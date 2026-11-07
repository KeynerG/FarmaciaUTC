namespace FarmaciaUTC.Tests;

/// <summary>
/// Pruebas de las consultas LINQ usando los datos semilla de la farmacia.
/// </summary>
[TestClass]
public class ConsultasTests
{
    private Escenario _escenario = null!;

    [TestInitialize]
    public void Inicializar() => _escenario = new Escenario(conDatosSemilla: true);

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
