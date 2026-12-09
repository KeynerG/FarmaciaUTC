using System.Data.Common;
using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Entidades;
using MySql.Data.MySqlClient;

namespace FarmaciaUTC.Datos.MySql;

/// <summary>DAO encargado del CRUD de clientes en la tabla <c>clientes</c> de MySQL.</summary>
public class ClienteDao : IRepositorio<Cliente>
{
    private const int ErrorFilaReferenciada = 1451;
    private readonly ConexionMySql _conexion;

    /// <summary>Crea el DAO recibiendo la conexión MySQL.</summary>
    public ClienteDao(ConexionMySql conexion) =>
        _conexion = conexion ?? throw new ArgumentNullException(nameof(conexion));

    /// <summary>Inserta un cliente nuevo y asigna su Id generado.</summary>
    public Cliente Agregar(Cliente entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);
        const string sql = "INSERT INTO clientes (cedula, nombre, telefono, correo, fecha_registro) VALUES (@ced, @nom, @tel, @cor, @fec)";
        return _conexion.Ejecutar("Error al registrar el cliente.", con =>
        {
            using var cmd = ConexionMySql.CrearComando(sql, con, null, Parametros(entidad));
            cmd.ExecuteNonQuery();
            entidad.Id = (int)cmd.LastInsertedId;
            return entidad;
        });
    }

    /// <summary>Busca un cliente por su Id.</summary>
    public Cliente? ObtenerPorId(int id) => _conexion.Ejecutar("Error al consultar el cliente.", con =>
    {
        using var cmd = ConexionMySql.CrearComando("SELECT * FROM clientes WHERE id = @id", con, null, ("@id", id));
        using var lector = cmd.ExecuteReader();
        return lector.Read() ? Mapear(lector) : null;
    });

    /// <summary>Devuelve todos los clientes ordenados por Id.</summary>
    public IReadOnlyList<Cliente> ObtenerTodos() => _conexion.Ejecutar("Error al consultar los clientes.", con =>
    {
        using var cmd = new MySqlCommand("SELECT * FROM clientes ORDER BY id", con);
        using var lector = cmd.ExecuteReader();
        var lista = new List<Cliente>();
        while (lector.Read()) lista.Add(Mapear(lector));
        return (IReadOnlyList<Cliente>)lista;
    });

    /// <summary>Actualiza los datos de un cliente existente.</summary>
    public bool Actualizar(Cliente entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);
        const string sql = "UPDATE clientes SET cedula=@ced, nombre=@nom, telefono=@tel, correo=@cor, fecha_registro=@fec WHERE id=@id";
        return _conexion.Ejecutar("Error al actualizar el cliente.", con =>
        {
            using var cmd = ConexionMySql.CrearComando(sql, con, null, [.. Parametros(entidad), ("@id", entidad.Id)]);
            return cmd.ExecuteNonQuery() > 0 || ObtenerPorId(entidad.Id) is not null;
        });
    }

    /// <summary>Elimina un cliente si no tiene ventas asociadas (traduce el error FK 1451).</summary>
    public bool Eliminar(int id)
    {
        try
        {
            using var con = _conexion.Abrir();
            using var cmd = ConexionMySql.CrearComando("DELETE FROM clientes WHERE id = @id", con, null, ("@id", id));
            return cmd.ExecuteNonQuery() > 0;
        }
        catch (MySqlException ex) when (ex.Number == ErrorFilaReferenciada)
        {
            throw new InvalidOperationException("No se puede eliminar el cliente porque tiene ventas registradas.", ex);
        }
        catch (MySqlException ex) { throw new DatosException("Error al eliminar el cliente.", ex); }
    }

    private static (string, object?)[] Parametros(Cliente c) =>
        [("@ced", c.Cedula), ("@nom", c.Nombre), ("@tel", c.Telefono), ("@cor", c.Correo), ("@fec", c.FechaRegistro.Date)];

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
