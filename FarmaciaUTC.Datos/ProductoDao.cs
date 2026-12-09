using System.Data.Common;
using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Entidades;
using MySql.Data.MySqlClient;

namespace FarmaciaUTC.Datos.MySql;

/// <summary>
/// DAO encargado del CRUD de productos (medicamentos y cuidado personal) en la tabla <c>productos</c>.
/// </summary>
public class ProductoDao : IRepositorioProductos
{
    private const string TipoMedicamento = "MEDICAMENTO";
    private const string TipoArticulo = "ARTICULO";
    private const int ErrorFilaReferenciada = 1451;
    private readonly ConexionMySql _conexion;

    /// <summary>Crea el DAO recibiendo la conexión MySQL.</summary>
    public ProductoDao(ConexionMySql conexion) =>
        _conexion = conexion ?? throw new ArgumentNullException(nameof(conexion));

    /// <summary>Inserta un producto nuevo (medicamento o artículo) y asigna su Id generado.</summary>
    public Producto Agregar(Producto entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);
        const string sql = """
            INSERT INTO productos (tipo, codigo, nombre, descripcion, precio, stock,
                principio_activo, concentracion, presentacion, laboratorio, condicion_venta, fecha_vencimiento, marca, categoria)
            VALUES (@tipo, @cod, @nom, @desc, @pre, @stock, @pa, @conc, @pres, @lab, @cond, @venc, @marca, @cat)
            """;
        return _conexion.Ejecutar("Error al registrar el producto.", con =>
        {
            using var cmd = ConexionMySql.CrearComando(sql, con, null, Parametros(entidad));
            cmd.ExecuteNonQuery();
            entidad.Id = (int)cmd.LastInsertedId;
            return entidad;
        });
    }

    /// <summary>Busca un producto por su Id.</summary>
    public Producto? ObtenerPorId(int id) => _conexion.Ejecutar("Error al consultar el producto.", con =>
    {
        using var cmd = ConexionMySql.CrearComando("SELECT * FROM productos WHERE id = @id", con, null, ("@id", id));
        using var lector = cmd.ExecuteReader();
        return lector.Read() ? Mapear(lector) : null;
    });

    /// <summary>Busca un producto por su código único.</summary>
    public Producto? ObtenerPorCodigo(string codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo)) return null;
        return _conexion.Ejecutar("Error al consultar el producto.", con =>
        {
            using var cmd = ConexionMySql.CrearComando("SELECT * FROM productos WHERE codigo = @cod", con, null, ("@cod", codigo.Trim()));
            using var lector = cmd.ExecuteReader();
            return lector.Read() ? Mapear(lector) : null;
        });
    }

    /// <summary>Devuelve todos los productos ordenados por Id.</summary>
    public IReadOnlyList<Producto> ObtenerTodos() => _conexion.Ejecutar("Error al consultar los productos.", con =>
    {
        using var cmd = new MySqlCommand("SELECT * FROM productos ORDER BY id", con);
        using var lector = cmd.ExecuteReader();
        var lista = new List<Producto>();
        while (lector.Read()) lista.Add(Mapear(lector));
        return (IReadOnlyList<Producto>)lista;
    });

    /// <summary>Actualiza los datos de un producto existente.</summary>
    public bool Actualizar(Producto entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);
        const string sql = """
            UPDATE productos SET tipo=@tipo, codigo=@cod, nombre=@nom, descripcion=@desc, precio=@pre, stock=@stock,
                principio_activo=@pa, concentracion=@conc, presentacion=@pres, laboratorio=@lab,
                condicion_venta=@cond, fecha_vencimiento=@venc, marca=@marca, categoria=@cat WHERE id=@id
            """;
        return _conexion.Ejecutar("Error al actualizar el producto.", con =>
        {
            using var cmd = ConexionMySql.CrearComando(sql, con, null, [.. Parametros(entidad), ("@id", entidad.Id)]);
            return cmd.ExecuteNonQuery() > 0 || ObtenerPorId(entidad.Id) is not null;
        });
    }

    /// <summary>Elimina un producto si no aparece en ventas registradas (traduce error FK 1451).</summary>
    public bool Eliminar(int id)
    {
        try
        {
            using var con = _conexion.Abrir();
            using var cmd = ConexionMySql.CrearComando("DELETE FROM productos WHERE id = @id", con, null, ("@id", id));
            return cmd.ExecuteNonQuery() > 0;
        }
        catch (MySqlException ex) when (ex.Number == ErrorFilaReferenciada)
        {
            throw new InvalidOperationException("No se puede eliminar el producto porque tiene ventas registradas.", ex);
        }
        catch (MySqlException ex) { throw new DatosException("Error al eliminar el producto.", ex); }
    }

    private static (string, object?)[] Parametros(Producto p)
    {
        var med = p as Medicamento;
        var art = p as ArticuloCuidadoPersonal;
        return
        [
            ("@tipo", med is not null ? TipoMedicamento : TipoArticulo),
            ("@cod", p.Codigo), ("@nom", p.Nombre), ("@desc", p.Descripcion), ("@pre", p.Precio), ("@stock", p.Stock),
            ("@pa", med?.PrincipioActivo), ("@conc", med?.Concentracion), ("@pres", med?.Presentacion),
            ("@lab", med?.Laboratorio), ("@cond", med is null ? null : (int)med.Condicion), ("@venc", med?.FechaVencimiento.Date),
            ("@marca", art?.Marca), ("@cat", art?.Categoria)
        ];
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
            _ => throw new InvalidOperationException($"Tipo de producto desconocido: '{tipo}'.")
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
