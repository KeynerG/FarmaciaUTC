using FarmaciaUTC.Entidades;
using FarmaciaUTC.Entidades.Excepciones;

namespace FarmaciaUTC.Tests;

[TestClass]
public class ProductoTests
{
    [TestMethod]
    public void MedicamentoValido_NoTieneErrores()
    {
        Assert.IsTrue(Escenario.NuevoMedicamento().EsValida);
    }

    [TestMethod]
    public void MedicamentoSinPrincipioActivoNiVencimiento_TieneDosErrores()
    {
        var medicamento = new Medicamento { Codigo = "M1", Nombre = "Prueba", Precio = 100m, Stock = 1 };

        Assert.AreEqual(2, medicamento.ObtenerErrores().Count);
    }

    [TestMethod]
    public void ArticuloSinNombreYPrecioCero_TieneDosErrores()
    {
        var articulo = new ArticuloCuidadoPersonal { Codigo = "A1", Nombre = "", Precio = 0m, Stock = 1 };

        Assert.AreEqual(2, articulo.ObtenerErrores().Count);
    }

    [TestMethod]
    public void TasaImpuesto_EsPolimorfica()
    {
        Producto medicamento = Escenario.NuevoMedicamento();
        Producto articulo = Escenario.NuevoArticulo();

        Assert.AreEqual(0.02m, medicamento.TasaImpuesto);
        Assert.AreEqual(0.13m, articulo.TasaImpuesto);
    }

    [TestMethod]
    public void MedicamentoVencido_NoPuedeVenderse()
    {
        var vencido = Escenario.NuevoMedicamento(diasParaVencer: -1);
        var venceHoy = Escenario.NuevoMedicamento(diasParaVencer: 0);

        Assert.IsTrue(vencido.EstaVencido());
        Assert.IsFalse(vencido.PuedeVenderse());
        Assert.IsTrue(venceHoy.PuedeVenderse());
    }

    [DataTestMethod]
    [DataRow(CondicionVenta.Libre, false)]
    [DataRow(CondicionVenta.BajoReceta, true)]
    [DataRow(CondicionVenta.Controlado, true)]
    public void RequiereReceta_SegunCondicion(CondicionVenta condicion, bool esperado)
    {
        var medicamento = Escenario.NuevoMedicamento(condicion: condicion);

        Assert.AreEqual(esperado, medicamento.RequiereReceta());
    }

    [TestMethod]
    public void DescontarStock_RestaLaCantidad()
    {
        var producto = Escenario.NuevoArticulo(stock: 10);

        producto.DescontarStock(3);

        Assert.AreEqual(7, producto.Stock);
    }

    [TestMethod]
    public void DescontarStock_SinSuficiente_LanzaExcepcion()
    {
        var producto = Escenario.NuevoArticulo(stock: 2);

        Assert.ThrowsException<StockInsuficienteException>(() => producto.DescontarStock(5));
        Assert.AreEqual(2, producto.Stock);
    }

    [TestMethod]
    public void ProductoConCamposExcedidos_EsDetectadoPorObtenerErrores()
    {
        var producto = new Medicamento
        {
            Codigo = new string('A', 21),
            Nombre = new string('N', 101),
            Descripcion = new string('D', 256),
            PrincipioActivo = new string('P', 101),
            Concentracion = new string('C', 51),
            Presentacion = new string('T', 101),
            Laboratorio = new string('L', 101),
            Precio = 10_000_000_000m,
            Stock = 5,
            FechaVencimiento = DateTime.Today.AddDays(30)
        };

        var errores = producto.ObtenerErrores();
        Assert.IsTrue(errores.Any(e => e.Contains("código")));
        Assert.IsTrue(errores.Any(e => e.Contains("nombre")));
        Assert.IsTrue(errores.Any(e => e.Contains("descripción")));
        Assert.IsTrue(errores.Any(e => e.Contains("principio activo")));
        Assert.IsTrue(errores.Any(e => e.Contains("concentración")));
        Assert.IsTrue(errores.Any(e => e.Contains("presentación")));
        Assert.IsTrue(errores.Any(e => e.Contains("laboratorio")));
        Assert.IsTrue(errores.Any(e => e.Contains("precio")));
        Assert.IsFalse(producto.EsValida);
        Assert.ThrowsException<ValidacionException>(() => producto.AsegurarValida());
    }

