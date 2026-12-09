using System.Text;

namespace FarmaciaUTC.Datos;

/// <summary>
/// Excepción propia de la capa de datos para aislar errores de MySQL y no exponerlos en la interfaz.
/// </summary>
public class DatosException : Exception
{
    /// <summary>Crea la excepción con mensaje genérico.</summary>
    public DatosException() : base("Ocurrió un error en la capa de datos.") { }
    /// <summary>Crea la excepción con un mensaje descriptivo.</summary>
    public DatosException(string mensaje) : base(mensaje) { }
    /// <summary>Crea la excepción conservando el error original como causa interna.</summary>
    public DatosException(string mensaje, Exception innerException) : base(mensaje, innerException) { }
}

/// <summary>
/// Guarda en un archivo de texto (<c>errores.txt</c>) los errores inesperados con fecha y detalle.
/// </summary>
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

    /// <summary>Guarda el tipo, mensaje, pila de llamadas y causas internas de una excepción.</summary>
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

    /// <summary>Guarda un mensaje de error en texto plano.</summary>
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
        catch { /* Si falla el disco, no debe detener la aplicación. */ }
    }
}
