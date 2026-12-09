using System.Text.Json;
using MySql.Data.MySqlClient;

namespace FarmaciaUTC.Datos.MySql;

/// <summary>
/// Administra la conexión a MySQL y ofrece métodos comunes para ejecutar consultas y transacciones
/// de forma segura (con parámetros y conversión de errores a <see cref="DatosException"/>).
/// </summary>
public class ConexionMySql
{
    private readonly string _cadenaConexion;

    /// <summary>Crea la conexión a partir de una cadena de conexión MySQL.</summary>
    public ConexionMySql(string cadenaConexion)
    {
        if (string.IsNullOrWhiteSpace(cadenaConexion))
            throw new ArgumentException("La cadena de conexión es obligatoria.", nameof(cadenaConexion));
        _cadenaConexion = cadenaConexion;
    }

    /// <summary>Lee la propiedad <c>CadenaConexion</c> desde <c>conexion.local.json</c>.</summary>
    public static ConexionMySql DesdeArchivo(string rutaArchivo)
    {
        if (!File.Exists(rutaArchivo))
            throw new FileNotFoundException("No se encontró el archivo de conexión.", rutaArchivo);

        using var doc = JsonDocument.Parse(File.ReadAllText(rutaArchivo));
        if (!doc.RootElement.TryGetProperty("CadenaConexion", out var valor) || string.IsNullOrWhiteSpace(valor.GetString()))
            throw new InvalidOperationException($"El archivo '{rutaArchivo}' no tiene la propiedad CadenaConexion.");

        return new ConexionMySql(valor.GetString()!);
    }

    /// <summary>Abre una nueva conexión a MySQL (quien la usa debe cerrarla con <c>using</c>).</summary>
    public MySqlConnection Abrir()
    {
        try
        {
            var conexion = new MySqlConnection(_cadenaConexion);
            conexion.Open();
            return conexion;
        }
        catch (MySqlException ex)
        {
            throw new DatosException("No se pudo conectar a la base de datos MySQL. Verifique que el servidor esté activo.", ex);
        }
    }

    /// <summary>Abre la conexión, ejecuta la operación indicada y traduce errores de MySQL a <see cref="DatosException"/>.</summary>
    internal T Ejecutar<T>(string mensajeError, Func<MySqlConnection, T> accion)
    {
        try
        {
            using var con = Abrir();
            return accion(con);
        }
        catch (MySqlException ex) { throw new DatosException(mensajeError, ex); }
    }

    /// <summary>Ejecuta varias sentencias SQL dentro de una sola transacción (Commit o Rollback si algo falla).</summary>
    internal void EjecutarTransaccion(string mensajeError, Action<MySqlConnection, MySqlTransaction> accion)
    {
        using var con = Abrir();
        using var tx = con.BeginTransaction();
        try
        {
            accion(con, tx);
            tx.Commit();
        }
        catch (MySqlException ex) { tx.Rollback(); throw new DatosException(mensajeError, ex); }
        catch { tx.Rollback(); throw; }
    }

    /// <summary>Crea un comando SQL parametrizado para prevenir inyección SQL.</summary>
    internal static MySqlCommand CrearComando(string sql, MySqlConnection con, MySqlTransaction? tx = null, params (string Nombre, object? Valor)[] parametros)
    {
        var cmd = tx is null ? new MySqlCommand(sql, con) : new MySqlCommand(sql, con, tx);
        foreach (var (nombre, valor) in parametros)
            cmd.Parameters.AddWithValue(nombre, valor);
        return cmd;
    }
}
