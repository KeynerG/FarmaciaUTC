using FarmaciaUTC.Datos;
using FarmaciaUTC.Datos.MySql;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Negocio.Facturacion;
using FarmaciaUTC.Negocio.Servicios;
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





/// <summary>
/// Pruebas de integración del DAO de clientes contra MySQL.
/// </summary>
[TestClass]
public class ClienteDaoTests
{
    private ClienteDao _dao = null!;
    private ConexionMySql _conexion = null!;
    private readonly List<int> _creados = new();

    [TestInitialize]
    public void Inicializar()
    {
        var cadena = Environment.GetEnvironmentVariable("FARMACIA_CONEXION_PRUEBAS");

        if (string.IsNullOrWhiteSpace(cadena))
            Assert.Inconclusive("Falta FARMACIA_CONEXION_PRUEBAS.");

        _conexion = new ConexionMySql(cadena);
        _dao = new ClienteDao(_conexion);
    }

    [TestCleanup]
    public void Limpiar()
    {
        foreach (var id in _creados)
        {
            using var conexion = _conexion.Abrir();

            // Elimina primero las ventas relacionadas con el cliente.
            using var comando = new MySqlCommand(
                "DELETE FROM ventas WHERE cliente_id = @id", conexion);

            comando.Parameters.AddWithValue("@id", id);
            comando.ExecuteNonQuery();

            _dao.Eliminar(id);
        }
    }

    private static string CedulaUnica() =>
        Random.Shared.NextInt64(100_000_000, 999_999_999_999).ToString();

    private Cliente Crear(Cliente cliente)
    {
        _dao.Agregar(cliente);
        _creados.Add(cliente.Id);
        return cliente;
    }

    private static Cliente NuevoCliente()
    {
        return new Cliente
        {
            Cedula = CedulaUnica(),
            Nombre = "Cliente de prueba",
            Telefono = "88880000",
            Correo = "prueba@correo.com",
            FechaRegistro = DateTime.Today
        };
    }

    [TestMethod]
    public void Agregar_ClienteSeGuardaYSeLeeConTodosSusDatos()
    {
        var original = Crear(NuevoCliente());

        var leido = _dao.ObtenerPorId(original.Id);

        Assert.IsNotNull(leido);
        Assert.AreEqual(original.Cedula, leido.Cedula);
        Assert.AreEqual(original.Nombre, leido.Nombre);
        Assert.AreEqual(original.Telefono, leido.Telefono);
        Assert.AreEqual(original.Correo, leido.Correo);
        Assert.AreEqual(original.FechaRegistro.Date, leido.FechaRegistro.Date);
    }

    [TestMethod]
    public void ObtenerTodos_DevuelveLosClientesRegistrados()
    {
        var original = Crear(NuevoCliente());

        var clientes = _dao.ObtenerTodos();

        Assert.IsTrue(clientes.Any(c => c.Id == original.Id));
    }

    [TestMethod]
    public void Actualizar_CambiaLosDatosDelCliente()
    {
        var cliente = Crear(NuevoCliente());

        cliente.Nombre = "Cliente actualizado";
        cliente.Telefono = "87776666";

        Assert.IsTrue(_dao.Actualizar(cliente));

        var actualizado = _dao.ObtenerPorId(cliente.Id);

        Assert.IsNotNull(actualizado);
        Assert.AreEqual("Cliente actualizado", actualizado.Nombre);
        Assert.AreEqual("87776666", actualizado.Telefono);
    }

    [TestMethod]
    public void Actualizar_SinCambios_DevuelveTrue()
    {
        var cliente = Crear(NuevoCliente());

        Assert.IsTrue(_dao.Actualizar(cliente));
    }

    [TestMethod]
    public void ObtenerPorId_Inexistente_DevuelveNull()
    {
        Assert.IsNull(_dao.ObtenerPorId(int.MaxValue));
    }

    [TestMethod]
    public void Eliminar_Inexistente_DevuelveFalse()
    {
        Assert.IsFalse(_dao.Eliminar(int.MaxValue));
    }

    [TestMethod]
    public void Eliminar_ClienteSinVentas_DevuelveTrue()
    {
        var cliente = Crear(NuevoCliente());

        Assert.IsTrue(_dao.Eliminar(cliente.Id));
    }

    [TestMethod]
    public void Eliminar_ClienteConVentas_LanzaMensajeClaro()
    {
        var cliente = Crear(NuevoCliente());
        var numero = "T" + Guid.NewGuid().ToString("N")[..10];

        using var conexion = _conexion.Abrir();

        using var comando = new MySqlCommand(
            """
            INSERT INTO ventas
                (numero_comprobante, fecha, cliente_id, nombre_cliente)
            VALUES
                (@numero, NOW(), @clienteId, @nombre)
            """, conexion);

        comando.Parameters.AddWithValue("@numero", numero);
        comando.Parameters.AddWithValue("@clienteId", cliente.Id);
        comando.Parameters.AddWithValue("@nombre", cliente.Nombre);
        comando.ExecuteNonQuery();

        try
        {
            var error = Assert.ThrowsException<InvalidOperationException>(
                () => _dao.Eliminar(cliente.Id));

            StringAssert.Contains(error.Message, "ventas registradas");
        }
        finally
        {
            using var eliminar = new MySqlCommand(
                "DELETE FROM ventas WHERE numero_comprobante = @numero",
                conexion);

            eliminar.Parameters.AddWithValue("@numero", numero);
            eliminar.ExecuteNonQuery();
        }
    }
}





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

