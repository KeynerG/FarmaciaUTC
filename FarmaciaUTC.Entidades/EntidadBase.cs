using FarmaciaUTC.Entidades.Excepciones;

namespace FarmaciaUTC.Entidades;

/// <summary>
/// Clase base abstracta para todas las entidades.
/// Define el identificador (Id) y el mecanismo común de validación.
/// </summary>
public abstract class EntidadBase
{
    /// <summary>Identificador único asignado por MySQL (AUTO_INCREMENT).</summary>
    public int Id { get; set; }

    /// <summary>Devuelve la lista de errores encontrados; si está vacía, la entidad es válida.</summary>
    public abstract IReadOnlyList<string> ObtenerErrores();

    /// <summary>Indica si la entidad cumple todas sus validaciones.</summary>
    public bool EsValida => ObtenerErrores().Count == 0;

    /// <summary>Lanza <see cref="ValidacionException"/> si la entidad tiene algún error.</summary>
    public virtual void AsegurarValida()
    {
        var errores = ObtenerErrores();
        if (errores.Count > 0)
            throw new ValidacionException(errores);
    }
}
