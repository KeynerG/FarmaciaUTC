using System.Text;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Entidades.Utilidades;

namespace FarmaciaUTC.Negocio.Facturacion;

/// <summary>Contrato para documentos que se pueden convertir en texto listo para imprimir.</summary>
public interface IImprimible
{
    /// <summary>Devuelve el comprobante formateado en texto.</summary>
    string Imprimir();
}

/// <summary>
/// Clase base abstracta para comprobantes (patrón Template Method).
/// Arma el formato común y deja que <see cref="Factura"/> y <see cref="Proforma"/> definan sus diferencias.
/// </summary>
public abstract class Comprobante : IImprimible
{
    /// <summary>Ancho en caracteres del recibo impreso.</summary>
    protected const int Ancho = 53;

    /// <summary>Nombre comercial en el encabezado.</summary>
    public const string NombreComercio = "Farmacia UTC";

    /// <summary>Crea el comprobante asociado a una venta.</summary>
    protected Comprobante(Venta venta) =>
        Venta = venta ?? throw new ArgumentNullException(nameof(venta));

    /// <summary>Venta asociada al comprobante.</summary>
    public Venta Venta { get; }

    /// <summary>Consecutivo asignado al emitir (por ejemplo "F-000001").</summary>
    public string Numero { get; set; } = "BORRADOR";

    /// <summary>Título del documento ("FACTURA" o "PROFORMA").</summary>
    public abstract string Titulo { get; }

    /// <summary>Prefijo del consecutivo ("F" o "P").</summary>
    public abstract string Prefijo { get; }

    /// <summary>Indica si al emitir se descuenta stock y se guarda la venta en BD.</summary>
    public abstract bool RegistraVenta { get; }

    /// <summary>Mensaje final propio de cada tipo de comprobante.</summary>
    protected abstract string ObtenerPiePagina();

    /// <summary>Genera el recibo completo mostrando receta (si aplica) e IVA separado por tasa (2 % y 13 %).</summary>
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
        if (Venta.Receta is not null) sb.AppendLine($"Receta:  {Venta.Receta}");
        sb.AppendLine(lineaSimple);
        sb.AppendLine($"{"Cant",4} {"Descripción",-22} {"P. unit.",12} {"Subtotal",12}");

        foreach (var d in Venta.Detalles)
        {
            var nombre = d.RequiereReceta ? $"Rx {d.NombreProducto}" : d.NombreProducto;
            sb.AppendLine($"{d.Cantidad,4} {Formato.Recortar(nombre, 22),-22} {Formato.Moneda(d.PrecioUnitario),12} {Formato.Moneda(d.Subtotal),12}");
        }

        sb.AppendLine(lineaSimple);
        sb.AppendLine(LineaTotal("Subtotal:", Venta.Subtotal));
        foreach (var grupo in Venta.Detalles.GroupBy(d => d.TasaImpuesto).OrderBy(g => g.Key))
            sb.AppendLine(LineaTotal($"IVA {grupo.Key:P0}:", grupo.Sum(d => d.Impuesto)));
        sb.AppendLine(LineaTotal("TOTAL:", Venta.Total));
        sb.AppendLine(lineaDoble);
        sb.AppendLine(Centrar(ObtenerPiePagina()));
        sb.Append(lineaDoble);
        return sb.ToString();
    }

    /// <summary>Centra un texto dentro del ancho del comprobante.</summary>
    protected static string Centrar(string texto) =>
        texto.Length >= Ancho ? texto : new string(' ', (Ancho - texto.Length) / 2) + texto;

    private static string LineaTotal(string etiqueta, decimal monto) =>
        $"{etiqueta,38}{Formato.Moneda(monto),15}";
}

/// <summary>Factura real: descuenta inventario y guarda la venta en MySQL.</summary>
public class Factura : Comprobante
{
    /// <summary>Crea una factura para la venta indicada.</summary>
    public Factura(Venta venta) : base(venta) { }
    /// <summary>Título del documento.</summary>
    public override string Titulo => "FACTURA";
    /// <summary>Prefijo de numeración.</summary>
    public override string Prefijo => "F";
    /// <summary>Sí registra la venta y descuenta stock.</summary>
    public override bool RegistraVenta => true;
    /// <summary>Pie de página de factura.</summary>
    protected override string ObtenerPiePagina() => "¡Gracias por su compra!";
}

/// <summary>Proforma (cotización): calcula los montos igual que una factura sin descontar inventario.</summary>
public class Proforma : Comprobante
{
    /// <summary>Crea una proforma con los días de validez indicados.</summary>
    public Proforma(Venta venta, int diasValidez = 15) : base(venta)
    {
        if (diasValidez <= 0)
            throw new ArgumentOutOfRangeException(nameof(diasValidez), "Los días de validez deben ser mayores que cero.");
        DiasValidez = diasValidez;
    }

    /// <summary>Días de vigencia de la cotización.</summary>
    public int DiasValidez { get; }
    /// <summary>Fecha límite de validez.</summary>
    public DateTime FechaVencimiento => Venta.Fecha.Date.AddDays(DiasValidez);
    /// <summary>Título del documento.</summary>
    public override string Titulo => "PROFORMA";
    /// <summary>Prefijo de numeración.</summary>
    public override string Prefijo => "P";
    /// <summary>No registra venta ni modifica stock.</summary>
    public override bool RegistraVenta => false;
    /// <summary>Pie de página con fecha de validez.</summary>
    protected override string ObtenerPiePagina() => $"Válida hasta {FechaVencimiento:dd/MM/yyyy}. No es factura.";
}
