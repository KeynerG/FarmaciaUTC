using FarmaciaUTC.Entidades;

namespace FarmaciaUTC.Negocio.Facturacion;

/// <summary>
/// Factura de venta: al emitirse registra la venta y descuenta el inventario.
/// </summary>
public class Factura : Comprobante
{
    /// <summary>Crea una factura para la venta indicada.</summary>
    /// <param name="venta">Venta facturada.</param>
    public Factura(Venta venta) : base(venta) { }

    /// <inheritdoc />
    public override string Titulo => "FACTURA";

    /// <inheritdoc />
    public override string Prefijo => "F";

    /// <inheritdoc />
    public override bool RegistraVenta => true;

    /// <inheritdoc />
    protected override string ObtenerPiePagina() => "¡Gracias por su compra!";
}
