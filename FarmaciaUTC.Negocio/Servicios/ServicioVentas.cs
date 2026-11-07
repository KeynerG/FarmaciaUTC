using FarmaciaUTC.Entidades;
using FarmaciaUTC.Negocio.Facturacion;
using FarmaciaUTC.Datos.Repositorios;

namespace FarmaciaUTC.Negocio.Servicios;

/// <summary>
/// Reglas de negocio para emitir comprobantes, registrar ventas y controlar el inventario.
/// </summary>
public class ServicioVentas
{
    private readonly IRepositorio<Venta> _ventas;
    private readonly IRepositorioProductos _productos;
    private readonly IRepositorio<Cliente> _clientes;
    private readonly Dictionary<string, int> _consecutivos = new();

    /// <summary>Crea el servicio con los repositorios indicados.</summary>
    public ServicioVentas(IRepositorio<Venta> ventas, IRepositorioProductos productos, IRepositorio<Cliente> clientes)
    {
        _ventas = ventas ?? throw new ArgumentNullException(nameof(ventas));
        _productos = productos ?? throw new ArgumentNullException(nameof(productos));
        _clientes = clientes ?? throw new ArgumentNullException(nameof(clientes));
    }

    /// <summary>Devuelve todas las ventas registradas.</summary>
    public IReadOnlyList<Venta> Listar() => _ventas.ObtenerTodos();

    /// <summary>Busca una venta por Id.</summary>
    public Venta? ObtenerPorId(int id) => _ventas.ObtenerPorId(id);

    /// <summary>
    /// Emite un comprobante. Gracias al polimorfismo, el mismo método sirve para cualquier
    /// tipo de comprobante: si <see cref="Comprobante.RegistraVenta"/> es <c>true</c>
    /// (factura) se descuenta el stock y se guarda la venta; si es <c>false</c> (proforma)
    /// solo se numera.
    /// </summary>
    /// <param name="comprobante">Comprobante a emitir.</param>
    /// <returns>El mismo comprobante, ya numerado.</returns>
    /// <exception cref="ArgumentException">Si la venta no es válida (por ejemplo, falta la receta).</exception>
    /// <exception cref="InvalidOperationException">
    /// Si el cliente o algún producto no existe, algún producto está vencido o no hay stock.
    /// </exception>
    public Comprobante Emitir(Comprobante comprobante)
    {
        ArgumentNullException.ThrowIfNull(comprobante);

        var venta = comprobante.Venta;
        venta.AsegurarValida();

        if (_clientes.ObtenerPorId(venta.ClienteId) is null)
            throw new InvalidOperationException($"No existe el cliente con ID {venta.ClienteId}.");

        // Primero se valida todo, para no dejar el inventario a medias si algo falla.
        var productos = new List<(Producto Producto, int Cantidad)>();
        foreach (var detalle in venta.Detalles)
        {
            var producto = _productos.ObtenerPorId(detalle.ProductoId)
                ?? throw new InvalidOperationException($"No existe el producto '{detalle.NombreProducto}'.");

            if (!producto.PuedeVenderse())
                throw new InvalidOperationException($"'{producto.Nombre}' no se puede vender: está vencido.");

            if (comprobante.RegistraVenta && !producto.HayStock(detalle.Cantidad))
                throw new InvalidOperationException(
                    $"Stock insuficiente para '{producto.Nombre}'. Disponible: {producto.Stock}, solicitado: {detalle.Cantidad}.");

            productos.Add((producto, detalle.Cantidad));
        }

        comprobante.Numero = GenerarNumero(comprobante.Prefijo);

        if (comprobante.RegistraVenta)
        {
            foreach (var (producto, cantidad) in productos)
            {
                producto.DescontarStock(cantidad);
                _productos.Actualizar(producto);
            }

            venta.NumeroComprobante = comprobante.Numero;
            _ventas.Agregar(venta);
        }

        return comprobante;
    }

    /// <summary>Anula (elimina) una venta y devuelve las unidades al inventario.</summary>
    /// <param name="ventaId">Id de la venta.</param>
    /// <exception cref="InvalidOperationException">Si la venta no existe.</exception>
    public void Anular(int ventaId)
    {
        var venta = _ventas.ObtenerPorId(ventaId)
            ?? throw new InvalidOperationException($"No existe la venta con ID {ventaId}.");

        foreach (var detalle in venta.Detalles)
        {
            var producto = _productos.ObtenerPorId(detalle.ProductoId);
            if (producto is null)
                continue; // El producto fue eliminado; no hay inventario que devolver.

            producto.AumentarStock(detalle.Cantidad);
            _productos.Actualizar(producto);
        }

        _ventas.Eliminar(ventaId);
    }

    private string GenerarNumero(string prefijo)
    {
        _consecutivos.TryGetValue(prefijo, out var actual);
        actual++;
        _consecutivos[prefijo] = actual;
        return $"{prefijo}-{actual:D6}";
    }
}
