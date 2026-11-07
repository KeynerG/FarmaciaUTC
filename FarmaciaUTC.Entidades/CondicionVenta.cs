namespace FarmaciaUTC.Entidades;

/// <summary>
/// Condición de venta de un medicamento.
/// </summary>
public enum CondicionVenta
{
    /// <summary>Venta libre, no requiere receta.</summary>
    Libre = 0,

    /// <summary>Requiere receta médica.</summary>
    BajoReceta = 1,

    /// <summary>Medicamento controlado: requiere receta y control especial.</summary>
    Controlado = 2
}
