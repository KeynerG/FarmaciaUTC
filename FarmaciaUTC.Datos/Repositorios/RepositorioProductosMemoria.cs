using FarmaciaUTC.Entidades;

namespace FarmaciaUTC.Datos.Repositorios;

/// <summary>
/// Repositorio de productos en memoria. Además del diccionario por Id,
/// mantiene un segundo diccionario indexado por código para búsquedas rápidas.
/// </summary>
public class RepositorioProductosMemoria : RepositorioMemoria<Producto>, IRepositorioProductos
{
    private readonly Dictionary<string, Producto> _porCodigo = new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public override Producto Agregar(Producto entidad)
    {
        var producto = base.Agregar(entidad);
        _porCodigo[producto.Codigo] = producto;
        return producto;
    }

    /// <inheritdoc />
    public override bool Actualizar(Producto entidad)
    {
        if (!base.Actualizar(entidad))
            return false;

        // El código pudo cambiar: se quita la entrada vieja y se agrega la nueva.
        QuitarDelIndice(entidad.Id);
        _porCodigo[entidad.Codigo] = entidad;
        return true;
    }

    /// <inheritdoc />
    public override bool Eliminar(int id)
    {
        if (!base.Eliminar(id))
            return false;

        QuitarDelIndice(id);
        return true;
    }

    /// <inheritdoc />
    public Producto? ObtenerPorCodigo(string codigo) =>
        _porCodigo.TryGetValue(codigo.Trim(), out var producto) ? producto : null;

    private void QuitarDelIndice(int id)
    {
        var claves = _porCodigo.Where(par => par.Value.Id == id).Select(par => par.Key).ToList();
        foreach (var clave in claves)
            _porCodigo.Remove(clave);
    }
}
