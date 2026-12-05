using System.Data.Common;
using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Entidades;
using MySql.Data.MySqlClient;

namespace FarmaciaUTC.Datos.MySql;

/// <summary>
/// DAO de ventas en MySQL. Guarda y reconstruye receta, cabecera y detalles usando transacciones.
/// </summary>
public class VentaDao : IRepositorio<Venta>
{
    private readonly ConexionMySql _conexion;

    /// <summary>Crea el DAO con la conexión indicada.</summary>
    public VentaDao(ConexionMySql conexion) =>
        _conexion = conexion ?? throw new ArgumentNullException(nameof(conexion));

    /// <inheritdoc />
    public Venta Agregar(Venta entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);
        EjecutarTransaccion("Error al registrar la venta en la base de datos.",
            (con, tx) => InsertarVentaCompleta(entidad, con, tx));
        return entidad;
    }

    /// <summary>
    /// Descuenta el stock y registra receta, venta y detalles en una única transacción (<c>Commit</c>/<c>Rollback</c>).
    /// </summary>
    public Venta RegistrarConStock(Venta venta)
    {
        ArgumentNullException.ThrowIfNull(venta);
        const string sqlStock = "UPDATE productos SET stock = stock - @c WHERE id = @id AND stock >= @c";

        EjecutarTransaccion("Error al registrar la venta con stock en la base de datos.", (con, tx) =>
        {
            foreach (var d in venta.Detalles)
            {
                using var cmd = CrearComando(sqlStock, con, tx, ("@c", d.Cantidad), ("@id", d.ProductoId));
                if (cmd.ExecuteNonQuery() == 0)
                    throw new InvalidOperationException($"No se pudo descontar el stock de '{d.NombreProducto}'.");
            }
            InsertarVentaCompleta(venta, con, tx);
        });
        return venta;
    }

    /// <summary>Devuelve el stock y elimina la venta en una única transacción.</summary>
    public bool AnularConStock(int ventaId)
    {
        var venta = ObtenerPorId(ventaId);
        if (venta is null) return false;

        var eliminada = false;
        EjecutarTransaccion("Error al anular la venta en la base de datos.", (con, tx) =>
        {
            foreach (var d in venta.Detalles)
            {
                using var cmd = CrearComando("UPDATE productos SET stock = stock + @c WHERE id = @id", con, tx,
                    ("@c", d.Cantidad), ("@id", d.ProductoId));
                cmd.ExecuteNonQuery();
            }
            eliminada = EliminarEnTransaccion(ventaId, con, tx);
        });
        return eliminada;
    }

    /// <summary>Obtiene el último número consecutivo usado en MySQL para el prefijo indicado.</summary>
    public int ObtenerUltimoConsecutivo(string prefijo)
    {
        if (string.IsNullOrWhiteSpace(prefijo))
            throw new ArgumentException("El prefijo es obligatorio.", nameof(prefijo));

        const string sql = """
            SELECT MAX(CAST(SUBSTRING_INDEX(numero_comprobante, '-', -1) AS UNSIGNED))
            FROM ventas WHERE numero_comprobante LIKE @patron
            """;

        try
        {
            using var con = _conexion.Abrir();
            using var cmd = CrearComando(sql, con, null, ("@patron", $"{prefijo.Trim()}-%"));
            var res = cmd.ExecuteScalar();
            return res is null or DBNull ? 0 : Convert.ToInt32(res);
        }
        catch (MySqlException ex)
        {
            throw new DatosException("Error al consultar el consecutivo de ventas.", ex);
        }
    }

    /// <inheritdoc />
    public Venta? ObtenerPorId(int id)
    {
        const string sql = """
            SELECT v.*, r.numero AS receta_numero, r.nombre_medico, r.codigo_medico, r.fecha_emision
            FROM ventas v LEFT JOIN recetas r ON r.id = v.receta_id WHERE v.id = @id
            """;

        try
        {
            using var con = _conexion.Abrir();
            Venta? venta;
            using (var cmd = CrearComando(sql, con, null, ("@id", id)))
            using (var lector = cmd.ExecuteReader())
            {
                if (!lector.Read()) return null;
                venta = MapearVenta(lector);
            }

            using var cmdDet = CrearComando("SELECT * FROM detalle_venta WHERE venta_id = @id ORDER BY id", con, null, ("@id", id));
            using var lectorDet = cmdDet.ExecuteReader();
            while (lectorDet.Read())
                venta.CargarDetalle(MapearDetalle(lectorDet));

            return venta;
        }
        catch (MySqlException ex)
        {
            throw new DatosException("Error al consultar la venta en la base de datos.", ex);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<Venta> ObtenerTodos()
    {
        const string sqlVentas = """
            SELECT v.*, r.numero AS receta_numero, r.nombre_medico, r.codigo_medico, r.fecha_emision
            FROM ventas v LEFT JOIN recetas r ON r.id = v.receta_id ORDER BY v.id
            """;

        try
        {
            using var con = _conexion.Abrir();
            var ventas = new List<Venta>();
            using (var cmd = new MySqlCommand(sqlVentas, con))
            using (var lector = cmd.ExecuteReader())
                while (lector.Read()) ventas.Add(MapearVenta(lector));

            if (ventas.Count == 0) return ventas;

            var porId = ventas.ToDictionary(v => v.Id);
            using var cmdDet = new MySqlCommand("SELECT * FROM detalle_venta ORDER BY venta_id, id", con);
            using var lectorDet = cmdDet.ExecuteReader();
            while (lectorDet.Read())
            {
                if (porId.TryGetValue(lectorDet.GetInt32(lectorDet.GetOrdinal("venta_id")), out var v))
                    v.CargarDetalle(MapearDetalle(lectorDet));
            }
            return ventas;
        }
        catch (MySqlException ex)
        {
            throw new DatosException("Error al consultar las ventas en la base de datos.", ex);
        }
    }

    /// <inheritdoc />
    public bool Actualizar(Venta entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);
        var existe = false;

        EjecutarTransaccion("Error al actualizar la venta en la base de datos.", (con, tx) =>
        {
            if (!BuscarRecetaActual(entidad.Id, con, tx, out var recetaAnteriorId)) return;
            existe = true;

            int? recetaId = entidad.Receta is null ? null : InsertarReceta(entidad.Receta, con, tx);

            const string sql = """
                UPDATE ventas SET numero_comprobante = @num, fecha = @fec,
                    cliente_id = @cli, nombre_cliente = @nom, receta_id = @rec WHERE id = @id
                """;
            using (var cmd = CrearComando(sql, con, tx,
                ("@num", entidad.NumeroComprobante), ("@fec", entidad.Fecha), ("@cli", entidad.ClienteId),
                ("@nom", entidad.NombreCliente), ("@rec", recetaId), ("@id", entidad.Id)))
                cmd.ExecuteNonQuery();

            if (recetaAnteriorId.HasValue)
            {
                using var cmdRec = CrearComando("DELETE FROM recetas WHERE id = @id", con, tx, ("@id", recetaAnteriorId.Value));
                cmdRec.ExecuteNonQuery();
            }

            using (var cmdDel = CrearComando("DELETE FROM detalle_venta WHERE venta_id = @id", con, tx, ("@id", entidad.Id)))
                cmdDel.ExecuteNonQuery();

            foreach (var d in entidad.Detalles)
                InsertarDetalle(entidad.Id, d, con, tx);
        });
        return existe;
    }

    /// <inheritdoc />
    public bool Eliminar(int id)
    {
        var eliminada = false;
        EjecutarTransaccion("Error al eliminar la venta en la base de datos.",
            (con, tx) => eliminada = EliminarEnTransaccion(id, con, tx));
        return eliminada;
    }

    private void EjecutarTransaccion(string errorMsg, Action<MySqlConnection, MySqlTransaction> accion)
    {
        using var con = _conexion.Abrir();
        using var tx = con.BeginTransaction();
        try
        {
            accion(con, tx);
            tx.Commit();
        }
        catch (MySqlException ex)
        {
            tx.Rollback();
            throw new DatosException(errorMsg, ex);
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    private static void InsertarVentaCompleta(Venta v, MySqlConnection con, MySqlTransaction tx)
    {
        int? recetaId = v.Receta is null ? null : InsertarReceta(v.Receta, con, tx);

        const string sql = """
            INSERT INTO ventas (numero_comprobante, fecha, cliente_id, nombre_cliente, receta_id)
            VALUES (@num, @fec, @cli, @nom, @rec)
            """;
        using (var cmd = CrearComando(sql, con, tx,
            ("@num", v.NumeroComprobante), ("@fec", v.Fecha),
            ("@cli", v.ClienteId), ("@nom", v.NombreCliente), ("@rec", recetaId)))
        {
            cmd.ExecuteNonQuery();
            v.Id = (int)cmd.LastInsertedId;
        }

        foreach (var d in v.Detalles)
            InsertarDetalle(v.Id, d, con, tx);
    }

    private static bool EliminarEnTransaccion(int id, MySqlConnection con, MySqlTransaction tx)
    {
        if (!BuscarRecetaActual(id, con, tx, out var recetaId)) return false;

        using (var cmd = CrearComando("DELETE FROM ventas WHERE id = @id", con, tx, ("@id", id)))
            cmd.ExecuteNonQuery();

        if (recetaId.HasValue)
        {
            using var cmdRec = CrearComando("DELETE FROM recetas WHERE id = @id", con, tx, ("@id", recetaId.Value));
            cmdRec.ExecuteNonQuery();
        }
        return true;
    }

    private static bool BuscarRecetaActual(int ventaId, MySqlConnection con, MySqlTransaction tx, out int? recetaId)
    {
        recetaId = null;
        using var cmd = CrearComando("SELECT receta_id FROM ventas WHERE id = @id", con, tx, ("@id", ventaId));
        using var lector = cmd.ExecuteReader();
        if (!lector.Read()) return false;
        if (!lector.IsDBNull(0)) recetaId = lector.GetInt32(0);
        return true;
    }

    private static int InsertarReceta(Receta r, MySqlConnection con, MySqlTransaction tx)
    {
        const string sql = "INSERT INTO recetas (numero, nombre_medico, codigo_medico, fecha_emision) VALUES (@n, @m, @c, @f)";
        using var cmd = CrearComando(sql, con, tx,
            ("@n", r.Numero), ("@m", r.NombreMedico), ("@c", r.CodigoMedico), ("@f", r.FechaEmision.Date));
        cmd.ExecuteNonQuery();
        return r.Id = (int)cmd.LastInsertedId;
    }

    private static void InsertarDetalle(int ventaId, DetalleVenta d, MySqlConnection con, MySqlTransaction tx)
    {
        const string sql = """
            INSERT INTO detalle_venta (venta_id, producto_id, codigo_producto, nombre_producto,
                cantidad, precio_unitario, tasa_impuesto, requiere_receta)
            VALUES (@v, @p, @cod, @nom, @cant, @pre, @iva, @rx)
            """;
        using var cmd = CrearComando(sql, con, tx,
            ("@v", ventaId), ("@p", d.ProductoId), ("@cod", d.CodigoProducto), ("@nom", d.NombreProducto),
            ("@cant", d.Cantidad), ("@pre", d.PrecioUnitario), ("@iva", d.TasaImpuesto), ("@rx", d.RequiereReceta));
        cmd.ExecuteNonQuery();
        d.Id = (int)cmd.LastInsertedId;
    }

    private static MySqlCommand CrearComando(string sql, MySqlConnection con, MySqlTransaction? tx, params (string Nombre, object? Valor)[] parametros)
    {
        var cmd = tx is null ? new MySqlCommand(sql, con) : new MySqlCommand(sql, con, tx);
        foreach (var (nombre, valor) in parametros)
            cmd.Parameters.AddWithValue(nombre, valor);
        return cmd;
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