    [TestMethod]
    public void ArticuloConMarcaYCategoriaLargas_EsDetectado()
    {
        var articulo = new ArticuloCuidadoPersonal
        {
            Codigo = "A001",
            Nombre = "Jabón",
            Precio = 1000m,
            Stock = 5,
            Marca = new string('M', 101),
            Categoria = new string('C', 101)
        };

        var errores = articulo.ObtenerErrores();
        Assert.IsTrue(errores.Any(e => e.Contains("marca")));
        Assert.IsTrue(errores.Any(e => e.Contains("categoría")));
    }
}

[TestClass]
public class ClienteTests
{
    [TestMethod]
    public void ClienteValido_NoTieneErrores()
    {
        Assert.IsTrue(Escenario.NuevoCliente().EsValida);
    }

    [DataTestMethod]
    [DataRow("sin-arroba.com")]
    [DataRow("usuario@")]
    [DataRow("")]
    public void CorreoInvalido_EsDetectado(string correo)
    {
        var cliente = Escenario.NuevoCliente();
        cliente.Correo = correo;

        Assert.IsFalse(cliente.EsValida);
    }

    [DataTestMethod]
    [DataRow("1-1234-567")]       // 8 dígitos
    [DataRow("1-1234-0567-1234")] // 13 dígitos
    [DataRow("1-ABCD-0567")]
    [DataRow("")]
    public void CedulaInvalida_EsDetectada(string cedula)
    {
        Assert.IsFalse(Escenario.NuevoCliente(cedula).EsValida);
    }

    [TestMethod]
    public void TelefonoConLetras_EsDetectado()
    {
        var cliente = Escenario.NuevoCliente();
        cliente.Telefono = "8888-ABCD";

        Assert.IsFalse(cliente.EsValida);
    }

    [TestMethod]
    public void ClienteConCamposExcedidos_TieneErrores()
    {
        var cliente = new Cliente
        {
            Cedula = "1-1234-0567-99999999999",
            Nombre = new string('N', 101),
            Telefono = "+506 8888-9999-00000",
            Correo = new string('c', 95) + "@correo.com" // > 100 caracteres
        };

        var errores = cliente.ObtenerErrores();
        Assert.IsTrue(errores.Any(e => e.Contains("nombre")));
        Assert.IsTrue(errores.Any(e => e.Contains("cédula")));
        Assert.IsTrue(errores.Any(e => e.Contains("teléfono")));
        Assert.IsTrue(errores.Any(e => e.Contains("correo")));
        Assert.IsFalse(cliente.EsValida);
        Assert.ThrowsException<ValidacionException>(() => cliente.AsegurarValida());
    }
}

[TestClass]
public class RecetaTests
{
    [TestMethod]
    public void Receta_EsVigenteHasta30Dias()
    {
        var hoy = DateTime.Today;

        Assert.IsTrue(Escenario.NuevaReceta(30).EstaVigente(hoy));
        Assert.IsFalse(Escenario.NuevaReceta(31).EstaVigente(hoy));
    }

    [TestMethod]
    public void Receta_ConFechaFutura_NoEsVigente()
    {
        var receta = Escenario.NuevaReceta(diasDesdeEmision: -1); // emitida mañana

        Assert.IsFalse(receta.EstaVigente(DateTime.Today));
    }

    [TestMethod]
    public void RecetaConCamposExcedidos_TieneErrores()
    {
        var receta = new Receta
        {
            Numero = new string('R', 31),
            NombreMedico = new string('M', 101),
            CodigoMedico = new string('C', 31)
        };

        var errores = receta.ObtenerErrores();
        Assert.IsTrue(errores.Any(e => e.Contains("número")));
        Assert.IsTrue(errores.Any(e => e.Contains("médico")));
        Assert.IsTrue(errores.Any(e => e.Contains("código")));
        Assert.IsFalse(receta.EsValida);
        Assert.ThrowsException<ValidacionException>(() => receta.AsegurarValida());
    }
}

