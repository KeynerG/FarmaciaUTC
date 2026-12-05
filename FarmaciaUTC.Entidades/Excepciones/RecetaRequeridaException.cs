namespace FarmaciaUTC.Entidades.Excepciones;

/// <summary>Excepción lanzada cuando una venta requiere receta médica y no se proporcionó.</summary>
public class RecetaRequeridaException : ValidacionException
{
    /// <summary>Crea una nueva instancia.</summary>
    public RecetaRequeridaException() : base("La venta incluye medicamentos bajo receta o controlados: debe registrar una receta médica válida.") { }
    /// <summary>Crea una nueva instancia con mensaje.</summary>
    public RecetaRequeridaException(string mensaje) : base(mensaje) { }
    /// <summary>Crea una nueva instancia con mensaje y causa interna.</summary>
    public RecetaRequeridaException(string mensaje, Exception innerException) : base(mensaje, innerException) { }
}
