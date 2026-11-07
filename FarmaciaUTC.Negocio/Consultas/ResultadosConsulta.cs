using FarmaciaUTC.Entidades.Utilidades;

namespace FarmaciaUTC.Negocio.Consultas;

/// <summary>Unidades e ingresos de un producto en todas las ventas.</summary>
/// <param name="Codigo">Código del producto.</param>
/// <param name="Nombre">Nombre del producto.</param>
/// <param name="UnidadesVendidas">Total de unidades vendidas.</param>
/// <param name="Ingresos">Total vendido (sin impuestos).</param>
public record ProductoVendido(string Codigo, string Nombre, int UnidadesVendidas, decimal Ingresos);

/// <summary>Resumen de compras de un cliente.</summary>
/// <param name="ClienteId">Id del cliente.</param>
/// <param name="Nombre">Nombre del cliente.</param>
/// <param name="CantidadCompras">Número de ventas realizadas.</param>
/// <param name="TotalComprado">Monto total comprado (con impuestos).</param>
public record ResumenCliente(int ClienteId, string Nombre, int CantidadCompras, decimal TotalComprado);

/// <summary>Ventas agrupadas por mes.</summary>
/// <param name="Anio">Año.</param>
/// <param name="Mes">Mes (1 a 12).</param>
/// <param name="CantidadVentas">Número de ventas del mes.</param>
/// <param name="Total">Monto total del mes (con impuestos).</param>
public record VentasMensuales(int Anio, int Mes, int CantidadVentas, decimal Total)
{
    /// <summary>Nombre del mes en español (por ejemplo "octubre").</summary>
    public string NombreMes => Formato.Cultura.DateTimeFormat.GetMonthName(Mes);
}

/// <summary>Estadísticas generales de las ventas.</summary>
/// <param name="CantidadVentas">Número de ventas.</param>
/// <param name="TotalVendido">Suma de los totales.</param>
/// <param name="PromedioVenta">Promedio por venta.</param>
/// <param name="VentaMayor">Total de la venta más alta.</param>
/// <param name="VentaMenor">Total de la venta más baja.</param>
public record EstadisticasVentas(int CantidadVentas, decimal TotalVendido, decimal PromedioVenta, decimal VentaMayor, decimal VentaMenor);
