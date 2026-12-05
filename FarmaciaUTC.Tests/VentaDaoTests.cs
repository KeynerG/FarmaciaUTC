using FarmaciaUTC.Datos;
using FarmaciaUTC.Datos.MySql;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Negocio.Facturacion;
using FarmaciaUTC.Negocio.Servicios;

namespace FarmaciaUTC.Tests;

/// <summary>
/// Pruebas de integración de <see cref="VentaDao"/> y transacciones contra MySQL real.
/// </summary>
[TestClass]
public class VentaDaoTests
{
    private ConexionMySql _conexion = null!;
    private ProductoDao _productoDao = null!;
    private ClienteDao _clienteDao = null!;
    private VentaDao _ventaDao = null!;

    private readonly List<int> _ventasCreadas = new();
    private readonly List<int> _productosCreados = new();
    private readonly List<int> _clientesCreados = new();

    [TestInitialize]
    public void Inicializar()
    {
        var cadena = Environment.GetEnvironmentVariable("FARMACIA_CONEXION_PRUEBAS");
        if (string.IsNullOrWhiteSpace(cadena))
            Assert.Inconclusive("Falta FARMACIA_CONEXION_PRUEBAS: no se probó contra MySQL.");

        _conexion = new ConexionMySql(cadena);
        _productoDao = new ProductoDao(_conexion);
        _clienteDao = new ClienteDao(_conexion);
        _ventaDao = new VentaDao(_conexion);
    }

    [TestCleanup]
    public void Limpiar()
    {
        foreach (var id in _ventasCreadas) _ventaDao.Eliminar(id);
        foreach (var id in _productosCreados) _productoDao.Eliminar(id);
        foreach (var id in _clientesCreados) _clienteDao.Eliminar(id);
    }

    private static string RefUnica() => "V" + Guid.NewGuid().ToString("N")[..9].ToUpperInvariant();

    private Cliente CrearCliente()
    {
        var c = _clienteDao.Agregar(Escenario.NuevoCliente(Random.Shared.NextInt64(100_000_000, 999_999_999).ToString()));
        _clientesCreados.Add(c.Id);
        return c;
    }

    private Medicamento CrearMedicamento(int stock = 10, CondicionVenta condicion = CondicionVenta.Libre)
    {
        var m = (Medicamento)_productoDao.Agregar(Escenario.NuevoMedicamento(RefUnica(), 2000m, stock, condicion));
        _productosCreados.Add(m.Id);
        return m;
    }

    [TestMethod]
    public void VentaConReceta_SeGuardaYSeLeeCompleta()
    {
        var cliente = CrearCliente();
        var med = CrearMedicamento(stock: 10, condicion: CondicionVenta.BajoReceta);
        var servicio = new ServicioVentas(_ventaDao, _productoDao, _clienteDao);

        var venta = new Venta(cliente) { Receta = Escenario.NuevaReceta() };
        venta.AgregarProducto(med, 2);

        servicio.Emitir(new Factura(venta));
        _ventasCreadas.Add(venta.Id);

        var leida = _ventaDao.ObtenerPorId(venta.Id);
        Assert.IsNotNull(leida);
        Assert.IsNotNull(leida.Receta);
        Assert.AreEqual(1, leida.Detalles.Count);
        Assert.AreEqual(8, _productoDao.ObtenerPorId(med.Id)!.Stock);
    }

    [TestMethod]
    public void RegistrarConStock_ErrorEnMitadDeTransaccion_HaceRollbackDeStockYVenta()
    {
        var cliente = CrearCliente();
        var medValido = CrearMedicamento(stock: 10);

        var venta = new Venta(cliente) { NumeroComprobante = RefUnica() };
        venta.AgregarProducto(medValido, 3);
        // Segundo detalle con ProductoId inexistente para forzar fallo tras descontar el primero.
        venta.CargarDetalle(new DetalleVenta
        {
            ProductoId = int.MaxValue,
            CodigoProducto = "NOEXISTE",
            NombreProducto = "Inexistente",
            Cantidad = 1,
            PrecioUnitario = 1000m,
            TasaImpuesto = 0.02m
        });

        Assert.ThrowsException<InvalidOperationException>(() => _ventaDao.RegistrarConStock(venta));

        Assert.AreEqual(10, _productoDao.ObtenerPorId(medValido.Id)!.Stock);
        Assert.AreEqual(0, venta.Id);
    }

    [TestMethod]
    public void Consecutivo_ContinuaDespuesDeCrearNuevoServicio()
    {
        var cliente = CrearCliente();
        var med = CrearMedicamento(stock: 20);

        var servicio1 = new ServicioVentas(_ventaDao, _productoDao, _clienteDao);
        var v1 = new Venta(cliente);
        v1.AgregarProducto(med, 1);
        var c1 = servicio1.Emitir(new Factura(v1));
        _ventasCreadas.Add(v1.Id);

        // Simula reiniciar el programa creando otra instancia nueva de ServicioVentas.
        var servicio2 = new ServicioVentas(_ventaDao, _productoDao, _clienteDao);
        var v2 = new Venta(cliente);
        v2.AgregarProducto(med, 1);
        var c2 = servicio2.Emitir(new Factura(v2));
        _ventasCreadas.Add(v2.Id);

        Assert.AreNotEqual(c1.Numero, c2.Numero);
    }
}
