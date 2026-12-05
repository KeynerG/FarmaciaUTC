using FarmaciaUTC.Datos;
using FarmaciaUTC.Negocio.Consultas;
using FarmaciaUTC.Negocio.Datos;
using FarmaciaUTC.Negocio.Servicios;
using FarmaciaUTC.WinForms.Formularios;

namespace FarmaciaUTC.WinForms;

/// <summary>Punto de entrada de la aplicación de escritorio WinForms.</summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        try
        {
            var repos = RepositorioFactory.CrearAutomatico();
            var productos = new ServicioProductos(repos.Productos);
            var clientes = new ServicioClientes(repos.Clientes);
            var ventas = new ServicioVentas(repos.Ventas, repos.Productos, repos.Clientes);
            var consultas = new ServicioConsultas(repos.Productos, repos.Clientes, repos.Ventas);

            if (!repos.UsaMySql)
                DatosSemilla.Cargar(productos, clientes, ventas);

            Application.Run(new FrmPrincipal(productos, clientes, ventas, consultas, repos.DescripcionModo));
        }
        catch (DatosException ex)
        {
            RegistroErrores.Registrar(ex, "WinForms.Main");
            MessageBox.Show($"{ex.Message}\n\nVerifique MySQL y 'conexion.local.json'.", "Error MySQL", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            RegistroErrores.Registrar(ex, "WinForms.Main");
            Ui.Error(ex);
        }
    }
}
