using FarmaciaUTC.Entidades;
using FarmaciaUTC.Datos.Repositorios;

namespace FarmaciaUTC.Negocio.Consultas;

/// <summary>
/// Consultas LINQ sobre productos, clientes y ventas de la farmacia (semana 6).
/// Se usan tanto la sintaxis de métodos como la sintaxis de consulta (query syntax).
/// </summary>
public class ServicioConsultas
{
    private readonly IRepositorioProductos _productos;
    private readonly IRepositorio<Cliente> _clientes;
    private readonly IRepositorio<Venta> _ventas;

    /// <summary>Crea el servicio con los repositorios indicados.</summary>
    public ServicioConsultas(IRepositorioProductos productos, IRepositorio<Cliente> clientes, IRepositorio<Venta> ventas)
    {
        _productos = productos ?? throw new ArgumentNullException(nameof(productos));
        _clientes = clientes ?? throw new ArgumentNullException(nameof(clientes));
        _ventas = ventas ?? throw new ArgumentNullException(nameof(ventas));
    }

    // ----------------------------------------------------------------- Productos

    /// <summary>Productos con stock menor o igual al umbral, del menor al mayor stock.</summary>
    /// <param name="umbral">Stock máximo para considerarse "bajo".</param>
    public List<Producto> ProductosConStockBajo(int umbral = 5) =>
        _productos.ObtenerTodos()
            .Where(p => p.Stock <= umbral)
            .OrderBy(p => p.Stock)
            .ThenBy(p => p.Nombre)
            .ToList();

