using System.Text.Json.Serialization;

namespace FarmaciaUTC.Entidades;

/// <summary>
/// Medicamento: paga IVA reducido (2 %), tiene fecha de vencimiento y
/// puede requerir receta según su <see cref="CondicionVenta"/>.
/// </summary>
public class Medicamento : Producto
{
    /// <summary>Tasa de IVA de los medicamentos en Costa Rica (2 %).</summary>
    public const decimal TasaIvaMedicamentos = 0.02m;

    /// <summary>Principio activo (por ejemplo "Ibuprofeno").</summary>
    public string PrincipioActivo { get; set; } = string.Empty;

    /// <summary>Concentración (por ejemplo "400 mg").</summary>
    public string Concentracion { get; set; } = string.Empty;

    /// <summary>Presentación (por ejemplo "Tabletas x 10").</summary>
    public string Presentacion { get; set; } = string.Empty;

    /// <summary>Laboratorio fabricante.</summary>
    public string Laboratorio { get; set; } = string.Empty;

    /// <summary>Condición de venta (libre, bajo receta o controlado).</summary>
    public CondicionVenta Condicion { get; set; } = CondicionVenta.Libre;

    /// <summary>Fecha de vencimiento del lote en inventario.</summary>
    public DateTime FechaVencimiento { get; set; }

    /// <inheritdoc />
    [JsonIgnore]
    public override decimal TasaImpuesto => TasaIvaMedicamentos;

    /// <inheritdoc />
    [JsonIgnore]
    public override string Tipo => "Medicamento";

    /// <summary>Indica si el medicamento requiere receta para venderse.</summary>
    public bool RequiereReceta() => Condicion != CondicionVenta.Libre;

    /// <summary>Indica si el medicamento ya venció (antes de hoy).</summary>
    public bool EstaVencido() => FechaVencimiento.Date < DateTime.Today;

    /// <summary>Días que faltan para el vencimiento (negativo si ya venció).</summary>
    public int DiasParaVencer() => (FechaVencimiento.Date - DateTime.Today).Days;

    /// <summary>Un medicamento vencido no se puede vender.</summary>
    public override bool PuedeVenderse() => !EstaVencido();

    /// <inheritdoc />
    public override IReadOnlyList<string> ObtenerErrores()
    {
        var errores = base.ObtenerErrores().ToList();

        if (string.IsNullOrWhiteSpace(PrincipioActivo))
            errores.Add("El principio activo es obligatorio.");
        else if (PrincipioActivo.Length > 100)
            errores.Add("El principio activo no puede superar los 100 caracteres.");

        if (Concentracion is not null && Concentracion.Length > 50)
            errores.Add("La concentración no puede superar los 50 caracteres.");

        if (Presentacion is not null && Presentacion.Length > 100)
            errores.Add("La presentación no puede superar los 100 caracteres.");

        if (Laboratorio is not null && Laboratorio.Length > 100)
            errores.Add("El laboratorio no puede superar los 100 caracteres.");

        if (FechaVencimiento == default)
            errores.Add("La fecha de vencimiento es obligatoria.");
        if (!Enum.IsDefined(Condicion))
            errores.Add("La condición de venta no es válida.");

        return errores;
    }
}
