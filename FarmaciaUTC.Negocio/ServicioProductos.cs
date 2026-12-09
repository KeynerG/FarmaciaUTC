using FarmaciaUTC.Entidades;
using FarmaciaUTC.Entidades.Excepciones;
using FarmaciaUTC.Datos.Repositorios;

namespace FarmaciaUTC.Negocio.Servicios;

/// <summary>
/// Reglas de negocio para la gestión (CRUD) de productos: medicamentos y artículos de cuidado personal.
/// </summary>
public class ServicioProductos
{
    private readonly IRepositorioProductos _repositorio;

    /// <summary>Crea el servicio con el repositorio indicado.</summary>
    public ServicioProductos(IRepositorioProductos repositorio)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
    }

    /// <summary>Devuelve todos los productos.</summary>
    public IReadOnlyList<Producto> Listar() => _repositorio.ObtenerTodos();

    /// <summary>Busca un producto por Id.</summary>
    public Producto? ObtenerPorId(int id) => _repositorio.ObtenerPorId(id);

    /// <summary>Busca un producto por código.</summary>
    public Producto? ObtenerPorCodigo(string codigo) => _repositorio.ObtenerPorCodigo(codigo);

    /// <summary>Valida y registra un producto nuevo.</summary>
    /// <param name="producto">Producto a registrar.</param>
    /// <returns>El producto registrado, con su Id.</returns>
    /// <exception cref="ValidacionException">Si los datos no son válidos.</exception>
    /// <exception cref="InvalidOperationException">Si el código ya existe.</exception>
    public T Agregar<T>(T producto) where T : Producto
    {
        ArgumentNullException.ThrowIfNull(producto);

        Normalizar(producto);
        producto.AsegurarValida();

        if (_repositorio.ObtenerPorCodigo(producto.Codigo) is not null)
            throw new InvalidOperationException($"Ya existe un producto con el código '{producto.Codigo}'.");

        _repositorio.Agregar(producto);
        return producto;
    }

    /// <summary>Valida y actualiza un producto existente.</summary>
    /// <param name="producto">Producto con los datos nuevos (mismo Id y mismo tipo).</param>
    /// <exception cref="ValidacionException">Si los datos no son válidos.</exception>
    /// <exception cref="InvalidOperationException">Si el producto no existe, cambia de tipo o el código está repetido.</exception>
    public void Actualizar(Producto producto)
    {
        ArgumentNullException.ThrowIfNull(producto);

        Normalizar(producto);
        producto.AsegurarValida();

        var existente = _repositorio.ObtenerPorId(producto.Id)
            ?? throw new InvalidOperationException($"No existe el producto con ID {producto.Id}.");

        if (existente.GetType() != producto.GetType())
            throw new InvalidOperationException("No se puede cambiar el tipo de un producto (medicamento / cuidado personal).");

        var otro = _repositorio.ObtenerPorCodigo(producto.Codigo);
        if (otro is not null && otro.Id != producto.Id)
            throw new InvalidOperationException($"El código '{producto.Codigo}' ya pertenece a otro producto.");

        _repositorio.Actualizar(producto);
    }

    /// <summary>Elimina un producto.</summary>
    /// <exception cref="InvalidOperationException">Si el producto no existe.</exception>
    public void Eliminar(int id)
    {
        if (!_repositorio.Eliminar(id))
            throw new InvalidOperationException($"No existe el producto con ID {id}.");
    }

    private static void Normalizar(Producto producto)
    {
        producto.Codigo = producto.Codigo.Trim().ToUpperInvariant();
        producto.Nombre = producto.Nombre.Trim();
        producto.Descripcion = producto.Descripcion.Trim();

        switch (producto)
        {
            case Medicamento medicamento:
                medicamento.PrincipioActivo = medicamento.PrincipioActivo.Trim();
                medicamento.Concentracion = medicamento.Concentracion.Trim();
                medicamento.Presentacion = medicamento.Presentacion.Trim();
                medicamento.Laboratorio = medicamento.Laboratorio.Trim();
                break;
            case ArticuloCuidadoPersonal articulo:
                articulo.Marca = articulo.Marca.Trim();
                articulo.Categoria = articulo.Categoria.Trim();
                break;
        }
    }
}
