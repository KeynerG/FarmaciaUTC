using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Negocio.Consultas;
using FarmaciaUTC.Negocio.Datos;
using FarmaciaUTC.Negocio.Servicios;
using FarmaciaUTC.WinForms.Formularios;

namespace FarmaciaUTC.WinForms;

/// <summary>
/// Punto de entrada WinForms (misma estructura que FarmaciaUTC.Consola/Program.cs).
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

      
        IRepositorioProductos repoProductos = new RepositorioProductosMemoria();
        IRepositorio<Cliente> repoClientes = new RepositorioMemoria<Cliente>();
        IRepositorio<Venta> repoVentas = new RepositorioMemoria<Venta>();

        var productos = new ServicioProductos(repoProductos);
        var clientes = new ServicioClientes(repoClientes);
        var ventas = new ServicioVentas(repoVentas, repoProductos, repoClientes);
        var consultas = new ServicioConsultas(repoProductos, repoClientes, repoVentas);

        DatosSemilla.Cargar(productos, clientes, ventas);

        Application.Run(new FrmPrincipal(productos, clientes, ventas, consultas));
    }
}
