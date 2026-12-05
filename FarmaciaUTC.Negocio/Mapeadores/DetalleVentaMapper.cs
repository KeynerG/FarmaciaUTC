using FarmaciaUTC.Entidades;
using FarmaciaUTC.Negocio.Dtos;

namespace FarmaciaUTC.Negocio.Mapeadores;

/// <summary>Convierte entre <see cref="DetalleVenta"/> y <see cref="DetalleVentaDto"/>.</summary>
public static class DetalleVentaMapper
{
    /// <summary>Convierte una entidad <see cref="DetalleVenta"/> a su DTO.</summary>
    public static DetalleVentaDto MapearADto(DetalleVenta detalle) => new()
    {
        Id = detalle.Id,
        ProductoId = detalle.ProductoId,
        CodigoProducto = detalle.CodigoProducto,
        NombreProducto = detalle.NombreProducto,
        Cantidad = detalle.Cantidad,
        PrecioUnitario = detalle.PrecioUnitario,
        TasaImpuesto = detalle.TasaImpuesto,
        RequiereReceta = detalle.RequiereReceta,
        Subtotal = detalle.Subtotal,
        Impuesto = detalle.Impuesto,
        Total = detalle.Total
    };

    /// <summary>Reconstruye una entidad <see cref="DetalleVenta"/> desde su DTO.</summary>
    public static DetalleVenta MapearDesdeDto(DetalleVentaDto dto) => new()
    {
        Id = dto.Id,
        ProductoId = dto.ProductoId,
        CodigoProducto = dto.CodigoProducto,
        NombreProducto = dto.NombreProducto,
        Cantidad = dto.Cantidad,
        PrecioUnitario = dto.PrecioUnitario,
        TasaImpuesto = dto.TasaImpuesto,
        RequiereReceta = dto.RequiereReceta
    };
}
