using System.Data.Common;
using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Entidades;
using MySql.Data.MySqlClient;

namespace FarmaciaUTC.Datos.MySql;

/// <summary>DAO de productos en MySQL con consultas parametrizadas.</summary>
public class ProductoDao : IRepositorioProductos
{
    private const string TipoMedicamento = "MEDICAMENTO";
    private const string TipoArticulo = "ARTICULO";
    private const int ErrorFilaReferenciada = 1451;
    private readonly ConexionMySql _conexion;

    /// <summary>Crea el DAO con la conexión indicada.</summary>
    public ProductoDao(ConexionMySql conexion) =>
        _conexion = conexion ?? throw new ArgumentNullException(nameof(conexion));

    /// <inheritdoc />
    public Producto Agregar(Producto entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);
        const string sql = """
            INSERT INTO productos (tipo, codigo, nombre, descripcion, precio, stock,
                principio_activo, concentracion, presentacion, laboratorio, condicion_venta, fecha_vencimiento, marca, categoria)
            VALUES (@tipo, @codigo, @nombre, @descripcion, @precio, @stock,
                @principioActivo, @concentracion, @presentacion, @laboratorio, @condicionVenta, @fechaVencimiento, @marca, @categoria)
            """;
        return Ejecutar("Error al registrar el producto en la base de datos.", con =>
        {
            using var cmd = CrearComando(sql, con, entidad);
            cmd.ExecuteNonQuery();
            entidad.Id = (int)cmd.LastInsertedId;
            return entidad;
        });
    }

    /// <inheritdoc />
    public Producto? ObtenerPorId(int id) => Ejecutar("Error al consultar el producto.", con =>
    {
        using var cmd = new MySqlCommand("SELECT * FROM productos WHERE id = @id", con);
        cmd.Parameters.AddWithValue("@id", id);
        using var lector = cmd.ExecuteReader();
        return lector.Read() ? Mapear(lector) : null;
    });

    /// <inheritdoc />
    public Producto? ObtenerPorCodigo(string codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo)) return null;
        return Ejecutar("Error al consultar el producto.", con =>
        {
            using var cmd = new MySqlCommand("SELECT * FROM productos WHERE codigo = @codigo", con);
            cmd.Parameters.AddWithValue("@codigo", codigo.Trim());
            using var lector = cmd.ExecuteReader();
            return lector.Read() ? Mapear(lector) : null;
        });
    }

    /// <inheritdoc />
    public IReadOnlyList<Producto> ObtenerTodos() => Ejecutar("Error al consultar los productos.", con =>
    {
        using var cmd = new MySqlCommand("SELECT * FROM productos ORDER BY id", con);
        using var lector = cmd.ExecuteReader();
        var lista = new List<Producto>();
        while (lector.Read()) lista.Add(Mapear(lector));
        return (IReadOnlyList<Producto>)lista;
    });

    /// <inheritdoc />
    public bool Actualizar(Producto entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);
        const string sql = """
            UPDATE productos SET tipo=@tipo, codigo=@codigo, nombre=@nombre, descripcion=@descripcion,
                precio=@precio, stock=@stock, principio_activo=@principioActivo, concentracion=@concentracion,
                presentacion=@presentacion, laboratorio=@laboratorio, condicion_venta=@condicionVenta,
                fecha_vencimiento=@fechaVencimiento, marca=@marca, categoria=@categoria
            WHERE id=@id
            """;
        return Ejecutar("Error al actualizar el producto.", con =>
        {
            using var cmd = CrearComando(sql, con, entidad);
            cmd.Parameters.AddWithValue("@id", entidad.Id);
            return cmd.ExecuteNonQuery() > 0 || ObtenerPorId(entidad.Id) is not null;
        });
    }

    /// <inheritdoc />
    public bool Eliminar(int id)
    {
        try
        {
            using var con = _conexion.Abrir();
            using var cmd = new MySqlCommand("DELETE FROM productos WHERE id = @id", con);
            cmd.Parameters.AddWithValue("@id", id);
            return cmd.ExecuteNonQuery() > 0;
        }
        catch (MySqlException ex) when (ex.Number == ErrorFilaReferenciada)
        {
            throw new InvalidOperationException("No se puede eliminar el producto porque tiene ventas registradas.", ex);
        }
        catch (MySqlException ex)
        {
            throw new DatosException("Error al eliminar el producto.", ex);
        }
    }

    private T Ejecutar<T>(string errorMsg, Func<MySqlConnection, T> accion)
    {
        try
        {
            using var con = _conexion.Abrir();
            return accion(con);
        }
        catch (MySqlException ex) { throw new DatosException(errorMsg, ex); }
    }

    private static MySqlCommand CrearComando(string sql, MySqlConnection con, Producto p)
    {
        var med = p as Medicamento;
        var art = p as ArticuloCuidadoPersonal;
        var cmd = new MySqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@tipo", med is not null ? TipoMedicamento : TipoArticulo);
        cmd.Parameters.AddWithValue("@codigo", p.Codigo);
        cmd.Parameters.AddWithValue("@nombre", p.Nombre);
        cmd.Parameters.AddWithValue("@descripcion", p.Descripcion);
        cmd.Parameters.AddWithValue("@precio", p.Precio);
        cmd.Parameters.AddWithValue("@stock", p.Stock);
        cmd.Parameters.AddWithValue("@principioActivo", med?.PrincipioActivo);
        cmd.Parameters.AddWithValue("@concentracion", med?.Concentracion);
        cmd.Parameters.AddWithValue("@presentacion", med?.Presentacion);
        cmd.Parameters.AddWithValue("@laboratorio", med?.Laboratorio);
        cmd.Parameters.AddWithValue("@condicionVenta", med is null ? null : (int)med.Condicion);
        cmd.Parameters.AddWithValue("@fechaVencimiento", med?.FechaVencimiento.Date);
        cmd.Parameters.AddWithValue("@marca", art?.Marca);
        cmd.Parameters.AddWithValue("@categoria", art?.Categoria);
        return cmd;
    }

    private static Producto Mapear(DbDataReader f)
    {
        var tipo = f.GetString(f.GetOrdinal("tipo"));
        Producto p = tipo switch
        {
            TipoMedicamento => new Medicamento
            {
                PrincipioActivo = Texto(f, "principio_activo"),
                Concentracion = Texto(f, "concentracion"),
                Presentacion = Texto(f, "presentacion"),
                Laboratorio = Texto(f, "laboratorio"),
                Condicion = (CondicionVenta)f.GetInt32(f.GetOrdinal("condicion_venta")),
                FechaVencimiento = f.GetDateTime(f.GetOrdinal("fecha_vencimiento"))
            },
            TipoArticulo => new ArticuloCuidadoPersonal { Marca = Texto(f, "marca"), Categoria = Texto(f, "categoria") },
            _ => throw new InvalidOperationException($"Tipo desconocido: '{tipo}'.")
        };

        p.Id = f.GetInt32(f.GetOrdinal("id"));
        p.Codigo = f.GetString(f.GetOrdinal("codigo"));
        p.Nombre = f.GetString(f.GetOrdinal("nombre"));
        p.Descripcion = f.GetString(f.GetOrdinal("descripcion"));
        p.Precio = f.GetDecimal(f.GetOrdinal("precio"));
        p.Stock = f.GetInt32(f.GetOrdinal("stock"));
        return p;
    }

    private static string Texto(DbDataReader f, string col)
    {
        var idx = f.GetOrdinal(col);
        return f.IsDBNull(idx) ? string.Empty : f.GetString(idx);
    }
}
