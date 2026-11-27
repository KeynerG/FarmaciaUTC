using FarmaciaUTC.Entidades.Utilidades;

namespace FarmaciaUTC.Entidades;

/// <summary>
/// Cliente de la farmacia.
/// Hereda nombre, teléfono, correo y su validación de <see cref="Persona"/>, y agrega la cédula.
/// </summary>
public class Cliente : Persona
{
    /// <summary>Cédula de identidad o DIMEX (de 9 a 12 dígitos; se permiten guiones).</summary>
    public string Cedula { get; set; } = string.Empty;

    /// <summary>Fecha en que se registró el cliente.</summary>
    public DateTime FechaRegistro { get; set; } = DateTime.Today;

    /// <inheritdoc />
    public override IReadOnlyList<string> ObtenerErrores()
    {
        var errores = base.ObtenerErrores().ToList();

        if (!Validaciones.EsCedulaValida(Cedula))
            errores.Add("La cédula no es válida (de 9 a 12 dígitos).");
        else if (Cedula.Length > 20)
            errores.Add("La cédula no puede superar los 20 caracteres.");

        return errores;
    }

    /// <summary>Representación corta del cliente para listados.</summary>
    public override string ToString() => $"[{Id}] {Nombre} - Céd. {Cedula} - {Telefono}";
}
