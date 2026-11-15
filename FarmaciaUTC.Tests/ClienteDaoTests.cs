
using FarmaciaUTC.Datos.MySql;
using FarmaciaUTC.Entidades;
using MySql.Data.MySqlClient;

namespace FarmaciaUTC.Tests;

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

