using FarmaciaUTC.Entidades.Utilidades;

namespace FarmaciaUTC.Entidades;

/// <summary>
/// Clase base abstracta para las personas del sistema (clientes y, más adelante, usuarios).
/// Agrupa los datos de contacto comunes y su validación.
/// </summary>
public abstract class Persona : EntidadBase
{
    /// <summary>Nombre completo.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Número de teléfono (8 a 15 dígitos; se permiten espacios, guiones y "+").</summary>
    public string Telefono { get; set; } = string.Empty;

    /// <summary>Correo electrónico.</summary>
    public string Correo { get; set; } = string.Empty;

    /// <inheritdoc />
    public override IReadOnlyList<string> ObtenerErrores()
    {
        var errores = new List<string>();

        if (string.IsNullOrWhiteSpace(Nombre))
            errores.Add("El nombre es obligatorio.");
        else if (Nombre.Length > 100)
            errores.Add("El nombre no puede superar los 100 caracteres.");

        if (!Validaciones.EsTelefonoValido(Telefono))
            errores.Add("El teléfono no es válido (mínimo 8 dígitos).");
        else if (Telefono.Length > 20)
            errores.Add("El teléfono no puede superar los 20 caracteres.");

        if (!Validaciones.EsCorreoValido(Correo))
            errores.Add("El correo electrónico no es válido.");
        else if (Correo.Length > 100)
            errores.Add("El correo electrónico no puede superar los 100 caracteres.");

        return errores;
    }
}
