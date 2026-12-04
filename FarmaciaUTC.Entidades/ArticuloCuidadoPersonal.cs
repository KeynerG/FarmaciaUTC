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
}
