using FarmaciaUTC.Entidades;
using FarmaciaUTC.Negocio.Dtos;

namespace FarmaciaUTC.Negocio.Mapeadores;

/// <summary>Convierte entre <see cref="Cliente"/> y <see cref="ClienteDto"/>.</summary>
public static class ClienteMapper
{
    /// <summary>Convierte una entidad <see cref="Cliente"/> a su DTO.</summary>
    public static ClienteDto MapearADto(Cliente cliente) => new()
    {
        Id = cliente.Id,
        Cedula = cliente.Cedula,
        Nombre = cliente.Nombre,
        Telefono = cliente.Telefono,
        Correo = cliente.Correo,
        FechaRegistro = cliente.FechaRegistro
    };

    /// <summary>Reconstruye una entidad <see cref="Cliente"/> desde su DTO.</summary>
    public static Cliente MapearDesdeDto(ClienteDto dto) => new()
    {
        Id = dto.Id,
        Cedula = dto.Cedula,
        Nombre = dto.Nombre,
        Telefono = dto.Telefono,
        Correo = dto.Correo,
        FechaRegistro = dto.FechaRegistro
    };
}
