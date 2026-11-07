using System.Globalization;

namespace FarmaciaUTC.Entidades.Utilidades;

/// <summary>
/// Utilidades de formato para mostrar datos al usuario.
/// </summary>
public static class Formato
{
    /// <summary>Cultura de Costa Rica (moneda en colones, ₡).</summary>
    public static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-CR");

    /// <summary>Formatea un monto como moneda (por ejemplo "₡25 000,00").</summary>
    /// <param name="monto">Monto a formatear.</param>
    public static string Moneda(decimal monto) => monto.ToString("C2", Cultura);

    /// <summary>Recorta un texto al largo máximo indicado, agregando "…" si se corta.</summary>
    /// <param name="texto">Texto original.</param>
    /// <param name="largoMaximo">Cantidad máxima de caracteres.</param>
    public static string Recortar(string texto, int largoMaximo) =>
        texto.Length <= largoMaximo ? texto : texto[..(largoMaximo - 1)] + "…";
}
