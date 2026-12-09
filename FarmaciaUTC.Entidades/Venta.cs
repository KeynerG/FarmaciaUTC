using FarmaciaUTC.Entidades.Excepciones;

namespace FarmaciaUTC.Entidades;

/// <summary>
/// Cabecera de una venta. Agrupa cliente, fecha, receta opcional y líneas de detalle,
/// calculando automáticamente subtotal, impuesto y total.
/// </summary>
public class Venta : EntidadBase
{
    private readonly List<DetalleVenta> _detalles = new();

    /// <summary>Constructor vacío para reconstruir la venta desde MySQL.</summary>
    public Venta() { }

    /// <summary>Crea una venta nueva asociada al cliente indicado.</summary>
    public Venta(Cliente cliente)
    {
        ArgumentNullException.ThrowIfNull(cliente);
        ClienteId = cliente.Id;
        NombreCliente = cliente.Nombre;
    }

    /// <summary>Fecha y hora de la venta.</summary>
    public DateTime Fecha { get; set; } = DateTime.Now;

    /// <summary>Id del cliente que realiza la compra.</summary>
    public int ClienteId { get; set; }

    /// <summary>Nombre del cliente al momento de la venta (histórico).</summary>
    public string NombreCliente { get; set; } = string.Empty;

    /// <summary>Número consecutivo del comprobante (por ejemplo "F-000001").</summary>
    public string NumeroComprobante { get; set; } = string.Empty;

    /// <summary>Receta médica asociada (obligatoria si hay medicamentos Rx).</summary>
    public Receta? Receta { get; set; }

    /// <summary>Lista de productos vendidos (solo lectura desde fuera).</summary>
    public IReadOnlyList<DetalleVenta> Detalles => _detalles;

    /// <summary>Suma de los subtotales de todas las líneas.</summary>
    public decimal Subtotal => _detalles.Sum(d => d.Subtotal);

    /// <summary>Suma del IVA de todas las líneas.</summary>
    public decimal Impuesto => _detalles.Sum(d => d.Impuesto);

    /// <summary>Monto final a pagar (subtotal + impuesto).</summary>
    public decimal Total => Subtotal + Impuesto;

    /// <summary>Cantidad total de unidades vendidas.</summary>
    public int CantidadArticulos => _detalles.Sum(d => d.Cantidad);

    /// <summary>Indica si alguna línea de la venta exige receta médica.</summary>
    public bool RequiereReceta() => _detalles.Any(d => d.RequiereReceta);

    /// <summary>Agrega un producto a la venta (o suma cantidad si ya estaba en el carrito).</summary>
    public void AgregarProducto(Producto producto, int cantidad)
    {
        ArgumentNullException.ThrowIfNull(producto);
        if (cantidad <= 0) throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad debe ser mayor que cero.");
        if (!producto.PuedeVenderse()) throw new MedicamentoVencidoException($"'{producto.Nombre}' no se puede vender: está vencido.");

        var existente = _detalles.FirstOrDefault(d => d.ProductoId == producto.Id);
        if (existente is not null)
        {
            existente.Cantidad += cantidad;
            return;
        }
        _detalles.Add(new DetalleVenta(producto, cantidad));
    }

    /// <summary>Carga una línea ya guardada al leer la venta desde MySQL (sin validar vencimiento histórico).</summary>
    public void CargarDetalle(DetalleVenta detalle)
    {
        ArgumentNullException.ThrowIfNull(detalle);
        _detalles.Add(detalle);
    }

    /// <summary>Elimina un producto del carrito por su Id.</summary>
    public bool QuitarProducto(int productoId) => _detalles.RemoveAll(d => d.ProductoId == productoId) > 0;

    /// <summary>Devuelve cuántas unidades de un producto ya están agregadas en la venta.</summary>
    public int CantidadDe(int productoId) => _detalles.Where(d => d.ProductoId == productoId).Sum(d => d.Cantidad);

    /// <summary>Valida cliente, líneas de detalle y vigencia de la receta cuando aplica.</summary>
    public override IReadOnlyList<string> ObtenerErrores()
    {
        var errores = new List<string>();
        if (ClienteId <= 0) errores.Add("La venta debe tener un cliente.");
        if (_detalles.Count == 0) errores.Add("La venta debe tener al menos un producto.");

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

    /// <summary>Lanza <see cref="RecetaRequeridaException"/> si falta receta, o <see cref="ValidacionException"/> ante otros errores.</summary>
    public override void AsegurarValida()
    {
        if (RequiereReceta() && Receta is null)
            throw new RecetaRequeridaException("La venta incluye medicamentos bajo receta o controlados: debe registrar la receta.");
        base.AsegurarValida();
    }
}

/// <summary>
/// Línea individual dentro de una venta.
/// Guarda copia del precio, código, nombre e IVA de ese momento para proteger el histórico.
/// </summary>
public class DetalleVenta : EntidadBase
{
    /// <summary>Constructor vacío para reconstruir desde MySQL.</summary>
    public DetalleVenta() { }

