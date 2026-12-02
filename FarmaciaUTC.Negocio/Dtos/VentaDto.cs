
namespace FarmaciaUTC.Negocio.Dtos;
public class VentaDto
{
    public int Id { get; set; }
    public DateTime Fecha { get; set; }
    public int ClienteId { get; set; }
    public string NombreCliente { get; set; } = string.Empty;
    public string NumeroComprobante { get; set; } = string.Empty;
    public string? NumeroReceta { get; set; }
    public string? NombreMedico { get; set; }
    public string? CodigoMedico { get; set; }
    public DateTime? FechaEmisionReceta { get; set; }
    public int? DiasVigenciaReceta { get; set; }
    public List<DetalleVentaDto> Detalles { get; set; } = new();
    public decimal Subtotal { get; set; }
    public decimal Impuesto { get; set; }
    public decimal Total { get; set; }
}

