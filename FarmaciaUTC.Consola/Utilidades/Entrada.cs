using System.Globalization;

namespace FarmaciaUTC.Consola.Utilidades;

/// <summary>
/// Lectura validada de datos desde el teclado. Cada método repite la pregunta
/// hasta que el usuario escribe un valor válido.
/// </summary>
internal static class Entrada
{
    /// <summary>Lee un texto.</summary>
    /// <param name="etiqueta">Texto que se muestra al usuario.</param>
    /// <param name="obligatorio">Si es <c>true</c>, no acepta texto vacío.</param>
    /// <param name="valorActual">Valor que se conserva si el usuario presiona ENTER (para editar).</param>
    public static string Texto(string etiqueta, bool obligatorio = true, string? valorActual = null)
    {
        while (true)
        {
            Console.Write(valorActual is null ? $"{etiqueta}: " : $"{etiqueta} [{valorActual}]: ");

            var linea = Console.ReadLine();
            if (linea is null)
                Environment.Exit(0); // Se cerró la entrada estándar.

            var valor = linea.Trim();
            if (valor.Length == 0 && valorActual is not null)
                return valorActual;
            if (valor.Length > 0 || !obligatorio)
                return valor;

            Pantalla.Error("Este campo es obligatorio.");
        }
    }

    /// <summary>Lee un número entero dentro de un rango opcional.</summary>
    public static int Entero(string etiqueta, int? minimo = null, int? maximo = null, int? valorActual = null)
    {
        while (true)
        {
            var texto = Texto(etiqueta, true, valorActual?.ToString());
            if (int.TryParse(texto, out var numero) && EstaEnRango(numero, minimo, maximo))
                return numero;

            Pantalla.Error($"Ingrese un número entero{DescribirRango(minimo, maximo)}.");
        }
    }

    /// <summary>Lee un número decimal (acepta punto o coma como separador decimal).</summary>
    public static decimal Decimal(string etiqueta, decimal? minimo = null, decimal? valorActual = null)
    {
        while (true)
        {
            var texto = Texto(etiqueta, true, valorActual?.ToString(CultureInfo.InvariantCulture));
            var normalizado = texto.Replace(',', '.');

            if (decimal.TryParse(normalizado, NumberStyles.Number, CultureInfo.InvariantCulture, out var numero)
                && (minimo is null || numero >= minimo))
                return numero;

            Pantalla.Error(minimo is null ? "Ingrese un número válido." : $"Ingrese un número mayor o igual a {minimo}.");
        }
    }

    /// <summary>Lee una fecha con formato dd/MM/yyyy.</summary>
    public static DateTime Fecha(string etiqueta, DateTime? valorActual = null)
    {
        while (true)
        {
            var texto = Texto($"{etiqueta} (dd/MM/yyyy)", true, valorActual?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
            if (DateTime.TryParseExact(texto, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
                return fecha;

            Pantalla.Error("Fecha inválida. Use el formato dd/MM/yyyy, por ejemplo 15/10/2026.");
        }
    }

    /// <summary>Hace una pregunta de sí/no.</summary>
    public static bool Confirmar(string pregunta) =>
        Texto($"{pregunta} (s/n)").StartsWith("s", StringComparison.OrdinalIgnoreCase);

    private static bool EstaEnRango(int numero, int? minimo, int? maximo) =>
        (minimo is null || numero >= minimo) && (maximo is null || numero <= maximo);

    private static string DescribirRango(int? minimo, int? maximo) => (minimo, maximo) switch
    {
        (not null, not null) => $" entre {minimo} y {maximo}",
        (not null, null) => $" mayor o igual a {minimo}",
        (null, not null) => $" menor o igual a {maximo}",
        _ => string.Empty
    };
}
