using FarmaciaUTC.Datos.MySql;
using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Entidades.Excepciones;
using FarmaciaUTC.Negocio.Facturacion;

namespace FarmaciaUTC.Negocio.Servicios;

/// <summary>
/// Coordina todo el proceso de una venta: valida cliente, vencimientos, receta y stock,
/// asigna el número consecutivo, descuenta el inventario y guarda o anula la venta.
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
    /// Emite una Factura o Proforma (polimorfismo):
    /// si es Factura descuenta el stock y guarda la venta; si es Proforma solo calcula y numera.
    /// </summary>
    public Comprobante Emitir(Comprobante comprobante)
    {
        ArgumentNullException.ThrowIfNull(comprobante);

        var venta = comprobante.Venta;
        venta.AsegurarValida();

        if (_clientes.ObtenerPorId(venta.ClienteId) is null)
            throw new InvalidOperationException($"No existe el cliente con ID {venta.ClienteId}.");

        var productos = new List<(Producto Producto, int Cantidad)>();
        foreach (var detalle in venta.Detalles)
        {
            var producto = _productos.ObtenerPorId(detalle.ProductoId)
                ?? throw new InvalidOperationException($"No existe el producto '{detalle.NombreProducto}'.");

            if (!producto.PuedeVenderse())
                throw new MedicamentoVencidoException($"'{producto.Nombre}' no se puede vender: está vencido.");

            if (comprobante.RegistraVenta && !producto.HayStock(detalle.Cantidad))
                throw new StockInsuficienteException(producto.Nombre, producto.Stock, detalle.Cantidad);

            productos.Add((producto, detalle.Cantidad));
        }

        comprobante.Numero = GenerarNumero(comprobante.Prefijo);

        if (comprobante.RegistraVenta)
        {
            venta.NumeroComprobante = comprobante.Numero;

            if (_ventas is VentaDao ventaDao)
            {
                // En MySQL se descuenta el stock y se guarda la venta en una sola transacción (todo o nada).
                ventaDao.RegistrarConStock(venta);
                foreach (var (producto, cantidad) in productos)
                    producto.DescontarStock(cantidad);
            }
            else
            {
                foreach (var (producto, cantidad) in productos)
                {
                    producto.DescontarStock(cantidad);
                    _productos.Actualizar(producto);
                }

                _ventas.Agregar(venta);
            }
        }

        return comprobante;
    }

    /// <summary>Anula (elimina) una venta y devuelve las unidades a los productos existentes.</summary>
    public void Anular(int ventaId)
    {
        if (_ventas is VentaDao ventaDao)
        {
            if (!ventaDao.AnularConStock(ventaId))
                throw new InvalidOperationException($"No existe la venta con ID {ventaId}.");
            return;
        }

        var venta = _ventas.ObtenerPorId(ventaId)
            ?? throw new InvalidOperationException($"No existe la venta con ID {ventaId}.");

        // Primero comprueba que todos los productos sigan existiendo antes de tocar stock o borrar la venta.
        var productos = new List<(Producto Producto, int Cantidad)>();
        foreach (var detalle in venta.Detalles)
        {
            var producto = _productos.ObtenerPorId(detalle.ProductoId)
                ?? throw new InvalidOperationException(
                    $"No se puede anular la venta porque el producto '{detalle.NombreProducto}' (ID {detalle.ProductoId}) ya no existe.");
            productos.Add((producto, detalle.Cantidad));
        }

        foreach (var (producto, cantidad) in productos)
        {
            producto.AumentarStock(cantidad);
            _productos.Actualizar(producto);
        }

        _ventas.Eliminar(ventaId);
    }

    /// <summary>
    /// Calcula el siguiente número (por ejemplo "F-000001").
    /// Si se usa MySQL, consulta primero el último número guardado para no repetirlo al reiniciar.
    /// </summary>
    private string GenerarNumero(string prefijo)
    {
        if (!_consecutivos.TryGetValue(prefijo, out var actual) && _ventas is VentaDao ventaDao)
            actual = ventaDao.ObtenerUltimoConsecutivo(prefijo);

        actual++;
        _consecutivos[prefijo] = actual;
        return $"{prefijo}-{actual:D6}";
    }
}
