using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Entidades.Utilidades;

namespace FarmaciaUTC.Negocio.Consultas;

/// <summary>
/// Consultas LINQ sobre productos, clientes y ventas de la farmacia.
/// </summary>
public class ServicioConsultas
{
    private readonly IRepositorioProductos _productos;
    private readonly IRepositorio<Cliente> _clientes;
    private readonly IRepositorio<Venta> _ventas;

    /// <summary>Crea el servicio de consultas recibiendo los 3 repositorios.</summary>
    public ServicioConsultas(IRepositorioProductos productos, IRepositorio<Cliente> clientes, IRepositorio<Venta> ventas)
    {
        _productos = productos ?? throw new ArgumentNullException(nameof(productos));
        _clientes = clientes ?? throw new ArgumentNullException(nameof(clientes));
        _ventas = ventas ?? throw new ArgumentNullException(nameof(ventas));
    }

    // --- Productos y Medicamentos ---

    /// <summary>Productos con stock menor o igual al umbral, ordenados de menor a mayor stock.</summary>
    public List<Producto> ProductosConStockBajo(int umbral = 5) =>
        _productos.ObtenerTodos().Where(p => p.Stock <= umbral).OrderBy(p => p.Stock).ThenBy(p => p.Nombre).ToList();

    /// <summary>Busca productos cuyo código, nombre o descripción contenga el texto indicado.</summary>
    public List<Producto> BuscarProductos(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return new List<Producto>();
        var buscado = texto.Trim();
        return _productos.ObtenerTodos()
            .Where(p => p.Codigo.Contains(buscado, StringComparison.OrdinalIgnoreCase)
                     || p.Nombre.Contains(buscado, StringComparison.OrdinalIgnoreCase)
                     || p.Descripcion.Contains(buscado, StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.Nombre).ToList();
    }

    /// <summary>Productos cuyo precio está entre el mínimo y el máximo (inclusive).</summary>
    public List<Producto> ProductosPorRangoDePrecio(decimal minimo, decimal maximo) =>
        (from p in _productos.ObtenerTodos()
         where p.Precio >= minimo && p.Precio <= maximo
         orderby p.Precio
         select p).ToList();

    /// <summary>Valor total del inventario (suma de precio × stock).</summary>
    public decimal ValorTotalInventario() => _productos.ObtenerTodos().Sum(p => p.Precio * p.Stock);

    /// <summary>Diccionario código → stock para consulta rápida.</summary>
    public Dictionary<string, int> InventarioPorCodigo() =>
        _productos.ObtenerTodos().ToDictionary(p => p.Codigo, p => p.Stock, StringComparer.OrdinalIgnoreCase);

    /// <summary>Cantidad de productos agrupados por tipo (Medicamento / Cuidado personal).</summary>
    public Dictionary<string, int> CantidadPorTipo() =>
        _productos.ObtenerTodos().GroupBy(p => p.Tipo).ToDictionary(g => g.Key, g => g.Count());

    /// <summary>Top N productos más vendidos por unidades (desempata por ingresos).</summary>
    public List<ProductoVendido> ProductosMasVendidos(int cantidad = 5) =>
        _ventas.ObtenerTodos()
            .SelectMany(v => v.Detalles)
            .GroupBy(d => d.ProductoId)
            .Select(g => new ProductoVendido(g.First().CodigoProducto, g.First().NombreProducto, g.Sum(d => d.Cantidad), g.Sum(d => d.Subtotal)))
            .OrderByDescending(p => p.UnidadesVendidas).ThenByDescending(p => p.Ingresos)
            .Take(cantidad).ToList();

    /// <summary>Medicamentos ya vencidos, del más antiguo al más reciente.</summary>
    public List<Medicamento> MedicamentosVencidos() =>
        Medicamentos().Where(m => m.EstaVencido()).OrderBy(m => m.FechaVencimiento).ToList();

    /// <summary>Medicamentos vigentes que vencen dentro de los próximos días indicados.</summary>
    public List<Medicamento> MedicamentosPorVencer(int dias = 30) =>
        Medicamentos().Where(m => !m.EstaVencido() && m.DiasParaVencer() <= dias).OrderBy(m => m.FechaVencimiento).ToList();

    /// <summary>Busca medicamentos por principio activo.</summary>
    public List<Medicamento> BuscarPorPrincipioActivo(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return new List<Medicamento>();
        var buscado = texto.Trim();
        return (from m in Medicamentos()
                where m.PrincipioActivo.Contains(buscado, StringComparison.OrdinalIgnoreCase)
                orderby m.Nombre
                select m).ToList();
    }

    /// <summary>Medicamentos bajo receta o controlados.</summary>
    public List<Medicamento> MedicamentosConReceta() =>
        Medicamentos().Where(m => m.RequiereReceta()).OrderBy(m => m.Condicion).ThenBy(m => m.Nombre).ToList();

    private IEnumerable<Medicamento> Medicamentos() => _productos.ObtenerTodos().OfType<Medicamento>();

    // --- Clientes ---

    /// <summary>Resumen de compras por cliente (incluye clientes sin compras) usando GroupJoin.</summary>
    public List<ResumenCliente> ResumenPorCliente() =>
        _clientes.ObtenerTodos()
            .GroupJoin(_ventas.ObtenerTodos(), c => c.Id, v => v.ClienteId,
                (c, ventas) => new ResumenCliente(c.Id, c.Nombre, ventas.Count(), ventas.Sum(v => v.Total)))
            .OrderByDescending(r => r.TotalComprado).ThenBy(r => r.Nombre).ToList();

    /// <summary>Clientes que todavía no tienen ninguna compra registrada.</summary>
    public List<Cliente> ClientesSinCompras()
    {
        var conCompras = _ventas.ObtenerTodos().Select(v => v.ClienteId).ToHashSet();
        return (from c in _clientes.ObtenerTodos() where !conCompras.Contains(c.Id) orderby c.Nombre select c).ToList();
    }

    // --- Ventas y Estadísticas ---

    /// <summary>Ventas realizadas dentro del rango de fechas (inclusive).</summary>
    public List<Venta> VentasEntreFechas(DateTime desde, DateTime hasta) =>
        _ventas.ObtenerTodos().Where(v => v.Fecha.Date >= desde.Date && v.Fecha.Date <= hasta.Date).OrderByDescending(v => v.Fecha).ToList();

    /// <summary>Ventas respaldadas con receta médica.</summary>
    public List<Venta> VentasConReceta() =>
        _ventas.ObtenerTodos().Where(v => v.Receta is not null).OrderByDescending(v => v.Fecha).ToList();

    /// <summary>Ventas agrupadas por año y mes en orden cronológico.</summary>
    public List<VentasMensuales> VentasPorMes() =>
        _ventas.ObtenerTodos()
            .GroupBy(v => new { v.Fecha.Year, v.Fecha.Month })
            .Select(g => new VentasMensuales(g.Key.Year, g.Key.Month, g.Count(), g.Sum(v => v.Total)))
            .OrderBy(m => m.Anio).ThenBy(m => m.Mes).ToList();

    /// <summary>IVA recaudado agrupado por tasa (2 % y 13 %).</summary>
    public Dictionary<decimal, decimal> ImpuestoPorTasa() =>
        _ventas.ObtenerTodos()
            .SelectMany(v => v.Detalles)
            .GroupBy(d => d.TasaImpuesto)
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.Sum(d => d.Impuesto));

