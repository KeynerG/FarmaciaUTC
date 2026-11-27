using FarmaciaUTC.Datos;
using FarmaciaUTC.Entidades.Excepciones;

namespace FarmaciaUTC.Tests;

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
