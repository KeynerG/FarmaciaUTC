using FarmaciaUTC.Datos;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Entidades.Excepciones;
using FarmaciaUTC.Negocio.Dtos;
using FarmaciaUTC.Negocio.Mapeadores;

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




[TestClass]
public class RegistroErroresTests
{
    private string _archivoLogTemporal = null!;
    private string _rutaOriginal = null!;

    [TestInitialize]
    public void Inicializar()
    {
        _rutaOriginal = RegistroErrores.RutaArchivo;
        _archivoLogTemporal = Path.Combine(Path.GetTempPath(), $"errores_test_{Guid.NewGuid():N}.txt");
        RegistroErrores.RutaArchivo = _archivoLogTemporal;
    }

    [TestCleanup]
    public void Limpiar()
    {
        RegistroErrores.RutaArchivo = _rutaOriginal;
        if (File.Exists(_archivoLogTemporal))
        {
            try { File.Delete(_archivoLogTemporal); } catch { }
        }
    }

    [TestMethod]
    public void Registrar_Excepcion_GuardaFechaYDetalle()
    {
        var mensaje = "Fallo simulado de base de datos";
        var ex = new InvalidOperationException(mensaje);

        RegistroErrores.Registrar(ex, "PruebaUnitaria");

        Assert.IsTrue(File.Exists(_archivoLogTemporal));
        var contenido = File.ReadAllText(_archivoLogTemporal);

        StringAssert.Contains(contenido, "ERROR INESPERADO");
        StringAssert.Contains(contenido, "PruebaUnitaria");
        StringAssert.Contains(contenido, typeof(InvalidOperationException).FullName);
        StringAssert.Contains(contenido, mensaje);
        // Debe tener fecha con formato yyyy-MM-dd
        StringAssert.Contains(contenido, DateTime.Now.ToString("yyyy-MM-dd"));
    }

    [TestMethod]
    public void Registrar_ExcepcionConCausaInterna_GuardaDetalleCompleto()
    {
        var causaInterna = new ArgumentException("Parámetro inválido");
        var ex = new DatosException("Error general de datos", causaInterna);

        RegistroErrores.Registrar(ex, "DAO.Guardar");

        var contenido = File.ReadAllText(_archivoLogTemporal);
        StringAssert.Contains(contenido, "Error general de datos");
        StringAssert.Contains(contenido, "Causa interna");
        StringAssert.Contains(contenido, "Parámetro inválido");
    }

    [TestMethod]
    public void Registrar_MensajeTexto_GuardaDetalleCorrecto()
    {
        RegistroErrores.Registrar("Mensaje informativo de error", "ContextoTexto");

        var contenido = File.ReadAllText(_archivoLogTemporal);
        StringAssert.Contains(contenido, "ContextoTexto");
        StringAssert.Contains(contenido, "Mensaje informativo de error");
    }

    [TestMethod]
    public void Registrar_ExcepcionNula_NoLanzaExcepcion()
    {
        RegistroErrores.Registrar((Exception)null!);
        Assert.IsFalse(File.Exists(_archivoLogTemporal));
    }
}

[TestClass]
public class ExcepcionesPersonalizadasTests
{
    [TestMethod]
    public void ValidacionException_ConstructoresYPropiedades()
    {
        var ex1 = new ValidacionException();
        Assert.IsNotNull(ex1.Message);

        var ex2 = new ValidacionException("Error 1");
        Assert.AreEqual("Error 1", ex2.Message);
        Assert.AreEqual(1, ex2.Errores.Count);

        var lista = new[] { "Error A", "Error B" };
        var ex3 = new ValidacionException(lista);
        Assert.AreEqual(2, ex3.Errores.Count);
        StringAssert.Contains(ex3.Message, "Error A");
        StringAssert.Contains(ex3.Message, "Error B");
    }

    [TestMethod]
    public void StockInsuficienteException_ConstructoresYPropiedades()
    {
        var ex1 = new StockInsuficienteException();
        Assert.IsNotNull(ex1.Message);

        var ex2 = new StockInsuficienteException("Paracetamol", 2, 5);
        Assert.AreEqual("Paracetamol", ex2.NombreProducto);
        Assert.AreEqual(2, ex2.Disponible);
        Assert.AreEqual(5, ex2.Solicitado);
        StringAssert.Contains(ex2.Message, "Paracetamol");
        StringAssert.Contains(ex2.Message, "Disponible: 2");
        StringAssert.Contains(ex2.Message, "solicitado: 5");
    }

