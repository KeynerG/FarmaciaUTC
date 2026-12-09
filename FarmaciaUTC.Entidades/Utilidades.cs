using System.Globalization;
using System.Text.RegularExpressions;

namespace FarmaciaUTC.Entidades.Utilidades;

/// <summary>Utilidades de formato para mostrar montos en colones (₡) y textos cortos.</summary>
public static class Formato
{
    /// <summary>Configuración regional de Costa Rica.</summary>
    public static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-CR");

    /// <summary>Formatea un monto como moneda (por ejemplo "₡25 000,00").</summary>
    public static string Moneda(decimal monto) => monto.ToString("C2", Cultura);

    /// <summary>Acorta un texto si supera el largo máximo indicado.</summary>
    public static string Recortar(string texto, int largoMaximo) =>
        texto.Length <= largoMaximo ? texto : texto[..(largoMaximo - 1)] + "…";
}

/// <summary>Validaciones reutilizables de correo, teléfono y cédula.</summary>
public static class Validaciones
{
    private static readonly Regex PatronCorreo = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    /// <summary>Comprueba si el correo tiene formato básico válido (usuario@dominio.ext).</summary>
    public static bool EsCorreoValido(string? correo) =>
        !string.IsNullOrWhiteSpace(correo) && PatronCorreo.IsMatch(correo.Trim());

    /// <summary>Comprueba si el teléfono tiene entre 8 y 15 dígitos (permite espacios, guiones y "+").</summary>
    public static bool EsTelefonoValido(string? telefono)
    {
        if (string.IsNullOrWhiteSpace(telefono)) return false;
        var texto = telefono.Trim().TrimStart('+');
        return ContarDigitos(texto, permitirEspacios: true) is >= 8 and <= 15;
    }

    /// <summary>Comprueba si la cédula o DIMEX tiene entre 9 y 12 dígitos (permite guiones).</summary>
    public static bool EsCedulaValida(string? cedula) =>
        !string.IsNullOrWhiteSpace(cedula) && ContarDigitos(cedula.Trim(), permitirEspacios: false) is >= 9 and <= 12;

    private static int ContarDigitos(string texto, bool permitirEspacios) =>
        texto.Any(c => !char.IsDigit(c) && c != '-' && !(permitirEspacios && c == ' '))
            ? -1
            : texto.Count(char.IsDigit);
}
