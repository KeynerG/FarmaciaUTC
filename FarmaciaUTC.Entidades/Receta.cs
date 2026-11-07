namespace FarmaciaUTC.Entidades;

/// <summary>
/// Receta médica que respalda la venta de medicamentos bajo receta o controlados.
/// </summary>
public class Receta : EntidadBase
{
    /// <summary>Días de vigencia de una receta desde su emisión.</summary>
    public const int DiasVigencia = 30;

    /// <summary>Número de la receta.</summary>
    public string Numero { get; set; } = string.Empty;

    /// <summary>Nombre del médico que la emitió.</summary>
    public string NombreMedico { get; set; } = string.Empty;

    /// <summary>Código del médico en el Colegio de Médicos.</summary>
    public string CodigoMedico { get; set; } = string.Empty;

    /// <summary>Fecha en que se emitió la receta.</summary>
    public DateTime FechaEmision { get; set; } = DateTime.Today;

    /// <summary>
    /// Indica si la receta es válida en la fecha indicada: no puede ser posterior a esa fecha
    /// ni tener más de <see cref="DiasVigencia"/> días.
    /// </summary>
    /// <param name="fecha">Fecha en que se quiere usar la receta.</param>
    public bool EstaVigente(DateTime fecha) =>
        fecha.Date >= FechaEmision.Date && fecha.Date <= FechaEmision.Date.AddDays(DiasVigencia);

    /// <inheritdoc />
    public override IReadOnlyList<string> ObtenerErrores()
    {
        var errores = new List<string>();

        if (string.IsNullOrWhiteSpace(Numero))
            errores.Add("El número de receta es obligatorio.");
        if (string.IsNullOrWhiteSpace(NombreMedico))
            errores.Add("El nombre del médico es obligatorio.");
        if (string.IsNullOrWhiteSpace(CodigoMedico))
            errores.Add("El código del médico es obligatorio.");

        return errores;
    }

    /// <summary>Representación corta de la receta.</summary>
    public override string ToString() => $"{Numero} - {NombreMedico} ({CodigoMedico}) del {FechaEmision:dd/MM/yyyy}";
}
