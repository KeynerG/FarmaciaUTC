namespace FarmaciaUTC.Entidades.Excepciones;

/// <summary>Error cuando los datos de una entidad no cumplen sus reglas de validación.</summary>
public class ValidacionException : Exception
{
    /// <summary>Lista detallada de errores encontrados.</summary>
    public IReadOnlyList<string> Errores { get; }

    /// <summary>Crea la excepción con mensaje genérico.</summary>
    public ValidacionException() : base("Se encontraron errores de validación en la entidad.") =>
        Errores = Array.Empty<string>();

    /// <summary>Crea la excepción con un mensaje específico.</summary>
    public ValidacionException(string mensaje) : base(mensaje) =>
        Errores = string.IsNullOrWhiteSpace(mensaje) ? Array.Empty<string>() : [mensaje];

    /// <summary>Crea la excepción con mensaje y causa interna.</summary>
    public ValidacionException(string mensaje, Exception innerException) : base(mensaje, innerException) =>
        Errores = string.IsNullOrWhiteSpace(mensaje) ? Array.Empty<string>() : [mensaje];

    /// <summary>Crea la excepción a partir de una lista de errores.</summary>
    public ValidacionException(IReadOnlyList<string> errores)
        : base(string.Join(Environment.NewLine, errores ?? Array.Empty<string>())) =>
        Errores = errores ?? Array.Empty<string>();

    /// <summary>Crea la excepción a partir de una colección de errores.</summary>
    public ValidacionException(IEnumerable<string> errores) : this((errores ?? Array.Empty<string>()).ToList()) { }
}

/// <summary>Error cuando una venta incluye medicamentos Rx y falta la receta médica.</summary>
public class RecetaRequeridaException : ValidacionException
{
    /// <summary>Crea la excepción con mensaje por defecto.</summary>
    public RecetaRequeridaException() : base("La venta incluye medicamentos bajo receta o controlados: debe registrar una receta médica válida.") { }
    /// <summary>Crea la excepción con mensaje específico.</summary>
    public RecetaRequeridaException(string mensaje) : base(mensaje) { }
    /// <summary>Crea la excepción con mensaje y causa interna.</summary>
    public RecetaRequeridaException(string mensaje, Exception innerException) : base(mensaje, innerException) { }
}

/// <summary>Error cuando la cantidad solicitada supera el stock disponible.</summary>
public class StockInsuficienteException : Exception
{
    /// <summary>Producto afectado.</summary>
    public string? NombreProducto { get; }
    /// <summary>Unidades disponibles.</summary>
    public int? Disponible { get; }
    /// <summary>Unidades solicitadas.</summary>
    public int? Solicitado { get; }

    /// <summary>Crea la excepción con mensaje genérico.</summary>
    public StockInsuficienteException() : base("Stock insuficiente para realizar la operación.") { }
    /// <summary>Crea la excepción con mensaje específico.</summary>
    public StockInsuficienteException(string mensaje) : base(mensaje) { }
    /// <summary>Crea la excepción con mensaje y causa interna.</summary>
    public StockInsuficienteException(string mensaje, Exception innerException) : base(mensaje, innerException) { }

    /// <summary>Crea la excepción detallando producto, disponible y solicitado.</summary>
    public StockInsuficienteException(string nombreProducto, int disponible, int solicitado)
        : base($"Stock insuficiente para '{nombreProducto}'. Disponible: {disponible}, solicitado: {solicitado}.")
    {
        NombreProducto = nombreProducto;
        Disponible = disponible;
        Solicitado = solicitado;
    }
}

/// <summary>Error cuando se intenta vender un medicamento cuya fecha de vencimiento ya expiró.</summary>
public class MedicamentoVencidoException : Exception
{
    /// <summary>Nombre del medicamento vencido.</summary>
    public string? NombreMedicamento { get; }
    /// <summary>Fecha en que venció.</summary>
    public DateTime? FechaVencimiento { get; }

    /// <summary>Crea la excepción con mensaje genérico.</summary>
    public MedicamentoVencidoException() : base("El medicamento está vencido y no se puede vender.") { }
    /// <summary>Crea la excepción con mensaje específico.</summary>
    public MedicamentoVencidoException(string mensaje) : base(mensaje) { }
    /// <summary>Crea la excepción con mensaje y causa interna.</summary>
    public MedicamentoVencidoException(string mensaje, Exception innerException) : base(mensaje, innerException) { }

    /// <summary>Crea la excepción indicando medicamento y fecha de vencimiento.</summary>
    public MedicamentoVencidoException(string nombreMedicamento, DateTime fechaVencimiento)
        : base($"'{nombreMedicamento}' no se puede vender: está vencido (venció el {fechaVencimiento:dd/MM/yyyy}).")
    {
        NombreMedicamento = nombreMedicamento;
        FechaVencimiento = fechaVencimiento;
    }
}
