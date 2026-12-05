using FarmaciaUTC.Datos.Json;
using FarmaciaUTC.Datos.MySql;
using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Entidades;

namespace FarmaciaUTC.Datos;

/// <summary>Agrupa los 3 repositorios MySQL que necesitan los servicios.</summary>
public record RepositoriosMySql(
    IRepositorioProductos Productos,
    IRepositorio<Cliente> Clientes,
    IRepositorio<Venta> Ventas);

/// <summary>
/// Patrón Factory: construye los DAO conectados a MySQL a partir de <c>conexion.local.json</c>.
/// </summary>
public static class RepositorioFactory
{
    /// <summary>
    /// Lee <c>conexion.local.json</c>, comprueba la conexión con MySQL y devuelve los 3 DAO listos.
    /// </summary>
    public static RepositoriosMySql CrearMySql(string? rutaArchivo = null)
    {
        var ruta = rutaArchivo ?? BuscarArchivoConexion();
        if (ruta is null)
            throw new DatosException("No se encontró 'conexion.local.json'. Copie 'conexion.ejemplo.json' con su contraseña de MySQL.");

        if (File.ReadAllText(ruta).Contains("TU_CONTRASENA"))
            throw new DatosException("Debe cambiar 'TU_CONTRASENA' en 'conexion.local.json' por la contraseña real de su servidor MySQL.");

        var conexion = ConexionMySql.DesdeArchivo(ruta);
        using (conexion.Abrir()) { } // Valida al iniciar que MySQL esté activo y la clave sea correcta.

        return new RepositoriosMySql(
            new ProductoDao(conexion),
            new ClienteDao(conexion),
            new VentaDao(conexion));
    }

    /// <summary>Crea un repositorio en archivo JSON para respaldo o serialización (Semana 7).</summary>
    public static IRepositorio<T> CrearJson<T>(string rutaArchivo) where T : EntidadBase =>
        new RepositorioJson<T>(rutaArchivo);

    private static string? BuscarArchivoConexion()
    {
        string[] rutas = ["conexion.local.json", Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\conexion.local.json")];
        return rutas.FirstOrDefault(File.Exists);
    }
}
