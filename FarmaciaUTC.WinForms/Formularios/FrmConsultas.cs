using System.ComponentModel;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Entidades.Utilidades;
using FarmaciaUTC.Negocio.Consultas;

namespace FarmaciaUTC.WinForms.Formularios;

/// <summary>
/// Ejecuta y muestra en tabla las consultas LINQ de <see cref="ServicioConsultas"/>.
/// </summary>
[DesignerCategory("Code")]
internal sealed class FrmConsultas : Form
{
    private readonly ServicioConsultas _consultas;
    private readonly ComboBox _cboConsulta = new() { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(12, 16), Size = new Size(310, 23) };
    private readonly TextBox _txtValor = new() { Location = new Point(332, 16), Size = new Size(180, 23), PlaceholderText = "Parámetro (opcional)" };
    private readonly DataGridView _tabla = new() { Dock = DockStyle.Fill };

    public FrmConsultas(ServicioConsultas consultas)
    {
        _consultas = consultas;
        Ui.ConfigurarTabla(_tabla);

        var e = _consultas.ObtenerEstadisticas();
        var lblResumen = new Label
        {
            Text = $"Ventas: {e.CantidadVentas} ({Formato.Moneda(e.TotalVendido)})  |  Inventario: {Formato.Moneda(_consultas.ValorTotalInventario())}",
            AutoSize = true,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Ui.Oscuro,
            Location = new Point(645, 19)
        };

        var pnlSuperior = new Panel { BackColor = Color.White, Dock = DockStyle.Top, Height = 56 };
        pnlSuperior.Controls.AddRange([_cboConsulta, _txtValor, Ui.Boton("Consultar", 522, 14, 110, Ui.Primario, Ejecutar, alto: 28), lblResumen]);

        Controls.Add(_tabla);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 10 });
        Controls.Add(pnlSuperior);

        _cboConsulta.Items.AddRange(
        [
            "Medicamentos vencidos",
            "Medicamentos por vencer (días)",
            "Buscar por principio activo",
            "Medicamentos que requieren receta",
            "Productos con stock bajo (umbral)",
            "Buscar productos por texto",
            "Productos más vendidos (Top N)",
            "Resumen de compras por cliente",
            "Clientes sin compras",
            "Ventas con receta",
            "Ventas por mes",
            "IVA cobrado por tasa"
        ]);
        _cboConsulta.SelectedIndexChanged += (_, _) =>
        {
            _txtValor.Text = _cboConsulta.SelectedIndex switch { 1 => "30", 2 => "Acetaminofén", 4 => "5", 5 => "mg", 6 => "5", _ => "" };
            Ejecutar();
        };
        _cboConsulta.SelectedIndex = 0;
    }

    private void Ejecutar()
    {
        int.TryParse(_txtValor.Text, out var n);
        if (n <= 0) n = 5;

        _tabla.DataSource = null;
        _tabla.DataSource = _cboConsulta.SelectedIndex switch
        {
            0 => Productos(_consultas.MedicamentosVencidos()),
            1 => Productos(_consultas.MedicamentosPorVencer(n)),
            2 => Productos(_consultas.BuscarPorPrincipioActivo(_txtValor.Text)),
            3 => Productos(_consultas.MedicamentosConReceta()),
            4 => Productos(_consultas.ProductosConStockBajo(n)),
            5 => Productos(_consultas.BuscarProductos(_txtValor.Text)),
            6 => _consultas.ProductosMasVendidos(n).Select(p => new { p.Codigo, p.Nombre, Unidades = p.UnidadesVendidas, Ingresos = Formato.Moneda(p.Ingresos) }).ToList(),
            7 => _consultas.ResumenPorCliente().Select(r => new { r.ClienteId, r.Nombre, Compras = r.CantidadCompras, Total = Formato.Moneda(r.TotalComprado) }).ToList(),
            8 => _consultas.ClientesSinCompras().Select(c => new { c.Id, c.Cedula, c.Nombre, c.Telefono, c.Correo }).ToList(),
            9 => _consultas.VentasConReceta().Select(v => new { v.NumeroComprobante, Fecha = v.Fecha.ToString("dd/MM/yyyy"), Cliente = v.NombreCliente, Receta = v.Receta?.Numero, Total = Formato.Moneda(v.Total) }).ToList(),
            10 => _consultas.VentasPorMes().Select(m => new { Mes = $"{m.NombreMes} {m.Anio}", Ventas = m.CantidadVentas, Total = Formato.Moneda(m.Total) }).ToList(),
            _ => _consultas.ImpuestoPorTasa().Select(i => new { Tasa = $"{i.Key:P0}", Monto = Formato.Moneda(i.Value) }).ToList()
        };
    }

    private static object Productos(IEnumerable<Producto> lista) =>
        lista.Select(p => new
        {
            p.Codigo,
            p.Tipo,
            p.Nombre,
            Precio = Formato.Moneda(p.Precio),
            p.Stock,
            Extra = p is Medicamento m ? $"{m.PrincipioActivo} (Vence {m.FechaVencimiento:dd/MM/yyyy})" : ((ArticuloCuidadoPersonal)p).Marca
        }).ToList();
}
