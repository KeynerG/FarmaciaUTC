namespace FarmaciaUTC.Negocio.Dtos;

/// <summary>DTO con una línea de detalle de una venta.</summary>
public class DetalleVentaDto
{
    /// <summary>Identificador del detalle.</summary>
    public int Id { get; set; }
    /// <summary>Identificador del producto.</summary>
    public int ProductoId { get; set; }
    /// <summary>Código del producto.</summary>
    public string CodigoProducto { get; set; } = string.Empty;
    /// <summary>Nombre del producto.</summary>
    public string NombreProducto { get; set; } = string.Empty;
    /// <summary>Cantidad vendida.</summary>
    public int Cantidad { get; set; }
    /// <summary>Precio unitario sin IVA.</summary>
    public decimal PrecioUnitario { get; set; }
    /// <summary>Tasa de impuesto aplicada.</summary>
    public decimal TasaImpuesto { get; set; }
    /// <summary>Indica si requería receta.</summary>
    public bool RequiereReceta { get; set; }
    /// <summary>Subtotal de la línea.</summary>
    public decimal Subtotal { get; set; }
    /// <summary>Monto de impuesto de la línea.</summary>
    public decimal Impuesto { get; set; }
    /// <summary>Total de la línea.</summary>
    public decimal Total { get; set; }
}
