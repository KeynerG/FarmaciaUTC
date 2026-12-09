using System.ComponentModel;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Entidades.Utilidades;
using FarmaciaUTC.Negocio.Consultas;
using FarmaciaUTC.Negocio.Mapeadores;
using FarmaciaUTC.Negocio.Reportes;
using FarmaciaUTC.Negocio.Servicios;

namespace FarmaciaUTC.WinForms.Formularios;

/// <summary>
/// Módulo completo de Consultas LINQ (las 14 consultas originales), Reportes generales (DTOs),
/// exportación a PDF/Excel y dashboard gráfico simple.
/// </summary>
[DesignerCategory("Code")]
internal sealed class FrmConsultas : Form
{
    private readonly ServicioConsultas _consultas;
    private readonly ServicioProductos _productos;
    private readonly ServicioClientes _clientes;
    private readonly ServicioVentas _ventas;

    private readonly ComboBox _cboConsulta = new() { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(12, 16), Size = new Size(280, 23) };
    private readonly TextBox _txt1 = new() { Location = new Point(300, 16), Size = new Size(115, 23) };
    private readonly TextBox _txt2 = new() { Location = new Point(422, 16), Size = new Size(115, 23), Visible = false };
    private readonly DateTimePicker _dtpDesde = new() { Format = DateTimePickerFormat.Short, Location = new Point(300, 16), Size = new Size(115, 23), Visible = false };
    private readonly DateTimePicker _dtpHasta = new() { Format = DateTimePickerFormat.Short, Location = new Point(422, 16), Size = new Size(115, 23), Visible = false };
    private readonly Label _lblInfo = new() { AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = Ui.Oscuro, Dock = DockStyle.Top, Height = 24 };
    private readonly DataGridView _tabla = new() { Dock = DockStyle.Fill };
    private readonly Panel _pnlGrafico = new() { BackColor = Color.White, Dock = DockStyle.Bottom, Height = 135 };

