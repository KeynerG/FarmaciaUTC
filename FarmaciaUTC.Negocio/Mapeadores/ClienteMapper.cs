
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Negocio.Dtos;

namespace FarmaciaUTC.Negocio.Mapeadores;

public static class ClienteMapper
{
    public static ClienteDto MapearADto(Cliente cliente)
    {
        return new ClienteDto
        {
            Id = cliente.Id,
            Cedula = cliente.Cedula,
            Nombre = cliente.Nombre,
            Telefono = cliente.Telefono,
            Correo = cliente.Correo,
            FechaRegistro = cliente.FechaRegistro
        };
    }

    public static Cliente MapearDesdeDto(ClienteDto dto)
    {
        return new Cliente
        {
            Id = dto.Id,
            Cedula = dto.Cedula,
            Nombre = dto.Nombre,
            Telefono = dto.Telefono,
            Correo = dto.Correo,
            FechaRegistro = dto.FechaRegistro
        };
    }
}


