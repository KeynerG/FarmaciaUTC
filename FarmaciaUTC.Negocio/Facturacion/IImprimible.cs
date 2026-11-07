namespace FarmaciaUTC.Negocio.Facturacion;

/// <summary>
/// Contrato para los objetos que pueden generar una representación en texto para imprimir.
/// </summary>
public interface IImprimible
{
    /// <summary>Genera el texto listo para mostrar o imprimir.</summary>
    string Imprimir();
}
