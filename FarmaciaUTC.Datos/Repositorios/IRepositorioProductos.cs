using FarmaciaUTC.Entidades;

namespace FarmaciaUTC.Datos.Repositorios;

/// <summary>
/// Repositorio de productos, con búsqueda adicional por código.
/// </summary>
public interface IRepositorioProductos : IRepositorio<Producto>
{
    /// <summary>Busca un producto por su código (sin distinguir mayúsculas).</summary>
    /// <returns>El producto o <c>null</c> si no existe.</returns>
    Producto? ObtenerPorCodigo(string codigo);
}
