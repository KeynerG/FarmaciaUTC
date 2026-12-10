using FarmaciaUTC.Entidades;
using FarmaciaUTC.Entidades.Excepciones;
using FarmaciaUTC.Negocio.Facturacion;
using FarmaciaUTC.Negocio.Reportes;

namespace FarmaciaUTC.Tests;

/// <summary>
/// Pruebas unitarias de caja negra sobre las operaciones principales del sistema:
/// productos, clientes, ventas/facturación, consultas LINQ y exportación PDF/Excel.
/// </summary>
[TestClass]
public class SistemaTests
{
    // --- PRODUCTOS ---

    [TestMethod]
    public void Productos_AgregarYConsultarPorCodigo_FuncionaCorrectamente()
    {
        var sistema = new Escenario();

        sistema.Productos.Agregar(Escenario.NuevoMedicamento("M001", precio: 1500m, stock: 20));
        sistema.Productos.Agregar(Escenario.NuevoArticulo("A001", precio: 2500m, stock: 15));

        Assert.AreEqual(2, sistema.Productos.Listar().Count);
        Assert.IsNotNull(sistema.Productos.ObtenerPorCodigo("m001")); // sin distinguir mayúsculas
        Assert.IsNotNull(sistema.Productos.ObtenerPorCodigo("A001"));
    }

    [TestMethod]
    public void Productos_CodigoRepetido_LanzaError()
    {
        var sistema = new Escenario();
        sistema.Productos.Agregar(Escenario.NuevoMedicamento("M001"));

        Assert.ThrowsException<InvalidOperationException>(
            () => sistema.Productos.Agregar(Escenario.NuevoArticulo("m001")));
    }

    [TestMethod]
    public void Productos_DatosInvalidos_LanzaValidacionException()
    {
        var sistema = new Escenario();
        var invalido = Escenario.NuevoMedicamento("M002", precio: 0m);

        Assert.ThrowsException<ValidacionException>(() => sistema.Productos.Agregar(invalido));
    }

    // --- CLIENTES ---

    [TestMethod]
    public void Clientes_AgregarYConsultar_FuncionaCorrectamente()
    {
        var sistema = new Escenario();

        var creado = sistema.Clientes.Agregar(Escenario.NuevoCliente("1-1234-0567", "Ana Rodríguez"));
        var consultado = sistema.Clientes.ObtenerPorId(creado.Id);

        Assert.IsNotNull(consultado);
        Assert.AreEqual("Ana Rodríguez", consultado.Nombre);
    }

    [TestMethod]
    public void Clientes_CedulaRepetidaOFormatoInvalido_LanzaError()
    {
        var sistema = new Escenario();
        sistema.Clientes.Agregar(Escenario.NuevoCliente("1-1234-0567"));

        Assert.ThrowsException<InvalidOperationException>(
            () => sistema.Clientes.Agregar(Escenario.NuevoCliente("1-1234-0567")));

        var correoMalo = Escenario.NuevoCliente("2-0456-0789");
        correoMalo.Correo = "correo-invalido";
        Assert.ThrowsException<ValidacionException>(() => sistema.Clientes.Agregar(correoMalo));
    }

    // --- VENTAS Y FACTURACIÓN ---

    [TestMethod]
    public void Ventas_EmitirFactura_CalculaIvaDiferenciadoDescuentaStockYNumera()
    {
        var sistema = new Escenario();
        var cliente = sistema.Clientes.Agregar(Escenario.NuevoCliente());
        var med = sistema.Productos.Agregar(Escenario.NuevoMedicamento("M01", precio: 1000m, stock: 10)); // IVA 2 %
        var art = sistema.Productos.Agregar(Escenario.NuevoArticulo("A01", precio: 1000m, stock: 10));    // IVA 13 %

        var venta = new Venta(cliente);
        venta.AgregarProducto(med, 2); // 2000 + 40
        venta.AgregarProducto(art, 1); // 1000 + 130

        var factura = sistema.Ventas.Emitir(new Factura(venta));

        Assert.AreEqual("F-000001", factura.Numero);
        Assert.AreEqual(3000m, venta.Subtotal);
        Assert.AreEqual(170m, venta.Impuesto);
        Assert.AreEqual(3170m, venta.Total);
        Assert.AreEqual(8, med.Stock);
        Assert.AreEqual(9, art.Stock);
        Assert.AreEqual(1, sistema.Ventas.Listar().Count);
        StringAssert.Contains(factura.Imprimir(), "FACTURA N.° F-000001");
    }

