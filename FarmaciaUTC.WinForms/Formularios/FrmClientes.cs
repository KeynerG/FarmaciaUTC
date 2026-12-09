using System.ComponentModel;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Entidades.Utilidades;
using FarmaciaUTC.Negocio.Servicios;

namespace FarmaciaUTC.WinForms.Formularios;

/// <summary>
/// Pantalla para registrar, editar, listar y eliminar clientes,
/// mostrando avisos visuales con <see cref="ErrorProvider"/> si algún formato es incorrecto.
/// </summary>
[DesignerCategory("Code")]
internal sealed class FrmClientes : Form
{
    private readonly ServicioClientes _servicio;
    private readonly DataGridView _tabla = new() { Dock = DockStyle.Fill };
    private readonly ErrorProvider _errores = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };

    private static Padding MargenCampo => new(0, 0, Ui.Px(18), Ui.Px(6));

    private readonly TextBox _txtCedula = new() { Dock = DockStyle.Fill, PlaceholderText = "Ej. 1-1234-0567", Margin = MargenCampo };
    private readonly TextBox _txtNombre = new() { Dock = DockStyle.Fill, Margin = MargenCampo };
    private readonly TextBox _txtTelefono = new() { Dock = DockStyle.Fill, PlaceholderText = "Ej. 8888-1234", Margin = MargenCampo };
    private readonly TextBox _txtCorreo = new() { Dock = DockStyle.Fill, PlaceholderText = "cliente@correo.com", Margin = MargenCampo };

    private int? _idActual;
    private DateTime _fechaRegistro = DateTime.Today;

    public FrmClientes(ServicioClientes servicio)
    {
        _servicio = servicio;
        _errores.ContainerControl = this;

        Ui.ConfigurarTabla(_tabla);
        _tabla.CellClick += Tabla_CellClick;

        var tblForm = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1 };
        tblForm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        tblForm.Controls.Add(Ui.Titulo("Datos del Cliente"), 0, 0);
        tblForm.Controls.Add(Ui.Etiqueta("Cédula (9 a 12 dígitos):"), 0, 1);
        tblForm.Controls.Add(_txtCedula, 0, 2);
        tblForm.Controls.Add(Ui.Etiqueta("Nombre completo:"), 0, 3);
        tblForm.Controls.Add(_txtNombre, 0, 4);
        tblForm.Controls.Add(Ui.Etiqueta("Teléfono:"), 0, 5);
        tblForm.Controls.Add(_txtTelefono, 0, 6);
        tblForm.Controls.Add(Ui.Etiqueta("Correo electrónico:"), 0, 7);
        tblForm.Controls.Add(_txtCorreo, 0, 8);
        tblForm.Controls.Add(Ui.FilaBotones(
            Ui.Boton("Guardar", Ui.Primario, Guardar),
            Ui.Boton("Eliminar", Ui.Peligro, Eliminar),
            Ui.Boton("Nuevo", Ui.Gris, Limpiar)), 0, 9);

        var pnlForm = new Panel { BackColor = Color.White, Dock = DockStyle.Right, Width = Ui.Px(335), Padding = new Padding(Ui.Px(14)), AutoScroll = true };
        pnlForm.Controls.Add(tblForm);

        Controls.Add(_tabla);
        Controls.Add(new Panel { Dock = DockStyle.Right, Width = Ui.Px(12) });
        Controls.Add(pnlForm);

        CargarTabla();
    }

    private void CargarTabla()
    {
        _tabla.DataSource = _servicio.Listar().Select(c => new
        {
            c.Id,
            Cédula = c.Cedula,
            c.Nombre,
            Teléfono = c.Telefono,
            c.Correo,
            Registro = c.FechaRegistro.ToString("dd/MM/yyyy")
        }).ToList();
    }

    private void Tabla_CellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0) return;
        var c = _servicio.ObtenerPorId((int)_tabla.Rows[e.RowIndex].Cells["Id"].Value!);
        if (c is null) return;

        _errores.Clear();
        _idActual = c.Id;
        _fechaRegistro = c.FechaRegistro;
        _txtCedula.Text = c.Cedula;
        _txtNombre.Text = c.Nombre;
        _txtTelefono.Text = c.Telefono;
        _txtCorreo.Text = c.Correo;
    }

    private void Guardar()
    {
        _errores.Clear();
        if (!Validaciones.EsCedulaValida(_txtCedula.Text)) _errores.SetError(_txtCedula, "Cédula inválida");
        if (string.IsNullOrWhiteSpace(_txtNombre.Text)) _errores.SetError(_txtNombre, "Obligatorio");
        if (!Validaciones.EsTelefonoValido(_txtTelefono.Text)) _errores.SetError(_txtTelefono, "Teléfono inválido");
        if (!Validaciones.EsCorreoValido(_txtCorreo.Text)) _errores.SetError(_txtCorreo, "Correo inválido");
        if (_errores.HasErrors) return;

        try
        {
            var cliente = new Cliente
            {
                Cedula = _txtCedula.Text,
                Nombre = _txtNombre.Text,
                Telefono = _txtTelefono.Text,
                Correo = _txtCorreo.Text,
                FechaRegistro = _idActual is null ? DateTime.Today : _fechaRegistro
            };

            if (_idActual is null) _servicio.Agregar(cliente);
            else { cliente.Id = _idActual.Value; _servicio.Actualizar(cliente); }

            CargarTabla();
            Limpiar();
            Ui.Info("Cliente guardado correctamente.");
        }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private void Eliminar()
    {
        if (_idActual is null || !Ui.Confirmar($"¿Eliminar a '{_txtNombre.Text}'?")) return;
        try { _servicio.Eliminar(_idActual.Value); CargarTabla(); Limpiar(); }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private void Limpiar()
    {
        _errores.Clear();
        _idActual = null;
        _txtCedula.Clear();
        _txtNombre.Clear();
        _txtTelefono.Clear();
        _txtCorreo.Clear();
    }
}
