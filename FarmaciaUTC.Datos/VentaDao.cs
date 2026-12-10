using System.Data.Common;
using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Entidades;
using MySql.Data.MySqlClient;

namespace FarmaciaUTC.Datos.MySql;

/// <summary>
/// DAO de ventas en MySQL. Maneja en transacciones atómicas las tablas <c>recetas</c>,
/// <c>ventas</c>, <c>detalle_venta</c> y el ajuste de stock en <c>productos</c>.
/// </summary>
public class VentaDao : IRepositorio<Venta>
{
    private const string SqlSelectVentas = """
        SELECT v.*, r.numero AS receta_numero, r.nombre_medico, r.codigo_medico, r.fecha_emision
        FROM ventas v LEFT JOIN recetas r ON r.id = v.receta_id
        """;

    private readonly ConexionMySql _conexion;

    /// <summary>Crea el DAO recibiendo la conexión MySQL.</summary>
    public VentaDao(ConexionMySql conexion) =>
        _conexion = conexion ?? throw new ArgumentNullException(nameof(conexion));

    /// <summary>Guarda la venta (receta, cabecera y detalles) dentro de una transacción.</summary>
    public Venta Agregar(Venta entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);
        _conexion.EjecutarTransaccion("Error al registrar la venta.", (con, tx) => InsertarVentaCompleta(entidad, con, tx));
        return entidad;
    }

    /// <summary>Descuenta el stock de cada producto y guarda la venta completa en una sola transacción.</summary>
    public Venta RegistrarConStock(Venta venta)
    {
        ArgumentNullException.ThrowIfNull(venta);
        const string sqlStock = "UPDATE productos SET stock = stock - @c WHERE id = @id AND stock >= @c";

        _conexion.EjecutarTransaccion("Error al registrar la venta con stock.", (con, tx) =>
        {
            foreach (var d in venta.Detalles)
            {
                using var cmd = ConexionMySql.CrearComando(sqlStock, con, tx, ("@c", d.Cantidad), ("@id", d.ProductoId));
                if (cmd.ExecuteNonQuery() == 0)
                    throw new InvalidOperationException($"No se pudo descontar el stock de '{d.NombreProducto}'.");
            }
            InsertarVentaCompleta(venta, con, tx);
        });
        return venta;
    }

    /// <summary>Devuelve el stock a los productos existentes y elimina la venta en una sola transacción.</summary>
    public bool AnularConStock(int ventaId)
    {
        var venta = ObtenerPorId(ventaId);
        if (venta is null) return false;

        var eliminada = false;
        _conexion.EjecutarTransaccion("Error al anular la venta.", (con, tx) =>
        {
            foreach (var d in venta.Detalles)
            {
                using var cmd = ConexionMySql.CrearComando("UPDATE productos SET stock = stock + @c WHERE id = @id", con, tx, ("@c", d.Cantidad), ("@id", d.ProductoId));
                if (cmd.ExecuteNonQuery() == 0)
                    throw new InvalidOperationException($"No se puede anular la venta porque el producto '{d.NombreProducto}' (ID {d.ProductoId}) ya no existe.");
            }
            eliminada = EliminarEnTransaccion(ventaId, con, tx);
        });
        return eliminada;
    }

    /// <summary>Devuelve el mayor consecutivo registrado para el prefijo (ej. "F" → último número de F-000001).</summary>
    public int ObtenerUltimoConsecutivo(string prefijo)
    {
        if (string.IsNullOrWhiteSpace(prefijo))
            throw new ArgumentException("El prefijo es obligatorio.", nameof(prefijo));

        const string sql = "SELECT MAX(CAST(SUBSTRING_INDEX(numero_comprobante, '-', -1) AS UNSIGNED)) FROM ventas WHERE numero_comprobante LIKE @p";
        return _conexion.Ejecutar("Error al consultar el consecutivo de ventas.", con =>
        {
            using var cmd = ConexionMySql.CrearComando(sql, con, null, ("@p", $"{prefijo.Trim()}-%"));
            var res = cmd.ExecuteScalar();
            return res is null or DBNull ? 0 : Convert.ToInt32(res);
        });
    }

    /// <summary>Busca una venta por Id reconstruyendo su receta y todas sus líneas de detalle.</summary>
    public Venta? ObtenerPorId(int id) => _conexion.Ejecutar("Error al consultar la venta.", con =>
    {
        Venta? venta;
        using (var cmd = ConexionMySql.CrearComando($"{SqlSelectVentas} WHERE v.id = @id", con, null, ("@id", id)))
        using (var lector = cmd.ExecuteReader())
        {
            if (!lector.Read()) return null;
            venta = MapearVenta(lector);
        }

        using var cmdDet = ConexionMySql.CrearComando("SELECT * FROM detalle_venta WHERE venta_id = @id ORDER BY id", con, null, ("@id", id));
        using var lectorDet = cmdDet.ExecuteReader();
        while (lectorDet.Read()) venta.CargarDetalle(MapearDetalle(lectorDet));
        return venta;
    });

    /// <summary>Devuelve todas las ventas con su receta y detalles ordenadas por Id.</summary>
    public IReadOnlyList<Venta> ObtenerTodos() => _conexion.Ejecutar("Error al consultar las ventas.", con =>
    {
        var ventas = new List<Venta>();
        using (var cmd = new MySqlCommand($"{SqlSelectVentas} ORDER BY v.id", con))
        using (var lector = cmd.ExecuteReader())
            while (lector.Read()) ventas.Add(MapearVenta(lector));

        if (ventas.Count == 0) return (IReadOnlyList<Venta>)ventas;

        var porId = ventas.ToDictionary(v => v.Id);
        using var cmdDet = new MySqlCommand("SELECT * FROM detalle_venta ORDER BY venta_id, id", con);
        using var lectorDet = cmdDet.ExecuteReader();
        while (lectorDet.Read())
            if (porId.TryGetValue(lectorDet.GetInt32(lectorDet.GetOrdinal("venta_id")), out var v))
                v.CargarDetalle(MapearDetalle(lectorDet));

        return (IReadOnlyList<Venta>)ventas;
    });

    /// <summary>Actualiza una venta existente, su receta y sus líneas en una transacción.</summary>
    public bool Actualizar(Venta entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);
        var existe = false;

        _conexion.EjecutarTransaccion("Error al actualizar la venta.", (con, tx) =>
        {
            if (!BuscarRecetaActual(entidad.Id, con, tx, out var recetaAnteriorId)) return;
            existe = true;

            int? recetaId = entidad.Receta is null ? null : InsertarReceta(entidad.Receta, con, tx);
            const string sql = "UPDATE ventas SET numero_comprobante=@num, fecha=@fec, cliente_id=@cli, nombre_cliente=@nom, receta_id=@rec WHERE id=@id";
            using (var cmd = ConexionMySql.CrearComando(sql, con, tx,
                ("@num", entidad.NumeroComprobante), ("@fec", entidad.Fecha), ("@cli", entidad.ClienteId),
                ("@nom", entidad.NombreCliente), ("@rec", recetaId), ("@id", entidad.Id)))
                cmd.ExecuteNonQuery();

            if (recetaAnteriorId.HasValue)
            {
                using var cmdRec = ConexionMySql.CrearComando("DELETE FROM recetas WHERE id = @id", con, tx, ("@id", recetaAnteriorId.Value));
                cmdRec.ExecuteNonQuery();
            }

            using (var cmdDel = ConexionMySql.CrearComando("DELETE FROM detalle_venta WHERE venta_id = @id", con, tx, ("@id", entidad.Id)))
                cmdDel.ExecuteNonQuery();

            foreach (var d in entidad.Detalles) InsertarDetalle(entidad.Id, d, con, tx);
        });
        return existe;
    }

    /// <summary>Elimina una venta, sus detalles (ON DELETE CASCADE) y su receta asociada.</summary>
    public bool Eliminar(int id)
    {
        var eliminada = false;
        _conexion.EjecutarTransaccion("Error al eliminar la venta.", (con, tx) => eliminada = EliminarEnTransaccion(id, con, tx));
        return eliminada;
    }

    private static void InsertarVentaCompleta(Venta v, MySqlConnection con, MySqlTransaction tx)
    {
        int? recetaId = v.Receta is null ? null : InsertarReceta(v.Receta, con, tx);
        const string sql = "INSERT INTO ventas (numero_comprobante, fecha, cliente_id, nombre_cliente, receta_id) VALUES (@num, @fec, @cli, @nom, @rec)";
        using (var cmd = ConexionMySql.CrearComando(sql, con, tx,
            ("@num", v.NumeroComprobante), ("@fec", v.Fecha), ("@cli", v.ClienteId), ("@nom", v.NombreCliente), ("@rec", recetaId)))
        {
            cmd.ExecuteNonQuery();
            v.Id = (int)cmd.LastInsertedId;
        }
        foreach (var d in v.Detalles) InsertarDetalle(v.Id, d, con, tx);
    }

    private static bool EliminarEnTransaccion(int id, MySqlConnection con, MySqlTransaction tx)
    {
        if (!BuscarRecetaActual(id, con, tx, out var recetaId)) return false;
        using (var cmd = ConexionMySql.CrearComando("DELETE FROM ventas WHERE id = @id", con, tx, ("@id", id)))
            cmd.ExecuteNonQuery();
        if (recetaId.HasValue)
        {
            using var cmdRec = ConexionMySql.CrearComando("DELETE FROM recetas WHERE id = @id", con, tx, ("@id", recetaId.Value));
            cmdRec.ExecuteNonQuery();
        }
        return true;
    }

    private static bool BuscarRecetaActual(int ventaId, MySqlConnection con, MySqlTransaction tx, out int? recetaId)
    {
        recetaId = null;
        using var cmd = ConexionMySql.CrearComando("SELECT receta_id FROM ventas WHERE id = @id", con, tx, ("@id", ventaId));
        using var lector = cmd.ExecuteReader();
        if (!lector.Read()) return false;
        if (!lector.IsDBNull(0)) recetaId = lector.GetInt32(0);
        return true;
    }

    private static int InsertarReceta(Receta r, MySqlConnection con, MySqlTransaction tx)
    {
        const string sql = "INSERT INTO recetas (numero, nombre_medico, codigo_medico, fecha_emision) VALUES (@n, @m, @c, @f)";
        using var cmd = ConexionMySql.CrearComando(sql, con, tx, ("@n", r.Numero), ("@m", r.NombreMedico), ("@c", r.CodigoMedico), ("@f", r.FechaEmision.Date));
        cmd.ExecuteNonQuery();
        return r.Id = (int)cmd.LastInsertedId;
    }

    private static void InsertarDetalle(int ventaId, DetalleVenta d, MySqlConnection con, MySqlTransaction tx)
    {
        const string sql = """
            INSERT INTO detalle_venta (venta_id, producto_id, codigo_producto, nombre_producto, cantidad, precio_unitario, tasa_impuesto, requiere_receta)
            VALUES (@v, @p, @cod, @nom, @cant, @pre, @iva, @rx)
            """;
        using var cmd = ConexionMySql.CrearComando(sql, con, tx,
            ("@v", ventaId), ("@p", d.ProductoId), ("@cod", d.CodigoProducto), ("@nom", d.NombreProducto),
            ("@cant", d.Cantidad), ("@pre", d.PrecioUnitario), ("@iva", d.TasaImpuesto), ("@rx", d.RequiereReceta));
        cmd.ExecuteNonQuery();
        d.Id = (int)cmd.LastInsertedId;
    }

    private static Venta MapearVenta(DbDataReader f)
    {
        var idxReceta = f.GetOrdinal("receta_id");
        return new Venta
        {
            Id = f.GetInt32(f.GetOrdinal("id")),
            NumeroComprobante = f.GetString(f.GetOrdinal("numero_comprobante")),
            Fecha = f.GetDateTime(f.GetOrdinal("fecha")),
            ClienteId = f.GetInt32(f.GetOrdinal("cliente_id")),
            NombreCliente = f.GetString(f.GetOrdinal("nombre_cliente")),
            Receta = f.IsDBNull(idxReceta) ? null : new Receta
            {
                Id = f.GetInt32(idxReceta),
                Numero = f.GetString(f.GetOrdinal("receta_numero")),
                NombreMedico = f.GetString(f.GetOrdinal("nombre_medico")),
                CodigoMedico = f.GetString(f.GetOrdinal("codigo_medico")),
                FechaEmision = f.GetDateTime(f.GetOrdinal("fecha_emision"))
            }
        };
    }

    private static DetalleVenta MapearDetalle(DbDataReader f) => new()
    {
        Id = f.GetInt32(f.GetOrdinal("id")),
        ProductoId = f.GetInt32(f.GetOrdinal("producto_id")),
        CodigoProducto = f.GetString(f.GetOrdinal("codigo_producto")),
        NombreProducto = f.GetString(f.GetOrdinal("nombre_producto")),
        Cantidad = f.GetInt32(f.GetOrdinal("cantidad")),
        PrecioUnitario = f.GetDecimal(f.GetOrdinal("precio_unitario")),
        TasaImpuesto = f.GetDecimal(f.GetOrdinal("tasa_impuesto")),
        RequiereReceta = f.GetBoolean(f.GetOrdinal("requiere_receta"))
    };
}