[TestClass]
public class VentaTests
{
    private static Venta NuevaVenta() => new() { ClienteId = 1 };

    [TestMethod]
    public void CargarDetalle_ReconstruyeLosTotalesGuardados()
    {
        var venta = NuevaVenta();

        venta.CargarDetalle(new DetalleVenta
        {
            ProductoId = 1,
            Cantidad = 2,
            PrecioUnitario = 1000m,
            TasaImpuesto = 0.02m,
            RequiereReceta = true
        });

        Assert.AreEqual(2040m, venta.Total);
        Assert.IsTrue(venta.RequiereReceta());
    }

    [TestMethod]
    public void VentaMixta_CalculaIvaPorProducto()
    {
        var medicamento = Escenario.NuevoMedicamento(precio: 1000m);
        medicamento.Id = 1;
        var articulo = Escenario.NuevoArticulo(precio: 1000m);
        articulo.Id = 2;
        var venta = NuevaVenta();

        venta.AgregarProducto(medicamento, 2); // 2000 + 2 %  = 40
        venta.AgregarProducto(articulo, 1);    // 1000 + 13 % = 130

        Assert.AreEqual(3000m, venta.Subtotal);
        Assert.AreEqual(170m, venta.Impuesto);
        Assert.AreEqual(3170m, venta.Total);
    }

    [TestMethod]
    public void AgregarMismoProductoDosVeces_SumaCantidadEnUnSoloDetalle()
    {
        var producto = Escenario.NuevoMedicamento();
        producto.Id = 1;
        var venta = NuevaVenta();

        venta.AgregarProducto(producto, 2);
        venta.AgregarProducto(producto, 3);

        Assert.AreEqual(1, venta.Detalles.Count);
        Assert.AreEqual(5, venta.Detalles[0].Cantidad);
    }

    [TestMethod]
    public void AgregarMedicamentoVencido_LanzaExcepcion()
    {
        var vencido = Escenario.NuevoMedicamento(diasParaVencer: -5);
        vencido.Id = 1;

        Assert.ThrowsException<MedicamentoVencidoException>(() => NuevaVenta().AgregarProducto(vencido, 1));
    }

    [TestMethod]
    public void VentaConMedicamentoBajoReceta_SinReceta_NoEsValida()
    {
        var antibiotico = Escenario.NuevoMedicamento(condicion: CondicionVenta.BajoReceta);
        antibiotico.Id = 1;
        var venta = NuevaVenta();
        venta.AgregarProducto(antibiotico, 1);

        Assert.IsTrue(venta.RequiereReceta());
        Assert.IsFalse(venta.EsValida);

        venta.Receta = Escenario.NuevaReceta();
        Assert.IsTrue(venta.EsValida);
    }

    [TestMethod]
    public void VentaConRecetaVencida_NoEsValida()
    {
        var controlado = Escenario.NuevoMedicamento(condicion: CondicionVenta.Controlado);
        controlado.Id = 1;
        var venta = NuevaVenta();
        venta.AgregarProducto(controlado, 1);
        venta.Receta = Escenario.NuevaReceta(diasDesdeEmision: 45);

        Assert.IsFalse(venta.EsValida);
    }

    [TestMethod]
    public void QuitarProducto_EliminaElDetalle()
    {
        var producto = Escenario.NuevoArticulo();
        producto.Id = 1;
        var venta = NuevaVenta();
        venta.AgregarProducto(producto, 1);

        Assert.IsTrue(venta.QuitarProducto(1));
        Assert.AreEqual(0, venta.Detalles.Count);
    }

    [TestMethod]
    public void VentaSinDetalles_NoEsValida()
    {
        Assert.IsFalse(NuevaVenta().EsValida);
    }
}
