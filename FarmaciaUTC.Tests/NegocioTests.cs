using FarmaciaUTC.Datos;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Entidades.Excepciones;
using FarmaciaUTC.Negocio.Facturacion;
using FarmaciaUTC.Negocio.Mapeadores;
using FarmaciaUTC.Negocio.Reportes;

namespace FarmaciaUTC.Tests;



[TestClass]
public class ServicioProductosTests
{
    [TestMethod]
    public void Agregar_AsignaIdsConsecutivos()
    {
        var escenario = new Escenario();

        var p1 = escenario.Productos.Agregar(Escenario.NuevoMedicamento("M1"));
        var p2 = escenario.Productos.Agregar(Escenario.NuevoArticulo("A1"));

        Assert.AreEqual(1, p1.Id);
        Assert.AreEqual(2, p2.Id);
    }

    [TestMethod]
    public void Agregar_CodigoRepetido_LanzaExcepcion()
    {
        var escenario = new Escenario();
        escenario.Productos.Agregar(Escenario.NuevoMedicamento("M1"));

        Assert.ThrowsException<InvalidOperationException>(
            () => escenario.Productos.Agregar(Escenario.NuevoArticulo("m1")));
    }

    [TestMethod]
    public void Agregar_ProductoInvalido_LanzaValidacionException()
    {
        var escenario = new Escenario();

        Assert.ThrowsException<ValidacionException>(
            () => escenario.Productos.Agregar(Escenario.NuevoMedicamento(precio: -5m)));
    }

    [TestMethod]
    public void ObtenerPorCodigo_NoDistingueMayusculas()
    {
        var escenario = new Escenario();
        escenario.Productos.Agregar(Escenario.NuevoMedicamento("ABC"));

        Assert.IsNotNull(escenario.Productos.ObtenerPorCodigo("abc"));
    }

    [TestMethod]
    public void Actualizar_CambiaCodigo_ActualizaElIndice()
    {
        var escenario = new Escenario();
        var original = escenario.Productos.Agregar(Escenario.NuevoMedicamento("VIEJO"));

        var editado = Escenario.NuevoMedicamento("NUEVO");
        editado.Id = original.Id;
        escenario.Productos.Actualizar(editado);

        Assert.IsNull(escenario.Productos.ObtenerPorCodigo("VIEJO"));
        Assert.IsNotNull(escenario.Productos.ObtenerPorCodigo("NUEVO"));
    }

    [TestMethod]
    public void Actualizar_CambiandoElTipo_LanzaExcepcion()
    {
        var escenario = new Escenario();
        var medicamento = escenario.Productos.Agregar(Escenario.NuevoMedicamento("X1"));

        var comoArticulo = Escenario.NuevoArticulo("X1");
        comoArticulo.Id = medicamento.Id;

        Assert.ThrowsException<InvalidOperationException>(() => escenario.Productos.Actualizar(comoArticulo));
    }

    [TestMethod]
    public void Eliminar_QuitaElProducto()
    {
        var escenario = new Escenario();
        var producto = escenario.Productos.Agregar(Escenario.NuevoArticulo());

        escenario.Productos.Eliminar(producto.Id);

        Assert.AreEqual(0, escenario.Productos.Listar().Count);
        Assert.IsNull(escenario.Productos.ObtenerPorCodigo(producto.Codigo));
    }
}

[TestClass]
public class ServicioClientesTests
{
    [TestMethod]
    public void Agregar_CedulaRepetida_LanzaExcepcion()
    {
        var escenario = new Escenario();
        escenario.Clientes.Agregar(Escenario.NuevoCliente("1-1111-1111"));

        Assert.ThrowsException<InvalidOperationException>(
            () => escenario.Clientes.Agregar(Escenario.NuevoCliente("1-1111-1111")));
    }
}

[TestClass]
public class ServicioVentasTests
{
    private Escenario _escenario = null!;
    private Medicamento _medicamento = null!;
    private Medicamento _antibiotico = null!;
    private Cliente _cliente = null!;

    [TestInitialize]
    public void Inicializar()
    {
        _escenario = new Escenario();
        _medicamento = _escenario.Productos.Agregar(Escenario.NuevoMedicamento("M1", stock: 10));
        _antibiotico = _escenario.Productos.Agregar(Escenario.NuevoMedicamento("M2", stock: 10, condicion: CondicionVenta.BajoReceta));
        _cliente = _escenario.Clientes.Agregar(Escenario.NuevoCliente());
    }

    private Venta CrearVenta(Producto producto, int cantidad)
    {
        var venta = new Venta(_cliente);
        venta.AgregarProducto(producto, cantidad);
        return venta;
    }

