using FarmaciaUTC.Datos;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Negocio.Consultas;
using FarmaciaUTC.Negocio.Facturacion;
using FarmaciaUTC.Negocio.Mapeadores;
using FarmaciaUTC.Negocio.Reportes;
using FarmaciaUTC.Negocio.Servicios;

namespace FarmaciaUTC.Tests;

/// <summary>
/// Pruebas de integración de flujo completo (Factory, servicios, LINQ, DTOs y exportación PDF/Excel).
/// </summary>
[TestClass]
public class FlujoCompletoTests
{
    [TestMethod]
    public void FlujoComercialCompleto_CrearVenderConsultarExportarYAnular_FuncionaCorrectamente()
    {
        var repos = RepositorioFactory.CrearEnMemoria();
        var productos = new ServicioProductos(repos.Productos);
        var clientes = new ServicioClientes(repos.Clientes);
        var ventas = new ServicioVentas(repos.Ventas, repos.Productos, repos.Clientes);
        var consultas = new ServicioConsultas(repos.Productos, repos.Clientes, repos.Ventas);

        var cliente = clientes.Agregar(Escenario.NuevoCliente("1-2345-6789"));
        var antibiotico = productos.Agregar(Escenario.NuevoMedicamento("M900", 5000m, 10, CondicionVenta.BajoReceta));
        var articulo = productos.Agregar(Escenario.NuevoArticulo("A900", 2000m, 5));

        var venta = new Venta(cliente) { Receta = Escenario.NuevaReceta() };
        venta.AgregarProducto(antibiotico, 2);
        venta.AgregarProducto(articulo, 1);

        var factura = ventas.Emitir(new Factura(venta));

        Assert.AreEqual("F-000001", factura.Numero);
        Assert.AreEqual(8, productos.ObtenerPorCodigo("M900")!.Stock);
        Assert.AreEqual(4, productos.ObtenerPorCodigo("A900")!.Stock);
        Assert.AreEqual(1, consultas.VentasConReceta().Count);

        var ventaDto = VentaMapper.MapearADto(venta);
        Assert.AreEqual(2, ventaDto.Detalles.Count);

        var rutaPdf = Path.Combine(Path.GetTempPath(), $"reporte_{Guid.NewGuid():N}.pdf");
        var rutaXlsx = Path.Combine(Path.GetTempPath(), $"reporte_{Guid.NewGuid():N}.xlsx");
        try
        {
            ExportadorReportes.ExportarPdf(rutaPdf, "Ventas", ["Comprobante", "Total"], [[factura.Numero, venta.Total.ToString("F2")]]);
            ExportadorReportes.ExportarExcel(rutaXlsx, "Ventas", ["Comprobante", "Total"], [[factura.Numero, venta.Total.ToString("F2")]]);

            Assert.IsTrue(File.Exists(rutaPdf) && new FileInfo(rutaPdf).Length > 100);
            Assert.IsTrue(File.Exists(rutaXlsx) && new FileInfo(rutaXlsx).Length > 100);
        }
        finally
        {
            if (File.Exists(rutaPdf)) File.Delete(rutaPdf);
            if (File.Exists(rutaXlsx)) File.Delete(rutaXlsx);
        }

        ventas.Anular(venta.Id);
        Assert.AreEqual(10, productos.ObtenerPorCodigo("M900")!.Stock);
        Assert.AreEqual(0, ventas.Listar().Count);
    }
}
