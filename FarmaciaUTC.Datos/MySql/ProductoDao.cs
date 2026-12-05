using System.Data.Common;
using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Entidades;
using MySql.Data.MySqlClient;

namespace FarmaciaUTC.Datos.MySql;

/// <summary>
/// DAO de productos en MySQL. Es el ejemplo a seguir para los demás DAO:
/// consultas con parámetros, <c>using</c> en conexiones y comandos, y conversión fila ↔ objeto.
/// </summary>
public class ProductoDao : IRepositorioProductos
{
    private const string TipoMedicamento = "MEDICAMENTO";
    private const string TipoArticulo = "ARTICULO";

    /// <summary>Código de error de MySQL: la fila está siendo usada por otra tabla.</summary>
    private const int ErrorFilaReferenciada = 1451;

    private readonly ConexionMySql _conexion;

    /// <summary>Crea el DAO con la conexión indicada.</summary>
    public ProductoDao(ConexionMySql conexion)
    {
        _conexion = conexion ?? throw new ArgumentNullException(nameof(conexion));
    }

    /// <inheritdoc />
    /// <exception cref="DatosException">Si ocurre un error en la base de datos.</exception>
    public Producto Agregar(Producto entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);

        const string sql = """
            INSERT INTO productos (tipo, codigo, nombre, descripcion, precio, stock,
                principio_activo, concentracion, presentacion, laboratorio, condicion_venta, fecha_vencimiento,
                marca, categoria)
            VALUES (@tipo, @codigo, @nombre, @descripcion, @precio, @stock,
                @principioActivo, @concentracion, @presentacion, @laboratorio, @condicionVenta, @fechaVencimiento,
                @marca, @categoria)
            """;

