using FarmaciaUTC.Entidades;
using FarmaciaUTC.Entidades.Excepciones;
using FarmaciaUTC.Negocio.Facturacion;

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
