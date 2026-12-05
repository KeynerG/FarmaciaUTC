using System.Text;
using FarmaciaUTC.Consola.Menus;
using FarmaciaUTC.Consola.Utilidades;
using FarmaciaUTC.Datos;
using FarmaciaUTC.Negocio.Consultas;
using FarmaciaUTC.Negocio.Datos;
using FarmaciaUTC.Negocio.Servicios;

namespace FarmaciaUTC.Consola;

/// <summary>Punto de entrada de la aplicación de consola.</summary>
internal static class Program
{
    private static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;

        try
        {
            var repos = RepositorioFactory.CrearAutomatico();
            var productos = new ServicioProductos(repos.Productos);
            var clientes = new ServicioClientes(repos.Clientes);
            var ventas = new ServicioVentas(repos.Ventas, repos.Productos, repos.Clientes);
            var consultas = new ServicioConsultas(repos.Productos, repos.Clientes, repos.Ventas);

            if (!repos.UsaMySql)
                DatosSemilla.Cargar(productos, clientes, ventas);

            var menuProductos = new MenuProductos(productos);
            var menuClientes = new MenuClientes(clientes);
            var menuVentas = new MenuVentas(ventas, productos, clientes);
            var menuConsultas = new MenuConsultas(consultas);

            var opciones = new[] { "Productos", "Clientes", "Ventas y facturación", "Consultas (LINQ)" };
            while (true)
            {
                switch (Pantalla.Menu($"FARMACIA UTC - MENÚ PRINCIPAL [{repos.DescripcionModo}]", opciones, "Salir"))
                {
                    case 0: Console.WriteLine("¡Hasta luego!"); return;
                    case 1: menuProductos.Mostrar(); break;
                    case 2: menuClientes.Mostrar(); break;
                    case 3: menuVentas.Mostrar(); break;
                    case 4: menuConsultas.Mostrar(); break;
                }
            }
        }
        catch (DatosException ex)
        {
            RegistroErrores.Registrar(ex, "Consola.Main");
            Pantalla.Error($"Error MySQL: {ex.Message} Revise el servidor y conexion.local.json.");
        }
        catch (Exception ex)
        {
            RegistroErrores.Registrar(ex, "Consola.Main");
            Pantalla.Error($"Error inesperado: {ex.Message}");
        }
    }
}
