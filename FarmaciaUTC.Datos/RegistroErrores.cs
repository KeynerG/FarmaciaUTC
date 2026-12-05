using System.Text;

namespace FarmaciaUTC.Datos;

/// <summary>
/// Registra errores inesperados del sistema en un archivo de texto con fecha y detalle.
/// </summary>
public static class RegistroErrores
{
    private static readonly object _bloqueo = new();
    private static string _rutaArchivo = "errores.txt";

    /// <summary>
    /// Ruta del archivo de texto donde se registran los errores. Por defecto es "errores.txt".
    /// </summary>
    public static string RutaArchivo
    {
        get
        {
            lock (_bloqueo)
            {
                return _rutaArchivo;
            }
        }
        set
        {
            lock (_bloqueo)
            {
                _rutaArchivo = string.IsNullOrWhiteSpace(value) ? "errores.txt" : value;
            }
        }
    }

    /// <summary>
    /// Registra una excepción inesperada en el archivo de log con fecha y detalle completo.
    /// </summary>
    /// <param name="excepcion">Excepción ocurrida.</param>
    /// <param name="contexto">Información o contexto adicional de la operación.</param>
    public static void Registrar(Exception excepcion, string? contexto = null)
    {
        if (excepcion is null)
            return;

        try
        {
            lock (_bloqueo)
            {
                var builder = new StringBuilder();
                builder.AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] ERROR INESPERADO");

                if (!string.IsNullOrWhiteSpace(contexto))
                    builder.AppendLine($"Contexto: {contexto}");

                builder.AppendLine($"Tipo: {excepcion.GetType().FullName}");
                builder.AppendLine($"Mensaje: {excepcion.Message}");

                if (!string.IsNullOrWhiteSpace(excepcion.StackTrace))
                {
                    builder.AppendLine("Pila de llamadas:");
                    builder.AppendLine(excepcion.StackTrace);
                }

                var interna = excepcion.InnerException;
                while (interna is not null)
                {
                    builder.AppendLine($"  --> Causa interna [{interna.GetType().FullName}]: {interna.Message}");
                    if (!string.IsNullOrWhiteSpace(interna.StackTrace))
                    {
                        builder.AppendLine("  Pila interna:");
                        builder.AppendLine(interna.StackTrace);
                    }
                    interna = interna.InnerException;
                }

                builder.AppendLine(new string('-', 70));

                File.AppendAllText(_rutaArchivo, builder.ToString(), Encoding.UTF8);
            }
        }
        catch
        {
            // El registro de errores no debe interrumpir el flujo principal de la aplicación.
        }
    }

    /// <summary>
    /// Registra un mensaje de error inesperado en el archivo de log con fecha y detalle.
    /// </summary>
    /// <param name="mensaje">Mensaje de error.</param>
    /// <param name="contexto">Información o contexto adicional de la operación.</param>
    public static void Registrar(string mensaje, string? contexto = null)
    {
        if (string.IsNullOrWhiteSpace(mensaje))
            return;

        try
        {
            lock (_bloqueo)
            {
                var builder = new StringBuilder();
                builder.AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] ERROR INESPERADO");

                if (!string.IsNullOrWhiteSpace(contexto))
                    builder.AppendLine($"Contexto: {contexto}");

                builder.AppendLine($"Detalle: {mensaje}");
                builder.AppendLine(new string('-', 70));

                File.AppendAllText(_rutaArchivo, builder.ToString(), Encoding.UTF8);
            }
        }
        catch
        {
            // El registro de errores no debe interrumpir el flujo principal de la aplicación.
        }
    }
}
