using System.Text.Json.Serialization;
using FarmaciaUTC.Entidades.Excepciones;

namespace FarmaciaUTC.Entidades;

/// <summary>
/// Cabecera de una venta. Contiene el cliente, la fecha, la receta (si aplica) y la lista
/// de detalles, y calcula automáticamente subtotal, impuesto y total.
/// </summary>
public class Venta : EntidadBase
{
    private readonly List<DetalleVenta> _detalles = new();

    /// <summary>Constructor vacío (necesario para reconstruir el objeto desde archivo o base de datos).</summary>
    public Venta() { }

    /// <summary>Crea una venta para el cliente indicado.</summary>
    /// <param name="cliente">Cliente que realiza la compra.</param>
    public Venta(Cliente cliente)
    {
        ArgumentNullException.ThrowIfNull(cliente);
        ClienteId = cliente.Id;
        NombreCliente = cliente.Nombre;
    }

    /// <summary>Fecha y hora de la venta.</summary>
    public DateTime Fecha { get; set; } = DateTime.Now;

    /// <summary>Identificador del cliente.</summary>
    public int ClienteId { get; set; }

    /// <summary>Nombre del cliente al momento de la venta.</summary>
    public string NombreCliente { get; set; } = string.Empty;

    /// <summary>Número del comprobante con el que se emitió la venta (por ejemplo "F-000001").</summary>
    public string NumeroComprobante { get; set; } = string.Empty;

    /// <summary>Receta que respalda la venta; obligatoria si algún medicamento la requiere.</summary>
    public Receta? Receta { get; set; }

    /// <summary>Detalles (productos) de la venta. Solo lectura desde fuera de la clase.</summary>
    public IReadOnlyList<DetalleVenta> Detalles => _detalles;

    /// <summary>Suma de los subtotales de los detalles (sin impuestos).</summary>
    [JsonIgnore]
    public decimal Subtotal => _detalles.Sum(d => d.Subtotal);

    /// <summary>Suma del IVA de cada línea (cada producto tiene su propia tasa).</summary>
    [JsonIgnore]
    public decimal Impuesto => _detalles.Sum(d => d.Impuesto);

    /// <summary>Total a pagar (subtotal + impuesto).</summary>
    [JsonIgnore]
    public decimal Total => Subtotal + Impuesto;

    /// <summary>Cantidad total de unidades vendidas.</summary>
    [JsonIgnore]
    public int CantidadArticulos => _detalles.Sum(d => d.Cantidad);

    /// <summary>Indica si algún producto de la venta requiere receta.</summary>
    public bool RequiereReceta() => _detalles.Any(d => d.RequiereReceta);

    /// <summary>
    /// Agrega un producto a la venta. Si el producto ya está en la venta, suma la cantidad.
    /// </summary>
    /// <param name="producto">Producto a agregar.</param>
    /// <param name="cantidad">Unidades a agregar.</param>
    /// <exception cref="ArgumentOutOfRangeException">Si la cantidad no es positiva.</exception>
    /// <exception cref="MedicamentoVencidoException">Si el producto no se puede vender por estar vencido.</exception>
    public void AgregarProducto(Producto producto, int cantidad)
    {
        ArgumentNullException.ThrowIfNull(producto);
        if (cantidad <= 0)
            throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad debe ser mayor que cero.");
        if (!producto.PuedeVenderse())
            throw new MedicamentoVencidoException($"'{producto.Nombre}' no se puede vender: está vencido.");

        var existente = _detalles.FirstOrDefault(d => d.ProductoId == producto.Id);
        if (existente is not null)
        {
            existente.Cantidad += cantidad;
            return;
        }

        _detalles.Add(new DetalleVenta(producto, cantidad));
    }

    /// <summary>
    /// Agrega un detalle ya existente al reconstruir una venta desde archivo o base de datos.
    /// No revisa vencimiento porque el histórico se conserva aunque el producto haya vencido.
    /// Para ventas nuevas se usa <see cref="AgregarProducto"/>.
    /// </summary>
    /// <param name="detalle">Detalle guardado.</param>
    public void CargarDetalle(DetalleVenta detalle)
    {
        ArgumentNullException.ThrowIfNull(detalle);
        _detalles.Add(detalle);
    }

    /// <summary>Quita un producto de la venta.</summary>
    /// <param name="productoId">Identificador del producto.</param>
    /// <returns><c>true</c> si el producto estaba en la venta.</returns>
    public bool QuitarProducto(int productoId) => _detalles.RemoveAll(d => d.ProductoId == productoId) > 0;

    /// <summary>Unidades de un producto que ya están en la venta.</summary>
    /// <param name="productoId">Identificador del producto.</param>
    public int CantidadDe(int productoId) => _detalles.Where(d => d.ProductoId == productoId).Sum(d => d.Cantidad);

    /// <inheritdoc />
    public override IReadOnlyList<string> ObtenerErrores()
    {
        var errores = new List<string>();

        if (ClienteId <= 0)
            errores.Add("La venta debe tener un cliente.");
        if (_detalles.Count == 0)
            errores.Add("La venta debe tener al menos un producto.");

        foreach (var detalle in _detalles)
            errores.AddRange(detalle.ObtenerErrores());

        if (RequiereReceta() && Receta is null)
            errores.Add("La venta incluye medicamentos bajo receta o controlados: debe registrar la receta.");

        if (Receta is not null)
        {
            errores.AddRange(Receta.ObtenerErrores());
            if (!Receta.EstaVigente(Fecha))
                errores.Add($"La receta {Receta.Numero} no está vigente (máximo {Receta.DiasVigencia} días desde su emisión).");
        }

        return errores;
    }

    /// <inheritdoc />
    /// <exception cref="RecetaRequeridaException">Si la venta requiere receta médica y no se proporcionó ninguna.</exception>
    /// <exception cref="ValidacionException">Si la venta tiene errores de validación.</exception>
    public override void AsegurarValida()
    {
        if (RequiereReceta() && Receta is null)
            throw new RecetaRequeridaException("La venta incluye medicamentos bajo receta o controlados: debe registrar la receta.");

        base.AsegurarValida();
    }
}