        try
        {
            using var conexion = _conexion.Abrir();
            using var comando = new MySqlCommand(sql, conexion);
            AgregarParametros(comando, entidad);
            comando.ExecuteNonQuery();

            entidad.Id = (int)comando.LastInsertedId;
            return entidad;
        }
        catch (MySqlException ex)
        {
            throw new DatosException("Error al registrar el producto en la base de datos.", ex);
        }
    }

    /// <inheritdoc />
    /// <exception cref="DatosException">Si ocurre un error en la base de datos.</exception>
    public Producto? ObtenerPorId(int id)
    {
        try
        {
            using var conexion = _conexion.Abrir();
            using var comando = new MySqlCommand("SELECT * FROM productos WHERE id = @id", conexion);
            comando.Parameters.AddWithValue("@id", id);

            return LeerUno(comando);
        }
        catch (MySqlException ex)
        {
            throw new DatosException("Error al consultar el producto en la base de datos.", ex);
        }
    }

    /// <inheritdoc />
    /// <exception cref="DatosException">Si ocurre un error en la base de datos.</exception>
    public Producto? ObtenerPorCodigo(string codigo)
    {
        try
        {
            using var conexion = _conexion.Abrir();
            using var comando = new MySqlCommand("SELECT * FROM productos WHERE codigo = @codigo", conexion);
            comando.Parameters.AddWithValue("@codigo", codigo.Trim());

            return LeerUno(comando);
        }
        catch (MySqlException ex)
        {
            throw new DatosException("Error al consultar el producto en la base de datos.", ex);
        }
    }

    /// <inheritdoc />
    /// <exception cref="DatosException">Si ocurre un error en la base de datos.</exception>
    public IReadOnlyList<Producto> ObtenerTodos()
    {
        try
        {
            using var conexion = _conexion.Abrir();
            using var comando = new MySqlCommand("SELECT * FROM productos ORDER BY id", conexion);
            using var lector = comando.ExecuteReader();

            var productos = new List<Producto>();
            while (lector.Read())
                productos.Add(Mapear(lector));

            return productos;
        }
        catch (MySqlException ex)
        {
            throw new DatosException("Error al consultar los productos en la base de datos.", ex);
        }
    }

    /// <inheritdoc />
    /// <exception cref="DatosException">Si ocurre un error en la base de datos.</exception>
    public bool Actualizar(Producto entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);

        const string sql = """
            UPDATE productos
            SET tipo = @tipo, codigo = @codigo, nombre = @nombre, descripcion = @descripcion,
                precio = @precio, stock = @stock,
                principio_activo = @principioActivo, concentracion = @concentracion,
                presentacion = @presentacion, laboratorio = @laboratorio,
                condicion_venta = @condicionVenta, fecha_vencimiento = @fechaVencimiento,
                marca = @marca, categoria = @categoria
            WHERE id = @id
            """;

        try
        {
            using var conexion = _conexion.Abrir();
            using var comando = new MySqlCommand(sql, conexion);
            AgregarParametros(comando, entidad);
            comando.Parameters.AddWithValue("@id", entidad.Id);

            // Se cuenta la fila encontrada: MySQL puede devolver 0 si los datos no cambiaron.
            if (comando.ExecuteNonQuery() > 0)
                return true;

            return ObtenerPorId(entidad.Id) is not null;
        }
        catch (MySqlException ex)
        {
            throw new DatosException("Error al actualizar el producto en la base de datos.", ex);
        }
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">Si el producto ya aparece en alguna venta.</exception>
    /// <exception cref="DatosException">Si ocurre un error en la base de datos.</exception>
    public bool Eliminar(int id)
    {
        try
        {
            using var conexion = _conexion.Abrir();
            using var comando = new MySqlCommand("DELETE FROM productos WHERE id = @id", conexion);
            comando.Parameters.AddWithValue("@id", id);

            return comando.ExecuteNonQuery() > 0;
        }
        catch (MySqlException ex) when (ex.Number == ErrorFilaReferenciada)
        {
            throw new InvalidOperationException("No se puede eliminar el producto porque tiene ventas registradas.", ex);
        }
        catch (MySqlException ex)
        {
            throw new DatosException("Error al eliminar el producto en la base de datos.", ex);
        }
    }

    private static Producto? LeerUno(MySqlCommand comando)
    {
        using var lector = comando.ExecuteReader();
        return lector.Read() ? Mapear(lector) : null;
    }

    private static void AgregarParametros(MySqlCommand comando, Producto producto)
    {
        var medicamento = producto as Medicamento;
        var articulo = producto as ArticuloCuidadoPersonal;

        comando.Parameters.AddWithValue("@tipo", medicamento is not null ? TipoMedicamento : TipoArticulo);
        comando.Parameters.AddWithValue("@codigo", producto.Codigo);
        comando.Parameters.AddWithValue("@nombre", producto.Nombre);
        comando.Parameters.AddWithValue("@descripcion", producto.Descripcion);
        comando.Parameters.AddWithValue("@precio", producto.Precio);
        comando.Parameters.AddWithValue("@stock", producto.Stock);

        comando.Parameters.AddWithValue("@principioActivo", medicamento?.PrincipioActivo);
        comando.Parameters.AddWithValue("@concentracion", medicamento?.Concentracion);
        comando.Parameters.AddWithValue("@presentacion", medicamento?.Presentacion);
        comando.Parameters.AddWithValue("@laboratorio", medicamento?.Laboratorio);
        comando.Parameters.AddWithValue("@condicionVenta", medicamento is null ? null : (int)medicamento.Condicion);
        comando.Parameters.AddWithValue("@fechaVencimiento", medicamento?.FechaVencimiento.Date);

        comando.Parameters.AddWithValue("@marca", articulo?.Marca);
        comando.Parameters.AddWithValue("@categoria", articulo?.Categoria);
    }

    private static Producto Mapear(DbDataReader fila)
    {
        var tipo = fila.GetString(fila.GetOrdinal("tipo"));

        Producto producto = tipo switch
        {
            TipoMedicamento => new Medicamento
            {
                PrincipioActivo = TextoOVacio(fila, "principio_activo"),
                Concentracion = TextoOVacio(fila, "concentracion"),
                Presentacion = TextoOVacio(fila, "presentacion"),
                Laboratorio = TextoOVacio(fila, "laboratorio"),
                Condicion = (CondicionVenta)fila.GetInt32(fila.GetOrdinal("condicion_venta")),
                FechaVencimiento = fila.GetDateTime(fila.GetOrdinal("fecha_vencimiento"))
            },
            TipoArticulo => new ArticuloCuidadoPersonal
            {
                Marca = TextoOVacio(fila, "marca"),
                Categoria = TextoOVacio(fila, "categoria")
            },
            _ => throw new InvalidOperationException($"Tipo de producto desconocido: '{tipo}'.")
        };

        producto.Id = fila.GetInt32(fila.GetOrdinal("id"));
        producto.Codigo = fila.GetString(fila.GetOrdinal("codigo"));
        producto.Nombre = fila.GetString(fila.GetOrdinal("nombre"));
        producto.Descripcion = fila.GetString(fila.GetOrdinal("descripcion"));
        producto.Precio = fila.GetDecimal(fila.GetOrdinal("precio"));
        producto.Stock = fila.GetInt32(fila.GetOrdinal("stock"));

        return producto;
    }

    private static string TextoOVacio(DbDataReader fila, string columna)
    {
        var indice = fila.GetOrdinal(columna);
        return fila.IsDBNull(indice) ? string.Empty : fila.GetString(indice);
    }
}
