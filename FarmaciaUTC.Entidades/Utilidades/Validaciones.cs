using System.Text.RegularExpressions;

namespace FarmaciaUTC.Entidades.Utilidades;

/// <summary>
/// Validaciones reutilizables de formato de datos.
/// </summary>
public static class Validaciones
{
    private static readonly Regex PatronCorreo = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    /// <summary>Indica si el texto tiene formato de correo electrónico.</summary>
    /// <param name="correo">Correo a validar.</param>
    public static bool EsCorreoValido(string? correo) =>
        !string.IsNullOrWhiteSpace(correo) && PatronCorreo.IsMatch(correo.Trim());

    /// <summary>
    /// Indica si el texto es un teléfono válido: entre 8 y 15 dígitos,
    /// permitiendo espacios, guiones y un "+" inicial.
    /// </summary>
    /// <param name="telefono">Teléfono a validar.</param>
    public static bool EsTelefonoValido(string? telefono)
    {
        if (string.IsNullOrWhiteSpace(telefono))
            return false;

        var texto = telefono.Trim();
        if (texto.StartsWith('+'))
            texto = texto[1..];

        return ContarDigitos(texto, permitirEspacios: true) is >= 8 and <= 15;
    }

    /// <summary>
    /// Indica si el texto es una cédula válida: de 9 dígitos (cédula física, por ejemplo "1-1234-0567")
    /// a 12 dígitos (DIMEX), permitiendo guiones.
    /// </summary>
    /// <param name="cedula">Cédula a validar.</param>
    public static bool EsCedulaValida(string? cedula)
    {
        if (string.IsNullOrWhiteSpace(cedula))
            return false;

        return ContarDigitos(cedula.Trim(), permitirEspacios: false) is >= 9 and <= 12;
    }

    /// <summary>
    /// Cuenta los dígitos del texto. Devuelve -1 si contiene caracteres no permitidos
    /// (solo se aceptan dígitos, guiones y, opcionalmente, espacios).
    /// </summary>
    private static int ContarDigitos(string texto, bool permitirEspacios)
    {
        if (texto.Any(c => !char.IsDigit(c) && c != '-' && !(permitirEspacios && c == ' ')))
            return -1;

        return texto.Count(char.IsDigit);
    }
}
