using System.Data.Common;
using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Entidades;
using MySql.Data.MySqlClient;

namespace FarmaciaUTC.Datos.MySql;

/// <summary>
/// DAO de ventas en MySQL. Guarda y reconstruye la relación completa de una venta:
/// su receta opcional (<c>recetas</c>), la cabecera (<c>ventas</c>) y sus líneas (<c>detalle_venta</c>).
/// </summary>
public class VentaDao : IRepositorio<Venta>
{
    private readonly ConexionMySql _conexion;

    /// <summary>Crea el DAO con la conexión indicada.</summary>
    public VentaDao(ConexionMySql conexion)
    {
        _conexion = conexion ?? throw new ArgumentNullException(nameof(conexion));
    }

    /// <inheritdoc />
    public Venta Agregar(Venta entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);

        using var conexion = _conexion.Abrir();
        using var transaccion = conexion.BeginTransaction();

        try
        {
            AgregarEnTransaccion(entidad, conexion, transaccion);
            transaccion.Commit();
            return entidad;
        }
        catch (MySqlException ex)
        {
            transaccion.Rollback();
            throw new DatosException("Error al registrar la venta en la base de datos.", ex);
        }
        catch
        {
            transaccion.Rollback();
            throw;
        }
    }

    /// <summary>
    /// Registra la venta (receta, cabecera y detalles) y descuenta el stock de cada producto
    /// dentro de una única transacción de MySQL. Si algo falla, hace <c>Rollback</c> de todo.
    /// </summary>
    /// <param name="venta">Venta a registrar.</param>
    /// <returns>La venta con su Id asignado.</returns>
    public Venta RegistrarConStock(Venta venta)
    {
        ArgumentNullException.ThrowIfNull(venta);

        const string sqlDescontarStock = """
            UPDATE productos
            SET stock = stock - @cantidad
            WHERE id = @productoId AND stock >= @cantidad
            """;

        using var conexion = _conexion.Abrir();
        using var transaccion = conexion.BeginTransaction();

        try
        {
            foreach (var detalle in venta.Detalles)
            {
                using var comandoStock = new MySqlCommand(sqlDescontarStock, conexion, transaccion);
                comandoStock.Parameters.AddWithValue("@cantidad", detalle.Cantidad);
                comandoStock.Parameters.AddWithValue("@productoId", detalle.ProductoId);

                if (comandoStock.ExecuteNonQuery() == 0)
                {
                    throw new InvalidOperationException(
                        $"No se pudo descontar el stock del producto '{detalle.NombreProducto}' (ID {detalle.ProductoId}).");
                }
            }

            AgregarEnTransaccion(venta, conexion, transaccion);
            transaccion.Commit();
            return venta;
        }
        catch (MySqlException ex)
        {
            transaccion.Rollback();
            throw new DatosException("Error al registrar la venta en la base de datos.", ex);
        }
        catch
        {
            transaccion.Rollback();
            throw;
        }
    }

    /// <summary>
    /// Anula una venta (elimina detalles, cabecera y receta) y devuelve el stock de sus productos
    /// dentro de una única transacción de MySQL.
    /// </summary>
    /// <param name="ventaId">Identificador de la venta a anular.</param>
    /// <returns><c>true</c> si la venta existía y fue anulada.</returns>
    public bool AnularConStock(int ventaId)
    {
        const string sqlDevolverStock = """
            UPDATE productos
            SET stock = stock + @cantidad
            WHERE id = @productoId
            """;

        var venta = ObtenerPorId(ventaId);
        if (venta is null)
            return false;

        using var conexion = _conexion.Abrir();
        using var transaccion = conexion.BeginTransaction();

        try
        {
            foreach (var detalle in venta.Detalles)
            {
                using var comandoStock = new MySqlCommand(sqlDevolverStock, conexion, transaccion);
                comandoStock.Parameters.AddWithValue("@cantidad", detalle.Cantidad);
                comandoStock.Parameters.AddWithValue("@productoId", detalle.ProductoId);
                comandoStock.ExecuteNonQuery();
            }

            var eliminada = EliminarEnTransaccion(ventaId, conexion, transaccion);
            transaccion.Commit();
            return eliminada;
        }
        catch (MySqlException ex)
        {
            transaccion.Rollback();
            throw new DatosException("Error al registrar la venta en la base de datos.", ex);
        }
        catch
        {
            transaccion.Rollback();
            throw;
        }
    }

    /// <summary>
    /// Obtiene el último número consecutivo registrado en la base de datos para el prefijo indicado
    /// (por ejemplo, para <c>"F"</c> busca comprobantes con formato <c>"F-000001"</c>).
    /// </summary>
    /// <param name="prefijo">Prefijo del comprobante (como <c>"F"</c> o <c>"P"</c>).</param>
    /// <returns>El mayor número usado con ese prefijo, o <c>0</c> si aún no hay ventas.</returns>
    public int ObtenerUltimoConsecutivo(string prefijo)
    {
        if (string.IsNullOrWhiteSpace(prefijo))
            throw new ArgumentException("El prefijo es obligatorio.", nameof(prefijo));

        const string sql = """
            SELECT MAX(CAST(SUBSTRING_INDEX(numero_comprobante, '-', -1) AS UNSIGNED))
            FROM ventas
            WHERE numero_comprobante LIKE @patron
            """;

        try
        {
            using var conexion = _conexion.Abrir();
            using var comando = new MySqlCommand(sql, conexion);
            comando.Parameters.AddWithValue("@patron", $"{prefijo.Trim()}-%");

            var resultado = comando.ExecuteScalar();
            return resultado is null or DBNull ? 0 : Convert.ToInt32(resultado);
        }
        catch (MySqlException ex)
        {
            throw new DatosException("Error al consultar el consecutivo de ventas en la base de datos.", ex);
        }
    }

    /// <inheritdoc />
    public Venta? ObtenerPorId(int id)
    {
        const string sql = """
            SELECT v.id, v.numero_comprobante, v.fecha, v.cliente_id, v.nombre_cliente, v.receta_id,
                   r.numero AS receta_numero, r.nombre_medico, r.codigo_medico, r.fecha_emision
            FROM ventas v
            LEFT JOIN recetas r ON r.id = v.receta_id
            WHERE v.id = @id
            """;

        try
        {
            using var conexion = _conexion.Abrir();
            using var comando = new MySqlCommand(sql, conexion);
            comando.Parameters.AddWithValue("@id", id);

            Venta? venta;
            using (var lector = comando.ExecuteReader())
            {
                if (!lector.Read())
                    return null;

                venta = MapearVenta(lector);
            }

            CargarDetalles(conexion, venta);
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
            SELECT v.id, v.numero_comprobante, v.fecha, v.cliente_id, v.nombre_cliente, v.receta_id,
                   r.numero AS receta_numero, r.nombre_medico, r.codigo_medico, r.fecha_emision
            FROM ventas v
            LEFT JOIN recetas r ON r.id = v.receta_id
            ORDER BY v.id
            """;

        const string sqlDetalles = """
            SELECT id, venta_id, producto_id, codigo_producto, nombre_producto,
                   cantidad, precio_unitario, tasa_impuesto, requiere_receta
            FROM detalle_venta
            ORDER BY venta_id, id
            """;

        try
        {
            using var conexion = _conexion.Abrir();

            var ventas = new List<Venta>();
            using (var comandoVentas = new MySqlCommand(sqlVentas, conexion))
            using (var lectorVentas = comandoVentas.ExecuteReader())
            {
                while (lectorVentas.Read())
                    ventas.Add(MapearVenta(lectorVentas));
            }

            if (ventas.Count == 0)
                return ventas;

            var porId = ventas.ToDictionary(v => v.Id);
            using var comandoDetalles = new MySqlCommand(sqlDetalles, conexion);
            using var lectorDetalles = comandoDetalles.ExecuteReader();
            while (lectorDetalles.Read())
            {
                var ventaId = lectorDetalles.GetInt32(lectorDetalles.GetOrdinal("venta_id"));
                if (porId.TryGetValue(ventaId, out var venta))
                    venta.CargarDetalle(MapearDetalle(lectorDetalles));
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

        const string sqlActualizarVenta = """
            UPDATE ventas
            SET numero_comprobante = @numeroComprobante,
                fecha = @fecha,
                cliente_id = @clienteId,
                nombre_cliente = @nombreCliente,
                receta_id = @recetaId
            WHERE id = @id
            """;

        using var conexion = _conexion.Abrir();
        using var transaccion = conexion.BeginTransaction();

        try
        {
            if (!ExisteVenta(entidad.Id, conexion, transaccion, out var recetaAnteriorId))
                return false;

            int? nuevaRecetaId = null;
            if (entidad.Receta is not null)
            {
                if (recetaAnteriorId.HasValue)
                {
                    entidad.Receta.Id = recetaAnteriorId.Value;
                    ActualizarReceta(entidad.Receta, conexion, transaccion);
                    nuevaRecetaId = recetaAnteriorId.Value;
                }
                else
                {
                    nuevaRecetaId = InsertarReceta(entidad.Receta, conexion, transaccion);
                }
            }

            using (var comandoVenta = new MySqlCommand(sqlActualizarVenta, conexion, transaccion))
            {
                comandoVenta.Parameters.AddWithValue("@numeroComprobante", entidad.NumeroComprobante);
                comandoVenta.Parameters.AddWithValue("@fecha", entidad.Fecha);
                comandoVenta.Parameters.AddWithValue("@clienteId", entidad.ClienteId);
                comandoVenta.Parameters.AddWithValue("@nombreCliente", entidad.NombreCliente);
                comandoVenta.Parameters.AddWithValue("@recetaId", nuevaRecetaId);
                comandoVenta.Parameters.AddWithValue("@id", entidad.Id);
                comandoVenta.ExecuteNonQuery();
            }

            if (recetaAnteriorId.HasValue && nuevaRecetaId is null)
                EliminarReceta(recetaAnteriorId.Value, conexion, transaccion);

            using (var comandoBorrarDetalles = new MySqlCommand(
                "DELETE FROM detalle_venta WHERE venta_id = @ventaId", conexion, transaccion))
            {
                comandoBorrarDetalles.Parameters.AddWithValue("@ventaId", entidad.Id);
                comandoBorrarDetalles.ExecuteNonQuery();
            }

            foreach (var detalle in entidad.Detalles)
                InsertarDetalle(entidad.Id, detalle, conexion, transaccion);

            transaccion.Commit();
            return true;
        }
        catch (MySqlException ex)
        {
            transaccion.Rollback();
            throw new DatosException("Error al registrar la venta en la base de datos.", ex);
        }
        catch
        {
            transaccion.Rollback();
            throw;
        }
    }

    /// <inheritdoc />
    public bool Eliminar(int id)
    {
        using var conexion = _conexion.Abrir();
        using var transaccion = conexion.BeginTransaction();

        try
        {
            var eliminada = EliminarEnTransaccion(id, conexion, transaccion);
            transaccion.Commit();
            return eliminada;
        }
        catch (MySqlException ex)
        {
            transaccion.Rollback();
            throw new DatosException("Error al registrar la venta en la base de datos.", ex);
        }
        catch
        {
            transaccion.Rollback();
            throw;
        }
    }

    private static void AgregarEnTransaccion(Venta entidad, MySqlConnection conexion, MySqlTransaction transaccion)
    {
        const string sqlVenta = """
            INSERT INTO ventas (numero_comprobante, fecha, cliente_id, nombre_cliente, receta_id)
            VALUES (@numeroComprobante, @fecha, @clienteId, @nombreCliente, @recetaId)
            """;

        int? recetaId = null;
        if (entidad.Receta is not null)
            recetaId = InsertarReceta(entidad.Receta, conexion, transaccion);

        using (var comandoVenta = new MySqlCommand(sqlVenta, conexion, transaccion))
        {
            comandoVenta.Parameters.AddWithValue("@numeroComprobante", entidad.NumeroComprobante);
            comandoVenta.Parameters.AddWithValue("@fecha", entidad.Fecha);
            comandoVenta.Parameters.AddWithValue("@clienteId", entidad.ClienteId);
            comandoVenta.Parameters.AddWithValue("@nombreCliente", entidad.NombreCliente);
            comandoVenta.Parameters.AddWithValue("@recetaId", recetaId);
            comandoVenta.ExecuteNonQuery();

            entidad.Id = (int)comandoVenta.LastInsertedId;
        }

        foreach (var detalle in entidad.Detalles)
            InsertarDetalle(entidad.Id, detalle, conexion, transaccion);
    }

    private static bool EliminarEnTransaccion(int id, MySqlConnection conexion, MySqlTransaction transaccion)
    {
        if (!ExisteVenta(id, conexion, transaccion, out var recetaId))
            return false;

        // detalle_venta se elimina automáticamente por ON DELETE CASCADE.
        using (var comandoVenta = new MySqlCommand("DELETE FROM ventas WHERE id = @id", conexion, transaccion))
        {
            comandoVenta.Parameters.AddWithValue("@id", id);
            comandoVenta.ExecuteNonQuery();
        }

        if (recetaId.HasValue)
            EliminarReceta(recetaId.Value, conexion, transaccion);

        return true;
    }

    private static bool ExisteVenta(
        int id,
        MySqlConnection conexion,
        MySqlTransaction transaccion,
        out int? recetaId)
    {
        recetaId = null;

        using var comando = new MySqlCommand("SELECT receta_id FROM ventas WHERE id = @id", conexion, transaccion);
        comando.Parameters.AddWithValue("@id", id);

        using var lector = comando.ExecuteReader();
        if (!lector.Read())
            return false;

        var indiceReceta = lector.GetOrdinal("receta_id");
        if (!lector.IsDBNull(indiceReceta))
            recetaId = lector.GetInt32(indiceReceta);

        return true;
    }

    private static int InsertarReceta(Receta receta, MySqlConnection conexion, MySqlTransaction transaccion)
    {
        const string sqlReceta = """
            INSERT INTO recetas (numero, nombre_medico, codigo_medico, fecha_emision)
            VALUES (@numero, @nombreMedico, @codigoMedico, @fechaEmision)
            """;

        using var comando = new MySqlCommand(sqlReceta, conexion, transaccion);
        comando.Parameters.AddWithValue("@numero", receta.Numero);
        comando.Parameters.AddWithValue("@nombreMedico", receta.NombreMedico);
        comando.Parameters.AddWithValue("@codigoMedico", receta.CodigoMedico);
        comando.Parameters.AddWithValue("@fechaEmision", receta.FechaEmision.Date);
        comando.ExecuteNonQuery();

        receta.Id = (int)comando.LastInsertedId;
        return receta.Id;
    }

    private static void ActualizarReceta(Receta receta, MySqlConnection conexion, MySqlTransaction transaccion)
    {
        const string sqlReceta = """
            UPDATE recetas
            SET numero = @numero,
                nombre_medico = @nombreMedico,
                codigo_medico = @codigoMedico,
                fecha_emision = @fechaEmision
            WHERE id = @id
            """;

        using var comando = new MySqlCommand(sqlReceta, conexion, transaccion);
        comando.Parameters.AddWithValue("@numero", receta.Numero);
        comando.Parameters.AddWithValue("@nombreMedico", receta.NombreMedico);
        comando.Parameters.AddWithValue("@codigoMedico", receta.CodigoMedico);
        comando.Parameters.AddWithValue("@fechaEmision", receta.FechaEmision.Date);
        comando.Parameters.AddWithValue("@id", receta.Id);
        comando.ExecuteNonQuery();
    }

    private static void EliminarReceta(int recetaId, MySqlConnection conexion, MySqlTransaction transaccion)
    {
        using var comando = new MySqlCommand("DELETE FROM recetas WHERE id = @id", conexion, transaccion);
        comando.Parameters.AddWithValue("@id", recetaId);
        comando.ExecuteNonQuery();
    }

    private static void InsertarDetalle(
        int ventaId,
        DetalleVenta detalle,
        MySqlConnection conexion,
        MySqlTransaction transaccion)
    {
        const string sqlDetalle = """
            INSERT INTO detalle_venta (venta_id, producto_id, codigo_producto, nombre_producto,
                cantidad, precio_unitario, tasa_impuesto, requiere_receta)
            VALUES (@ventaId, @productoId, @codigoProducto, @nombreProducto,
                @cantidad, @precioUnitario, @tasaImpuesto, @requiereReceta)
            """;

        using var comando = new MySqlCommand(sqlDetalle, conexion, transaccion);
        comando.Parameters.AddWithValue("@ventaId", ventaId);
        comando.Parameters.AddWithValue("@productoId", detalle.ProductoId);
        comando.Parameters.AddWithValue("@codigoProducto", detalle.CodigoProducto);
        comando.Parameters.AddWithValue("@nombreProducto", detalle.NombreProducto);
        comando.Parameters.AddWithValue("@cantidad", detalle.Cantidad);
        comando.Parameters.AddWithValue("@precioUnitario", detalle.PrecioUnitario);
        comando.Parameters.AddWithValue("@tasaImpuesto", detalle.TasaImpuesto);
        comando.Parameters.AddWithValue("@requiereReceta", detalle.RequiereReceta);
        comando.ExecuteNonQuery();

        detalle.Id = (int)comando.LastInsertedId;
    }

    private static void CargarDetalles(MySqlConnection conexion, Venta venta)
    {
        const string sql = """
            SELECT id, venta_id, producto_id, codigo_producto, nombre_producto,
                   cantidad, precio_unitario, tasa_impuesto, requiere_receta
            FROM detalle_venta
            WHERE venta_id = @ventaId
            ORDER BY id
            """;

        using var comando = new MySqlCommand(sql, conexion);
        comando.Parameters.AddWithValue("@ventaId", venta.Id);
        using var lector = comando.ExecuteReader();

        while (lector.Read())
            venta.CargarDetalle(MapearDetalle(lector));
    }

    private static Venta MapearVenta(DbDataReader fila)
    {
        var venta = new Venta
        {
            Id = fila.GetInt32(fila.GetOrdinal("id")),
            NumeroComprobante = fila.GetString(fila.GetOrdinal("numero_comprobante")),
            Fecha = fila.GetDateTime(fila.GetOrdinal("fecha")),
            ClienteId = fila.GetInt32(fila.GetOrdinal("cliente_id")),
            NombreCliente = fila.GetString(fila.GetOrdinal("nombre_cliente"))
        };

        var indiceReceta = fila.GetOrdinal("receta_id");
        if (!fila.IsDBNull(indiceReceta))
        {
            venta.Receta = new Receta
            {
                Id = fila.GetInt32(indiceReceta),
                Numero = fila.GetString(fila.GetOrdinal("receta_numero")),
                NombreMedico = fila.GetString(fila.GetOrdinal("nombre_medico")),
                CodigoMedico = fila.GetString(fila.GetOrdinal("codigo_medico")),
                FechaEmision = fila.GetDateTime(fila.GetOrdinal("fecha_emision"))
            };
        }

        return venta;
    }

    private static DetalleVenta MapearDetalle(DbDataReader fila) => new()
    {
        Id = fila.GetInt32(fila.GetOrdinal("id")),
        ProductoId = fila.GetInt32(fila.GetOrdinal("producto_id")),
        CodigoProducto = fila.GetString(fila.GetOrdinal("codigo_producto")),
        NombreProducto = fila.GetString(fila.GetOrdinal("nombre_producto")),
        Cantidad = fila.GetInt32(fila.GetOrdinal("cantidad")),
        PrecioUnitario = fila.GetDecimal(fila.GetOrdinal("precio_unitario")),
        TasaImpuesto = fila.GetDecimal(fila.GetOrdinal("tasa_impuesto")),
        RequiereReceta = fila.GetBoolean(fila.GetOrdinal("requiere_receta"))
    };
}
