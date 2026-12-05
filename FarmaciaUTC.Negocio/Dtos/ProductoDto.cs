using FarmaciaUTC.Entidades;

namespace FarmaciaUTC.Negocio.Dtos;

/// <summary>DTO con los datos de un producto (medicamento o cuidado personal).</summary>
public class ProductoDto
{
    /// <summary>Identificador del producto.</summary>
    public int Id { get; set; }
    /// <summary>Código único.</summary>
    public string Codigo { get; set; } = string.Empty;
    /// <summary>Nombre del producto.</summary>
    public string Nombre { get; set; } = string.Empty;
    /// <summary>Descripción opcional.</summary>
    public string Descripcion { get; set; } = string.Empty;
    /// <summary>Precio sin IVA.</summary>
    public decimal Precio { get; set; }
    /// <summary>Unidades en inventario.</summary>
    public int Stock { get; set; }
    /// <summary>Tipo de producto ("Medicamento" o "Cuidado personal").</summary>
    public string Tipo { get; set; } = string.Empty;
    /// <summary>Tasa de IVA correspondiente.</summary>
    public decimal TasaImpuesto { get; set; }
    /// <summary>Principio activo (solo medicamentos).</summary>
    public string? PrincipioActivo { get; set; }
    /// <summary>Concentración (solo medicamentos).</summary>
    public string? Concentracion { get; set; }
    /// <summary>Presentación (solo medicamentos).</summary>
    public string? Presentacion { get; set; }
    /// <summary>Laboratorio (solo medicamentos).</summary>
    public string? Laboratorio { get; set; }
    /// <summary>Condición de venta (solo medicamentos).</summary>
    public CondicionVenta? Condicion { get; set; }
    /// <summary>Fecha de vencimiento (solo medicamentos).</summary>
    public DateTime? FechaVencimiento { get; set; }
    /// <summary>Marca (solo cuidado personal).</summary>
    public string? Marca { get; set; }
    /// <summary>Categoría (solo cuidado personal).</summary>
    public string? Categoria { get; set; }
}