    public FrmConsultas(ServicioConsultas consultas, ServicioProductos productos, ServicioClientes clientes, ServicioVentas ventas)
    {
        _consultas = consultas;
        _productos = productos;
        _clientes = clientes;
        _ventas = ventas;

        Ui.ConfigurarTabla(_tabla);
        _dtpDesde.Value = DateTime.Today.AddDays(-60);
        _dtpHasta.Value = DateTime.Today;
        _pnlGrafico.Paint += DibujarDashboard;

        var pnlSuperior = new Panel { BackColor = Color.White, Dock = DockStyle.Top, Height = 56 };
        pnlSuperior.Controls.AddRange(
        [
            _cboConsulta, _txt1, _txt2, _dtpDesde, _dtpHasta,
            Ui.Boton("Consultar", 548, 14, 95, Ui.Primario, Ejecutar, alto: 28),
            Ui.Boton("Exportar PDF", 655, 14, 115, Ui.Oscuro, () => Exportar(esPdf: true), alto: 28),
            Ui.Boton("Exportar Excel", 778, 14, 120, Ui.Primario, () => Exportar(esPdf: false), alto: 28)
        ]);

        var pnlCentro = new Panel { BackColor = Color.White, Dock = DockStyle.Fill, Padding = new Padding(10) };
        pnlCentro.Controls.Add(_tabla);
        pnlCentro.Controls.Add(_lblInfo);

        Controls.Add(pnlCentro);
        Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 10 });
        Controls.Add(_pnlGrafico);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 10 });
        Controls.Add(pnlSuperior);

        _cboConsulta.Items.AddRange(
        [
            "1. Medicamentos vencidos",
            "2. Medicamentos por vencer (días)",
            "3. Buscar por principio activo",
            "4. Medicamentos que requieren receta",
            "5. Productos con stock bajo",
            "6. Buscar productos por texto",
            "7. Productos por rango de precio",
            "8. Productos más vendidos",
            "9. Resumen de compras por cliente",
            "10. Clientes sin compras",
            "11. Ventas con receta",
            "12. Ventas por mes",
            "13. Ventas entre fechas",
            "14. Estadísticas generales",
            "15. Reporte general de Productos",
            "16. Reporte general de Clientes",
            "17. Reporte general de Ventas"
        ]);
        _cboConsulta.SelectedIndexChanged += (_, _) => ConfigurarParametros();
        _cboConsulta.SelectedIndex = 0;
    }

    /// <summary>Muestra solo las cajas de filtro (texto, rango o fechas) que necesita la consulta elegida.</summary>
    private void ConfigurarParametros()
    {
        var idx = _cboConsulta.SelectedIndex;
        _txt1.Visible = idx is 1 or 2 or 4 or 5 or 6 or 7;
        _txt2.Visible = idx == 6;
        _dtpDesde.Visible = _dtpHasta.Visible = idx == 12;

        (_txt1.PlaceholderText, _txt1.Text) = idx switch
        {
            1 => ("Días", "30"),
            2 => ("Principio activo", "Acetaminofén"),
            4 => ("Stock máx.", "5"),
            5 => ("Texto", "mg"),
            6 => ("Precio mín.", "1000"),
            7 => ("Top N", "5"),
            _ => ("", "")
        };
        if (idx == 6) { _txt2.PlaceholderText = "Precio máx."; _txt2.Text = "5000"; }

        Ejecutar();
    }

    /// <summary>Ejecuta la consulta LINQ o reporte seleccionado y actualiza la tabla y el gráfico.</summary>
    private void Ejecutar()
    {
        try
        {
            int.TryParse(_txt1.Text, out var n);
            if (n <= 0) n = 5;
            decimal.TryParse(_txt1.Text, out var min);
            decimal.TryParse(_txt2.Text, out var max);
            if (max < min) (min, max) = (max, min);

            var desde = _dtpDesde.Value.Date;
            var hasta = _dtpHasta.Value.Date;
            if (hasta < desde) (desde, hasta) = (hasta, desde);

            var idx = _cboConsulta.SelectedIndex;
            object datos = idx switch
            {
                0 => TablaProductos(_consultas.MedicamentosVencidos()),
                1 => TablaProductos(_consultas.MedicamentosPorVencer(n)),
                2 => TablaProductos(_consultas.BuscarPorPrincipioActivo(_txt1.Text)),
                3 => TablaProductos(_consultas.MedicamentosConReceta()),
                4 => TablaProductos(_consultas.ProductosConStockBajo(int.TryParse(_txt1.Text, out var u) ? u : 5)),
                5 => TablaProductos(_consultas.BuscarProductos(_txt1.Text)),
                6 => TablaProductos(_consultas.ProductosPorRangoDePrecio(min, max)),
                7 => _consultas.ProductosMasVendidos(n).Select((p, i) => new { Pos = i + 1, p.Codigo, p.Nombre, Unidades = p.UnidadesVendidas, Ingresos = Formato.Moneda(p.Ingresos) }).ToList(),
                8 => _consultas.ResumenPorCliente().Select(r => new { ID = r.ClienteId, Cliente = r.Nombre, Compras = r.CantidadCompras, Total = Formato.Moneda(r.TotalComprado) }).ToList(),
                9 => _consultas.ClientesSinCompras().Select(c => new { c.Id, Cédula = c.Cedula, c.Nombre, Teléfono = c.Telefono, c.Correo }).ToList(),
                10 => TablaVentas(_consultas.VentasConReceta()),
                11 => _consultas.VentasPorMes().Select(m => new { Mes = $"{m.NombreMes} {m.Anio}", Ventas = m.CantidadVentas, Total = Formato.Moneda(m.Total) }).ToList(),
                12 => TablaVentas(_consultas.VentasEntreFechas(desde, hasta)),
                13 => ConstruirEstadisticas(),
                14 => _productos.Listar().Select(ProductoMapper.MapearADto).Select(d => new { d.Codigo, d.Tipo, d.Nombre, Precio = Formato.Moneda(d.Precio), IVA = $"{d.TasaImpuesto:P0}", d.Stock }).ToList(),
                15 => _clientes.Listar().Select(ClienteMapper.MapearADto).Select(d => new { d.Id, Cédula = d.Cedula, d.Nombre, Teléfono = d.Telefono, d.Correo, Registro = d.FechaRegistro.ToString("dd/MM/yyyy") }).ToList(),
                _ => _ventas.Listar().Select(VentaMapper.MapearADto).Select(d => new { d.Id, Comprobante = d.NumeroComprobante, Fecha = d.Fecha.ToString("dd/MM/yyyy HH:mm"), Cliente = d.NombreCliente, Receta = d.NumeroReceta ?? "-", Subtotal = Formato.Moneda(d.Subtotal), IVA = Formato.Moneda(d.Impuesto), Total = Formato.Moneda(d.Total) }).ToList()
            };

            _tabla.DataSource = null;
            _tabla.DataSource = datos;
            _lblInfo.Text = $"{_cboConsulta.Text}  —  {_tabla.Rows.Count} fila(s)";
            _pnlGrafico.Invalidate();
        }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private object ConstruirEstadisticas()
    {
        var e = _consultas.ObtenerEstadisticas();
        var filas = new List<(string Indicador, string Valor)>
        {
            ("Cantidad de ventas", e.CantidadVentas.ToString()),
            ("Total vendido", Formato.Moneda(e.TotalVendido)),
            ("Promedio por venta", Formato.Moneda(e.PromedioVenta)),
            ("Venta más alta", Formato.Moneda(e.VentaMayor)),
            ("Venta más baja", Formato.Moneda(e.VentaMenor))
        };
        foreach (var (tasa, monto) in _consultas.ImpuestoPorTasa())
            filas.Add(($"IVA cobrado al {tasa:P0}", Formato.Moneda(monto)));
        filas.Add(("Valor del inventario", Formato.Moneda(_consultas.ValorTotalInventario())));
        foreach (var (tipo, cant) in _consultas.CantidadPorTipo())
            filas.Add(($"Productos ({tipo})", cant.ToString()));
        filas.Add(("Medicamentos vencidos", _consultas.MedicamentosVencidos().Count.ToString()));
        filas.Add(("Productos con stock ≤ 5", _consultas.ProductosConStockBajo().Count.ToString()));

        return filas.Select(f => new { f.Indicador, f.Valor }).ToList();
    }

    /// <summary>Exporta las columnas y filas actuales de la tabla a un archivo PDF o Excel (.xlsx).</summary>
    private void Exportar(bool esPdf)
    {
        if (_tabla.Columns.Count == 0) return;

        using var dlg = new SaveFileDialog
        {
            Title = esPdf ? "Exportar reporte a PDF" : "Exportar reporte a Excel",
            Filter = esPdf ? "Documento PDF (*.pdf)|*.pdf" : "Libro de Excel (*.xlsx)|*.xlsx",
            FileName = $"Reporte_{DateTime.Now:yyyyMMdd_HHmm}" + (esPdf ? ".pdf" : ".xlsx")
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            var encabezados = _tabla.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).Select(c => c.HeaderText).ToList();
            var indices = _tabla.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).Select(c => c.Index).ToList();
            var filas = _tabla.Rows.Cast<DataGridViewRow>()
                .Select(r => indices.Select(i => r.Cells[i].Value?.ToString() ?? "").ToArray())
                .ToList();

            if (esPdf) ExportadorReportes.ExportarPdf(dlg.FileName, _cboConsulta.Text, encabezados, filas);
            else ExportadorReportes.ExportarExcel(dlg.FileName, _cboConsulta.Text, encabezados, filas);

            Ui.Info($"Reporte exportado correctamente en:\n{dlg.FileName}");
        }
        catch (Exception ex) { Ui.Error(ex); }
    }

    /// <summary>Dibuja un gráfico simple de barras horizontales con los productos más vendidos.</summary>
    private void DibujarDashboard(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        var est = _consultas.ObtenerEstadisticas();
        using var fTitulo = new Font("Segoe UI", 9F, FontStyle.Bold);
        using var fTexto = new Font("Segoe UI", 8.5F);
        using var pincelBarra = new SolidBrush(Ui.Primario);
        using var pincelTexto = new SolidBrush(Ui.Oscuro);

        g.DrawString($"Dashboard — Ventas: {est.CantidadVentas} ({Formato.Moneda(est.TotalVendido)})  |  Inventario: {Formato.Moneda(_consultas.ValorTotalInventario())}  |  Vencidos: {_consultas.MedicamentosVencidos().Count}",
            fTitulo, pincelTexto, 12, 8);

        var top = _consultas.ProductosMasVendidos(4);
        if (top.Count == 0) return;

        var maxUnid = Math.Max(1, top.Max(t => t.UnidadesVendidas));
        for (var i = 0; i < top.Count; i++)
        {
            var y = 34 + i * 23;
            var anchoBarra = (int)(280.0 * top[i].UnidadesVendidas / maxUnid);
            g.DrawString(Formato.Recortar(top[i].Nombre, 24), fTexto, Brushes.Black, 12, y);
            g.FillRectangle(pincelBarra, 195, y + 2, Math.Max(6, anchoBarra), 15);
            g.DrawString($"{top[i].UnidadesVendidas} unid. ({Formato.Moneda(top[i].Ingresos)})", fTexto, pincelTexto, 485, y);
        }
    }

    private static object TablaProductos(IEnumerable<Producto> lista) =>
        lista.Select(p => new
        {
            Código = p.Codigo,
            p.Tipo,
            p.Nombre,
            Precio = Formato.Moneda(p.Precio),
            p.Stock,
            Detalle = p is Medicamento m
                ? $"{m.PrincipioActivo} | Vence {m.FechaVencimiento:dd/MM/yyyy}" + (m.EstaVencido() ? " (!)" : "")
                : $"{((ArticuloCuidadoPersonal)p).Marca} ({((ArticuloCuidadoPersonal)p).Categoria})"
        }).ToList();

    private static object TablaVentas(IEnumerable<Venta> lista) =>
        lista.Select(v => new
        {
            Número = v.NumeroComprobante,
            Fecha = v.Fecha.ToString("dd/MM/yyyy"),
            Cliente = v.NombreCliente,
            Artículos = v.CantidadArticulos,
            Receta = v.Receta?.Numero ?? "-",
            Total = Formato.Moneda(v.Total)
        }).ToList();
}
