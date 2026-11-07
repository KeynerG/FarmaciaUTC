using FarmaciaUTC.Entidades;

namespace FarmaciaUTC.Negocio.Facturacion;

/// <summary>
/// Proforma (cotización): muestra los mismos montos que una factura,
/// pero no registra la venta ni descuenta inventario.
/// </summary>
public class Proforma : Comprobante
{
    /// <summary>Crea una proforma para la venta indicada.</summary>
    /// <param name="venta">Venta cotizada.</param>
    /// <param name="diasValidez">Días durante los que la proforma es válida.</param>
    public Proforma(Venta venta, int diasValidez = 15) : base(venta)
    {
        if (diasValidez <= 0)
            throw new ArgumentOutOfRangeException(nameof(diasValidez), "Los días de validez deben ser mayores que cero.");

        DiasValidez = diasValidez;
    }

    /// <summary>Días durante los que la proforma es válida.</summary>
    public int DiasValidez { get; }

    /// <summary>Fecha hasta la que la proforma es válida.</summary>
    public DateTime FechaVencimiento => Venta.Fecha.Date.AddDays(DiasValidez);

    /// <inheritdoc />
    public override string Titulo => "PROFORMA";

    /// <inheritdoc />
    public override string Prefijo => "P";

    /// <inheritdoc />
    public override bool RegistraVenta => false;

    /// <inheritdoc />
    protected override string ObtenerPiePagina() =>
        $"Válida hasta {FechaVencimiento:dd/MM/yyyy}. No es factura.";
}
