namespace FarmaciaUTC.Entidades.Excepciones;

/// <summary>Excepción lanzada cuando se intenta vender un medicamento vencido.</summary>
public class MedicamentoVencidoException : Exception
{
    /// <summary>Nombre del medicamento vencido.</summary>
    public string? NombreMedicamento { get; }
    /// <summary>Fecha de vencimiento del lote.</summary>
    public DateTime? FechaVencimiento { get; }

    /// <summary>Crea una nueva instancia.</summary>
    public MedicamentoVencidoException() : base("El medicamento está vencido y no se puede vender.") { }
    /// <summary>Crea una nueva instancia con mensaje.</summary>
    public MedicamentoVencidoException(string mensaje) : base(mensaje) { }
    /// <summary>Crea una nueva instancia con mensaje y causa interna.</summary>
    public MedicamentoVencidoException(string mensaje, Exception innerException) : base(mensaje, innerException) { }

    /// <summary>Crea una nueva instancia indicando medicamento y fecha de vencimiento.</summary>
    public MedicamentoVencidoException(string nombreMedicamento, DateTime fechaVencimiento)
        : base($"'{nombreMedicamento}' no se puede vender: está vencido (venció el {fechaVencimiento:dd/MM/yyyy}).")
    {
        NombreMedicamento = nombreMedicamento;
        FechaVencimiento = fechaVencimiento;
    }
}