    [TestMethod]
    public void EmitirFactura_DescuentaStockYRegistraVenta()
    {
        var factura = _escenario.Ventas.Emitir(new Factura(CrearVenta(_medicamento, 4)));

        Assert.AreEqual(6, _medicamento.Stock);
        Assert.AreEqual(1, _escenario.Ventas.Listar().Count);
        Assert.AreEqual("F-000001", factura.Numero);
    }

    [TestMethod]
    public void EmitirProforma_NoDescuentaStockNiRegistraVenta()
    {
        var proforma = _escenario.Ventas.Emitir(new Proforma(CrearVenta(_medicamento, 4)));

        Assert.AreEqual(10, _medicamento.Stock);
        Assert.AreEqual(0, _escenario.Ventas.Listar().Count);
        Assert.AreEqual("P-000001", proforma.Numero);
    }

    [TestMethod]
    public void EmitirFactura_SinStock_LanzaExcepcionYNoCambiaNada()
    {
        Assert.ThrowsException<StockInsuficienteException>(
            () => _escenario.Ventas.Emitir(new Factura(CrearVenta(_medicamento, 50))));

        Assert.AreEqual(10, _medicamento.Stock);
        Assert.AreEqual(0, _escenario.Ventas.Listar().Count);
    }

    [TestMethod]
    public void EmitirFactura_MedicamentoBajoRecetaSinReceta_LanzaExcepcion()
    {
        Assert.ThrowsException<RecetaRequeridaException>(
            () => _escenario.Ventas.Emitir(new Factura(CrearVenta(_antibiotico, 1))));

        Assert.AreEqual(10, _antibiotico.Stock);
    }

    [TestMethod]
    public void EmitirFactura_MedicamentoBajoRecetaConReceta_SeRegistra()
    {
        var venta = CrearVenta(_antibiotico, 1);
        venta.Receta = Escenario.NuevaReceta();

        _escenario.Ventas.Emitir(new Factura(venta));

        Assert.AreEqual(9, _antibiotico.Stock);
        Assert.AreEqual(1, _escenario.Ventas.Listar().Count);
    }

    [TestMethod]
    public void EmitirFactura_ProductoQueVencioDespuesDeAgregarlo_LanzaExcepcion()
    {
        var venta = CrearVenta(_medicamento, 1);
        _medicamento.FechaVencimiento = DateTime.Today.AddDays(-1);

        Assert.ThrowsException<MedicamentoVencidoException>(() => _escenario.Ventas.Emitir(new Factura(venta)));
    }

    [TestMethod]
    public void Anular_DevuelveElStock()
    {
        _escenario.Ventas.Emitir(new Factura(CrearVenta(_medicamento, 4)));
        var venta = _escenario.Ventas.Listar()[0];

        _escenario.Ventas.Anular(venta.Id);

        Assert.AreEqual(10, _medicamento.Stock);
        Assert.AreEqual(0, _escenario.Ventas.Listar().Count);
    }

    [TestMethod]
    public void Imprimir_Factura_MuestraRecetaYIvaPorTasa()
    {
        var articulo = _escenario.Productos.Agregar(Escenario.NuevoArticulo("A1"));
        var venta = CrearVenta(_antibiotico, 1);
        venta.AgregarProducto(articulo, 1);
        venta.Receta = Escenario.NuevaReceta();

        var texto = _escenario.Ventas.Emitir(new Factura(venta)).Imprimir();

        StringAssert.Contains(texto, "FACTURA");
        StringAssert.Contains(texto, "F-000001");
        StringAssert.Contains(texto, "Receta:");
        StringAssert.Contains(texto, "Rx ");
        Assert.AreEqual(2, texto.Split('\n').Count(l => l.Contains("IVA")), "Debe haber una línea de IVA por cada tasa.");
    }
}



/// <summary>
/// Pruebas de las consultas LINQ con datos de prueba controlados.
/// </summary>
[TestClass]
public class ConsultasTests
{
    private Escenario _escenario = null!;

    [TestInitialize]
    public void Inicializar() => _escenario = new Escenario(conDatosPrueba: true);

    [TestMethod]
    public void ProductosMasVendidos_ElPrimeroEsLaLoratadina()
    {
        var top = _escenario.Consultas.ProductosMasVendidos(3);

        Assert.AreEqual(3, top.Count);
        Assert.AreEqual("M004", top[0].Codigo);   // 4 unidades
        Assert.AreEqual(4, top[0].UnidadesVendidas);
        Assert.AreEqual("M002", top[1].Codigo);   // 3 unidades y más ingresos que M001
        Assert.AreEqual("M001", top[2].Codigo);
    }

