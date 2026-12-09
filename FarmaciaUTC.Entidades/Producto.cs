using FarmaciaUTC.Entidades.Excepciones;
using FarmaciaUTC.Entidades.Utilidades;

namespace FarmaciaUTC.Entidades;

/// <summary>Indica si un medicamento es de venta libre, bajo receta o controlado.</summary>
public enum CondicionVenta
{
    /// <summary>Se vende sin receta médica.</summary>
    Libre = 0,
    /// <summary>Exige receta médica vigente.</summary>
    BajoReceta = 1,
    /// <summary>Psicotrópico o estupefaciente: exige receta médica vigente.</summary>
    Controlado = 2
}

/// <summary>
/// Clase base abstracta para todo producto que vende la farmacia.
/// Sus subclases definen por polimorfismo la tasa de IVA y si puede venderse.
/// </summary>
public abstract class Producto : EntidadBase
{
    /// <summary>Código único del producto (por ejemplo "M001").</summary>
    public string Codigo { get; set; } = string.Empty;

    /// <summary>Nombre comercial del producto.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Descripción opcional.</summary>
    public string Descripcion { get; set; } = string.Empty;

    /// <summary>Precio unitario sin IVA.</summary>
    public decimal Precio { get; set; }

    /// <summary>Unidades disponibles en inventario.</summary>
    public int Stock { get; set; }

    /// <summary>Porcentaje de IVA del producto (2 % medicamentos, 13 % cuidado personal).</summary>
    public abstract decimal TasaImpuesto { get; }

    /// <summary>Nombre legible del tipo de producto.</summary>
    public abstract string Tipo { get; }

    /// <summary>Indica si se puede vender hoy. <see cref="Medicamento"/> lo sobrescribe para revisar vencimiento.</summary>
    public virtual bool PuedeVenderse() => true;

    /// <summary>Indica si hay suficiente inventario para la cantidad pedida.</summary>
    public bool HayStock(int cantidad) => cantidad > 0 && Stock >= cantidad;

    /// <summary>Resta unidades del inventario al emitir una factura.</summary>
    public void DescontarStock(int cantidad)
    {
        if (cantidad <= 0) throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad debe ser mayor que cero.");
        if (!HayStock(cantidad)) throw new StockInsuficienteException($"Stock insuficiente para '{Nombre}'. Disponible: {Stock}.");
        Stock -= cantidad;
    }

    /// <summary>Devuelve unidades al inventario (por ejemplo, al anular una venta).</summary>
    public void AumentarStock(int cantidad)
    {
        if (cantidad <= 0) throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad debe ser mayor que cero.");
        Stock += cantidad;
    }

    /// <summary>Valida código, nombre, descripción, precio y stock.</summary>
    public override IReadOnlyList<string> ObtenerErrores()
    {
        var errores = new List<string>();

        if (string.IsNullOrWhiteSpace(Codigo)) errores.Add("El código es obligatorio.");
        else if (Codigo.Length > 20) errores.Add("El código no puede superar los 20 caracteres.");

        if (string.IsNullOrWhiteSpace(Nombre)) errores.Add("El nombre es obligatorio.");
        else if (Nombre.Length > 100) errores.Add("El nombre no puede superar los 100 caracteres.");

        if (Descripcion is not null && Descripcion.Length > 255) errores.Add("La descripción no puede superar los 255 caracteres.");

        if (Precio <= 0) errores.Add("El precio debe ser mayor que cero.");
        else if (Precio > 9999999999.99m) errores.Add("El precio no puede superar 9,999,999,999.99.");

        if (Stock < 0) errores.Add("El stock no puede ser negativo.");

        return errores;
    }

    /// <summary>Texto corto para mostrar el producto en listas desplegables.</summary>
    public override string ToString() => $"[{Codigo}] {Nombre} - {Formato.Moneda(Precio)} (stock: {Stock})";
}

/// <summary>
/// Medicamento: paga IVA reducido (2 %), tiene fecha de vencimiento y puede exigir receta médica.
/// </summary>
public class Medicamento : Producto
{
    /// <summary>Tasa de IVA para medicamentos (2 %).</summary>
    public const decimal TasaIvaMedicamentos = 0.02m;

