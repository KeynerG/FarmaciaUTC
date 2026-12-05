namespace FarmaciaUTC.Negocio.Dtos;

/// <summary>DTO con los datos de un cliente para transferencia entre capas.</summary>
public class ClienteDto
{
    /// <summary>Identificador del cliente.</summary>
    public int Id { get; set; }
    /// <summary>Cédula de identidad o DIMEX.</summary>
    public string Cedula { get; set; } = string.Empty;
    /// <summary>Nombre completo.</summary>
    public string Nombre { get; set; } = string.Empty;
    /// <summary>Número de teléfono.</summary>
    public string Telefono { get; set; } = string.Empty;
    /// <summary>Correo electrónico.</summary>
    public string Correo { get; set; } = string.Empty;
    /// <summary>Fecha de registro.</summary>
    public DateTime FechaRegistro { get; set; }
}
