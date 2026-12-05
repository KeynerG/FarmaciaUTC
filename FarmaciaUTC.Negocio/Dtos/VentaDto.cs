namespace FarmaciaUTC.Negocio.Dtos;

/// <summary>DTO con los datos completos de una venta y sus detalles.</summary>
public class VentaDto
{
    /// <summary>Identificador de la venta.</summary>
    public int Id { get; set; }
    /// <summary>Fecha y hora de emisión.</summary>
    public DateTime Fecha { get; set; }
    /// <summary>Identificador del cliente.</summary>
    public int ClienteId { get; set; }
    /// <summary>Nombre del cliente.</summary>
    public string NombreCliente { get; set; } = string.Empty;
    /// <summary>Número de comprobante.</summary>
    public string NumeroComprobante { get; set; } = string.Empty;
    /// <summary>Número de receta (si aplica).</summary>
    public string? NumeroReceta { get; set; }
    /// <summary>Nombre del médico (si aplica).</summary>
    public string? NombreMedico { get; set; }
    /// <summary>Código del médico (si aplica).</summary>
    public string? CodigoMedico { get; set; }
    /// <summary>Fecha de emisión de la receta (si aplica).</summary>
    public DateTime? FechaEmisionReceta { get; set; }
    /// <summary>Días de vigencia de la receta (si aplica).</summary>
    public int? DiasVigenciaReceta { get; set; }
    /// <summary>Líneas de detalle de la venta.</summary>
    public List<DetalleVentaDto> Detalles { get; set; } = new();
    /// <summary>Subtotal de la venta.</summary>
    public decimal Subtotal { get; set; }
    /// <summary>Impuesto total de la venta.</summary>
    public decimal Impuesto { get; set; }
    /// <summary>Monto total de la venta.</summary>
    public decimal Total { get; set; }
}