    [TestMethod]
    public void MedicamentoVencidoException_ConstructoresYPropiedades()
    {
        var ex1 = new MedicamentoVencidoException();
        Assert.IsNotNull(ex1.Message);

        var fecha = new DateTime(2025, 1, 15);
        var ex2 = new MedicamentoVencidoException("Amoxicilina", fecha);
        Assert.AreEqual("Amoxicilina", ex2.NombreMedicamento);
        Assert.AreEqual(fecha, ex2.FechaVencimiento);
        StringAssert.Contains(ex2.Message, "Amoxicilina");
        StringAssert.Contains(ex2.Message, "15/01/2025");
    }

    [TestMethod]
    public void RecetaRequeridaException_EsValidacionException()
    {
        var ex = new RecetaRequeridaException("Falta receta");
        Assert.IsInstanceOfType<ValidacionException>(ex);
        Assert.AreEqual("Falta receta", ex.Message);
    }

    [TestMethod]
    public void DatosException_Constructores()
    {
        var ex1 = new DatosException();
        Assert.IsNotNull(ex1.Message);

        var inner = new Exception("MySQL offline");
        var ex2 = new DatosException("Error conexion", inner);
        Assert.AreEqual("Error conexion", ex2.Message);
        Assert.AreSame(inner, ex2.InnerException);
    }
}





[TestClass]
public class MapeadoresTests
{
    [TestMethod]
    public void ProductoMapper_Medicamento_ConvierteEnDtoYRegresaAEntidad()
    {
        var original = Escenario.NuevoMedicamento("M1", 1500.50m, 7, CondicionVenta.Controlado, 90);
        var dto = ProductoMapper.MapearADto(original);
        var resultado = ProductoMapper.MapearDesdeDto(dto);
        Assert.AreEqual(original.Codigo, dto.Codigo);
        Assert.AreEqual(original.Nombre, dto.Nombre);
        Assert.AreEqual(original.Precio, resultado.Precio);
        Assert.IsInstanceOfType<Medicamento>(resultado);
        Assert.AreEqual(original.Condicion, ((Medicamento)resultado).Condicion);
    }

    [TestMethod]
    public void ProductoMapper_Articulo_ConvierteEnDtoYRegresaAEntidad()
    {
        var original = Escenario.NuevoArticulo("A1");
        var dto = ProductoMapper.MapearADto(original);
        var resultado = ProductoMapper.MapearDesdeDto(dto);
        Assert.AreEqual(original.Codigo, dto.Codigo);
        Assert.IsInstanceOfType<ArticuloCuidadoPersonal>(resultado);
        Assert.AreEqual(((ArticuloCuidadoPersonal)original).Marca, ((ArticuloCuidadoPersonal)resultado).Marca);
    }

    [TestMethod]
    public void ClienteMapper_ConvierteEnDtoYRegresaAEntidad()
    {
        var original = Escenario.NuevoCliente();
        var dto = ClienteMapper.MapearADto(original);
        var resultado = ClienteMapper.MapearDesdeDto(dto);
        Assert.AreEqual(original.Cedula, dto.Cedula);
        Assert.AreEqual(original.Nombre, resultado.Nombre);
        Assert.AreEqual(original.Telefono, resultado.Telefono);
        Assert.AreEqual(original.Correo, resultado.Correo);
    }

    [TestMethod]
    public void DetalleVentaMapper_ConvierteEnDtoYRegresaAEntidad()
    {
        var producto = Escenario.NuevoMedicamento("M2");
        var original = new DetalleVenta(producto, 2);
        var dto = DetalleVentaMapper.MapearADto(original);
        var resultado = DetalleVentaMapper.MapearDesdeDto(dto);
        Assert.AreEqual(original.CodigoProducto, dto.CodigoProducto);
        Assert.AreEqual(original.Cantidad, resultado.Cantidad);
        Assert.AreEqual(original.PrecioUnitario, resultado.PrecioUnitario);
        Assert.AreEqual(original.Total, resultado.Total);
    }

    [TestMethod]
    public void VentaMapper_ConvierteEnDtoYRegresaAEntidad()
    {
        var cliente = Escenario.NuevoCliente();
        var producto = Escenario.NuevoMedicamento("M3");
        var original = new Venta(cliente);
        original.AgregarProducto(producto, 2);
        original.Receta = Escenario.NuevaReceta();
        var dto = VentaMapper.MapearADto(original);
        var resultado = VentaMapper.MapearDesdeDto(dto);
        Assert.AreEqual(original.NombreCliente, dto.NombreCliente);
        Assert.AreEqual(original.NumeroComprobante, resultado.NumeroComprobante);
        Assert.AreEqual(original.Detalles.Count, resultado.Detalles.Count);
        Assert.AreEqual(original.Detalles[0].Cantidad, resultado.Detalles[0].Cantidad);
        Assert.AreEqual(original.Receta!.Numero, resultado.Receta!.Numero);
    }
}

