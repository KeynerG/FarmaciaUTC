namespace FarmaciaUTC.Entidades.Excepciones;

/// <summary>Excepción lanzada cuando la cantidad solicitada supera el stock disponible.</summary>
public class StockInsuficienteException : Exception
{
    /// <summary>Nombre del producto afectado.</summary>
    public string? NombreProducto { get; }
    /// <summary>Unidades disponibles.</summary>
    public int? Disponible { get; }
    /// <summary>Unidades solicitadas.</summary>
    public int? Solicitado { get; }

    /// <summary>Crea una nueva instancia.</summary>
    public StockInsuficienteException() : base("Stock insuficiente para realizar la operación.") { }
    /// <summary>Crea una nueva instancia con mensaje.</summary>
    public StockInsuficienteException(string mensaje) : base(mensaje) { }
    /// <summary>Crea una nueva instancia con mensaje y causa interna.</summary>
    public StockInsuficienteException(string mensaje, Exception innerException) : base(mensaje, innerException) { }

    /// <summary>Crea una nueva instancia detallando producto y cantidades.</summary>
    public StockInsuficienteException(string nombreProducto, int disponible, int solicitado)
        : base($"Stock insuficiente para '{nombreProducto}'. Disponible: {disponible}, solicitado: {solicitado}.")
    {
        NombreProducto = nombreProducto;
        Disponible = disponible;
        Solicitado = solicitado;
    }
}
