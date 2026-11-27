namespace FarmaciaUTC.Entidades.Excepciones;

/// <summary>
/// Excepción lanzada cuando una venta contiene medicamentos bajo receta o controlados y no se ha proporcionado una receta médica válida.
/// </summary>
public class RecetaRequeridaException : ValidacionException
{
    /// <summary>Crea una nueva instancia de <see cref="RecetaRequeridaException"/>.</summary>
    public RecetaRequeridaException()
        : base("La venta incluye medicamentos bajo receta o controlados: debe registrar una receta médica válida.")
    {
    }

    /// <summary>Crea una nueva instancia con un mensaje específico.</summary>
    public RecetaRequeridaException(string mensaje)
        : base(mensaje)
    {
    }

    /// <summary>Crea una nueva instancia con un mensaje y una excepción interna.</summary>
    public RecetaRequeridaException(string mensaje, Exception innerException)
        : base(mensaje, innerException)
    {
    }
}
