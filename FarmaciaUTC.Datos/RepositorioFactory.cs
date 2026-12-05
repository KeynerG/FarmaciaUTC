using FarmaciaUTC.Datos.Json;
using FarmaciaUTC.Datos.MySql;
using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Entidades;

namespace FarmaciaUTC.Datos;

/// <summary>
/// Conjunto de repositorios creados por <see cref="RepositorioFactory"/>.
/// </summary>
public record ConjuntoRepositorios(
    IRepositorioProductos Productos,
    IRepositorio<Cliente> Clientes,
    IRepositorio<Venta> Ventas,
    bool UsaMySql,
    string DescripcionModo);

/// <summary>
/// Patrón Factory: centraliza la creación de repositorios (MySQL, JSON o Memoria)
/// para desacoplar la capa de presentación del mecanismo de persistencia.
/// </summary>
public static class RepositorioFactory
{
    /// <summary>
    /// Crea los repositorios en MySQL si existe <c>conexion.local.json</c> configurado,
    /// o en memoria en caso contrario.
    /// </summary>
    public static ConjuntoRepositorios CrearAutomatico()
    {
        var ruta = BuscarArchivoConexion();
        if (ruta is null)
            return CrearEnMemoria();

        var conexion = ConexionMySql.DesdeArchivo(ruta);
        using (conexion.Abrir()) { } // Verifica al inicio que el servidor responda y la clave sea válida.

        return new ConjuntoRepositorios(
            new ProductoDao(conexion),
            new ClienteDao(conexion),
            new VentaDao(conexion),
            UsaMySql: true,
            DescripcionModo: "Conectado a MySQL (farmacia_utc)");
    }

    /// <summary>Crea repositorios en memoria RAM.</summary>
    public static ConjuntoRepositorios CrearEnMemoria() => new(
        new RepositorioProductosMemoria(),
        new RepositorioMemoria<Cliente>(),
        new RepositorioMemoria<Venta>(),
        UsaMySql: false,
        DescripcionModo: "Memoria (edite conexion.local.json para MySQL)");

    /// <summary>Crea un repositorio persistente en archivo JSON para cualquier entidad.</summary>
    public static IRepositorio<T> CrearJson<T>(string rutaArchivo) where T : EntidadBase =>
        new RepositorioJson<T>(rutaArchivo);

    private static string? BuscarArchivoConexion()
    {
        string[] rutas = ["conexion.local.json", Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\conexion.local.json")];
        var encontrada = rutas.FirstOrDefault(File.Exists);
        return encontrada is not null && !File.ReadAllText(encontrada).Contains("TU_CONTRASENA")
            ? encontrada
            : null;
    }
}