    [TestMethod]
    public void ResumenPorCliente_CarlosEsElQueMasCompro()
    {
        var resumen = _escenario.Consultas.ResumenPorCliente();

        Assert.AreEqual(5, resumen.Count);                    // incluye al cliente sin compras
        Assert.AreEqual("Carlos Jiménez", resumen[0].Nombre);
        Assert.AreEqual(2, resumen[0].CantidadCompras);
        Assert.AreEqual(30518m, resumen[0].TotalComprado);   // 8 160 + 22 358
    }

    [TestMethod]
    public void ClientesSinCompras_SoloLaura()
    {
        var sinCompras = _escenario.Consultas.ClientesSinCompras();

        Assert.AreEqual(1, sinCompras.Count);
        Assert.AreEqual("Laura Mora", sinCompras[0].Nombre);
    }

    [TestMethod]
    public void MedicamentosVencidos_SoloElDiclofenaco()
    {
        var vencidos = _escenario.Consultas.MedicamentosVencidos();

        Assert.AreEqual(1, vencidos.Count);
        Assert.AreEqual("M008", vencidos[0].Codigo);
    }

    [TestMethod]
    public void MedicamentosPorVencer_EnTreintaDias_SoloElJarabe()
    {
        var porVencer = _escenario.Consultas.MedicamentosPorVencer(30);

        Assert.AreEqual(1, porVencer.Count);
        Assert.AreEqual("M007", porVencer[0].Codigo);
    }

    [TestMethod]
    public void BuscarPorPrincipioActivo_EncuentraElJarabe()
    {
        var resultado = _escenario.Consultas.BuscarPorPrincipioActivo("dextrometorfano");

        Assert.AreEqual(1, resultado.Count);
        Assert.AreEqual("M007", resultado[0].Codigo);
    }

    [TestMethod]
    public void MedicamentosConReceta_AmoxicilinaYClonazepam()
    {
        var conReceta = _escenario.Consultas.MedicamentosConReceta();

        CollectionAssert.AreEqual(new[] { "M003", "M006" }, conReceta.Select(m => m.Codigo).ToArray());
    }

    [TestMethod]
    public void VentasConReceta_SonDos()
    {
        Assert.AreEqual(2, _escenario.Consultas.VentasConReceta().Count);
    }

    [TestMethod]
    public void ProductosConStockBajo_PanalesYOmeprazol()
    {
        var bajos = _escenario.Consultas.ProductosConStockBajo(5);

        CollectionAssert.AreEqual(new[] { "A003", "M005" }, bajos.Select(p => p.Codigo).ToArray());
    }

    [TestMethod]
    public void ImpuestoPorTasa_SeparaMedicamentosYArticulos()
    {
        var impuestos = _escenario.Consultas.ImpuestoPorTasa();

        Assert.AreEqual(762m, impuestos[0.02m]);
        Assert.AreEqual(3874m, impuestos[0.13m]);
    }

    [TestMethod]
    public void CantidadPorTipo_OchoMedicamentosYCuatroArticulos()
    {
        var porTipo = _escenario.Consultas.CantidadPorTipo();

        Assert.AreEqual(8, porTipo["Medicamento"]);
        Assert.AreEqual(4, porTipo["Cuidado personal"]);
    }

    [TestMethod]
    public void VentasPorMes_SumaTodasLasVentas()
    {
        var porMes = _escenario.Consultas.VentasPorMes();
        var totalVentas = _escenario.Ventas.Listar().Sum(v => v.Total);

        Assert.AreEqual(6, porMes.Sum(m => m.CantidadVentas));
        Assert.AreEqual(totalVentas, porMes.Sum(m => m.Total));
    }

    [TestMethod]
    public void Estadisticas_CuentaLasSeisVentas()
    {
        var estadisticas = _escenario.Consultas.ObtenerEstadisticas();

        Assert.AreEqual(6, estadisticas.CantidadVentas);
        Assert.IsTrue(estadisticas.VentaMayor >= estadisticas.PromedioVenta);
        Assert.IsTrue(estadisticas.PromedioVenta >= estadisticas.VentaMenor);
    }

    [TestMethod]
    public void InventarioPorCodigo_TieneTodosLosProductos()
    {
        var inventario = _escenario.Consultas.InventarioPorCodigo();

        Assert.AreEqual(12, inventario.Count);
        Assert.AreEqual(40 - 4, inventario["m004"]); // no distingue mayúsculas
    }
}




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

