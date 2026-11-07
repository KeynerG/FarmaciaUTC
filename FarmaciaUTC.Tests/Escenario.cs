using FarmaciaUTC.Negocio.Consultas;
using FarmaciaUTC.Negocio.Datos;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Negocio.Servicios;

namespace FarmaciaUTC.Tests;

/// <summary>
/// Arma repositorios y servicios en memoria para las pruebas, y crea objetos de prueba.
/// </summary>
internal sealed class Escenario
{
    public RepositorioProductosMemoria RepoProductos { get; } = new();
    public RepositorioMemoria<Cliente> RepoClientes { get; } = new();
    public RepositorioMemoria<Venta> RepoVentas { get; } = new();

    public ServicioProductos Productos { get; }
    public ServicioClientes Clientes { get; }
    public ServicioVentas Ventas { get; }
    public ServicioConsultas Consultas { get; }

    public Escenario(bool conDatosSemilla = false)
    {
        Productos = new ServicioProductos(RepoProductos);
        Clientes = new ServicioClientes(RepoClientes);
        Ventas = new ServicioVentas(RepoVentas, RepoProductos, RepoClientes);
        Consultas = new ServicioConsultas(RepoProductos, RepoClientes, RepoVentas);

        if (conDatosSemilla)
            DatosSemilla.Cargar(Productos, Clientes, Ventas);
    }

    public static Medicamento NuevoMedicamento(string codigo = "M100", decimal precio = 1000m, int stock = 10,
        CondicionVenta condicion = CondicionVenta.Libre, int diasParaVencer = 365) =>
        new()
        {
            Codigo = codigo,
            Nombre = $"Medicamento {codigo}",
            PrincipioActivo = "Principio de prueba",
            Condicion = condicion,
            Precio = precio,
            Stock = stock,
            FechaVencimiento = DateTime.Today.AddDays(diasParaVencer)
        };

    public static ArticuloCuidadoPersonal NuevoArticulo(string codigo = "A100", decimal precio = 1000m, int stock = 10) =>
        new() { Codigo = codigo, Nombre = $"Artículo {codigo}", Marca = "Marca", Categoria = "Higiene", Precio = precio, Stock = stock };

    public static Cliente NuevoCliente(string cedula = "1-1111-1111") =>
        new() { Cedula = cedula, Nombre = "Cliente Prueba", Telefono = "8888-0000", Correo = "prueba@correo.com" };

    public static Receta NuevaReceta(int diasDesdeEmision = 0) =>
        new() { Numero = "R-1", NombreMedico = "Dr. Prueba", CodigoMedico = "MED-1", FechaEmision = DateTime.Today.AddDays(-diasDesdeEmision) };
}
