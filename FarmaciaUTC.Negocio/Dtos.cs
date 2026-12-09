using FarmaciaUTC.Entidades;

namespace FarmaciaUTC.Negocio.Dtos;

/// <summary>DTO con los datos planos de un cliente para pantalla o reportes.</summary>
public class ClienteDto
{
    /// <summary>Id del cliente.</summary>
    public int Id { get; set; }
    /// <summary>Cédula o DIMEX.</summary>
    public string Cedula { get; set; } = string.Empty;
    /// <summary>Nombre completo.</summary>
    public string Nombre { get; set; } = string.Empty;
    /// <summary>Teléfono.</summary>
    public string Telefono { get; set; } = string.Empty;
    /// <summary>Correo electrónico.</summary>
    public string Correo { get; set; } = string.Empty;
    /// <summary>Fecha de registro.</summary>
    public DateTime FechaRegistro { get; set; }
}

/// <summary>DTO con los datos de un producto (medicamento o cuidado personal).</summary>
public class ProductoDto
{
    /// <summary>Id del producto.</summary>
    public int Id { get; set; }
    /// <summary>Código único.</summary>
    public string Codigo { get; set; } = string.Empty;
    /// <summary>Nombre del producto.</summary>
    public string Nombre { get; set; } = string.Empty;
    /// <summary>Descripción opcional.</summary>
    public string Descripcion { get; set; } = string.Empty;
    /// <summary>Precio unitario sin IVA.</summary>
    public decimal Precio { get; set; }
    /// <summary>Unidades disponibles.</summary>
    public int Stock { get; set; }
    /// <summary>Tipo ("Medicamento" o "Cuidado personal").</summary>
    public string Tipo { get; set; } = string.Empty;
    /// <summary>Tasa de IVA.</summary>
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

/// <summary>DTO con una línea de detalle de una venta.</summary>
public class DetalleVentaDto
{
    /// <summary>Id del detalle.</summary>
    public int Id { get; set; }
    /// <summary>Id del producto.</summary>
    public int ProductoId { get; set; }
    /// <summary>Código del producto.</summary>
    public string CodigoProducto { get; set; } = string.Empty;
    /// <summary>Nombre del producto.</summary>
    public string NombreProducto { get; set; } = string.Empty;
    /// <summary>Cantidad vendida.</summary>
    public int Cantidad { get; set; }
    /// <summary>Precio unitario.</summary>
    public decimal PrecioUnitario { get; set; }
    /// <summary>Tasa de IVA.</summary>
    public decimal TasaImpuesto { get; set; }
    /// <summary>Indica si requería receta.</summary>
    public bool RequiereReceta { get; set; }
    /// <summary>Subtotal de la línea.</summary>
    public decimal Subtotal { get; set; }
    /// <summary>Impuesto de la línea.</summary>
    public decimal Impuesto { get; set; }
    /// <summary>Total de la línea.</summary>
    public decimal Total { get; set; }
}

/// <summary>DTO con la cabecera, receta opcional, detalles y totales de una venta.</summary>
public class VentaDto
{
    /// <summary>Id de la venta.</summary>
    public int Id { get; set; }
    /// <summary>Fecha y hora.</summary>
    public DateTime Fecha { get; set; }
    /// <summary>Id del cliente.</summary>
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
    /// <summary>Líneas de detalle.</summary>
    public List<DetalleVentaDto> Detalles { get; set; } = new();
    /// <summary>Subtotal general.</summary>
    public decimal Subtotal { get; set; }
    /// <summary>IVA total.</summary>
    public decimal Impuesto { get; set; }
    /// <summary>Total a pagar.</summary>
    public decimal Total { get; set; }
}
