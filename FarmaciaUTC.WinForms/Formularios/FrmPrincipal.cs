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
    private readonly Panel _pnlContenido = new()
    {
        BackColor = Color.FromArgb(242, 246, 249),
        Dock = DockStyle.Fill,
        Padding = new Padding(Ui.Px(14))
    };
    private readonly Button[] _botones;
    private Form? _actual;

    public FrmPrincipal(
        ServicioProductos productos,
        ServicioClientes clientes,
        ServicioVentas ventas,
        ServicioConsultas consultas)
    {
        Text = "Farmacia UTC - Sistema de Ventas";
        Font = new Font("Segoe UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;

        // Ajusta el tamaño inicial al DPI de Windows sin pasarse del área visible de la pantalla.
        var area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
        ClientSize = new Size(Math.Min(Ui.Px(1180), area.Width - 60), Math.Min(Ui.Px(680), area.Height - 60));
        MinimumSize = new Size(Math.Min(Ui.Px(960), area.Width - 40), Math.Min(Ui.Px(560), area.Height - 40));

        // FlowLayoutPanel evita que el logo y los botones se monten al cambiar el zoom de Windows.
        var pnlMenu = new FlowLayoutPanel
        {
            BackColor = Ui.Oscuro,
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Padding = new Padding(Ui.Px(16), Ui.Px(10), Ui.Px(16), Ui.Px(10))
        };
        var lblLogo = new Label
        {
            Text = "✚ Farmacia UTC",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 13F, FontStyle.Bold),
            AutoSize = true,
            Anchor = AnchorStyles.None,
            Margin = new Padding(0, 0, Ui.Px(26), 0)
        };

        var btnProductos = CrearBotonMenu("Productos", () => new FrmProductos(productos));
        var btnClientes = CrearBotonMenu("Clientes", () => new FrmClientes(clientes));
        var btnVentas = CrearBotonMenu("Ventas", () => new FrmVentas(ventas, productos, clientes));
        var btnConsultas = CrearBotonMenu("Consultas y Reportes", () => new FrmConsultas(consultas, productos, clientes, ventas));
        _botones = [btnProductos, btnClientes, btnVentas, btnConsultas];

        pnlMenu.Controls.Add(lblLogo);
        pnlMenu.Controls.AddRange(_botones);
        Controls.Add(_pnlContenido);
        Controls.Add(pnlMenu);

        Abrir(new FrmProductos(productos), btnProductos);
    }

    private Button CrearBotonMenu(string texto, Func<Form> fabrica)
    {
        var btn = new Button
        {
            Text = texto,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(Ui.Px(14), Ui.Px(5), Ui.Px(14), Ui.Px(5)),
            MinimumSize = new Size(Ui.Px(100), Ui.Px(34)),
            Anchor = AnchorStyles.None,
            Margin = new Padding(0, 0, Ui.Px(8), 0)
        };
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
