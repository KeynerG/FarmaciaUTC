using System.Text.Json;
using MySql.Data.MySqlClient;

namespace FarmaciaUTC.Datos.MySql;

/// <summary>
/// Crea conexiones a MySQL a partir de una cadena de conexión.
/// Todos los DAO la reciben por constructor, así nadie escribe la contraseña en el código.
/// </summary>
public class ConexionMySql
{
    private readonly string _cadenaConexion;

    /// <summary>Crea la fábrica de conexiones.</summary>
    /// <param name="cadenaConexion">Cadena de conexión de MySQL.</param>
    /// <exception cref="ArgumentException">Si la cadena está vacía.</exception>
    public ConexionMySql(string cadenaConexion)
    {
        if (string.IsNullOrWhiteSpace(cadenaConexion))
            throw new ArgumentException("La cadena de conexión es obligatoria.", nameof(cadenaConexion));

        _cadenaConexion = cadenaConexion;
    }

    /// <summary>
    /// Lee la cadena de conexión de un archivo JSON con la propiedad "CadenaConexion".
    /// </summary>
    /// <param name="rutaArchivo">Ruta del archivo <c>conexion.local.json</c>.</param>
    /// <returns>La fábrica de conexiones configurada.</returns>
    /// <exception cref="FileNotFoundException">Si el archivo no existe.</exception>
    /// <exception cref="InvalidOperationException">Si el archivo no tiene la cadena de conexión.</exception>
    public static ConexionMySql DesdeArchivo(string rutaArchivo)
    {
        if (!File.Exists(rutaArchivo))
            throw new FileNotFoundException("No se encontró el archivo de conexión.", rutaArchivo);

        using var documento = JsonDocument.Parse(File.ReadAllText(rutaArchivo));
        if (!documento.RootElement.TryGetProperty("CadenaConexion", out var valor)
            || string.IsNullOrWhiteSpace(valor.GetString()))
        {
            throw new InvalidOperationException($"El archivo '{rutaArchivo}' no tiene la propiedad CadenaConexion.");
        }

        return new ConexionMySql(valor.GetString()!);
    }

    /// <summary>Crea y abre una conexión. Quien la pide debe cerrarla con <c>using</c>.</summary>
    /// <exception cref="DatosException">Si ocurre un error al conectar con la base de datos MySQL.</exception>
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
}
