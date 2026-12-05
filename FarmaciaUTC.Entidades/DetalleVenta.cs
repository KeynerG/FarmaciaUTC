using System.Text.Json.Serialization;

namespace FarmaciaUTC.Entidades;

/// <summary>
/// Línea de detalle de una venta (relación cabecera-detalle).
/// Guarda una copia del código, nombre, precio, tasa de IVA y si requería receta
/// al momento de la venta, para que el histórico no cambie si luego se edita el producto.
/// </summary>
public class DetalleVenta : EntidadBase
{
    /// <summary>Constructor vacío (necesario para reconstruir el objeto desde archivo o base de datos).</summary>
    public DetalleVenta() { }

    /// <summary>Crea un detalle a partir de un producto y una cantidad.</summary>
    /// <param name="producto">Producto vendido.</param>
    /// <param name="cantidad">Unidades vendidas.</param>
    /// <exception cref="ArgumentOutOfRangeException">Si la cantidad no es positiva.</exception>
    public DetalleVenta(Producto producto, int cantidad)
    {
        ArgumentNullException.ThrowIfNull(producto);
        if (cantidad <= 0)
            throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad debe ser mayor que cero.");

        ProductoId = producto.Id;
        CodigoProducto = producto.Codigo;
        NombreProducto = producto.Nombre;
        PrecioUnitario = producto.Precio;
        TasaImpuesto = producto.TasaImpuesto;
        RequiereReceta = producto is Medicamento medicamento && medicamento.RequiereReceta();
        Cantidad = cantidad;
    }

    /// <summary>Identificador del producto vendido.</summary>
    public int ProductoId { get; set; }

    /// <summary>Código del producto al momento de la venta.</summary>
    public string CodigoProducto { get; set; } = string.Empty;

    /// <summary>Nombre del producto al momento de la venta.</summary>
    public string NombreProducto { get; set; } = string.Empty;

    /// <summary>Unidades vendidas.</summary>
    public int Cantidad { get; set; }

    /// <summary>Precio unitario al momento de la venta.</summary>
    public decimal PrecioUnitario { get; set; }

    /// <summary>Tasa de IVA del producto al momento de la venta.</summary>
    public decimal TasaImpuesto { get; set; }

    /// <summary>Indica si el producto requería receta al momento de la venta.</summary>
    public bool RequiereReceta { get; set; }

    /// <summary>Cantidad × precio unitario.</summary>
    [JsonIgnore]
    public decimal Subtotal => Cantidad * PrecioUnitario;

    /// <summary>IVA de la línea, redondeado a 2 decimales.</summary>
    [JsonIgnore]
    public decimal Impuesto => Math.Round(Subtotal * TasaImpuesto, 2, MidpointRounding.AwayFromZero);

    /// <summary>Subtotal + IVA.</summary>
    [JsonIgnore]
    public decimal Total => Subtotal + Impuesto;

    /// <inheritdoc />
    public override IReadOnlyList<string> ObtenerErrores()
    {
        var errores = new List<string>();

        if (ProductoId <= 0)
            errores.Add("El detalle debe tener un producto.");
        if (string.IsNullOrWhiteSpace(CodigoProducto))
            errores.Add("El código del producto es obligatorio.");
        else if (CodigoProducto.Length > 20)
            errores.Add("El código del producto no puede superar los 20 caracteres.");
        if (string.IsNullOrWhiteSpace(NombreProducto))
            errores.Add("El nombre del producto es obligatorio.");
        else if (NombreProducto.Length > 100)
            errores.Add("El nombre del producto no puede superar los 100 caracteres.");
        if (Cantidad <= 0)
            errores.Add("La cantidad debe ser mayor que cero.");
        if (PrecioUnitario <= 0)
            errores.Add("El precio unitario debe ser mayor que cero.");
        else if (PrecioUnitario > 9999999999.99m)
            errores.Add("El precio unitario no puede superar 9,999,999,999.99.");
        if (TasaImpuesto < 0)
            errores.Add("La tasa de impuesto no puede ser negativa.");

        return errores;
    }
}