    /// <summary>Sustancia activa (por ejemplo "Ibuprofeno").</summary>
    public string PrincipioActivo { get; set; } = string.Empty;

    /// <summary>Concentración (por ejemplo "400 mg").</summary>
    public string Concentracion { get; set; } = string.Empty;

    /// <summary>Presentación (por ejemplo "Tabletas x 10").</summary>
    public string Presentacion { get; set; } = string.Empty;

    /// <summary>Laboratorio fabricante.</summary>
    public string Laboratorio { get; set; } = string.Empty;

    /// <summary>Condición de venta (libre, bajo receta o controlado).</summary>
    public CondicionVenta Condicion { get; set; } = CondicionVenta.Libre;

    /// <summary>Fecha de vencimiento del lote actual.</summary>
    public DateTime FechaVencimiento { get; set; }

    /// <summary>Tasa de IVA de medicamentos (2 %).</summary>
    public override decimal TasaImpuesto => TasaIvaMedicamentos;

    /// <summary>Nombre del tipo de producto.</summary>
    public override string Tipo => "Medicamento";

    /// <summary>Indica si exige receta médica (bajo receta o controlado).</summary>
    public bool RequiereReceta() => Condicion != CondicionVenta.Libre;

    /// <summary>Indica si la fecha de vencimiento ya pasó.</summary>
    public bool EstaVencido() => FechaVencimiento.Date < DateTime.Today;

    /// <summary>Cantidad de días que faltan para vencer (negativo si ya venció).</summary>
    public int DiasParaVencer() => (FechaVencimiento.Date - DateTime.Today).Days;

    /// <summary>Impide vender medicamentos vencidos.</summary>
    public override bool PuedeVenderse() => !EstaVencido();

    /// <summary>Valida los campos comunes más los datos propios del medicamento.</summary>
    public override IReadOnlyList<string> ObtenerErrores()
    {
        var errores = base.ObtenerErrores().ToList();

        if (string.IsNullOrWhiteSpace(PrincipioActivo)) errores.Add("El principio activo es obligatorio.");
        else if (PrincipioActivo.Length > 100) errores.Add("El principio activo no puede superar los 100 caracteres.");

        if (Concentracion is not null && Concentracion.Length > 50) errores.Add("La concentración no puede superar los 50 caracteres.");
        if (Presentacion is not null && Presentacion.Length > 100) errores.Add("La presentación no puede superar los 100 caracteres.");
        if (Laboratorio is not null && Laboratorio.Length > 100) errores.Add("El laboratorio no puede superar los 100 caracteres.");
        if (FechaVencimiento == default) errores.Add("La fecha de vencimiento es obligatoria.");
        if (!Enum.IsDefined(Condicion)) errores.Add("La condición de venta no es válida.");

        return errores;
    }
}

/// <summary>
/// Artículo de cuidado personal, higiene o bebé. Paga la tarifa general de IVA (13 %).
/// </summary>
public class ArticuloCuidadoPersonal : Producto
{
    /// <summary>Tasa general de IVA (13 %).</summary>
    public const decimal TasaIvaGeneral = 0.13m;

    /// <summary>Marca del artículo.</summary>
    public string Marca { get; set; } = string.Empty;

    /// <summary>Categoría (por ejemplo "Higiene", "Bebé").</summary>
    public string Categoria { get; set; } = string.Empty;

    /// <summary>Tasa de IVA general (13 %).</summary>
    public override decimal TasaImpuesto => TasaIvaGeneral;

    /// <summary>Nombre del tipo de producto.</summary>
    public override string Tipo => "Cuidado personal";

    /// <summary>Valida los campos comunes más los largos máximos de marca y categoría.</summary>
    public override IReadOnlyList<string> ObtenerErrores()
    {
        var errores = base.ObtenerErrores().ToList();
        if (Marca is not null && Marca.Length > 100) errores.Add("La marca no puede superar los 100 caracteres.");
        if (Categoria is not null && Categoria.Length > 100) errores.Add("La categoría no puede superar los 100 caracteres.");
        return errores;
    }
}
