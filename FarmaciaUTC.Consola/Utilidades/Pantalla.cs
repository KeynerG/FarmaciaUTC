namespace FarmaciaUTC.Consola.Utilidades;

/// <summary>
/// Utilidades para mostrar títulos, mensajes y menús en la consola.
/// </summary>
internal static class Pantalla
{
    /// <summary>Limpia la pantalla y muestra un título.</summary>
    public static void Titulo(string titulo)
    {
        try
        {
            Console.Clear();
        }
        catch (IOException)
        {
            // La salida está redirigida (por ejemplo, a un archivo); no se puede limpiar.
        }

        var linea = new string('=', Math.Max(titulo.Length + 4, 40));
        Console.WriteLine(linea);
        Console.WriteLine($"  {titulo}");
        Console.WriteLine(linea);
    }

    /// <summary>Muestra un mensaje de éxito en verde.</summary>
    public static void Exito(string mensaje) => EnColor(ConsoleColor.Green, $"✔ {mensaje}");

    /// <summary>Muestra un mensaje de error en rojo.</summary>
    public static void Error(string mensaje) => EnColor(ConsoleColor.Red, $"✘ {mensaje}");

    /// <summary>Muestra un mensaje informativo en amarillo.</summary>
    public static void Info(string mensaje) => EnColor(ConsoleColor.Yellow, mensaje);

    /// <summary>Espera a que el usuario presione ENTER.</summary>
    public static void Pausa()
    {
        Console.WriteLine();
        Console.Write("Presione ENTER para continuar...");
        Console.ReadLine();
    }

    /// <summary>
    /// Muestra un menú numerado y devuelve la opción elegida (0 = volver/salir).
    /// </summary>
    /// <param name="titulo">Título del menú.</param>
    /// <param name="opciones">Opciones, numeradas desde 1.</param>
    /// <param name="textoCero">Texto de la opción 0.</param>
    public static int Menu(string titulo, string[] opciones, string textoCero = "Volver")
    {
        Titulo(titulo);
        for (var i = 0; i < opciones.Length; i++)
            Console.WriteLine($"  {i + 1}. {opciones[i]}");
        Console.WriteLine($"  0. {textoCero}");
        Console.WriteLine();

        return Entrada.Entero("Opción", 0, opciones.Length);
    }

    private static void EnColor(ConsoleColor color, string mensaje)
    {
        var anterior = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.WriteLine(mensaje);
        Console.ForegroundColor = anterior;
    }
}
