using FarmaciaUTC.Datos.Json;
using FarmaciaUTC.Datos.MySql;
using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Entidades;

namespace FarmaciaUTC.Datos;

/// <summary>
/// Agrupa los 3 repositorios del sistema junto con el texto que indica dónde se están guardando los datos.
/// </summary>
public record ConjuntoRepositorios(
    IRepositorioProductos Productos,
    IRepositorio<Cliente> Clientes,
    IRepositorio<Venta> Ventas,
    bool UsaMySql,
    string DescripcionModo);

/// <summary>
/// Patrón Factory: construye los repositorios de Productos, Clientes y Ventas en un solo lugar.
/// Así los formularios y servicios no necesitan saber si trabajan contra MySQL, JSON o Memoria.
/// </summary>
public static class RepositorioFactory
{
    /// <summary>
    /// Revisa si existe <c>conexion.local.json</c> con una contraseña real.
    /// Si existe, abre y devuelve los DAO de MySQL; si no, devuelve repositorios vacíos en memoria.
    /// </summary>
    public static ConjuntoRepositorios CrearAutomatico()
    {
        var ruta = BuscarArchivoConexion();
        if (ruta is null)
            return CrearEnMemoria();

        var conexion = ConexionMySql.DesdeArchivo(ruta);
        using (conexion.Abrir()) { } // Comprueba al inicio que MySQL esté encendido y la clave sea correcta.

        return new ConjuntoRepositorios(
            new ProductoDao(conexion),
            new ClienteDao(conexion),
            new VentaDao(conexion),
            UsaMySql: true,
            DescripcionModo: "Conectado a MySQL (farmacia_utc)");
    }

    /// <summary>Crea repositorios vacíos en memoria RAM (útil para pruebas o cuando aún no se configura MySQL).</summary>
    public static ConjuntoRepositorios CrearEnMemoria() => new(
        new RepositorioProductosMemoria(),
        new RepositorioMemoria<Cliente>(),
        new RepositorioMemoria<Venta>(),
        UsaMySql: false,
        DescripcionModo: "Modo Memoria (configure conexion.local.json para usar MySQL)");

    /// <summary>Crea un repositorio que guarda los datos en un archivo <c>.json</c>.</summary>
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
