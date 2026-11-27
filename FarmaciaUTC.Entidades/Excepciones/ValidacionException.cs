namespace FarmaciaUTC.Entidades.Excepciones;

/// <summary>
/// Excepción lanzada cuando los datos de una entidad no superan las validaciones requeridas.
/// </summary>
public class ValidacionException : Exception
{
    /// <summary>
    /// Lista de errores de validación encontrados.
    /// </summary>
    public IReadOnlyList<string> Errores { get; }

    /// <summary>Crea una nueva instancia de <see cref="ValidacionException"/>.</summary>
    public ValidacionException()
        : base("Se encontraron errores de validación en la entidad.")
    {
        Errores = Array.Empty<string>();
    }

    /// <summary>Crea una nueva instancia con un mensaje específico.</summary>
    public ValidacionException(string mensaje)
        : base(mensaje)
    {
        Errores = string.IsNullOrWhiteSpace(mensaje) ? Array.Empty<string>() : new[] { mensaje };
    }

    /// <summary>Crea una nueva instancia con un mensaje y una excepción interna.</summary>
    public ValidacionException(string mensaje, Exception innerException)
        : base(mensaje, innerException)
    {
        Errores = string.IsNullOrWhiteSpace(mensaje) ? Array.Empty<string>() : new[] { mensaje };
    }

    /// <summary>Crea una nueva instancia a partir de una lista de errores.</summary>
    public ValidacionException(IReadOnlyList<string> errores)
        : base(string.Join(Environment.NewLine, errores ?? Array.Empty<string>()))
    {
        Errores = errores ?? Array.Empty<string>();
    }

    /// <summary>Crea una nueva instancia a partir de una colección de errores.</summary>
    public ValidacionException(IEnumerable<string> errores)
        : this((errores ?? Array.Empty<string>()).ToList())
    {
    }
}
