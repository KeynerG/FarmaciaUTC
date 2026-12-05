using FarmaciaUTC.Datos;
using FarmaciaUTC.Entidades.Excepciones;

namespace FarmaciaUTC.WinForms;

/// <summary>
/// Fábrica mínima de controles, estilos y cuadros de mensaje para los formularios.
/// </summary>
internal static class Ui
{
    public static readonly Color Primario = Color.FromArgb(16, 137, 123);
    public static readonly Color Oscuro = Color.FromArgb(15, 61, 76);
    public static readonly Color Peligro = Color.FromArgb(204, 62, 68);
    public static readonly Color Gris = Color.FromArgb(108, 117, 125);

    public static Label Etiqueta(string texto, int x, int y) =>
        new() { Text = texto, AutoSize = true, Location = new Point(x, y) };

    public static Label Titulo(string texto, int x, int y) =>
        new() { Text = texto, AutoSize = true, Location = new Point(x, y), Font = new Font("Segoe UI", 11F, FontStyle.Bold), ForeColor = Oscuro };

    public static Button Boton(string texto, int x, int y, int ancho, Color color, Action accion, int alto = 34)
    {
        var btn = new Button { Text = texto, Location = new Point(x, y), Size = new Size(ancho, alto) };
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
    }

    public static void ConfigurarTabla(DataGridView tabla)
    {
        tabla.BackgroundColor = Color.White;
        tabla.BorderStyle = BorderStyle.FixedSingle;
        tabla.EnableHeadersVisualStyles = false;
        tabla.ColumnHeadersDefaultCellStyle.BackColor = Oscuro;
        tabla.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        tabla.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        tabla.ColumnHeadersHeight = 32;
        tabla.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 250, 252);
        tabla.RowHeadersVisible = false;
        tabla.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        tabla.MultiSelect = false;
        tabla.ReadOnly = true;
        tabla.AllowUserToAddRows = false;
        tabla.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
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