    /// <summary>Busca productos cuyo código, nombre o descripción contenga el texto (sin distinguir mayúsculas).</summary>
    /// <param name="texto">Texto a buscar.</param>
    public List<Producto> BuscarProductos(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return new List<Producto>();

        var buscado = texto.Trim();
        return _productos.ObtenerTodos()
            .Where(p => p.Codigo.Contains(buscado, StringComparison.OrdinalIgnoreCase)
                     || p.Nombre.Contains(buscado, StringComparison.OrdinalIgnoreCase)
                     || p.Descripcion.Contains(buscado, StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.Nombre)
            .ToList();
    }

    /// <summary>Productos cuyo precio está entre el mínimo y el máximo (inclusive), del más barato al más caro.</summary>
    public List<Producto> ProductosPorRangoDePrecio(decimal minimo, decimal maximo) =>
        (from p in _productos.ObtenerTodos()
         where p.Precio >= minimo && p.Precio <= maximo
         orderby p.Precio
         select p).ToList();

    /// <summary>Valor total del inventario (precio × stock de todos los productos).</summary>
    public decimal ValorTotalInventario() => _productos.ObtenerTodos().Sum(p => p.Precio * p.Stock);

    /// <summary>Diccionario código → stock, útil para consultar el inventario rápidamente.</summary>
    public Dictionary<string, int> InventarioPorCodigo() =>
        _productos.ObtenerTodos().ToDictionary(p => p.Codigo, p => p.Stock, StringComparer.OrdinalIgnoreCase);

    /// <summary>Cantidad de productos por tipo (por ejemplo "Medicamento" → 8).</summary>
    public Dictionary<string, int> CantidadPorTipo() =>
        _productos.ObtenerTodos()
            .GroupBy(p => p.Tipo)
            .ToDictionary(g => g.Key, g => g.Count());

    /// <summary>Productos más vendidos por unidades (en empate, por ingresos).</summary>
    /// <param name="cantidad">Cuántos productos devolver.</param>
    public List<ProductoVendido> ProductosMasVendidos(int cantidad = 5) =>
        _ventas.ObtenerTodos()
            .SelectMany(v => v.Detalles)
            .GroupBy(d => d.ProductoId)
            .Select(g => new ProductoVendido(
                g.First().CodigoProducto,
                g.First().NombreProducto,
                g.Sum(d => d.Cantidad),
                g.Sum(d => d.Subtotal)))
            .OrderByDescending(p => p.UnidadesVendidas)
            .ThenByDescending(p => p.Ingresos)
            .Take(cantidad)
            .ToList();

    // ----------------------------------------------------------------- Medicamentos

    /// <summary>Medicamentos vencidos (no se pueden vender), del más antiguo al más reciente.</summary>
    public List<Medicamento> MedicamentosVencidos() =>
        Medicamentos()
            .Where(m => m.EstaVencido())
            .OrderBy(m => m.FechaVencimiento)
            .ToList();

    /// <summary>Medicamentos que vencen dentro de los próximos días indicados (sin incluir los ya vencidos).</summary>
    /// <param name="dias">Cantidad de días hacia adelante.</param>
    public List<Medicamento> MedicamentosPorVencer(int dias = 30) =>
        Medicamentos()
            .Where(m => !m.EstaVencido() && m.DiasParaVencer() <= dias)
            .OrderBy(m => m.FechaVencimiento)
            .ToList();

    /// <summary>Busca medicamentos por principio activo (sin distinguir mayúsculas).</summary>
    /// <param name="texto">Texto a buscar en el principio activo.</param>
    public List<Medicamento> BuscarPorPrincipioActivo(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return new List<Medicamento>();

        var buscado = texto.Trim();
        return (from m in Medicamentos()
                where m.PrincipioActivo.Contains(buscado, StringComparison.OrdinalIgnoreCase)
                orderby m.Nombre
                select m).ToList();
    }

    /// <summary>Medicamentos que requieren receta (bajo receta o controlados).</summary>
    public List<Medicamento> MedicamentosConReceta() =>
        Medicamentos()
            .Where(m => m.RequiereReceta())
            .OrderBy(m => m.Condicion)
            .ThenBy(m => m.Nombre)
            .ToList();

    /// <summary>Solo los medicamentos del inventario (<c>OfType</c> filtra por tipo).</summary>
    private IEnumerable<Medicamento> Medicamentos() => _productos.ObtenerTodos().OfType<Medicamento>();

    // ----------------------------------------------------------------- Clientes

    /// <summary>
    /// Resumen de compras por cliente (incluye clientes sin compras), del que más compró al que menos.
    /// Usa <c>GroupJoin</c> para unir clientes con sus ventas.
    /// </summary>
    public List<ResumenCliente> ResumenPorCliente() =>
        _clientes.ObtenerTodos()
            .GroupJoin(
                _ventas.ObtenerTodos(),
                cliente => cliente.Id,
                venta => venta.ClienteId,
                (cliente, ventas) => new ResumenCliente(
                    cliente.Id,
                    cliente.Nombre,
                    ventas.Count(),
                    ventas.Sum(v => v.Total)))
            .OrderByDescending(r => r.TotalComprado)
            .ThenBy(r => r.Nombre)
            .ToList();

    /// <summary>Clientes que no tienen ninguna venta registrada.</summary>
    public List<Cliente> ClientesSinCompras()
    {
        // HashSet: búsqueda rápida de los Id de clientes que sí compraron.
        var conCompras = _ventas.ObtenerTodos().Select(v => v.ClienteId).ToHashSet();

        return (from c in _clientes.ObtenerTodos()
                where !conCompras.Contains(c.Id)
                orderby c.Nombre
                select c).ToList();
    }

    // ----------------------------------------------------------------- Ventas

    /// <summary>Ventas cuya fecha está entre las fechas indicadas (inclusive), de la más reciente a la más antigua.</summary>
    public List<Venta> VentasEntreFechas(DateTime desde, DateTime hasta) =>
        _ventas.ObtenerTodos()
            .Where(v => v.Fecha.Date >= desde.Date && v.Fecha.Date <= hasta.Date)
            .OrderByDescending(v => v.Fecha)
            .ToList();

    /// <summary>Ventas que se hicieron con receta médica, de la más reciente a la más antigua.</summary>
    public List<Venta> VentasConReceta() =>
        _ventas.ObtenerTodos()
            .Where(v => v.Receta is not null)
            .OrderByDescending(v => v.Fecha)
            .ToList();

    /// <summary>Ventas agrupadas por año y mes, en orden cronológico.</summary>
    public List<VentasMensuales> VentasPorMes() =>
        _ventas.ObtenerTodos()
            .GroupBy(v => new { v.Fecha.Year, v.Fecha.Month })
            .Select(g => new VentasMensuales(g.Key.Year, g.Key.Month, g.Count(), g.Sum(v => v.Total)))
            .OrderBy(m => m.Anio)
            .ThenBy(m => m.Mes)
            .ToList();

    /// <summary>IVA cobrado agrupado por tasa (por ejemplo 0.02 → ₡500, 0.13 → ₡2 600).</summary>
    public Dictionary<decimal, decimal> ImpuestoPorTasa() =>
        _ventas.ObtenerTodos()
            .SelectMany(v => v.Detalles)
            .GroupBy(d => d.TasaImpuesto)
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.Sum(d => d.Impuesto));

    /// <summary>Cantidad, total, promedio, máximo y mínimo de las ventas.</summary>
    public EstadisticasVentas ObtenerEstadisticas()
    {
        var ventas = _ventas.ObtenerTodos();
        if (ventas.Count == 0)
            return new EstadisticasVentas(0, 0m, 0m, 0m, 0m);

        return new EstadisticasVentas(
            ventas.Count,
            ventas.Sum(v => v.Total),
            Math.Round(ventas.Average(v => v.Total), 2),
            ventas.Max(v => v.Total),
            ventas.Min(v => v.Total));
    }
}
