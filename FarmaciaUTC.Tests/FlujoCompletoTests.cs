using FarmaciaUTC.Datos;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Negocio.Facturacion;
using FarmaciaUTC.Negocio.Mapeadores;
using FarmaciaUTC.Negocio.Reportes;

namespace FarmaciaUTC.Tests;

/// <summary>
/// Pruebas de flujo completo: clientes, productos, ventas con receta, LINQ, DTOs, Factory y PDF/Excel.
/// </summary>
[TestClass]
public class FlujoCompletoTests
{
    [TestMethod]
    public void FlujoComercialCompleto_CrearVenderConsultarExportarYAnular_FuncionaCorrectamente()
    {
        var escenario = new Escenario();
        var cliente = escenario.Clientes.Agregar(Escenario.NuevoCliente("1-2345-6789"));
        var antibiotico = escenario.Productos.Agregar(Escenario.NuevoMedicamento("M900", 5000m, 10, CondicionVenta.BajoReceta));
        var articulo = escenario.Productos.Agregar(Escenario.NuevoArticulo("A900", 2000m, 5));

        var venta = new Venta(cliente) { Receta = Escenario.NuevaReceta() };
        venta.AgregarProducto(antibiotico, 2);
        venta.AgregarProducto(articulo, 1);

        var factura = escenario.Ventas.Emitir(new Factura(venta));

        Assert.AreEqual("F-000001", factura.Numero);
        Assert.AreEqual(8, escenario.Productos.ObtenerPorCodigo("M900")!.Stock);
        Assert.AreEqual(4, escenario.Productos.ObtenerPorCodigo("A900")!.Stock);
        Assert.AreEqual(1, escenario.Consultas.VentasConReceta().Count);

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

        escenario.Ventas.Anular(venta.Id);
        Assert.AreEqual(10, escenario.Productos.ObtenerPorCodigo("M900")!.Stock);
        Assert.AreEqual(0, escenario.Ventas.Listar().Count);
    }

    [TestMethod]
    public void RepositorioFactory_SinContrasenaReal_LanzaDatosExceptionClara()
    {
        var ruta = Path.GetTempFileName();
        try
        {
            File.WriteAllText(ruta, """{ "CadenaConexion": "Server=localhost;Database=farmacia_utc;Uid=root;Pwd=TU_CONTRASENA;" }""");
            Assert.ThrowsException<DatosException>(() => RepositorioFactory.CrearMySql(ruta));
        }
        finally
        {
            File.Delete(ruta);
        }
    }
}
