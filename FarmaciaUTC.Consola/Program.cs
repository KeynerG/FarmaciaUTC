using System.Text;
using FarmaciaUTC.Consola.Menus;
using FarmaciaUTC.Consola.Utilidades;
using FarmaciaUTC.Datos;
using FarmaciaUTC.Negocio.Consultas;
using FarmaciaUTC.Negocio.Datos;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Negocio.Servicios;

namespace FarmaciaUTC.Consola;

/// <summary>
/// Punto de entrada de la aplicación de consola del sistema de ventas.
/// </summary>
internal static class Program
{
    private static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;

        try
        {
            // Repositorios en memoria. En la semana 8 se reemplazan por repositorios MySQL
            // que implementan las mismas interfaces, sin cambiar los servicios.
            var repoProductos = new RepositorioProductosMemoria();
            var repoClientes = new RepositorioMemoria<Cliente>();
            var repoVentas = new RepositorioMemoria<Venta>();

            var servicioProductos = new ServicioProductos(repoProductos);
            var servicioClientes = new ServicioClientes(repoClientes);
            var servicioVentas = new ServicioVentas(repoVentas, repoProductos, repoClientes);
            var servicioConsultas = new ServicioConsultas(repoProductos, repoClientes, repoVentas);

            DatosSemilla.Cargar(servicioProductos, servicioClientes, servicioVentas);

            var menuProductos = new MenuProductos(servicioProductos);
            var menuClientes = new MenuClientes(servicioClientes);
            var menuVentas = new MenuVentas(servicioVentas, servicioProductos, servicioClientes);
            var menuConsultas = new MenuConsultas(servicioConsultas);

            var opciones = new[] { "Productos", "Clientes", "Ventas y facturación", "Consultas (LINQ)" };

            while (true)
            {
                var opcion = Pantalla.Menu("FARMACIA UTC - MENÚ PRINCIPAL", opciones, "Salir");
                switch (opcion)
                {
                    case 0:
                        Console.WriteLine("¡Hasta luego!");
                        return;
                    case 1: menuProductos.Mostrar(); break;
                    case 2: menuClientes.Mostrar(); break;
                    case 3: menuVentas.Mostrar(); break;
                    case 4: menuConsultas.Mostrar(); break;
                }
            }
        }
        catch (Exception ex)
        {
            RegistroErrores.Registrar(ex, "Program.Main");
            Pantalla.Error($"Error crítico inesperado: {ex.Message}. Se guardó el registro en errores.txt.");
        }
    }
}