    [TestMethod]
    public void Ventas_EmitirProforma_NoDescuentaStockNiGuardaVenta()
    {
        var sistema = new Escenario();
        var cliente = sistema.Clientes.Agregar(Escenario.NuevoCliente());
        var med = sistema.Productos.Agregar(Escenario.NuevoMedicamento("M01", precio: 1000m, stock: 10));

        var venta = new Venta(cliente);
        venta.AgregarProducto(med, 3);

        var proforma = sistema.Ventas.Emitir(new Proforma(venta));

        Assert.AreEqual("P-000001", proforma.Numero);
        Assert.AreEqual(10, med.Stock);
        Assert.AreEqual(0, sistema.Ventas.Listar().Count);
    }

    [TestMethod]
    public void Ventas_SinStockSuficiente_RechazaYNoModificaInventario()
    {
        var sistema = new Escenario();
        var cliente = sistema.Clientes.Agregar(Escenario.NuevoCliente());
        var med = sistema.Productos.Agregar(Escenario.NuevoMedicamento("M01", stock: 5));

        var venta = new Venta(cliente);
        venta.AgregarProducto(med, 10);

        Assert.ThrowsException<StockInsuficienteException>(() => sistema.Ventas.Emitir(new Factura(venta)));
        Assert.AreEqual(5, med.Stock);
        Assert.AreEqual(0, sistema.Ventas.Listar().Count);
    }

    [TestMethod]
    public void Ventas_MedicamentoVencido_BloqueaLaVenta()
    {
        var sistema = new Escenario();
        var cliente = sistema.Clientes.Agregar(Escenario.NuevoCliente());
        var vencido = sistema.Productos.Agregar(Escenario.NuevoMedicamento("M09", diasParaVencer: -5));

        var venta = new Venta(cliente);

        Assert.ThrowsException<MedicamentoVencidoException>(() => venta.AgregarProducto(vencido, 1));
    }

    [TestMethod]
    public void Ventas_MedicamentoBajoReceta_ExigeRecetaVigente()
    {
        var sistema = new Escenario();
        var cliente = sistema.Clientes.Agregar(Escenario.NuevoCliente());
        var antibiotico = sistema.Productos.Agregar(
            Escenario.NuevoMedicamento("M03", stock: 10, condicion: CondicionVenta.BajoReceta));

        // Sin receta debe bloquear la factura.
        var sinReceta = new Venta(cliente);
        sinReceta.AgregarProducto(antibiotico, 1);
        Assert.ThrowsException<RecetaRequeridaException>(() => sistema.Ventas.Emitir(new Factura(sinReceta)));
        Assert.AreEqual(10, antibiotico.Stock);

        // Con receta vigente debe permitir facturar y descontar stock.
        sinReceta.Receta = Escenario.NuevaReceta();
        sistema.Ventas.Emitir(new Factura(sinReceta));
        Assert.AreEqual(9, antibiotico.Stock);
    }

    [TestMethod]
    public void Ventas_VenderTodoElStockDejaCeroYAlAnularDevuelveAlMismoProducto()
    {
        var sistema = new Escenario();
        var cliente = sistema.Clientes.Agregar(Escenario.NuevoCliente());
        var med = sistema.Productos.Agregar(Escenario.NuevoMedicamento("M01", stock: 4));

        var venta = new Venta(cliente);
        venta.AgregarProducto(med, 4);
        sistema.Ventas.Emitir(new Factura(venta));

        // El producto sigue existiendo con stock 0 (no se elimina).
        var agotado = sistema.Productos.ObtenerPorCodigo("M01");
        Assert.IsNotNull(agotado);
        Assert.AreEqual(0, agotado.Stock);

        // Al anular la factura, el stock vuelve a sumarse al mismo producto.
        sistema.Ventas.Anular(venta.Id);

        Assert.AreEqual(4, sistema.Productos.ObtenerPorCodigo("M01")!.Stock);
        Assert.AreEqual(0, sistema.Ventas.Listar().Count);
    }

