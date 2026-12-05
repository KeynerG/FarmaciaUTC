using System.Data.Common;
using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Entidades;
using MySql.Data.MySqlClient;

namespace FarmaciaUTC.Datos.MySql;

/// <summary>DAO de clientes en MySQL con consultas parametrizadas.</summary>
public class ClienteDao : IRepositorio<Cliente>
{
    private const int ErrorFilaReferenciada = 1451;
    private readonly ConexionMySql _conexion;

    /// <summary>Crea el DAO con la conexión indicada.</summary>
    public ClienteDao(ConexionMySql conexion) =>
        _conexion = conexion ?? throw new ArgumentNullException(nameof(conexion));

    /// <inheritdoc />
    public Cliente Agregar(Cliente entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);
        const string sql = "INSERT INTO clientes (cedula, nombre, telefono, correo, fecha_registro) VALUES (@ced, @nom, @tel, @cor, @fec)";
        return Ejecutar("Error al registrar el cliente.", con =>
        {
            using var cmd = CrearComando(sql, con, entidad);
            cmd.ExecuteNonQuery();
            entidad.Id = (int)cmd.LastInsertedId;
            return entidad;
        });
    }

    /// <inheritdoc />
    public Cliente? ObtenerPorId(int id) => Ejecutar("Error al consultar el cliente.", con =>
    {
        using var cmd = new MySqlCommand("SELECT * FROM clientes WHERE id = @id", con);
        cmd.Parameters.AddWithValue("@id", id);
        using var lector = cmd.ExecuteReader();
        return lector.Read() ? Mapear(lector) : null;
    });

    /// <inheritdoc />
    public IReadOnlyList<Cliente> ObtenerTodos() => Ejecutar("Error al consultar los clientes.", con =>
    {
        using var cmd = new MySqlCommand("SELECT * FROM clientes ORDER BY id", con);
        using var lector = cmd.ExecuteReader();
        var lista = new List<Cliente>();
        while (lector.Read()) lista.Add(Mapear(lector));
        return (IReadOnlyList<Cliente>)lista;
    });

    /// <inheritdoc />
    public bool Actualizar(Cliente entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);
        const string sql = "UPDATE clientes SET cedula=@ced, nombre=@nom, telefono=@tel, correo=@cor, fecha_registro=@fec WHERE id=@id";
        return Ejecutar("Error al actualizar el cliente.", con =>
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
            using var cmd = new MySqlCommand("DELETE FROM clientes WHERE id = @id", con);
            cmd.Parameters.AddWithValue("@id", id);
            return cmd.ExecuteNonQuery() > 0;
        }
        catch (MySqlException ex) when (ex.Number == ErrorFilaReferenciada)
        {
            throw new InvalidOperationException("No se puede eliminar el cliente porque tiene ventas registradas.", ex);
        }
        catch (MySqlException ex)
        {
            throw new DatosException("Error al eliminar el cliente.", ex);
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

    private static MySqlCommand CrearComando(string sql, MySqlConnection con, Cliente c)
    {
        var cmd = new MySqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@ced", c.Cedula);
        cmd.Parameters.AddWithValue("@nom", c.Nombre);
        cmd.Parameters.AddWithValue("@tel", c.Telefono);
        cmd.Parameters.AddWithValue("@cor", c.Correo);
        cmd.Parameters.AddWithValue("@fec", c.FechaRegistro.Date);
        return cmd;
    }

    private static Cliente Mapear(DbDataReader f) => new()
    {
        Id = f.GetInt32(f.GetOrdinal("id")),
        Cedula = f.GetString(f.GetOrdinal("cedula")),
        Nombre = f.GetString(f.GetOrdinal("nombre")),
        Telefono = f.GetString(f.GetOrdinal("telefono")),
        Correo = f.GetString(f.GetOrdinal("correo")),
        FechaRegistro = f.GetDateTime(f.GetOrdinal("fecha_registro"))
    };
}
