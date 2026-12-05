using System.Text;

namespace FarmaciaUTC.Datos;

/// <summary>Registra errores inesperados del sistema en un archivo de texto con fecha y detalle.</summary>
public static class RegistroErrores
{
    private static readonly object _bloqueo = new();
    private static string _rutaArchivo = "errores.txt";

    /// <summary>Ruta del archivo de log (por defecto <c>errores.txt</c>).</summary>
    public static string RutaArchivo
    {
        get { lock (_bloqueo) return _rutaArchivo; }
        set { lock (_bloqueo) _rutaArchivo = string.IsNullOrWhiteSpace(value) ? "errores.txt" : value; }
    }

    /// <summary>Registra una excepción inesperada con su contexto y pila de llamadas.</summary>
    public static void Registrar(Exception excepcion, string? contexto = null)
    {
        if (excepcion is null) return;

        var sb = new StringBuilder();
        sb.AppendLine($"Tipo: {excepcion.GetType().FullName}");
        sb.AppendLine($"Mensaje: {excepcion.Message}");
        if (!string.IsNullOrWhiteSpace(excepcion.StackTrace))
            sb.AppendLine($"Pila de llamadas:\n{excepcion.StackTrace}");

        for (var inner = excepcion.InnerException; inner is not null; inner = inner.InnerException)
            sb.AppendLine($"  --> Causa interna [{inner.GetType().FullName}]: {inner.Message}");

        EscribirBloque(sb.ToString(), contexto);
    }

    /// <summary>Registra un mensaje de error inesperado.</summary>
    public static void Registrar(string mensaje, string? contexto = null)
    {
        if (!string.IsNullOrWhiteSpace(mensaje))
            EscribirBloque($"Detalle: {mensaje}", contexto);
    }

    private static void EscribirBloque(string cuerpo, string? contexto)
    {
        try
        {
            lock (_bloqueo)
            {
                var encabezado = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] ERROR INESPERADO" +
                                 (string.IsNullOrWhiteSpace(contexto) ? "" : $"{Environment.NewLine}Contexto: {contexto}");
                File.AppendAllText(_rutaArchivo, $"{encabezado}{Environment.NewLine}{cuerpo}{Environment.NewLine}{new string('-', 70)}{Environment.NewLine}", Encoding.UTF8);
            }
        }
        catch { /* No interrumpir el flujo principal si falla el log. */ }
    }
}
