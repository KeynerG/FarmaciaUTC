using FarmaciaUTC.Datos;
using FarmaciaUTC.Negocio.Consultas;
using FarmaciaUTC.Negocio.Servicios;
using FarmaciaUTC.WinForms.Formularios;

namespace FarmaciaUTC.WinForms;

/// <summary>
/// Punto de entrada del sistema WinForms conectado directamente a MySQL.
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        try
        {
            // 1. Crea los 3 DAO conectados a MySQL mediante el patrón Factory.
            var repos = RepositorioFactory.CrearMySql();

            // 2. Crea los servicios de negocio con esos repositorios.
            var productos = new ServicioProductos(repos.Productos);
            var clientes = new ServicioClientes(repos.Clientes);
            var ventas = new ServicioVentas(repos.Ventas, repos.Productos, repos.Clientes);
            var consultas = new ServicioConsultas(repos.Productos, repos.Clientes, repos.Ventas);

            // 3. Abre la ventana principal.
            Application.Run(new FrmPrincipal(productos, clientes, ventas, consultas));
        }
        catch (DatosException ex)
        {
            RegistroErrores.Registrar(ex, "WinForms.Main");
            MessageBox.Show(
                $"{ex.Message}\n\nVerifique que MySQL esté iniciado y revise 'conexion.local.json'.",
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
}
