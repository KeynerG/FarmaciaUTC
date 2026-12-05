using System.Text.Json;
using FarmaciaUTC.Datos.Json;
using FarmaciaUTC.Entidades;

namespace FarmaciaUTC.Tests;

[TestClass]
public class RepositorioJsonTests
{
    private string _carpetaTemporal = null!;

    [TestInitialize]
    public void Inicializar()
    {
        _carpetaTemporal = Path.Combine(Path.GetTempPath(), "FarmaciaUTC_JsonTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_carpetaTemporal);
    }

    [TestCleanup]
    public void Limpiar()
    {
        if (Directory.Exists(_carpetaTemporal))
            Directory.Delete(_carpetaTemporal, recursive: true);
    }

    private string RutaArchivo(string nombre = "datos.json") => Path.Combine(_carpetaTemporal, nombre);

    [TestMethod]
    public void Constructor_RutaVacia_LanzaArgumentException()
    {
        Assert.ThrowsException<ArgumentException>(() => new RepositorioJson<Cliente>("   "));
    }

    [TestMethod]
    public void ArchivoInexistente_IniciaVacioYCreaArchivoAlGuardar()
    {
        var ruta = Path.Combine(_carpetaTemporal, "subcarpeta", "clientes.json");
        var repo = new RepositorioJson<Cliente>(ruta);

        Assert.AreEqual(0, repo.ObtenerTodos().Count);
        Assert.IsNull(repo.ObtenerPorId(1));
        Assert.IsFalse(File.Exists(ruta));

        var cliente = repo.Agregar(Escenario.NuevoCliente());

        Assert.AreEqual(1, cliente.Id);
        Assert.IsTrue(File.Exists(ruta));
    }

    [TestMethod]
    public void Clientes_GuardarActualizarYEliminar_SeRecuperanEnRepositorioNuevo()
    {
        var ruta = RutaArchivo("clientes.json");
        var repo1 = new RepositorioJson<Cliente>(ruta);

        var c1 = repo1.Agregar(Escenario.NuevoCliente("1-1111-1111"));
        var c2 = repo1.Agregar(Escenario.NuevoCliente("2-2222-2222"));

        c2.Nombre = "Ana Pérez";
        Assert.IsTrue(repo1.Actualizar(c2));
        Assert.IsTrue(repo1.Eliminar(c1.Id));

        var inexistente = Escenario.NuevoCliente("3-3333-3333");
        inexistente.Id = 999;
        Assert.IsFalse(repo1.Actualizar(inexistente));
        Assert.IsFalse(repo1.Eliminar(999));

        var repo2 = new RepositorioJson<Cliente>(ruta);
        var todos = repo2.ObtenerTodos();

        Assert.AreEqual(1, todos.Count);
        Assert.AreEqual(c2.Id, todos[0].Id);
        Assert.AreEqual("Ana Pérez", todos[0].Nombre);
        Assert.AreEqual("2-2222-2222", todos[0].Cedula);

        var c3 = repo2.Agregar(Escenario.NuevoCliente("3-3333-3333"));
        Assert.AreEqual(c2.Id + 1, c3.Id);
    }

    [TestMethod]
    public void Productos_Polimorfismo_RecuperaTiposYPropiedadesCorrectas()
    {
        var ruta = RutaArchivo("productos.json");
        var repo1 = new RepositorioJson<Producto>(ruta);

        var medicamento = Escenario.NuevoMedicamento("M001", 2500m, 15, CondicionVenta.BajoReceta, 120);
        medicamento.Concentracion = "500 mg";
        medicamento.Presentacion = "Cápsulas x 12";
        medicamento.Laboratorio = "Lab UTC";

        var articulo = Escenario.NuevoArticulo("A001", 4200m, 8);
        articulo.Descripcion = "Protector solar FPS 50";

        repo1.Agregar(medicamento);
        repo1.Agregar(articulo);

        var repo2 = new RepositorioJson<Producto>(ruta);
        var recuperados = repo2.ObtenerTodos();

        Assert.AreEqual(2, recuperados.Count);

        var medRecuperado = recuperados[0] as Medicamento;
        Assert.IsNotNull(medRecuperado);
        Assert.AreEqual("M001", medRecuperado.Codigo);
        Assert.AreEqual(2500m, medRecuperado.Precio);
        Assert.AreEqual(15, medRecuperado.Stock);
        Assert.AreEqual(CondicionVenta.BajoReceta, medRecuperado.Condicion);
        Assert.AreEqual("500 mg", medRecuperado.Concentracion);
        Assert.AreEqual("Cápsulas x 12", medRecuperado.Presentacion);
        Assert.AreEqual("Lab UTC", medRecuperado.Laboratorio);
        Assert.AreEqual(Medicamento.TasaIvaMedicamentos, medRecuperado.TasaImpuesto);

        var artRecuperado = recuperados[1] as ArticuloCuidadoPersonal;
        Assert.IsNotNull(artRecuperado);
        Assert.AreEqual("A001", artRecuperado.Codigo);
        Assert.AreEqual(4200m, artRecuperado.Precio);
        Assert.AreEqual(8, artRecuperado.Stock);
        Assert.AreEqual("Marca", artRecuperado.Marca);
        Assert.AreEqual("Higiene", artRecuperado.Categoria);
        Assert.AreEqual(ArticuloCuidadoPersonal.TasaIvaGeneral, artRecuperado.TasaImpuesto);
    }

    [TestMethod]
    public void Ventas_RecuperaDetallesYReceta_UsandoCargarDetalle()
    {
        var ruta = RutaArchivo("ventas.json");
        var repo1 = new RepositorioJson<Venta>(ruta);

        var cliente = Escenario.NuevoCliente();
        cliente.Id = 7;

        var med = Escenario.NuevoMedicamento("M010", 1000m, 10, CondicionVenta.Controlado);
        med.Id = 1;
        var art = Escenario.NuevoArticulo("A010", 2000m, 5);
        art.Id = 2;

        var venta = new Venta(cliente)
        {
            NumeroComprobante = "F-000001",
            Fecha = new DateTime(2026, 10, 15, 14, 30, 0),
            Receta = Escenario.NuevaReceta(diasDesdeEmision: 2)
        };
        venta.AgregarProducto(med, 2); // 2000 + 2% = 2040
        venta.AgregarProducto(art, 1); // 2000 + 13% = 2260

        repo1.Agregar(venta);

        var repo2 = new RepositorioJson<Venta>(ruta);
        var recuperada = repo2.ObtenerPorId(venta.Id);

        Assert.IsNotNull(recuperada);
        Assert.AreEqual(venta.Id, recuperada.Id);
        Assert.AreEqual("F-000001", recuperada.NumeroComprobante);
        Assert.AreEqual(7, recuperada.ClienteId);
        Assert.AreEqual(cliente.Nombre, recuperada.NombreCliente);
        Assert.IsNotNull(recuperada.Receta);
        Assert.AreEqual("R-1", recuperada.Receta.Numero);
        Assert.AreEqual(2, recuperada.Detalles.Count);
        Assert.AreEqual(4000m, recuperada.Subtotal);
        Assert.AreEqual(300m, recuperada.Impuesto);
        Assert.AreEqual(4300m, recuperada.Total);
        Assert.AreEqual(3, recuperada.CantidadArticulos);
        Assert.IsTrue(recuperada.RequiereReceta());
    }

    [TestMethod]
    public void PropiedadesCalculadas_NoSeGuardanEnElJson()
    {
        var rutaProductos = RutaArchivo("productos_sin_calculadas.json");
        var repoProductos = new RepositorioJson<Producto>(rutaProductos);
        repoProductos.Agregar(Escenario.NuevoMedicamento("M1"));
        repoProductos.Agregar(Escenario.NuevoArticulo("A1"));

        using (var doc = JsonDocument.Parse(File.ReadAllText(rutaProductos)))
        {
            foreach (var elem in doc.RootElement.EnumerateArray())
            {
                Assert.IsFalse(elem.TryGetProperty("EsValida", out _));
                Assert.IsFalse(elem.TryGetProperty("TasaImpuesto", out _));
                Assert.IsFalse(elem.TryGetProperty("Tipo", out _));
            }
        }

        var rutaVentas = RutaArchivo("ventas_sin_calculadas.json");
        var repoVentas = new RepositorioJson<Venta>(rutaVentas);
        var cliente = Escenario.NuevoCliente();
        cliente.Id = 1;
        var med = Escenario.NuevoMedicamento("M1");
        med.Id = 1;

        var venta = new Venta(cliente) { NumeroComprobante = "F-000001" };
        venta.AgregarProducto(med, 2);
        repoVentas.Agregar(venta);

        using (var doc = JsonDocument.Parse(File.ReadAllText(rutaVentas)))
        {
            var ventaJson = doc.RootElement[0];
            Assert.IsFalse(ventaJson.TryGetProperty("EsValida", out _));
            Assert.IsFalse(ventaJson.TryGetProperty("Subtotal", out _));
            Assert.IsFalse(ventaJson.TryGetProperty("Impuesto", out _));
            Assert.IsFalse(ventaJson.TryGetProperty("Total", out _));
            Assert.IsFalse(ventaJson.TryGetProperty("CantidadArticulos", out _));

            var detalleJson = ventaJson.GetProperty("Detalles")[0];
            Assert.IsFalse(detalleJson.TryGetProperty("EsValida", out _));
            Assert.IsFalse(detalleJson.TryGetProperty("Subtotal", out _));
            Assert.IsFalse(detalleJson.TryGetProperty("Impuesto", out _));
            Assert.IsFalse(detalleJson.TryGetProperty("Total", out _));
            Assert.IsTrue(detalleJson.TryGetProperty("TasaImpuesto", out _));
        }
    }

    [TestMethod]
    public void JsonDanado_LanzaExcepcionConJsonExceptionInterna()
    {
        var ruta = RutaArchivo("danado.json");
        File.WriteAllText(ruta, "{ esto no es json valido");

        var error = Assert.ThrowsException<InvalidOperationException>(() => new RepositorioJson<Cliente>(ruta));

        Assert.IsInstanceOfType<JsonException>(error.InnerException);
    }

    [TestMethod]
    public void ArchivoVacio_LanzaExcepcionConJsonExceptionInterna()
    {
        var ruta = RutaArchivo("vacio.json");
        File.WriteAllText(ruta, string.Empty);

        var error = Assert.ThrowsException<InvalidOperationException>(() => new RepositorioJson<Cliente>(ruta));

        Assert.IsInstanceOfType<JsonException>(error.InnerException);
    }

    [TestMethod]
    public void ErrorDeDiscoAlLeer_LanzaExcepcionConIOExceptionInterna()
    {
        var ruta = RutaArchivo("bloqueado_lectura.json");
        File.WriteAllText(ruta, "[]");

        using var bloqueo = new FileStream(ruta, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var error = Assert.ThrowsException<InvalidOperationException>(() => new RepositorioJson<Cliente>(ruta));

        Assert.IsInstanceOfType<IOException>(error.InnerException);
    }

    [TestMethod]
    public void ErrorDeDiscoAlGuardar_LanzaExcepcionConIOExceptionInternaYNoCorrompeMemoria()
    {
        var ruta = RutaArchivo("bloqueado_escritura.json");
        var repo = new RepositorioJson<Cliente>(ruta);
        repo.Agregar(Escenario.NuevoCliente("1-1111-1111"));

        using var bloqueo = new FileStream(ruta, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var error = Assert.ThrowsException<InvalidOperationException>(
            () => repo.Agregar(Escenario.NuevoCliente("2-2222-2222")));

        Assert.IsInstanceOfType<IOException>(error.InnerException);
        Assert.AreEqual(1, repo.ObtenerTodos().Count);
    }
}