    /// <summary>Estadísticas generales de ventas (cantidad, total, promedio, mayor y menor).</summary>
    public EstadisticasVentas ObtenerEstadisticas()
    {
        var ventas = _ventas.ObtenerTodos();
        if (ventas.Count == 0) return new EstadisticasVentas(0, 0m, 0m, 0m, 0m);

        return new EstadisticasVentas(
            ventas.Count,
            ventas.Sum(v => v.Total),
            Math.Round(ventas.Average(v => v.Total), 2),
            ventas.Max(v => v.Total),
            ventas.Min(v => v.Total));
    }
}

/// <summary>Unidades e ingresos acumulados de un producto.</summary>
public record ProductoVendido(string Codigo, string Nombre, int UnidadesVendidas, decimal Ingresos);

/// <summary>Resumen de compras totales de un cliente.</summary>
public record ResumenCliente(int ClienteId, string Nombre, int CantidadCompras, decimal TotalComprado);

/// <summary>Total de ventas agrupadas por año y mes.</summary>
public record VentasMensuales(int Anio, int Mes, int CantidadVentas, decimal Total)
{
    /// <summary>Nombre del mes en español.</summary>
    public string NombreMes => Formato.Cultura.DateTimeFormat.GetMonthName(Mes);
}

/// <summary>Resumen estadístico general de las ventas registradas.</summary>
public record EstadisticasVentas(int CantidadVentas, decimal TotalVendido, decimal PromedioVenta, decimal VentaMayor, decimal VentaMenor);
