using FarmaciaUTC.Entidades;

namespace FarmaciaUTC.Datos.Repositorios;

/// <summary>
/// Contrato genérico de acceso a datos (CRUD) para cualquier entidad.
/// Hoy lo implementa una versión en memoria; en la semana 8 se agregará una versión MySQL
/// sin cambiar los servicios que lo usan.
/// </summary>
/// <typeparam name="T">Tipo de entidad.</typeparam>
public interface IRepositorio<T> where T : EntidadBase
{
    /// <summary>Agrega la entidad y le asigna un Id nuevo.</summary>
    /// <returns>La entidad agregada, con su Id.</returns>
    T Agregar(T entidad);

    /// <summary>Busca una entidad por su Id.</summary>
    /// <returns>La entidad o <c>null</c> si no existe.</returns>
    T? ObtenerPorId(int id);

    /// <summary>Devuelve todas las entidades ordenadas por Id.</summary>
    IReadOnlyList<T> ObtenerTodos();

    /// <summary>Reemplaza la entidad que tiene el mismo Id.</summary>
    /// <returns><c>true</c> si la entidad existía.</returns>
    bool Actualizar(T entidad);

    /// <summary>Elimina la entidad con el Id indicado.</summary>
    /// <returns><c>true</c> si la entidad existía.</returns>
    bool Eliminar(int id);
}
