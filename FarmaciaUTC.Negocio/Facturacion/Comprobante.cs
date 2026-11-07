using System.Text;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Entidades.Utilidades;

namespace FarmaciaUTC.Negocio.Facturacion;

/// <summary>
/// Clase base abstracta de los comprobantes que se emiten a partir de una venta.
/// Usa el patrón "Template Method": <see cref="Imprimir"/> arma el formato común y
/// cada clase hija define su título, prefijo, pie de página y si registra la venta.
/// </summary>
public abstract class Comprobante : IImprimible
{
    /// <summary>Ancho en caracteres del comprobante impreso.</summary>
    protected const int Ancho = 53;

    /// <summary>Nombre del comercio que aparece en el encabezado.</summary>
    public const string NombreComercio = "Farmacia UTC";

    /// <summary>Crea un comprobante para la venta indicada.</summary>
    /// <param name="venta">Venta a la que pertenece el comprobante.</param>
    protected Comprobante(Venta venta)
    {
        Venta = venta ?? throw new ArgumentNullException(nameof(venta));
    }

    /// <summary>Venta asociada al comprobante.</summary>
    public Venta Venta { get; }

    /// <summary>Número consecutivo del comprobante (lo asigna el servicio al emitirlo).</summary>
    public string Numero { get; set; } = "BORRADOR";

    /// <summary>Título que aparece en el encabezado (por ejemplo "FACTURA").</summary>
    public abstract string Titulo { get; }

    /// <summary>Prefijo usado para numerar el comprobante (por ejemplo "F").</summary>
    public abstract string Prefijo { get; }

    /// <summary>
    /// Indica si al emitir el comprobante se registra la venta y se descuenta el inventario.
    /// </summary>
    public abstract bool RegistraVenta { get; }

    /// <summary>Texto que se muestra al final del comprobante.</summary>
    protected abstract string ObtenerPiePagina();

    /// <inheritdoc />
    public virtual string Imprimir()
    {
        var sb = new StringBuilder();
        var lineaDoble = new string('=', Ancho);
        var lineaSimple = new string('-', Ancho);

        sb.AppendLine(lineaDoble);
        sb.AppendLine(Centrar(NombreComercio));
        sb.AppendLine(Centrar($"{Titulo} N.° {Numero}"));
        sb.AppendLine(lineaDoble);
        sb.AppendLine($"Fecha:   {Venta.Fecha:dd/MM/yyyy HH:mm}");
        sb.AppendLine($"Cliente: {Venta.NombreCliente} (ID {Venta.ClienteId})");
        if (Venta.Receta is not null)
            sb.AppendLine($"Receta:  {Venta.Receta}");
        sb.AppendLine(lineaSimple);
        sb.AppendLine($"{"Cant",4} {"Descripción",-22} {"P. unit.",12} {"Subtotal",12}");

        foreach (var detalle in Venta.Detalles)
        {
            // "Rx" marca los medicamentos que requieren receta.
            var nombre = detalle.RequiereReceta ? $"Rx {detalle.NombreProducto}" : detalle.NombreProducto;
            sb.AppendLine($"{detalle.Cantidad,4} {Formato.Recortar(nombre, 22),-22} " +
                          $"{Formato.Moneda(detalle.PrecioUnitario),12} {Formato.Moneda(detalle.Subtotal),12}");
        }

        sb.AppendLine(lineaSimple);
        sb.AppendLine(LineaTotal("Subtotal:", Venta.Subtotal));

        // IVA separado por tasa: 2 % medicamentos, 13 % cuidado personal.
        foreach (var grupo in Venta.Detalles.GroupBy(d => d.TasaImpuesto).OrderBy(g => g.Key))
            sb.AppendLine(LineaTotal($"IVA {grupo.Key:P0}:", grupo.Sum(d => d.Impuesto)));

        sb.AppendLine(LineaTotal("TOTAL:", Venta.Total));
        sb.AppendLine(lineaDoble);
        sb.AppendLine(Centrar(ObtenerPiePagina()));
        sb.Append(lineaDoble);

        return sb.ToString();
    }

    /// <summary>Centra un texto dentro del ancho del comprobante.</summary>
    protected static string Centrar(string texto)
    {
        if (texto.Length >= Ancho)
            return texto;

        var espacios = (Ancho - texto.Length) / 2;
        return new string(' ', espacios) + texto;
    }

    private static string LineaTotal(string etiqueta, decimal monto) =>
        $"{etiqueta,38}{Formato.Moneda(monto),15}";
}
