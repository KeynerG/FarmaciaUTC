using FarmaciaUTC.Entidades;

namespace FarmaciaUTC.Datos.Repositorios;

/// <summary>
/// Implementación genérica de <see cref="IRepositorio{T}"/> que guarda los datos en memoria
/// usando un <see cref="Dictionary{TKey, TValue}"/> indexado por Id.
/// </summary>
/// <typeparam name="T">Tipo de entidad.</typeparam>
public class RepositorioMemoria<T> : IRepositorio<T> where T : EntidadBase
{
    /// <summary>Datos almacenados, indexados por Id.</summary>
    protected readonly Dictionary<int, T> Datos = new();

    private int _siguienteId = 1;

    /// <inheritdoc />
    public virtual T Agregar(T entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);

        entidad.Id = _siguienteId++;
        Datos.Add(entidad.Id, entidad);
        return entidad;
    }

    /// <inheritdoc />
    public T? ObtenerPorId(int id) => Datos.TryGetValue(id, out var entidad) ? entidad : null;

    /// <inheritdoc />
    public IReadOnlyList<T> ObtenerTodos() => Datos.Values.OrderBy(e => e.Id).ToList();

    /// <inheritdoc />
    public virtual bool Actualizar(T entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);

        if (!Datos.ContainsKey(entidad.Id))
            return false;

        Datos[entidad.Id] = entidad;
        return true;
    }

    /// <inheritdoc />
    public virtual bool Eliminar(int id) => Datos.Remove(id);
}
