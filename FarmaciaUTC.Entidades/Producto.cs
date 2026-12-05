using System.Text.Json.Serialization;
using FarmaciaUTC.Entidades.Excepciones;
using FarmaciaUTC.Entidades.Utilidades;

namespace FarmaciaUTC.Entidades;

/// <summary>
/// Clase base abstracta de todo lo que vende la farmacia.
/// Cada tipo de producto define su tasa de impuesto y si puede venderse.
/// </summary>
[JsonPolymorphic]
[JsonDerivedType(typeof(Medicamento), nameof(Medicamento))]
[JsonDerivedType(typeof(ArticuloCuidadoPersonal), nameof(ArticuloCuidadoPersonal))]
public abstract class Producto : EntidadBase
{
    /// <summary>Código único del producto (por ejemplo "M001").</summary>
    public string Codigo { get; set; } = string.Empty;

    /// <summary>Nombre del producto.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Descripción opcional del producto.</summary>
    public string Descripcion { get; set; } = string.Empty;

    /// <summary>Precio unitario sin impuestos.</summary>
    public decimal Precio { get; set; }

    /// <summary>Unidades disponibles en inventario.</summary>
    public int Stock { get; set; }

    /// <summary>Tasa de IVA que se aplica al producto (por ejemplo 0.13 = 13 %).</summary>
    [JsonIgnore]
    public abstract decimal TasaImpuesto { get; }

    /// <summary>Nombre del tipo de producto para mostrar al usuario.</summary>
    [JsonIgnore]
    public abstract string Tipo { get; }

    /// <summary>
    /// Indica si el producto se puede vender hoy. En la clase base siempre es <c>true</c>;
    /// las clases hijas pueden agregar restricciones (por ejemplo, el vencimiento).
    /// </summary>
    public virtual bool PuedeVenderse() => true;

    /// <summary>Indica si hay suficientes unidades para vender la cantidad indicada.</summary>
    /// <param name="cantidad">Unidades solicitadas.</param>
    /// <returns><c>true</c> si la cantidad es positiva y hay stock suficiente.</returns>
    public bool HayStock(int cantidad) => cantidad > 0 && Stock >= cantidad;

    /// <summary>Descuenta unidades del inventario.</summary>
    /// <param name="cantidad">Unidades a descontar.</param>
    /// <exception cref="ArgumentOutOfRangeException">Si la cantidad no es positiva.</exception>
    /// <exception cref="StockInsuficienteException">Si no hay stock suficiente.</exception>
    public void DescontarStock(int cantidad)
    {
        if (cantidad <= 0)
            throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad debe ser mayor que cero.");
        if (!HayStock(cantidad))
            throw new StockInsuficienteException($"Stock insuficiente para '{Nombre}'. Disponible: {Stock}.");

        Stock -= cantidad;
    }

    /// <summary>Agrega unidades al inventario (por ejemplo, al anular una venta).</summary>
    /// <param name="cantidad">Unidades a agregar.</param>
    /// <exception cref="ArgumentOutOfRangeException">Si la cantidad no es positiva.</exception>
    public void AumentarStock(int cantidad)
    {
        if (cantidad <= 0)
            throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad debe ser mayor que cero.");

        Stock += cantidad;
    }

    /// <inheritdoc />
    public override IReadOnlyList<string> ObtenerErrores()
    {
        var errores = new List<string>();

        if (string.IsNullOrWhiteSpace(Codigo))
            errores.Add("El código es obligatorio.");
        else if (Codigo.Length > 20)
            errores.Add("El código no puede superar los 20 caracteres.");

        if (string.IsNullOrWhiteSpace(Nombre))
            errores.Add("El nombre es obligatorio.");
        else if (Nombre.Length > 100)
            errores.Add("El nombre no puede superar los 100 caracteres.");

        if (Descripcion is not null && Descripcion.Length > 255)
            errores.Add("La descripción no puede superar los 255 caracteres.");

        if (Precio <= 0)
            errores.Add("El precio debe ser mayor que cero.");
        else if (Precio > 9999999999.99m)
            errores.Add("El precio no puede superar 9,999,999,999.99.");

        if (Stock < 0)
            errores.Add("El stock no puede ser negativo.");

        return errores;
    }

    /// <summary>Representación corta del producto para listados.</summary>
    public override string ToString() => $"[{Codigo}] {Nombre} - {Formato.Moneda(Precio)} (stock: {Stock})";
}
