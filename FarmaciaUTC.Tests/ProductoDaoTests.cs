using FarmaciaUTC.Datos.MySql;
using FarmaciaUTC.Entidades;
using MySql.Data.MySqlClient;

namespace FarmaciaUTC.Tests;

/// <summary>
/// Pruebas de integración contra un MySQL real. Si no existe la variable de entorno
/// FARMACIA_CONEXION_PRUEBAS, quedan como "inconclusas" y no fallan.
/// </summary>
[TestClass]
public class ProductoDaoTests
{
    private ProductoDao _dao = null!;
    private ConexionMySql _conexion = null!;
    private readonly List<int> _creados = new();

    [TestInitialize]
    public void Inicializar()
    {
        var cadena = Environment.GetEnvironmentVariable("FARMACIA_CONEXION_PRUEBAS");
        if (string.IsNullOrWhiteSpace(cadena))
            Assert.Inconclusive("Falta FARMACIA_CONEXION_PRUEBAS: no se probó contra MySQL.");

        _conexion = new ConexionMySql(cadena);
        _dao = new ProductoDao(_conexion);
    }

    [TestCleanup]
    public void Limpiar()
    {
        foreach (var id in _creados)
            _dao.Eliminar(id);
    }

    private static string CodigoUnico() => "T" + Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();

    private T Crear<T>(T producto) where T : Producto
    {
        _dao.Agregar(producto);
        _creados.Add(producto.Id);
        return producto;
    }

    [TestMethod]
    public void Medicamento_SeGuardaYSeLeeConTodosSusDatos()
    {
        var original = Crear(Escenario.NuevoMedicamento(CodigoUnico(), 1500.50m, 7, CondicionVenta.Controlado, 90));

        var leido = _dao.ObtenerPorId(original.Id) as Medicamento;

        Assert.IsNotNull(leido);
        Assert.AreEqual(original.Codigo, leido.Codigo);
        Assert.AreEqual(1500.50m, leido.Precio);
        Assert.AreEqual(CondicionVenta.Controlado, leido.Condicion);
        Assert.AreEqual(original.FechaVencimiento.Date, leido.FechaVencimiento.Date);
    }

    [TestMethod]
    public void Articulo_SeLeeComoArticulo()
    {
        var original = Crear(Escenario.NuevoArticulo(CodigoUnico()));

        var leido = _dao.ObtenerPorCodigo(original.Codigo);

        Assert.IsInstanceOfType<ArticuloCuidadoPersonal>(leido);
        Assert.AreEqual("Marca", ((ArticuloCuidadoPersonal)leido).Marca);
    }

    [TestMethod]
    public void Actualizar_CambiaElStock()
    {
        var producto = Crear(Escenario.NuevoArticulo(CodigoUnico(), stock: 10));

        producto.DescontarStock(4);

        Assert.IsTrue(_dao.Actualizar(producto));
        Assert.AreEqual(6, _dao.ObtenerPorId(producto.Id)!.Stock);
    }

    [TestMethod]
    public void Actualizar_SinCambios_DevuelveTrue()
    {
        var producto = Crear(Escenario.NuevoArticulo(CodigoUnico()));

        Assert.IsTrue(_dao.Actualizar(producto));
    }

    [TestMethod]
    public void Eliminar_Inexistente_DevuelveFalse()
    {
        Assert.IsFalse(_dao.Eliminar(int.MaxValue));
    }

    [TestMethod]
    public void Eliminar_ProductoConVentas_LanzaMensajeClaro()
    {
        var producto = Crear(Escenario.NuevoArticulo(CodigoUnico()));
        var referencia = CodigoUnico();

        using var conexion = _conexion.Abrir();
        var clienteId = Insertar(conexion,
            "INSERT INTO clientes (cedula, nombre, telefono, correo, fecha_registro) " +
            "VALUES (@ref, 'Prueba', '88880000', 'prueba@correo.com', CURDATE())", referencia, 0);
        var ventaId = Insertar(conexion,
            "INSERT INTO ventas (numero_comprobante, fecha, cliente_id, nombre_cliente) " +
            "VALUES (@ref, NOW(), @id, 'Prueba')", referencia, clienteId);
        Insertar(conexion,
            "INSERT INTO detalle_venta (venta_id, producto_id, codigo_producto, nombre_producto, " +
            "cantidad, precio_unitario, tasa_impuesto, requiere_receta) " +
            $"VALUES (@id, {producto.Id}, @ref, 'Prueba', 1, 1000, 0.13, FALSE)", referencia, ventaId);

        try
        {
            var error = Assert.ThrowsException<InvalidOperationException>(() => _dao.Eliminar(producto.Id));
            StringAssert.Contains(error.Message, "ventas registradas");
        }
        finally
        {
            Insertar(conexion, "DELETE FROM ventas WHERE numero_comprobante = @ref AND @id > 0", referencia, ventaId);
            Insertar(conexion, "DELETE FROM clientes WHERE cedula = @ref AND @id > 0", referencia, clienteId);
        }
    }

    private static int Insertar(MySqlConnection conexion, string sql, string referencia, int id)
    {
        using var comando = new MySqlCommand(sql, conexion);
        comando.Parameters.AddWithValue("@ref", referencia);
        comando.Parameters.AddWithValue("@id", id);
        comando.ExecuteNonQuery();
        return (int)comando.LastInsertedId;
    }

    [TestMethod]
    public void Busqueda_ConTextoMalicioso_NoRompeLaConsulta()
    {
        Assert.IsNull(_dao.ObtenerPorCodigo("' OR '1'='1"));
    }
}

[TestClass]
public class ConexionMySqlTests
{
    [TestMethod]
    public void DesdeArchivo_ConCadena_CreaLaConexion()
    {
        var ruta = Path.GetTempFileName();
        try
        {
            File.WriteAllText(ruta, """{ "CadenaConexion": "Server=localhost;Database=x;" }""");

            Assert.IsNotNull(ConexionMySql.DesdeArchivo(ruta));
        }
        finally
        {
            File.Delete(ruta);
        }
    }

    [TestMethod]
    public void DesdeArchivo_SinCadena_LanzaExcepcion()
    {
        var ruta = Path.GetTempFileName();
        try
        {
            File.WriteAllText(ruta, "{}");

            Assert.ThrowsException<InvalidOperationException>(() => ConexionMySql.DesdeArchivo(ruta));
        }
        finally
        {
            File.Delete(ruta);
        }
    }

    [TestMethod]
    public void DesdeArchivo_Inexistente_LanzaExcepcion()
    {
        Assert.ThrowsException<FileNotFoundException>(() => ConexionMySql.DesdeArchivo("no-existe.json"));
    }
}
