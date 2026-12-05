using System.Text;
using FarmaciaUTC.Consola.Menus;
using FarmaciaUTC.Consola.Utilidades;
using FarmaciaUTC.Datos;
using FarmaciaUTC.Datos.MySql;
using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Negocio.Consultas;
using FarmaciaUTC.Negocio.Datos;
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
            IRepositorioProductos repoProductos;
            IRepositorio<Cliente> repoClientes;
            IRepositorio<Venta> repoVentas;
            var usaMySql = false;

            var rutaConexion = BuscarArchivoConexion();
            if (rutaConexion is not null)
            {
                var conexion = ConexionMySql.DesdeArchivo(rutaConexion);
                using (conexion.Abrir()) { } // Verifica que MySQL esté activo y la clave sea correcta.

                repoProductos = new ProductoDao(conexion);
                repoClientes = new ClienteDao(conexion);
                repoVentas = new VentaDao(conexion);
                usaMySql = true;
            }
            else
            {
                repoProductos = new RepositorioProductosMemoria();
                repoClientes = new RepositorioMemoria<Cliente>();
                repoVentas = new RepositorioMemoria<Venta>();
            }

            var servicioProductos = new ServicioProductos(repoProductos);
            var servicioClientes = new ServicioClientes(repoClientes);
            var servicioVentas = new ServicioVentas(repoVentas, repoProductos, repoClientes);
            var servicioConsultas = new ServicioConsultas(repoProductos, repoClientes, repoVentas);

            if (!usaMySql)
                DatosSemilla.Cargar(servicioProductos, servicioClientes, servicioVentas);

            var menuProductos = new MenuProductos(servicioProductos);
            var menuClientes = new MenuClientes(servicioClientes);
            var menuVentas = new MenuVentas(servicioVentas, servicioProductos, servicioClientes);
            var menuConsultas = new MenuConsultas(servicioConsultas);

            var titulo = usaMySql ? "FARMACIA UTC - MENÚ PRINCIPAL (MySQL)" : "FARMACIA UTC - MENÚ PRINCIPAL (Memoria)";
            var opciones = new[] { "Productos", "Clientes", "Ventas y facturación", "Consultas (LINQ)" };

            while (true)
            {
                var opcion = Pantalla.Menu(titulo, opciones, "Salir");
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
        catch (DatosException ex)
        {
            RegistroErrores.Registrar(ex, "Program.Main");
            Pantalla.Error($"No se pudo iniciar con MySQL: {ex.Message}\nVerifique que el servidor esté encendido y revise la contraseña en conexion.local.json.");
        }
        catch (Exception ex)
        {
            RegistroErrores.Registrar(ex, "Program.Main");
            Pantalla.Error($"Error crítico inesperado: {ex.Message}. Se guardó el registro en errores.txt.");
        }
    }

    private static string? BuscarArchivoConexion()
    {
        string[] rutas = ["conexion.local.json", Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\conexion.local.json")];
        var encontrada = rutas.FirstOrDefault(File.Exists);
        if (encontrada is null) return null;

        // Si todavía tiene la plantilla sin contraseña, continúa en memoria para no bloquear el arranque.
        return File.ReadAllText(encontrada).Contains("TU_CONTRASENA") ? null : encontrada;
    }
}