    /// <summary>Crea una línea copiando los datos actuales del producto.</summary>
    public DetalleVenta(Producto producto, int cantidad)
    {
        ArgumentNullException.ThrowIfNull(producto);
        if (cantidad <= 0) throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad debe ser mayor que cero.");

        ProductoId = producto.Id;
        CodigoProducto = producto.Codigo;
        NombreProducto = producto.Nombre;
        PrecioUnitario = producto.Precio;
        TasaImpuesto = producto.TasaImpuesto;
        RequiereReceta = producto is Medicamento med && med.RequiereReceta();
        Cantidad = cantidad;
    }

    /// <summary>Id del producto vendido.</summary>
    public int ProductoId { get; set; }
    /// <summary>Código del producto al momento de vender.</summary>
    public string CodigoProducto { get; set; } = string.Empty;
    /// <summary>Nombre del producto al momento de vender.</summary>
    public string NombreProducto { get; set; } = string.Empty;
    /// <summary>Unidades vendidas.</summary>
    public int Cantidad { get; set; }
    /// <summary>Precio unitario sin IVA.</summary>
    public decimal PrecioUnitario { get; set; }
    /// <summary>Tasa de IVA aplicada (0.02 o 0.13).</summary>
    public decimal TasaImpuesto { get; set; }
    /// <summary>Indica si el producto exigía receta.</summary>
    public bool RequiereReceta { get; set; }

    /// <summary>Cantidad × precio unitario.</summary>
    public decimal Subtotal => Cantidad * PrecioUnitario;
    /// <summary>IVA redondeado a 2 decimales.</summary>
    public decimal Impuesto => Math.Round(Subtotal * TasaImpuesto, 2, MidpointRounding.AwayFromZero);
    /// <summary>Subtotal + IVA.</summary>
    public decimal Total => Subtotal + Impuesto;

    /// <summary>Valida los datos y largos máximos de la línea.</summary>
    public override IReadOnlyList<string> ObtenerErrores()
    {
        var errores = new List<string>();
        if (ProductoId <= 0) errores.Add("El detalle debe tener un producto.");
        if (string.IsNullOrWhiteSpace(CodigoProducto)) errores.Add("El código del producto es obligatorio.");
        else if (CodigoProducto.Length > 20) errores.Add("El código del producto no puede superar los 20 caracteres.");
        if (string.IsNullOrWhiteSpace(NombreProducto)) errores.Add("El nombre del producto es obligatorio.");
        else if (NombreProducto.Length > 100) errores.Add("El nombre del producto no puede superar los 100 caracteres.");
        if (Cantidad <= 0) errores.Add("La cantidad debe ser mayor que cero.");
        if (PrecioUnitario <= 0) errores.Add("El precio unitario debe ser mayor que cero.");
        else if (PrecioUnitario > 9999999999.99m) errores.Add("El precio unitario no puede superar 9,999,999,999.99.");
        if (TasaImpuesto < 0) errores.Add("La tasa de impuesto no puede ser negativa.");
        return errores;
    }
}

/// <summary>
/// Receta médica que respalda la compra de medicamentos bajo receta o controlados.
/// </summary>
public class Receta : EntidadBase
{
    /// <summary>Vigencia máxima de una receta en días.</summary>
    public const int DiasVigencia = 30;

    /// <summary>Número de receta.</summary>
    public string Numero { get; set; } = string.Empty;
    /// <summary>Nombre del médico emisor.</summary>
    public string NombreMedico { get; set; } = string.Empty;
    /// <summary>Código del médico.</summary>
    public string CodigoMedico { get; set; } = string.Empty;
    /// <summary>Fecha en que se emitió la receta.</summary>
    public DateTime FechaEmision { get; set; } = DateTime.Today;

    /// <summary>Comprueba que la receta no sea futura ni tenga más de 30 días.</summary>
    public bool EstaVigente(DateTime fecha) =>
        fecha.Date >= FechaEmision.Date && fecha.Date <= FechaEmision.Date.AddDays(DiasVigencia);

    /// <summary>Valida número, médico y código del médico.</summary>
    public override IReadOnlyList<string> ObtenerErrores()
    {
        var errores = new List<string>();
        if (string.IsNullOrWhiteSpace(Numero)) errores.Add("El número de receta es obligatorio.");
        else if (Numero.Length > 30) errores.Add("El número de receta no puede superar los 30 caracteres.");
        if (string.IsNullOrWhiteSpace(NombreMedico)) errores.Add("El nombre del médico es obligatorio.");
        else if (NombreMedico.Length > 100) errores.Add("El nombre del médico no puede superar los 100 caracteres.");
        if (string.IsNullOrWhiteSpace(CodigoMedico)) errores.Add("El código del médico es obligatorio.");
        else if (CodigoMedico.Length > 30) errores.Add("El código del médico no puede superar los 30 caracteres.");
        return errores;
    }

    /// <summary>Resumen corto de la receta para impresión en comprobantes.</summary>
    public override string ToString() => $"{Numero} - {NombreMedico} ({CodigoMedico}) del {FechaEmision:dd/MM/yyyy}";
}
