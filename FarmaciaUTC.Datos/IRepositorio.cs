using FarmaciaUTC.Entidades;

namespace FarmaciaUTC.Datos.Repositorios;

/// <summary>
/// Contrato genérico de acceso a datos (CRUD) que implementan los DAO de MySQL.
/// </summary>
public interface IRepositorio<T> where T : EntidadBase
{
    /// <summary>Inserta la entidad y le asigna el Id generado por la base de datos.</summary>
    T Agregar(T entidad);

    /// <summary>Busca una entidad por su Id (devuelve <c>null</c> si no existe).</summary>
    T? ObtenerPorId(int id);

    /// <summary>Devuelve todas las entidades ordenadas por Id.</summary>
    IReadOnlyList<T> ObtenerTodos();

    /// <summary>Actualiza una entidad existente; devuelve <c>true</c> si existía.</summary>
    bool Actualizar(T entidad);

    /// <summary>Elimina la entidad por Id; devuelve <c>true</c> si existía.</summary>
    bool Eliminar(int id);
}

/// <summary>
/// Contrato de repositorio para productos; agrega búsqueda directa por código único.
/// </summary>
public interface IRepositorioProductos : IRepositorio<Producto>
{
    /// <summary>Busca un producto por su código (sin distinguir mayúsculas).</summary>
    Producto? ObtenerPorCodigo(string codigo);
}
