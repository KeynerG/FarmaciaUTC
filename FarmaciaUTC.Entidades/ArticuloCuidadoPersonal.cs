using System.Text.Json.Serialization;

namespace FarmaciaUTC.Entidades;

/// <summary>
/// Artículo de cuidado personal, higiene o bebé (bloqueador, alcohol en gel, pañales…).
/// Paga la tarifa general de IVA (13 %).
/// </summary>
public class ArticuloCuidadoPersonal : Producto
{
    /// <summary>Tasa general de IVA en Costa Rica (13 %).</summary>
    public const decimal TasaIvaGeneral = 0.13m;

    /// <summary>Marca del artículo.</summary>
    public string Marca { get; set; } = string.Empty;

    /// <summary>Categoría (por ejemplo "Higiene", "Bebé", "Protección solar").</summary>
    public string Categoria { get; set; } = string.Empty;

    /// <inheritdoc />
    [JsonIgnore]
    public override decimal TasaImpuesto => TasaIvaGeneral;

    /// <inheritdoc />
    [JsonIgnore]
    public override string Tipo => "Cuidado personal";

    /// <inheritdoc />
    public override IReadOnlyList<string> ObtenerErrores()
    {
        var errores = base.ObtenerErrores().ToList();

        if (Marca is not null && Marca.Length > 100)
            errores.Add("La marca no puede superar los 100 caracteres.");

        if (Categoria is not null && Categoria.Length > 100)
            errores.Add("La categoría no puede superar los 100 caracteres.");

        return errores;
    }
}
