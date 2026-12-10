using System.ComponentModel;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Entidades.Utilidades;
using FarmaciaUTC.Negocio.Facturacion;
using FarmaciaUTC.Negocio.Servicios;

namespace FarmaciaUTC.WinForms.Formularios;

/// <summary>
/// Pantalla de facturación: arma el carrito de productos, pide receta médica cuando aplica,
/// emite Factura o Proforma, muestra el comprobante y despliega el historial solo bajo demanda.
/// </summary>
[DesignerCategory("Code")]
internal sealed class FrmVentas : Form
{
    private readonly ServicioVentas _ventas;
    private readonly ServicioProductos _productos;
    private readonly ServicioClientes _clientes;
    private readonly ErrorProvider _errores = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };

    private readonly ComboBox _cboCliente = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, Margin = new Padding(0, 0, Ui.Px(20), Ui.Px(4)) };
    private readonly ComboBox _cboProducto = new() { DropDownStyle = ComboBoxStyle.DropDownList, Anchor = AnchorStyles.Left | AnchorStyles.Right, Margin = new Padding(0) };
    private readonly NumericUpDown _nudCantidad = new() { Width = Ui.Px(68), Minimum = 1, Maximum = 9999, Value = 1, Anchor = AnchorStyles.Left, Margin = new Padding(Ui.Px(8), 0, Ui.Px(8), 0) };
    private readonly TextBox _txtRecetaNum = new() { Dock = DockStyle.Fill, PlaceholderText = "N.° Receta", Margin = new Padding(0, Ui.Px(2), Ui.Px(18), Ui.Px(2)) };
    private readonly TextBox _txtMedico = new() { Dock = DockStyle.Fill, PlaceholderText = "Nombre del médico", Margin = new Padding(0, Ui.Px(2), Ui.Px(18), Ui.Px(2)) };
    private readonly TextBox _txtCodMedico = new() { Dock = DockStyle.Fill, PlaceholderText = "Código médico", Margin = new Padding(0, Ui.Px(2), Ui.Px(18), Ui.Px(2)) };
    private readonly DateTimePicker _dtpReceta = new() { Format = DateTimePickerFormat.Short, Dock = DockStyle.Fill, Margin = new Padding(0, Ui.Px(2), 0, Ui.Px(2)) };

    private readonly DataGridView _dgvLineas = new() { Dock = DockStyle.Fill };
    private readonly DataGridView _dgvHistorial = new() { Dock = DockStyle.Fill };
    private readonly Panel _pnlHistorial = new() { Dock = DockStyle.Bottom, Height = Ui.Px(215), Padding = new Padding(0, Ui.Px(10), 0, 0), Visible = false };
    private readonly Button _btnHistorial;
    private readonly TextBox _txtComprobante = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        WordWrap = false,
        ScrollBars = ScrollBars.Both,
        BorderStyle = BorderStyle.FixedSingle,
        Font = new Font("Consolas", 8.5F),
        BackColor = Color.FromArgb(250, 252, 253)
    };
    private readonly Label _lblTotal = new() { Text = "TOTAL: ₡0,00", Font = new Font("Segoe UI", 11F, FontStyle.Bold), ForeColor = Ui.Primario, AutoSize = true, Anchor = AnchorStyles.Left };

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

        // Fila de producto + cantidad + botones de agregar/quitar alineados dinámicamente.
        var filaProd = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 4, Margin = new Padding(0, 0, 0, Ui.Px(6)) };
        filaProd.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        filaProd.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        filaProd.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        filaProd.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var lblCant = Ui.Etiqueta("Cant.:");
        lblCant.Margin = new Padding(Ui.Px(8), Ui.Px(5), 0, Ui.Px(2));
        var btnAgregar = Ui.Boton("+ Agregar", Ui.Oscuro, AgregarLinea);
        btnAgregar.Anchor = AnchorStyles.Left;
        var btnQuitar = Ui.Boton("Quitar", Ui.Gris, QuitarLinea);
        btnQuitar.Anchor = AnchorStyles.Left;
        btnQuitar.Margin = new Padding(0);

        filaProd.Controls.Add(Ui.Etiqueta("Producto:"), 0, 0);
        filaProd.Controls.Add(lblCant, 1, 0);
        filaProd.Controls.Add(_cboProducto, 0, 1);
        filaProd.Controls.Add(_nudCantidad, 1, 1);
        filaProd.Controls.Add(btnAgregar, 2, 1);
        filaProd.Controls.Add(btnQuitar, 3, 1);

        // Caja de receta médica con columnas proporcionales para evitar cortes de texto.
        var tblReceta = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 4 };
        tblReceta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22f));
        tblReceta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34f));
        tblReceta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22f));
        tblReceta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22f));
        tblReceta.Controls.Add(_txtRecetaNum, 0, 0);
        tblReceta.Controls.Add(_txtMedico, 1, 0);
        tblReceta.Controls.Add(_txtCodMedico, 2, 0);
        tblReceta.Controls.Add(_dtpReceta, 3, 0);

        var grpReceta = new GroupBox
        {
            Text = "Receta médica (obligatoria si hay productos Rx)",
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(Ui.Px(8), Ui.Px(4), Ui.Px(8), Ui.Px(8)),
            Margin = new Padding(0, Ui.Px(2), 0, 0)
        };
        grpReceta.Controls.Add(tblReceta);

        var pnlControles = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, Padding = new Padding(0, 0, 0, Ui.Px(8)) };
        pnlControles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        pnlControles.Controls.Add(Ui.Etiqueta("Cliente:"), 0, 0);
        pnlControles.Controls.Add(_cboCliente, 0, 1);
        pnlControles.Controls.Add(filaProd, 0, 2);
        pnlControles.Controls.Add(grpReceta, 0, 3);

        // Panel desplegable del historial (oculto hasta que se pulse "Ver historial").
        var lblHistorial = new Label
        {
            Text = "Historial de Ventas (clic para ver factura)",
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            ForeColor = Ui.Oscuro,
            AutoSize = true,
            Anchor = AnchorStyles.Left
        };
        var btnAnular = Ui.Boton("Anular venta seleccionada", Ui.Peligro, Anular);
        btnAnular.Margin = new Padding(Ui.Px(8), 0, 0, 0);
        btnAnular.Anchor = AnchorStyles.Right;

        var barraHistorial = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, Padding = new Padding(0, 0, 0, Ui.Px(6)) };
        barraHistorial.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        barraHistorial.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        barraHistorial.Controls.Add(lblHistorial, 0, 0);
        barraHistorial.Controls.Add(btnAnular, 1, 0);

        _pnlHistorial.Controls.Add(_dgvHistorial);
        _pnlHistorial.Controls.Add(barraHistorial);

        _btnHistorial = Ui.Boton("Ver historial", Color.FromArgb(41, 98, 125), AlternarHistorial);
        _btnHistorial.Margin = new Padding(0);

        var botonesPie = Ui.FilaBotones(
            Ui.Boton("Emitir Factura", Ui.Primario, () => Emitir(esFactura: true)),
            Ui.Boton("Proforma", Ui.Oscuro, () => Emitir(esFactura: false)),
            Ui.Boton("Limpiar", Ui.Gris, ReiniciarVenta),
            _btnHistorial);
        botonesPie.Margin = new Padding(Ui.Px(8), 0, 0, 0);
        botonesPie.Anchor = AnchorStyles.Right;

        var pnlPie = new TableLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, Padding = new Padding(0, Ui.Px(10), 0, 0) };
        pnlPie.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        pnlPie.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        pnlPie.Controls.Add(_lblTotal, 0, 0);
        pnlPie.Controls.Add(botonesPie, 1, 0);

        var pnlIzq = new Panel { BackColor = Color.White, Dock = DockStyle.Fill, Padding = new Padding(Ui.Px(12)) };
        pnlIzq.Controls.Add(_dgvLineas);
        pnlIzq.Controls.Add(_pnlHistorial);
        pnlIzq.Controls.Add(pnlControles);
        pnlIzq.Controls.Add(pnlPie);

        // Mide el ancho exacto del recibo en Consolas para que las 53+ columnas nunca se partan ni se desplacen.
        var anchoRecibo = TextRenderer.MeasureText(new string('=', 58), _txtComprobante.Font, Size.Empty, TextFormatFlags.NoPadding).Width;
        var anchoDer = anchoRecibo + SystemInformation.VerticalScrollBarWidth + Ui.Px(46);

        var lblComprobante = new Label
        {
            Text = "Comprobante / Factura",
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            ForeColor = Ui.Oscuro,
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(0, 0, 0, Ui.Px(6))
        };

        var pnlDer = new Panel { BackColor = Color.White, Dock = DockStyle.Right, Width = anchoDer, Padding = new Padding(Ui.Px(12)) };
        pnlDer.Controls.Add(_txtComprobante);
        pnlDer.Controls.Add(lblComprobante);

        Controls.Add(pnlIzq);
        Controls.Add(new Panel { Dock = DockStyle.Right, Width = Ui.Px(12) });
        Controls.Add(pnlDer);

        CargarCombos();
    }

    private void CargarCombos()
    {
        _cboCliente.DataSource = _clientes.Listar().ToList();
        _cboProducto.DataSource = _productos.Listar().ToList();
    }

    /// <summary>Muestra u oculta el panel de historial de ventas en la parte inferior de la pantalla.</summary>
    private void AlternarHistorial()
    {
        _pnlHistorial.Visible = !_pnlHistorial.Visible;
        _btnHistorial.Text = _pnlHistorial.Visible ? "Ocultar historial" : "Ver historial";
        if (_pnlHistorial.Visible)
            CargarHistorial();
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
            if (_pnlHistorial.Visible) CargarHistorial();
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

    /// <summary>Anula la venta elegida en el historial y devuelve el stock al producto existente.</summary>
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
