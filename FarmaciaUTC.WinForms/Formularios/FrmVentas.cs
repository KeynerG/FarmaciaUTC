using System.ComponentModel;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Entidades.Utilidades;
using FarmaciaUTC.Negocio.Facturacion;
using FarmaciaUTC.Negocio.Servicios;

namespace FarmaciaUTC.WinForms.Formularios;

/// <summary>
/// Pantalla de facturación: arma el carrito de productos, pide receta médica cuando aplica,
/// emite Factura o Proforma, muestra el recibo impreso y permite anular ventas anteriores.
/// </summary>
[DesignerCategory("Code")]
internal sealed class FrmVentas : Form
{
    private readonly ServicioVentas _ventas;
    private readonly ServicioProductos _productos;
    private readonly ServicioClientes _clientes;
    private readonly ErrorProvider _errores = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };

    private readonly ComboBox _cboCliente = new() { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(0, 20), Size = new Size(340, 23) };
    private readonly ComboBox _cboProducto = new() { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(0, 66), Size = new Size(340, 23) };
    private readonly NumericUpDown _nudCantidad = new() { Location = new Point(350, 66), Size = new Size(65, 23), Minimum = 1, Maximum = 9999, Value = 1 };
    private readonly TextBox _txtRecetaNum = new() { Location = new Point(10, 24), Size = new Size(110, 23), PlaceholderText = "N.° Receta" };
    private readonly TextBox _txtMedico = new() { Location = new Point(128, 24), Size = new Size(185, 23), PlaceholderText = "Nombre del médico" };
    private readonly TextBox _txtCodMedico = new() { Location = new Point(320, 24), Size = new Size(120, 23), PlaceholderText = "Código médico" };
    private readonly DateTimePicker _dtpReceta = new() { Format = DateTimePickerFormat.Short, Location = new Point(448, 24), Size = new Size(132, 23) };

    private readonly DataGridView _dgvLineas = new() { Dock = DockStyle.Fill };
    private readonly DataGridView _dgvHistorial = new() { Dock = DockStyle.Top, Height = 190 };
    private readonly TextBox _txtComprobante = new() { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Consolas", 8.5F), BackColor = Color.FromArgb(250, 252, 253) };
    private readonly Label _lblTotal = new() { Text = "TOTAL: ₡0,00", Font = new Font("Segoe UI", 11.5F, FontStyle.Bold), ForeColor = Ui.Primario, AutoSize = true, Location = new Point(0, 14) };

    private Venta _actual = new();

    public FrmVentas(ServicioVentas ventas, ServicioProductos productos, ServicioClientes clientes)
    {
        _ventas = ventas;
        _productos = productos;
        _clientes = clientes;
        _errores.ContainerControl = this;

        Ui.ConfigurarTabla(_dgvLineas);
        Ui.ConfigurarTabla(_dgvHistorial);
        _dgvHistorial.CellClick += Historial_CellClick;

        var grpReceta = new GroupBox { Text = "Receta médica (obligatoria si hay productos Rx)", Location = new Point(0, 98), Size = new Size(593, 60) };
        grpReceta.Controls.AddRange([_txtRecetaNum, _txtMedico, _txtCodMedico, _dtpReceta]);

        var pnlControles = new Panel { Dock = DockStyle.Top, Height = 165 };
        pnlControles.Controls.AddRange(
        [
            Ui.Etiqueta("Cliente:", 0, 2), _cboCliente,
            Ui.Etiqueta("Producto:", 0, 48), _cboProducto,
            Ui.Etiqueta("Cant.:", 350, 48), _nudCantidad,
            Ui.Boton("+ Agregar", 422, 64, 90, Ui.Oscuro, AgregarLinea, alto: 27),
            Ui.Boton("Quitar", 518, 64, 75, Ui.Gris, QuitarLinea, alto: 27),
            grpReceta
        ]);

        var pnlPie = new Panel { Dock = DockStyle.Bottom, Height = 50 };
        pnlPie.Controls.AddRange(
        [
            _lblTotal,
            Ui.Boton("Emitir Factura", 250, 10, 125, Ui.Primario, () => Emitir(esFactura: true)),
            Ui.Boton("Proforma", 382, 10, 105, Ui.Oscuro, () => Emitir(esFactura: false)),
            Ui.Boton("Limpiar", 494, 10, 90, Ui.Gris, ReiniciarVenta)
        ]);

        var pnlIzq = new Panel { BackColor = Color.White, Dock = DockStyle.Fill, Padding = new Padding(12) };
        pnlIzq.Controls.Add(_dgvLineas);
        pnlIzq.Controls.Add(pnlControles);
        pnlIzq.Controls.Add(pnlPie);

        var btnAnular = new Button { Text = "Anular venta seleccionada", Dock = DockStyle.Bottom, Height = 34 };
        Ui.PintarBoton(btnAnular, Ui.Peligro);
        btnAnular.Click += (_, _) => Anular();

        var pnlDer = new Panel { BackColor = Color.White, Dock = DockStyle.Right, Width = 420, Padding = new Padding(12) };
        pnlDer.Controls.Add(_txtComprobante);
        pnlDer.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8 });
        pnlDer.Controls.Add(_dgvHistorial);
        pnlDer.Controls.Add(new Label { Text = "Historial de Ventas (clic para ver factura)", Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = Ui.Oscuro, Dock = DockStyle.Top, Height = 24 });
        pnlDer.Controls.Add(btnAnular);

        Controls.Add(pnlIzq);
        Controls.Add(new Panel { Dock = DockStyle.Right, Width = 12 });
        Controls.Add(pnlDer);

        CargarCombos();
        CargarHistorial();
    }

    private void CargarCombos()
    {
        _cboCliente.DataSource = _clientes.Listar().ToList();
        _cboProducto.DataSource = _productos.Listar().ToList();
    }

    /// <summary>Agrega el producto elegido y su cantidad al carrito de la venta actual.</summary>
    private void AgregarLinea()
    {
        if (_cboProducto.SelectedItem is not Producto prod) return;
        try { _actual.AgregarProducto(prod, (int)_nudCantidad.Value); _nudCantidad.Value = 1; RefrescarLineas(); }
        catch (Exception ex) { Ui.Error(ex); }
    }

    /// <summary>Quita del carrito la fila que el usuario tenga seleccionada en la tabla.</summary>
    private void QuitarLinea()
    {
        if (_dgvLineas.CurrentRow is null) return;
        _actual.QuitarProducto((int)_dgvLineas.CurrentRow.Cells["ProductoId"].Value!);
        RefrescarLineas();
    }

    /// <summary>Valida el cliente y la receta, crea la Factura o Proforma y le pide a ServicioVentas emitirla.</summary>
    private void Emitir(bool esFactura)
    {
        _errores.Clear();
        if (_cboCliente.SelectedItem is not Cliente cliente) { _errores.SetError(_cboCliente, "Seleccione un cliente"); return; }

        _actual.ClienteId = cliente.Id;
        _actual.NombreCliente = cliente.Nombre;
        _actual.Fecha = DateTime.Now;

        var hayDatosReceta = !string.IsNullOrWhiteSpace(_txtRecetaNum.Text)
                          || !string.IsNullOrWhiteSpace(_txtMedico.Text)
                          || !string.IsNullOrWhiteSpace(_txtCodMedico.Text);

        if (_actual.RequiereReceta() || hayDatosReceta)
        {
            if (string.IsNullOrWhiteSpace(_txtRecetaNum.Text)) _errores.SetError(_txtRecetaNum, "Obligatorio");
            if (string.IsNullOrWhiteSpace(_txtMedico.Text)) _errores.SetError(_txtMedico, "Obligatorio");
            if (string.IsNullOrWhiteSpace(_txtCodMedico.Text)) _errores.SetError(_txtCodMedico, "Obligatorio");
            if (_errores.HasErrors) return;

            _actual.Receta = new Receta
            {
                Numero = _txtRecetaNum.Text.Trim(),
                NombreMedico = _txtMedico.Text.Trim(),
                CodigoMedico = _txtCodMedico.Text.Trim(),
                FechaEmision = _dtpReceta.Value.Date
            };
        }

        try
        {
            Comprobante comp = esFactura ? new Factura(_actual) : new Proforma(_actual);
            _ventas.Emitir(comp);
            _txtComprobante.Text = comp.Imprimir();
            CargarCombos();
            CargarHistorial();
            ReiniciarVenta();
            Ui.Info($"{comp.Titulo} {comp.Numero} emitida correctamente.");
        }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private void Historial_CellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0) return;
        var venta = _ventas.ObtenerPorId((int)_dgvHistorial.Rows[e.RowIndex].Cells["Id"].Value!);
        if (venta is not null)
            _txtComprobante.Text = new Factura(venta) { Numero = venta.NumeroComprobante }.Imprimir();
    }

    /// <summary>Anula la venta elegida en el historial y devuelve el stock a MySQL.</summary>
    private void Anular()
    {
        if (_dgvHistorial.CurrentRow is null) return;
        var id = (int)_dgvHistorial.CurrentRow.Cells["Id"].Value!;
        if (!Ui.Confirmar($"¿Anular la venta #{id} y devolver el stock?")) return;

        try { _ventas.Anular(id); _txtComprobante.Clear(); CargarCombos(); CargarHistorial(); }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private void RefrescarLineas()
    {
        _dgvLineas.DataSource = _actual.Detalles.Select(d => new
        {
            d.ProductoId,
            Código = d.CodigoProducto,
            Producto = d.NombreProducto,
            Cant = d.Cantidad,
            Precio = Formato.Moneda(d.PrecioUnitario),
            IVA = $"{d.TasaImpuesto:P0}",
            Total = Formato.Moneda(d.Total),
            Rx = d.RequiereReceta ? "Sí" : "No"
        }).ToList();

        if (_dgvLineas.Columns["ProductoId"] is { } col) col.Visible = false;
        _lblTotal.Text = $"IVA: {Formato.Moneda(_actual.Impuesto)}  |  TOTAL: {Formato.Moneda(_actual.Total)}";
    }

    private void CargarHistorial()
    {
        _dgvHistorial.DataSource = _ventas.Listar().OrderByDescending(v => v.Id).Select(v => new
        {
            v.Id,
            Número = v.NumeroComprobante,
            Fecha = v.Fecha.ToString("dd/MM/yyyy"),
            Cliente = v.NombreCliente,
            Total = Formato.Moneda(v.Total)
        }).ToList();
    }

    private void ReiniciarVenta()
    {
        _errores.Clear();
        _actual = new Venta();
        _txtRecetaNum.Clear();
        _txtMedico.Clear();
        _txtCodMedico.Clear();
        _dtpReceta.Value = DateTime.Today;
        RefrescarLineas();
    }
}
