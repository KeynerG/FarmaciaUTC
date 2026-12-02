
using FarmaciaUTC.Entidades;

namespace FarmaciaUTC.Negocio.Dtos;

public class ProductoDto
{
    public int Id{ get; set; }
    public string Codigo{ get; set; }=string.Empty;
    public string Nombre{ get; set; }=string.Empty;
    public string Descripcion{ get; set; }=string.Empty;
    public decimal Precio{ get; set; }
    public int Stock{ get; set; }

    public string Tipo { get; set; } = string.Empty;
    public decimal TasaImpuesto { get; set; }

    public string? PrincipioActivo { get; set; }
    public string? Concentracion { get; set; }
    public string? Presentacion { get; set; }
    public string? Laboratorio { get; set; }
    public CondicionVenta? Condicion { get; set; }
    public DateTime? FechaVencimiento { get; set; }

    public string? Marca { get; set; }
    public string? Categoria { get; set; }
}

