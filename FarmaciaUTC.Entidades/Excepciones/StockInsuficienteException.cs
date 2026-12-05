namespace FarmaciaUTC.Entidades.Excepciones;

/// <summary>
/// Excepción lanzada cuando la cantidad solicitada de un producto excede el inventario disponible.
/// </summary>
public class StockInsuficienteException : Exception
{
    /// <summary>Nombre del producto afectado.</summary>
    public string? NombreProducto { get; }

    /// <summary>Unidades disponibles en inventario.</summary>
    public int? Disponible { get; }

    /// <summary>Unidades solicitadas en la operación.</summary>
    public int? Solicitado { get; }

    /// <summary>Crea una nueva instancia de <see cref="StockInsuficienteException"/>.</summary>
    public StockInsuficienteException()
        : base("Stock insuficiente para realizar la operación.")
    {
    }

    /// <summary>Crea una nueva instancia con un mensaje específico.</summary>
    public StockInsuficienteException(string mensaje)
        : base(mensaje)
    {
    }

    /// <summary>Crea una nueva instancia con un mensaje y una excepción interna.</summary>
    public StockInsuficienteException(string mensaje, Exception innerException)
        : base(mensaje, innerException)
    {
    }

    /// <summary>Crea una nueva instancia especificando el producto y las cantidades.</summary>
    public StockInsuficienteException(string nombreProducto, int disponible, int solicitado)
        : base($"Stock insuficiente para '{nombreProducto}'. Disponible: {disponible}, solicitado: {solicitado}.")
    {
        NombreProducto = nombreProducto;
        Disponible = disponible;
        Solicitado = solicitado;
    }
}
