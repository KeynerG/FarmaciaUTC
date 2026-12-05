namespace FarmaciaUTC.Datos;

/// <summary>
/// Excepción lanzada cuando ocurre un error en la capa de datos o persistencia
/// (por ejemplo, fallo de conexión a MySQL o error al ejecutar una consulta).
/// Permite que las capas superiores no dependan directamente del proveedor de base de datos.
/// </summary>
public class DatosException : Exception
{
    /// <summary>Crea una nueva instancia de <see cref="DatosException"/>.</summary>
    public DatosException()
        : base("Ocurrió un error en la capa de datos.")
    {
    }

    /// <summary>Crea una nueva instancia con un mensaje específico.</summary>
    public DatosException(string mensaje)
        : base(mensaje)
    {
    }

    /// <summary>Crea una nueva instancia con un mensaje y una excepción interna.</summary>
    public DatosException(string mensaje, Exception innerException)
        : base(mensaje, innerException)
    {
    }
}