    [TestMethod]
    public void Ventas_AnularSinProductoExistente_NoPermiteAnular()
    {
        var sistema = new Escenario();
        var cliente = sistema.Clientes.Agregar(Escenario.NuevoCliente());
        var med = sistema.Productos.Agregar(Escenario.NuevoMedicamento("M01", stock: 5));

        var venta = new Venta(cliente);
        venta.AgregarProducto(med, 2);
        sistema.Ventas.Emitir(new Factura(venta));

        // Simula que el producto ya no existe en el catálogo.
        sistema.Productos.Eliminar(med.Id);

        Assert.ThrowsException<InvalidOperationException>(() => sistema.Ventas.Anular(venta.Id));
        Assert.AreEqual(1, sistema.Ventas.Listar().Count);
    }

    // --- CONSULTAS LINQ Y REPORTES ---

    [TestMethod]
    public void Consultas_DetectanVencidosStockBajoMasVendidoYSinCompras()
    {
        var sistema = new Escenario();
        var medNormal = sistema.Productos.Agregar(Escenario.NuevoMedicamento("M01", precio: 2000m, stock: 20));
        sistema.Productos.Agregar(Escenario.NuevoMedicamento("M02", stock: 10, diasParaVencer: -3));
        sistema.Productos.Agregar(Escenario.NuevoArticulo("A01", stock: 3));

        var comprador = sistema.Clientes.Agregar(Escenario.NuevoCliente("1-1111-1111", "Carlos"));
        sistema.Clientes.Agregar(Escenario.NuevoCliente("2-2222-2222", "Laura"));

        var venta = new Venta(comprador);
        venta.AgregarProducto(medNormal, 4);
        sistema.Ventas.Emitir(new Factura(venta));

        Assert.AreEqual("M02", sistema.Consultas.MedicamentosVencidos().Single().Codigo);
        Assert.AreEqual("A01", sistema.Consultas.ProductosConStockBajo(5).Single().Codigo);
        Assert.AreEqual("M01", sistema.Consultas.ProductosMasVendidos(1).Single().Codigo);
        Assert.AreEqual("Laura", sistema.Consultas.ClientesSinCompras().Single().Nombre);
    }

    [TestMethod]
    public void Reportes_ExportarPdfYExcel_GeneranArchivosConContenido()
    {
        var rutaPdf = Path.Combine(Path.GetTempPath(), $"farmacia_test_{Guid.NewGuid():N}.pdf");
        var rutaXlsx = Path.Combine(Path.GetTempPath(), $"farmacia_test_{Guid.NewGuid():N}.xlsx");
        try
        {
            ExportadorReportes.ExportarPdf(rutaPdf, "Reporte de Ventas", ["Factura", "Total"], [["F-000001", "₡3 170,00"]]);
            ExportadorReportes.ExportarExcel(rutaXlsx, "Reporte de Ventas", ["Factura", "Total"], [["F-000001", "₡3 170,00"]]);

            Assert.IsTrue(File.Exists(rutaPdf) && new FileInfo(rutaPdf).Length > 100);
            Assert.IsTrue(File.Exists(rutaXlsx) && new FileInfo(rutaXlsx).Length > 100);
        }
        finally
        {
            if (File.Exists(rutaPdf)) File.Delete(rutaPdf);
            if (File.Exists(rutaXlsx)) File.Delete(rutaXlsx);
        }
    }

    // --- FLUJO COMPLETO ---

    [TestMethod]
    public void FlujoCompleto_CrearVenderConsultarYAnular_FuncionaDePuntaAPunta()
    {
        var sistema = new Escenario();
        var cliente = sistema.Clientes.Agregar(Escenario.NuevoCliente("1-2345-6789", "María"));
        var medRx = sistema.Productos.Agregar(Escenario.NuevoMedicamento("M10", precio: 5000m, stock: 8, condicion: CondicionVenta.BajoReceta));

        var venta = new Venta(cliente) { Receta = Escenario.NuevaReceta() };
        venta.AgregarProducto(medRx, 2);

        var factura = sistema.Ventas.Emitir(new Factura(venta));

        Assert.AreEqual("F-000001", factura.Numero);
        Assert.AreEqual(6, sistema.Productos.ObtenerPorCodigo("M10")!.Stock);
        Assert.AreEqual(1, sistema.Consultas.VentasConReceta().Count);

        sistema.Ventas.Anular(venta.Id);

        Assert.AreEqual(8, sistema.Productos.ObtenerPorCodigo("M10")!.Stock);
        Assert.AreEqual(0, sistema.Ventas.Listar().Count);
    }
}
