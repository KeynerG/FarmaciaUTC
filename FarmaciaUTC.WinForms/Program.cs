using FarmaciaUTC.Datos;
using FarmaciaUTC.Negocio.Consultas;
using FarmaciaUTC.Negocio.Servicios;
using FarmaciaUTC.WinForms.Formularios;

namespace FarmaciaUTC.WinForms;

/// <summary>
/// Punto de inicio de la aplicación.
/// Pide los repositorios a <see cref="RepositorioFactory"/>, arma los servicios de negocio y abre la ventana principal.
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        try
        {
            // 1. El Factory decide si usa MySQL (si conexion.local.json tiene contraseña) o Memoria.
            var repos = RepositorioFactory.CrearAutomatico();

            // 2. Se crean los servicios de negocio pasándoles las interfaces de repositorio.
            var productos = new ServicioProductos(repos.Productos);
            var clientes = new ServicioClientes(repos.Clientes);
            var ventas = new ServicioVentas(repos.Ventas, repos.Productos, repos.Clientes);
            var consultas = new ServicioConsultas(repos.Productos, repos.Clientes, repos.Ventas);

            // 3. Se abre la interfaz gráfica pasándole los servicios listos.
            Application.Run(new FrmPrincipal(productos, clientes, ventas, consultas, repos.DescripcionModo));
        }
        catch (DatosException ex)
        {
            // Si MySQL está apagado o la contraseña falla, se guarda en errores.txt y se avisa claro al usuario.
            RegistroErrores.Registrar(ex, "WinForms.Main");
            MessageBox.Show(
                $"{ex.Message}\n\nVerifique que el servicio MySQL esté iniciado y revise la contraseña en 'conexion.local.json'.",
                "Error de conexión a Base de Datos",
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
