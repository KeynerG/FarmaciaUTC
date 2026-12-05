using System.ComponentModel;
using FarmaciaUTC.Negocio.Consultas;
using FarmaciaUTC.Negocio.Servicios;

namespace FarmaciaUTC.WinForms.Formularios;

/// <summary>
/// Ventana principal del sistema. Muestra la barra de menú superior y carga adentro
/// la pantalla elegida (Productos, Clientes, Ventas o Consultas/Reportes).
/// </summary>
[DesignerCategory("Code")]
internal sealed class FrmPrincipal : Form
{
    private readonly Panel _pnlContenido = new() { BackColor = Color.FromArgb(242, 246, 249), Dock = DockStyle.Fill, Padding = new Padding(14) };
    private readonly Button[] _botones;
    private Form? _actual;

    public FrmPrincipal(
        ServicioProductos productos,
        ServicioClientes clientes,
        ServicioVentas ventas,
        ServicioConsultas consultas,
        string modo = "Memoria")
    {
        Text = $"Farmacia UTC - Sistema de Ventas [{modo}]";
        ClientSize = new Size(1120, 650);
        MinimumSize = new Size(980, 580);
        Font = new Font("Segoe UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;

        var pnlMenu = new Panel { BackColor = Ui.Oscuro, Dock = DockStyle.Top, Height = 54 };
        var lblLogo = new Label
        {
            Text = "✚ Farmacia UTC",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 13F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(18, 13)
        };

        var btnProductos = CrearBotonMenu("Productos", 220, () => new FrmProductos(productos));
        var btnClientes = CrearBotonMenu("Clientes", 348, () => new FrmClientes(clientes));
        var btnVentas = CrearBotonMenu("Ventas", 476, () => new FrmVentas(ventas, productos, clientes));
        var btnConsultas = CrearBotonMenu("Consultas y Reportes", 604, () => new FrmConsultas(consultas, productos, clientes, ventas), ancho: 165);
        _botones = [btnProductos, btnClientes, btnVentas, btnConsultas];

        pnlMenu.Controls.Add(lblLogo);
        pnlMenu.Controls.AddRange(_botones);
        Controls.Add(_pnlContenido);
        Controls.Add(pnlMenu);

        Abrir(new FrmProductos(productos), btnProductos);
    }

    private Button CrearBotonMenu(string texto, int x, Func<Form> fabrica, int ancho = 120)
    {
        var btn = new Button { Text = texto, Location = new Point(x, 10), Size = new Size(ancho, 34) };
        btn.Click += (_, _) => Abrir(fabrica(), btn);
        return btn;
    }

    /// <summary>Reemplaza el formulario mostrado en el panel central y resalta el botón activo.</summary>
    private void Abrir(Form formulario, Button activo)
    {
        foreach (var btn in _botones)
            Ui.PintarBoton(btn, btn == activo ? Ui.Primario : Ui.Oscuro);

        _actual?.Dispose();
        _actual = formulario;
        formulario.TopLevel = false;
        formulario.FormBorderStyle = FormBorderStyle.None;
        formulario.Dock = DockStyle.Fill;

        _pnlContenido.Controls.Clear();
        _pnlContenido.Controls.Add(formulario);
        formulario.Show();
    }
}
