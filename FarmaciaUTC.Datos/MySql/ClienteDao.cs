
using System.Data.Common;
using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Entidades;
using MySql.Data.MySqlClient;

namespace FarmaciaUTC.Datos.MySql;

/// <summary>
/// DAO de clientes en MySQL.
/// </summary>
public class ClienteDao : IRepositorio<Cliente>
{
    /// <summary>Código de error cuando otra tabla utiliza el registro.</summary>
    private const int ErrorFilaReferenciada = 1451;
    private readonly ConexionMySql _conexion;
    /// <summary>Crea el DAO con la conexión indicada.</summary>
    public ClienteDao(ConexionMySql conexion)
    {
        _conexion = conexion ?? throw new ArgumentNullException(nameof(conexion));
    }
    /// <inheritdoc />
    public Cliente Agregar(Cliente entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);

        const string sql = """
            INSERT INTO clientes (cedula, nombre, telefono, correo, fecha_registro)
            VALUES (@cedula, @nombre, @telefono, @correo, @fechaRegistro)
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
            throw new DatosException("Error al registrar el cliente en la base de datos.", ex);
        }
    }
    /// <inheritdoc />
    public Cliente? ObtenerPorId(int id)
    {
        try
        {
            using var conexion = _conexion.Abrir();
            using var comando = new MySqlCommand(
                "SELECT * FROM clientes WHERE id = @id", conexion);

            comando.Parameters.AddWithValue("@id", id);

            return LeerUno(comando);
        }
        catch (MySqlException ex)
        {
            throw new DatosException("Error al consultar el cliente en la base de datos.", ex);
        }
    }
    /// <inheritdoc />
    public IReadOnlyList<Cliente> ObtenerTodos()
    {
        try
        {
            using var conexion = _conexion.Abrir();
            using var comando = new MySqlCommand(
                "SELECT * FROM clientes ORDER BY id", conexion);

            using var lector = comando.ExecuteReader();

            var clientes = new List<Cliente>();

            while (lector.Read())
                clientes.Add(Mapear(lector));

            return clientes;
        }
        catch (MySqlException ex)
        {
            throw new DatosException("Error al consultar los clientes en la base de datos.", ex);
        }
    }
    /// <inheritdoc />
    public bool Actualizar(Cliente entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);
        const string sql = """
            UPDATE clientes
            SET cedula = @cedula,
                nombre = @nombre,
                telefono = @telefono,
                correo = @correo,
                fecha_registro = @fechaRegistro
            WHERE id = @id
            """;
        try
        {
            using var conexion = _conexion.Abrir();
            using var comando = new MySqlCommand(sql, conexion);

            AgregarParametros(comando, entidad);
            comando.Parameters.AddWithValue("@id", entidad.Id);

            if (comando.ExecuteNonQuery() > 0)
                return true;

            return ObtenerPorId(entidad.Id) is not null;
        }
        catch (MySqlException ex)
        {
            throw new DatosException("Error al actualizar el cliente en la base de datos.", ex);
        }
    }
    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    /// Si el cliente tiene ventas registradas.
    /// </exception>
    public bool Eliminar(int id)
    {
        try
        {
            using var conexion = _conexion.Abrir();
            using var comando = new MySqlCommand(
                "DELETE FROM clientes WHERE id = @id", conexion);

            comando.Parameters.AddWithValue("@id", id);
            return comando.ExecuteNonQuery() > 0;
        }
        catch (MySqlException ex) when (ex.Number == ErrorFilaReferenciada)
        {
            throw new InvalidOperationException(
                "No se puede eliminar el cliente porque tiene ventas registradas.", ex);
        }
        catch (MySqlException ex)
        {
            throw new DatosException("Error al eliminar el cliente en la base de datos.", ex);
        }
    }
    private static Cliente? LeerUno(MySqlCommand comando)
    {
        using var lector = comando.ExecuteReader();

        return lector.Read() ? Mapear(lector) : null;
    }
    private static void AgregarParametros(
        MySqlCommand comando, Cliente cliente)
    {
        comando.Parameters.AddWithValue("@cedula", cliente.Cedula);
        comando.Parameters.AddWithValue("@nombre", cliente.Nombre);
        comando.Parameters.AddWithValue("@telefono", cliente.Telefono);
        comando.Parameters.AddWithValue("@correo", cliente.Correo);
        comando.Parameters.AddWithValue("@fechaRegistro",cliente.FechaRegistro.Date);
    }
    private static Cliente Mapear(DbDataReader fila)
    {
        return new Cliente
        {
            Id = fila.GetInt32(fila.GetOrdinal("id")),
            Cedula = fila.GetString(fila.GetOrdinal("cedula")),
            Nombre = fila.GetString(fila.GetOrdinal("nombre")),
            Telefono = fila.GetString(fila.GetOrdinal("telefono")),
            Correo = fila.GetString(fila.GetOrdinal("correo")),
            FechaRegistro = fila.GetDateTime(
                fila.GetOrdinal("fecha_registro"))
        };
    }
}

