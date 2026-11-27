using FarmaciaUTC.Entidades;
using FarmaciaUTC.Entidades.Excepciones;
using FarmaciaUTC.Datos.Repositorios;

namespace FarmaciaUTC.Negocio.Servicios;

/// <summary>
/// Reglas de negocio para la gestión (CRUD) de clientes.
/// </summary>
public class ServicioClientes
{
    private readonly IRepositorio<Cliente> _repositorio;

    /// <summary>Crea el servicio con el repositorio indicado.</summary>
    public ServicioClientes(IRepositorio<Cliente> repositorio)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
    }

    /// <summary>Devuelve todos los clientes.</summary>
    public IReadOnlyList<Cliente> Listar() => _repositorio.ObtenerTodos();

    /// <summary>Busca un cliente por Id.</summary>
    public Cliente? ObtenerPorId(int id) => _repositorio.ObtenerPorId(id);

    /// <summary>Valida y registra un cliente nuevo.</summary>
    /// <returns>El cliente registrado, con su Id.</returns>
    /// <exception cref="ValidacionException">Si los datos no son válidos.</exception>
    /// <exception cref="InvalidOperationException">Si la cédula ya está registrada.</exception>
    public Cliente Agregar(Cliente cliente)
    {
        ArgumentNullException.ThrowIfNull(cliente);

        Normalizar(cliente);
        cliente.AsegurarValida();
        VerificarCedulaUnica(cliente);
        return _repositorio.Agregar(cliente);
    }

    /// <summary>Valida y actualiza un cliente existente.</summary>
    /// <exception cref="ValidacionException">Si los datos no son válidos.</exception>
    /// <exception cref="InvalidOperationException">Si el cliente no existe o la cédula ya pertenece a otro cliente.</exception>
    public void Actualizar(Cliente cliente)
    {
        ArgumentNullException.ThrowIfNull(cliente);

        Normalizar(cliente);
        cliente.AsegurarValida();
        VerificarCedulaUnica(cliente);

        if (!_repositorio.Actualizar(cliente))
            throw new InvalidOperationException($"No existe el cliente con ID {cliente.Id}.");
    }

    /// <summary>Elimina un cliente.</summary>
    /// <exception cref="InvalidOperationException">Si el cliente no existe.</exception>
    public void Eliminar(int id)
    {
        if (!_repositorio.Eliminar(id))
            throw new InvalidOperationException($"No existe el cliente con ID {id}.");
    }

    private void VerificarCedulaUnica(Cliente cliente)
    {
        var repetido = _repositorio.ObtenerTodos()
            .Any(c => c.Id != cliente.Id && c.Cedula == cliente.Cedula);

        if (repetido)
            throw new InvalidOperationException($"Ya existe un cliente con la cédula {cliente.Cedula}.");
    }

    private static void Normalizar(Cliente cliente)
    {
        cliente.Nombre = cliente.Nombre.Trim();
        cliente.Cedula = cliente.Cedula.Trim();
        cliente.Telefono = cliente.Telefono.Trim();
        cliente.Correo = cliente.Correo.Trim().ToLowerInvariant();
    }
}
