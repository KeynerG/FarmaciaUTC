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

    private readonly TextBox _txtCedula = new() { Location = new Point(16, 70), Size = new Size(280, 23), PlaceholderText = "Ej. 1-1234-0567" };
    private readonly TextBox _txtNombre = new() { Location = new Point(16, 124), Size = new Size(280, 23) };
    private readonly TextBox _txtTelefono = new() { Location = new Point(16, 178), Size = new Size(280, 23), PlaceholderText = "Ej. 8888-1234" };
    private readonly TextBox _txtCorreo = new() { Location = new Point(16, 232), Size = new Size(280, 23), PlaceholderText = "cliente@correo.com" };

    private int? _idActual;
    private DateTime _fechaRegistro = DateTime.Today;

    public FrmClientes(ServicioClientes servicio)
    {
        _servicio = servicio;
        _errores.ContainerControl = this;

        Ui.ConfigurarTabla(_tabla);
        _tabla.CellClick += Tabla_CellClick;

        var pnlForm = new Panel { BackColor = Color.White, Dock = DockStyle.Right, Width = 330 };
        pnlForm.Controls.AddRange(
        [
            Ui.Titulo("Datos del Cliente", 16, 16),
            Ui.Etiqueta("Cédula (9 a 12 dígitos):", 16, 52), _txtCedula,
            Ui.Etiqueta("Nombre completo:", 16, 106), _txtNombre,
            Ui.Etiqueta("Teléfono:", 16, 160), _txtTelefono,
            Ui.Etiqueta("Correo electrónico:", 16, 214), _txtCorreo,
            Ui.Boton("Guardar", 16, 282, 100, Ui.Primario, Guardar),
            Ui.Boton("Eliminar", 122, 282, 90, Ui.Peligro, Eliminar),
            Ui.Boton("Nuevo", 218, 282, 80, Ui.Gris, Limpiar)
        ]);

        Controls.Add(_tabla);
        Controls.Add(new Panel { Dock = DockStyle.Right, Width = 12 });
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
