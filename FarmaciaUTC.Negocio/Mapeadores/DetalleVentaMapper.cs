
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Negocio.Dtos;

namespace FarmaciaUTC.Negocio.Mapeadores;

public static class DetalleVentaMapper
{
    public static DetalleVentaDto MapearADto(DetalleVenta detalle)
    {
        return new DetalleVentaDto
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
    }
    public static DetalleVenta MapearDesdeDto(DetalleVentaDto dto)
    {
        return new DetalleVenta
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
}

