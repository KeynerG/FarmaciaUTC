using System.Text.Json.Serialization;

namespace FarmaciaUTC.Entidades;

/// <summary>
/// Clase base abstracta de todas las entidades del sistema.
/// Define el identificador común y el contrato de validación.
/// </summary>
public abstract class EntidadBase
{
    /// <summary>Identificador único de la entidad (lo asigna el repositorio).</summary>
    public int Id { get; set; }

    /// <summary>
    /// Devuelve la lista de errores de validación de la entidad.
    /// Una lista vacía significa que la entidad es válida.
    /// </summary>
    /// <returns>Mensajes de error encontrados.</returns>
    public abstract IReadOnlyList<string> ObtenerErrores();

    /// <summary>Indica si la entidad no tiene errores de validación.</summary>
    [JsonIgnore]
    public bool EsValida => ObtenerErrores().Count == 0;

    /// <summary>
    /// Verifica que la entidad sea válida.
    /// </summary>
    /// <exception cref="ArgumentException">Si la entidad tiene uno o más errores.</exception>
    public void AsegurarValida()
    {
        var errores = ObtenerErrores();
        if (errores.Count > 0)
        {
            throw new ArgumentException(string.Join(Environment.NewLine, errores));
        }
    }
}
