using FarmaciaUTC.Datos;
using FarmaciaUTC.Entidades.Excepciones;

namespace FarmaciaUTC.WinForms;

/// <summary>
/// Fábrica mínima de controles, estilos, escalado DPI y cuadros de mensaje para los formularios.
/// </summary>
internal static class Ui
{
    public static readonly Color Primario = Color.FromArgb(16, 137, 123);
    public static readonly Color Oscuro = Color.FromArgb(15, 61, 76);
    public static readonly Color Peligro = Color.FromArgb(204, 62, 68);
    public static readonly Color Gris = Color.FromArgb(108, 117, 125);

    private static readonly string[] ColumnasAnchas = ["Detalle", "Nombre", "Producto", "Cliente", "Correo", "Indicador"];

    /// <summary>Factor de escala de Windows (1.0 en 100 %, 1.25 en 125 %, 1.5 en 150 %).</summary>
    public static float Escala { get; } = ObtenerEscalaDpi();

    /// <summary>Escala una medida base (pensada para 96 DPI) al DPI actual de la pantalla.</summary>
    public static int Px(int valor) => (int)Math.Round(valor * Escala);

    public static Label Etiqueta(string texto) =>
        new() { Text = texto, AutoSize = true, Margin = new Padding(0, Px(5), 0, Px(2)) };

    public static Label Titulo(string texto) =>
        new()
        {
            Text = texto,
            AutoSize = true,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            ForeColor = Oscuro,
            Margin = new Padding(0, 0, 0, Px(8))
        };

    /// <summary>Crea un botón que se ajusta automáticamente al ancho de su texto sin recortarlo.</summary>
    public static Button Boton(string texto, Color color, Action accion, int minAncho = 0)
    {
        var btn = new Button
        {
            Text = texto,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(Px(10), Px(4), Px(10), Px(4)),
            MinimumSize = new Size(Px(minAncho), Px(32)),
            Margin = new Padding(0, 0, Px(6), 0)
        };
        PintarBoton(btn, color);
        btn.Click += (_, _) => accion();
        return btn;
    }

    public static void PintarBoton(Button boton, Color color)
    {
        boton.BackColor = color;
        boton.ForeColor = Color.White;
        boton.FlatStyle = FlatStyle.Flat;
        boton.FlatAppearance.BorderSize = 0;
        boton.Cursor = Cursors.Hand;
    }

    /// <summary>Agrupa varios botones en una sola fila horizontal con espaciado uniforme.</summary>
    public static FlowLayoutPanel FilaBotones(params Button[] botones)
    {
        var fila = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Margin = new Padding(0, Px(8), 0, 0)
        };
        fila.Controls.AddRange(botones);
        return fila;
    }

    public static void ConfigurarTabla(DataGridView tabla)
    {
        tabla.BackgroundColor = Color.White;
        tabla.BorderStyle = BorderStyle.FixedSingle;
        tabla.EnableHeadersVisualStyles = false;
        tabla.ColumnHeadersDefaultCellStyle.BackColor = Oscuro;
        tabla.ColumnHeadersDefaultCellStyle.SelectionBackColor = Oscuro;
        tabla.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        tabla.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        tabla.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
        tabla.ColumnHeadersDefaultCellStyle.Padding = new Padding(Px(4), Px(5), Px(4), Px(5));
        tabla.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        tabla.DefaultCellStyle.Padding = new Padding(Px(4), Px(2), Px(4), Px(2));
        tabla.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 250, 252);
        tabla.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        tabla.RowHeadersVisible = false;
        tabla.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        tabla.MultiSelect = false;
        tabla.ReadOnly = true;
        tabla.AllowUserToAddRows = false;
        tabla.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        tabla.DataBindingComplete += (_, _) => AjustarColumnas(tabla);
    }

    /// <summary>Ajusta cada columna a su contenido real y expande la columna descriptiva para llenar el ancho.</summary>
    private static void AjustarColumnas(DataGridView tabla)
    {
        var visibles = tabla.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).ToList();
        if (visibles.Count == 0) return;

        foreach (var col in visibles)
            col.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;

        var principal = ColumnasAnchas
            .Select(nombre => visibles.FirstOrDefault(c => string.Equals(c.HeaderText, nombre, StringComparison.OrdinalIgnoreCase)))
            .FirstOrDefault(c => c is not null) ?? visibles[^1];

        var anchoIdeal = principal.GetPreferredWidth(DataGridViewAutoSizeColumnMode.AllCells, fixedHeight: true);
        principal.MinimumWidth = Math.Clamp(anchoIdeal, Px(60), Px(110));
        principal.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
    }

    private static float ObtenerEscalaDpi()
    {
        using var g = Graphics.FromHwnd(IntPtr.Zero);
        return Math.Max(1f, g.DpiX / 96f);
    }

    public static void Info(string mensaje) =>
        MessageBox.Show(mensaje, "Farmacia UTC", MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static void Error(Exception ex)
    {
        if (ex is ValidacionException or StockInsuficienteException or MedicamentoVencidoException or InvalidOperationException or ArgumentException)
        {
            MessageBox.Show(ex.Message, "Atención", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        RegistroErrores.Registrar(ex, "WinForms");
        MessageBox.Show(ex.Message, "Error - Farmacia UTC", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    public static bool Confirmar(string pregunta) =>
        MessageBox.Show(pregunta, "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
}
