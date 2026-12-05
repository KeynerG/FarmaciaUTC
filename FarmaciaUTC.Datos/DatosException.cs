namespace FarmaciaUTC.Datos;

/// <summary>Excepción de la capa de datos para desacoplar errores de MySQL o archivos.</summary>
public class DatosException : Exception
{
    /// <summary>Crea una nueva instancia.</summary>
    public DatosException() : base("Ocurrió un error en la capa de datos.") { }
    /// <summary>Crea una nueva instancia con mensaje.</summary>
    public DatosException(string mensaje) : base(mensaje) { }
    /// <summary>Crea una nueva instancia con mensaje y causa interna.</summary>
    public DatosException(string mensaje, Exception innerException) : base(mensaje, innerException) { }
}
