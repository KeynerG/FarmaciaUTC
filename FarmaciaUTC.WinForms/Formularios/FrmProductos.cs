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

    private static Padding MargenCampo => new(0, 0, Ui.Px(18), Ui.Px(2));

    private readonly ComboBox _cboTipo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, Margin = MargenCampo };
    private readonly TextBox _txtCodigo = new() { Dock = DockStyle.Fill, PlaceholderText = "Ej. M009", Margin = MargenCampo };
    private readonly NumericUpDown _nudStock = new() { Dock = DockStyle.Fill, Maximum = 100000, Margin = MargenCampo };
    private readonly TextBox _txtNombre = new() { Dock = DockStyle.Fill, Margin = MargenCampo };
    private readonly NumericUpDown _nudPrecio = new() { Dock = DockStyle.Fill, DecimalPlaces = 2, Maximum = 10000000, Increment = 100, Margin = MargenCampo };
    private readonly TextBox _txtDescripcion = new() { Dock = DockStyle.Fill, Margin = MargenCampo };

    private readonly GroupBox _grpMed = new() { Text = "Medicamento", Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(Ui.Px(8), Ui.Px(4), Ui.Px(8), Ui.Px(8)), Margin = new Padding(0, Ui.Px(8), 0, 0) };
    private readonly TextBox _txtPrincipio = new() { Dock = DockStyle.Fill, Margin = MargenCampo };
    private readonly TextBox _txtConcentracion = new() { Dock = DockStyle.Fill, PlaceholderText = "500 mg", Margin = MargenCampo };
    private readonly TextBox _txtPresentacion = new() { Dock = DockStyle.Fill, PlaceholderText = "Caja x 10", Margin = MargenCampo };
    private readonly TextBox _txtLaboratorio = new() { Dock = DockStyle.Fill, Margin = MargenCampo };
    private readonly ComboBox _cboCondicion = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, Margin = MargenCampo };
    private readonly DateTimePicker _dtpVencimiento = new() { Format = DateTimePickerFormat.Short, Dock = DockStyle.Fill, Margin = MargenCampo };

    private readonly GroupBox _grpArt = new() { Text = "Cuidado Personal", Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(Ui.Px(8), Ui.Px(4), Ui.Px(8), Ui.Px(8)), Margin = new Padding(0, Ui.Px(8), 0, 0), Visible = false };
    private readonly TextBox _txtMarca = new() { Dock = DockStyle.Fill, Margin = MargenCampo };
    private readonly TextBox _txtCategoria = new() { Dock = DockStyle.Fill, PlaceholderText = "Higiene, Bebé...", Margin = MargenCampo };

    private int? _idActual;

    public FrmProductos(ServicioProductos servicio)
    {
        _servicio = servicio;
        _errores.ContainerControl = this;

        Ui.ConfigurarTabla(_tabla);
        _tabla.CellClick += Tabla_CellClick;

        _cboTipo.Items.AddRange(["Medicamento (IVA 2 %)", "Cuidado personal (IVA 13 %)"]);
        _cboTipo.SelectedIndexChanged += (_, _) =>
        {
            var esMed = _cboTipo.SelectedIndex == 0;
            _grpMed.Visible = esMed;
            _grpArt.Visible = !esMed;
        };
        _cboCondicion.Items.AddRange(["Libre", "Bajo receta", "Controlado"]);

        // Campos exclusivos de Medicamento ordenados en 2 columnas automáticas.
        var tblMed = CrearTablaDosColumnas();
        AgregarSpan(tblMed, Ui.Etiqueta("Principio activo:"), 0);
        AgregarSpan(tblMed, _txtPrincipio, 1);
        tblMed.Controls.Add(Ui.Etiqueta("Concentración:"), 0, 2);
        tblMed.Controls.Add(Ui.Etiqueta("Presentación:"), 1, 2);
        tblMed.Controls.Add(_txtConcentracion, 0, 3);
        tblMed.Controls.Add(_txtPresentacion, 1, 3);
        AgregarSpan(tblMed, Ui.Etiqueta("Laboratorio:"), 4);
        AgregarSpan(tblMed, _txtLaboratorio, 5);
        tblMed.Controls.Add(Ui.Etiqueta("Venta:"), 0, 6);
        tblMed.Controls.Add(Ui.Etiqueta("Vencimiento:"), 1, 6);
        tblMed.Controls.Add(_cboCondicion, 0, 7);
        tblMed.Controls.Add(_dtpVencimiento, 1, 7);
        _grpMed.Controls.Add(tblMed);

        // Campos exclusivos de Cuidado Personal.
        var tblArt = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1 };
        tblArt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        tblArt.Controls.Add(Ui.Etiqueta("Marca:"), 0, 0);
        tblArt.Controls.Add(_txtMarca, 0, 1);
        tblArt.Controls.Add(Ui.Etiqueta("Categoría:"), 0, 2);
        tblArt.Controls.Add(_txtCategoria, 0, 3);
        _grpArt.Controls.Add(tblArt);

        // Panel derecho con flujo vertical automático y scroll si la pantalla es pequeña.
        var tblForm = CrearTablaDosColumnas();
        tblForm.Dock = DockStyle.Top;
        AgregarSpan(tblForm, Ui.Titulo("Datos del Producto"), 0);
        AgregarSpan(tblForm, Ui.Etiqueta("Tipo:"), 1);
        AgregarSpan(tblForm, _cboTipo, 2);
        tblForm.Controls.Add(Ui.Etiqueta("Código:"), 0, 3);
        tblForm.Controls.Add(Ui.Etiqueta("Stock:"), 1, 3);
        tblForm.Controls.Add(_txtCodigo, 0, 4);
        tblForm.Controls.Add(_nudStock, 1, 4);
        AgregarSpan(tblForm, Ui.Etiqueta("Nombre:"), 5);
        AgregarSpan(tblForm, _txtNombre, 6);
        tblForm.Controls.Add(Ui.Etiqueta("Precio (₡):"), 0, 7);
        tblForm.Controls.Add(Ui.Etiqueta("Descripción:"), 1, 7);
        tblForm.Controls.Add(_nudPrecio, 0, 8);
        tblForm.Controls.Add(_txtDescripcion, 1, 8);
        AgregarSpan(tblForm, _grpMed, 9);
        AgregarSpan(tblForm, _grpArt, 10);
        AgregarSpan(tblForm, Ui.FilaBotones(
            Ui.Boton("Guardar", Ui.Primario, Guardar),
            Ui.Boton("Eliminar", Ui.Peligro, Eliminar),
            Ui.Boton("Nuevo", Ui.Gris, Limpiar)), 11);

        var pnlForm = new Panel { BackColor = Color.White, Dock = DockStyle.Right, Width = Ui.Px(365), Padding = new Padding(Ui.Px(14)), AutoScroll = true };
        pnlForm.Controls.Add(tblForm);

        Controls.Add(_tabla);
        Controls.Add(new Panel { Dock = DockStyle.Right, Width = Ui.Px(12) });
        Controls.Add(pnlForm);

        Limpiar();
        CargarTabla();
    }

    private static TableLayoutPanel CrearTablaDosColumnas()
    {
        var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2 };
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        return tbl;
    }

    private static void AgregarSpan(TableLayoutPanel tbl, Control control, int fila)
    {
        tbl.Controls.Add(control, 0, fila);
        tbl.SetColumnSpan(control, 2);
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
