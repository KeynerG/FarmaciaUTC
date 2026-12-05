using FarmaciaUTC.Entidades;
using FarmaciaUTC.Negocio.Dtos;

namespace FarmaciaUTC.Negocio.Mapeadores;

/// <summary>Convierte entre <see cref="Venta"/> y <see cref="VentaDto"/>.</summary>
public static class VentaMapper
{
    /// <summary>Convierte una entidad <see cref="Venta"/> a su DTO.</summary>
    public static VentaDto MapearADto(Venta venta) => new()
    {
        Id = venta.Id,
        Fecha = venta.Fecha,
        ClienteId = venta.ClienteId,
        NombreCliente = venta.NombreCliente,
        NumeroComprobante = venta.NumeroComprobante,
        NumeroReceta = venta.Receta?.Numero,
        NombreMedico = venta.Receta?.NombreMedico,
        CodigoMedico = venta.Receta?.CodigoMedico,
        FechaEmisionReceta = venta.Receta?.FechaEmision,
        DiasVigenciaReceta = venta.Receta != null ? Receta.DiasVigencia : null,
        Detalles = venta.Detalles.Select(DetalleVentaMapper.MapearADto).ToList(),
        Subtotal = venta.Subtotal,
        Impuesto = venta.Impuesto,
        Total = venta.Total
    };

    /// <summary>Reconstruye una entidad <see cref="Venta"/> desde su DTO.</summary>
    public static Venta MapearDesdeDto(VentaDto dto)
    {
        var venta = new Venta
        {
            Id = dto.Id,
            Fecha = dto.Fecha,
            ClienteId = dto.ClienteId,
            NombreCliente = dto.NombreCliente,
            NumeroComprobante = dto.NumeroComprobante
        };

        if (!string.IsNullOrWhiteSpace(dto.NumeroReceta))
        {
            venta.Receta = new Receta
            {
                Numero = dto.NumeroReceta,
                NombreMedico = dto.NombreMedico ?? string.Empty,
                CodigoMedico = dto.CodigoMedico ?? string.Empty,
                FechaEmision = dto.FechaEmisionReceta ?? DateTime.Today
            };
        }

        foreach (var detalleDto in dto.Detalles)
            venta.CargarDetalle(DetalleVentaMapper.MapearDesdeDto(detalleDto));

        return venta;
    }
}
