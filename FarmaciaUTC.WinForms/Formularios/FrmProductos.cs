using System.ComponentModel;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Entidades.Utilidades;
using FarmaciaUTC.Negocio.Servicios;

namespace FarmaciaUTC.WinForms.Formularios;

/// <summary>
/// Pantalla para agregar, editar, consultar y eliminar productos.
/// Muestra campos distintos según sea Medicamento (IVA 2 %) o Cuidado Personal (IVA 13 %).
/// </summary>
[DesignerCategory("Code")]
internal sealed class FrmProductos : Form
{
    private readonly ServicioProductos _servicio;
    private readonly DataGridView _tabla = new() { Dock = DockStyle.Fill };
    private readonly ErrorProvider _errores = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };

    private readonly ComboBox _cboTipo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(16, 56), Size = new Size(305, 23) };
    private readonly TextBox _txtCodigo = new() { Location = new Point(16, 104), Size = new Size(140, 23), PlaceholderText = "Ej. M009" };
    private readonly NumericUpDown _nudStock = new() { Location = new Point(176, 104), Size = new Size(145, 23), Maximum = 100000 };
    private readonly TextBox _txtNombre = new() { Location = new Point(16, 152), Size = new Size(305, 23) };
    private readonly NumericUpDown _nudPrecio = new() { Location = new Point(16, 200), Size = new Size(140, 23), DecimalPlaces = 2, Maximum = 10000000, Increment = 100 };
    private readonly TextBox _txtDescripcion = new() { Location = new Point(176, 200), Size = new Size(145, 23) };

    private readonly GroupBox _grpMed = new() { Text = "Medicamento", Location = new Point(16, 236), Size = new Size(315, 215) };
    private readonly TextBox _txtPrincipio = new() { Location = new Point(12, 38), Size = new Size(275, 23) };
    private readonly TextBox _txtConcentracion = new() { Location = new Point(12, 84), Size = new Size(130, 23), PlaceholderText = "500 mg" };
    private readonly TextBox _txtPresentacion = new() { Location = new Point(155, 84), Size = new Size(132, 23), PlaceholderText = "Caja x 10" };
    private readonly TextBox _txtLaboratorio = new() { Location = new Point(12, 130), Size = new Size(275, 23) };
    private readonly ComboBox _cboCondicion = new() { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(12, 178), Size = new Size(130, 23) };
    private readonly DateTimePicker _dtpVencimiento = new() { Format = DateTimePickerFormat.Short, Location = new Point(155, 178), Size = new Size(132, 23) };

    private readonly GroupBox _grpArt = new() { Text = "Cuidado Personal", Location = new Point(16, 236), Size = new Size(315, 125), Visible = false };
    private readonly TextBox _txtMarca = new() { Location = new Point(12, 38), Size = new Size(275, 23) };
    private readonly TextBox _txtCategoria = new() { Location = new Point(12, 86), Size = new Size(275, 23), PlaceholderText = "Higiene, Bebé..." };

    private int? _idActual;

    public FrmProductos(ServicioProductos servicio)
    {
        _servicio = servicio;
        _errores.ContainerControl = this;

        Ui.ConfigurarTabla(_tabla);
        _tabla.CellClick += Tabla_CellClick;

        _cboTipo.Items.AddRange(["Medicamento (IVA 2 %)", "Cuidado personal (IVA 13 %)"]);
        _cboTipo.SelectedIndexChanged += (_, _) => { _grpMed.Visible = _cboTipo.SelectedIndex == 0; _grpArt.Visible = !_grpMed.Visible; };
        _cboCondicion.Items.AddRange(["Libre", "Bajo receta", "Controlado"]);

        _grpMed.Controls.AddRange(
        [
            Ui.Etiqueta("Principio activo:", 12, 20), _txtPrincipio,
            Ui.Etiqueta("Concentración:", 12, 66), _txtConcentracion,
            Ui.Etiqueta("Presentación:", 155, 66), _txtPresentacion,
            Ui.Etiqueta("Laboratorio:", 12, 112), _txtLaboratorio,
            Ui.Etiqueta("Venta:", 12, 160), _cboCondicion,
            Ui.Etiqueta("Vencimiento:", 155, 160), _dtpVencimiento
        ]);
        _grpArt.Controls.AddRange([Ui.Etiqueta("Marca:", 12, 20), _txtMarca, Ui.Etiqueta("Categoría:", 12, 68), _txtCategoria]);

        var btnGuardar = Ui.Boton("Guardar", 16, 468, 110, Ui.Primario, Guardar);
        var btnEliminar = Ui.Boton("Eliminar", 134, 468, 95, Ui.Peligro, Eliminar);
        var btnLimpiar = Ui.Boton("Nuevo", 236, 468, 85, Ui.Gris, Limpiar);

        var pnlForm = new Panel { BackColor = Color.White, Dock = DockStyle.Right, Width = 350 };
        pnlForm.Controls.AddRange(
        [
            Ui.Titulo("Datos del Producto", 16, 12),
            Ui.Etiqueta("Tipo:", 16, 38), _cboTipo,
            Ui.Etiqueta("Código:", 16, 86), _txtCodigo,
            Ui.Etiqueta("Stock:", 176, 86), _nudStock,
            Ui.Etiqueta("Nombre:", 16, 134), _txtNombre,
            Ui.Etiqueta("Precio (₡):", 16, 182), _nudPrecio,
            Ui.Etiqueta("Descripción:", 176, 182), _txtDescripcion,
            _grpMed, _grpArt, btnGuardar, btnEliminar, btnLimpiar
        ]);

        Controls.Add(_tabla);
        Controls.Add(new Panel { Dock = DockStyle.Right, Width = 12 });
        Controls.Add(pnlForm);

        Limpiar();
        CargarTabla();
    }

    private void CargarTabla()
    {
        _tabla.DataSource = _servicio.Listar().Select(p => new
        {
            p.Id,
            Código = p.Codigo,
            p.Tipo,
            p.Nombre,
            Precio = Formato.Moneda(p.Precio),
            p.Stock,
            Detalle = p is Medicamento m
                ? $"{m.FechaVencimiento:dd/MM/yyyy}" + (m.EstaVencido() ? " (Vencido)" : "")
                : ((ArticuloCuidadoPersonal)p).Marca
        }).ToList();
    }

    /// <summary>Al hacer clic en una fila de la tabla, carga sus datos en las cajas de la derecha para editar.</summary>
    private void Tabla_CellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0) return;
        var p = _servicio.ObtenerPorId((int)_tabla.Rows[e.RowIndex].Cells["Id"].Value!);
        if (p is null) return;

        _errores.Clear();
        _idActual = p.Id;
        _cboTipo.Enabled = false;
        _txtCodigo.Text = p.Codigo;
        _txtNombre.Text = p.Nombre;
        _txtDescripcion.Text = p.Descripcion;
        _nudPrecio.Value = p.Precio;
        _nudStock.Value = p.Stock;

        if (p is Medicamento m)
        {
            _cboTipo.SelectedIndex = 0;
            _txtPrincipio.Text = m.PrincipioActivo;
            _txtConcentracion.Text = m.Concentracion;
            _txtPresentacion.Text = m.Presentacion;
            _txtLaboratorio.Text = m.Laboratorio;
            _cboCondicion.SelectedIndex = (int)m.Condicion;
            _dtpVencimiento.Value = m.FechaVencimiento;
        }
        else if (p is ArticuloCuidadoPersonal a)
        {
            _cboTipo.SelectedIndex = 1;
            _txtMarca.Text = a.Marca;
            _txtCategoria.Text = a.Categoria;
        }
    }

    /// <summary>Revisa los campos con ErrorProvider y envía el producto al servicio para guardar o actualizar.</summary>
    private void Guardar()
    {
        _errores.Clear();
        if (string.IsNullOrWhiteSpace(_txtCodigo.Text)) _errores.SetError(_txtCodigo, "Obligatorio");
        if (string.IsNullOrWhiteSpace(_txtNombre.Text)) _errores.SetError(_txtNombre, "Obligatorio");
        if (_nudPrecio.Value <= 0) _errores.SetError(_nudPrecio, "Mayor que cero");
        if (_cboTipo.SelectedIndex == 0 && string.IsNullOrWhiteSpace(_txtPrincipio.Text))
            _errores.SetError(_txtPrincipio, "Obligatorio");
        if (_errores.HasErrors) return;

        try
        {
            Producto p = _cboTipo.SelectedIndex == 0
                ? new Medicamento
                {
                    PrincipioActivo = _txtPrincipio.Text,
                    Concentracion = _txtConcentracion.Text,
                    Presentacion = _txtPresentacion.Text,
                    Laboratorio = _txtLaboratorio.Text,
                    Condicion = (CondicionVenta)_cboCondicion.SelectedIndex,
                    FechaVencimiento = _dtpVencimiento.Value.Date
                }
                : new ArticuloCuidadoPersonal { Marca = _txtMarca.Text, Categoria = _txtCategoria.Text };

            p.Codigo = _txtCodigo.Text;
            p.Nombre = _txtNombre.Text;
            p.Descripcion = _txtDescripcion.Text;
            p.Precio = _nudPrecio.Value;
            p.Stock = (int)_nudStock.Value;

            if (_idActual is null) _servicio.Agregar(p);
            else { p.Id = _idActual.Value; _servicio.Actualizar(p); }

            CargarTabla();
            Limpiar();
            Ui.Info("Producto guardado correctamente.");
        }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private void Eliminar()
    {
        if (_idActual is null || !Ui.Confirmar($"¿Eliminar '{_txtNombre.Text}'?")) return;
        try { _servicio.Eliminar(_idActual.Value); CargarTabla(); Limpiar(); }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private void Limpiar()
    {
        _errores.Clear();
        _idActual = null;
        _cboTipo.Enabled = true;
        _cboTipo.SelectedIndex = 0;
        _cboCondicion.SelectedIndex = 0;
        foreach (var t in new[] { _txtCodigo, _txtNombre, _txtDescripcion, _txtPrincipio, _txtConcentracion, _txtPresentacion, _txtLaboratorio, _txtMarca, _txtCategoria })
            t.Clear();
        _nudPrecio.Value = 1000;
        _nudStock.Value = 10;
        _dtpVencimiento.Value = DateTime.Today.AddYears(1);
    }
}
