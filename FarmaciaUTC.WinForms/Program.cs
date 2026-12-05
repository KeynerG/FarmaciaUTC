using FarmaciaUTC.Datos;
using FarmaciaUTC.Datos.MySql;
using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Negocio.Consultas;
using FarmaciaUTC.Negocio.Datos;
using FarmaciaUTC.Negocio.Servicios;
using FarmaciaUTC.WinForms.Formularios;

namespace FarmaciaUTC.WinForms;

/// <summary>
/// Punto de entrada WinForms. Usa automáticamente MySQL si <c>conexion.local.json</c>
/// tiene una contraseña configurada; de lo contrario arranca en memoria con datos semilla.
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        try
        {
            IRepositorioProductos repoProductos;
            IRepositorio<Cliente> repoClientes;
            IRepositorio<Venta> repoVentas;
            var modo = "Memoria (edite conexion.local.json para usar MySQL)";

            var rutaConexion = BuscarArchivoConexion();
            if (rutaConexion is not null)
            {
                var conexion = ConexionMySql.DesdeArchivo(rutaConexion);
                using (conexion.Abrir()) { } // Valida al iniciar que MySQL responda y la clave sea correcta.

                repoProductos = new ProductoDao(conexion);
                repoClientes = new ClienteDao(conexion);
                repoVentas = new VentaDao(conexion);
                modo = "Conectado a MySQL (farmacia_utc)";
            }
            else
            {
                repoProductos = new RepositorioProductosMemoria();
                repoClientes = new RepositorioMemoria<Cliente>();
                repoVentas = new RepositorioMemoria<Venta>();
            }

            var productos = new ServicioProductos(repoProductos);
            var clientes = new ServicioClientes(repoClientes);
            var ventas = new ServicioVentas(repoVentas, repoProductos, repoClientes);
            var consultas = new ServicioConsultas(repoProductos, repoClientes, repoVentas);

            if (rutaConexion is null)
                DatosSemilla.Cargar(productos, clientes, ventas);

            Application.Run(new FrmPrincipal(productos, clientes, ventas, consultas, modo));
        }
        catch (DatosException ex)
        {
            RegistroErrores.Registrar(ex, "WinForms.Main");
            MessageBox.Show(
                $"{ex.Message}\n\nVerifique que MySQL esté encendido y que la contraseña en 'conexion.local.json' sea correcta.",
                "Error de conexión MySQL - Farmacia UTC",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            RegistroErrores.Registrar(ex, "WinForms.Main");
            Ui.Error(ex);
        }
    }

    private static string? BuscarArchivoConexion()
    {
        string[] rutas = ["conexion.local.json", Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\conexion.local.json")];
        var encontrada = rutas.FirstOrDefault(File.Exists);
        if (encontrada is null) return null;

        return File.ReadAllText(encontrada).Contains("TU_CONTRASENA") ? null : encontrada;
    }
}
