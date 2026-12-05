using FarmaciaUTC.Consola.Utilidades;
using FarmaciaUTC.Datos;
using FarmaciaUTC.Entidades.Excepciones;
using FarmaciaUTC.Negocio.Consultas;
using FarmaciaUTC.Entidades.Utilidades;

namespace FarmaciaUTC.Consola.Menus;

/// <summary>
/// Menú de consola que muestra las consultas LINQ del sistema.
/// </summary>
internal class MenuConsultas
{
    private readonly ServicioConsultas _consultas;

    public MenuConsultas(ServicioConsultas consultas)
    {
        _consultas = consultas;
    }

    /// <summary>Muestra el menú hasta que el usuario elija volver.</summary>
    public void Mostrar()
    {
        var opciones = new[]
        {
            "Medicamentos vencidos",
            "Medicamentos por vencer",
            "Buscar por principio activo",
            "Medicamentos que requieren receta",
            "Productos con stock bajo",
            "Buscar productos por texto",
            "Productos por rango de precio",
            "Productos más vendidos",
            "Resumen de compras por cliente",
            "Clientes sin compras",
            "Ventas con receta",
            "Ventas por mes",
            "Ventas entre fechas",
            "Estadísticas generales"
        };

        while (true)
        {
            var opcion = Pantalla.Menu("CONSULTAS (LINQ)", opciones);
            if (opcion == 0)
                return;

            Pantalla.Titulo(opciones[opcion - 1].ToUpper());
            try
            {
                switch (opcion)
                {
                    case 1: MenuProductos.ImprimirTabla(_consultas.MedicamentosVencidos()); break;
                    case 2: PorVencer(); break;
                    case 3: BuscarPrincipioActivo(); break;
                    case 4: MenuProductos.ImprimirTabla(_consultas.MedicamentosConReceta()); break;
                    case 5: StockBajo(); break;
                    case 6: Buscar(); break;
                    case 7: RangoPrecio(); break;
                    case 8: MasVendidos(); break;
                    case 9: ResumenClientes(); break;
                    case 10: MenuClientes.ImprimirTabla(_consultas.ClientesSinCompras()); break;
                    case 11: MenuVentas.ImprimirTabla(_consultas.VentasConReceta()); break;
                    case 12: VentasPorMes(); break;
                    case 13: VentasEntreFechas(); break;
                    case 14: Estadisticas(); break;
                }
            }
            catch (Exception ex) when (ex is ValidacionException or StockInsuficienteException or MedicamentoVencidoException or RecetaRequeridaException or InvalidOperationException or ArgumentException)
            {
                Pantalla.Error(ex.Message);
            }
            catch (DatosException ex)
            {
                RegistroErrores.Registrar(ex, "MenuConsultas - " + opciones[opcion - 1]);
                Pantalla.Error($"Error en base de datos: {ex.Message}");
            }
            catch (Exception ex)
            {
                RegistroErrores.Registrar(ex, "MenuConsultas - " + opciones[opcion - 1]);
                Pantalla.Error("Ocurrió un error inesperado. Se registró el detalle en el log.");
            }

            Pantalla.Pausa();
        }
    }

    private void PorVencer()
    {
        var dias = Entrada.Entero("¿Dentro de cuántos días?", 1, valorActual: 30);
        MenuProductos.ImprimirTabla(_consultas.MedicamentosPorVencer(dias));
    }

    private void BuscarPrincipioActivo()
    {
        var texto = Entrada.Texto("Principio activo");
        MenuProductos.ImprimirTabla(_consultas.BuscarPorPrincipioActivo(texto));
    }

    private void StockBajo()
    {
        var umbral = Entrada.Entero("Mostrar productos con stock menor o igual a", 0, valorActual: 5);
        MenuProductos.ImprimirTabla(_consultas.ProductosConStockBajo(umbral));
    }

    private void Buscar()
    {
        var texto = Entrada.Texto("Texto a buscar");
        MenuProductos.ImprimirTabla(_consultas.BuscarProductos(texto));
    }

    private void RangoPrecio()
    {
        var minimo = Entrada.Decimal("Precio mínimo", 0m);
        var maximo = Entrada.Decimal("Precio máximo", minimo);
        MenuProductos.ImprimirTabla(_consultas.ProductosPorRangoDePrecio(minimo, maximo));
    }

    private void MasVendidos()
    {
        var cantidad = Entrada.Entero("¿Cuántos productos mostrar?", 1, valorActual: 5);
        var lista = _consultas.ProductosMasVendidos(cantidad);

        Console.WriteLine($"{"#",3} {"Código",-8} {"Nombre",-25} {"Unid.",6} {"Ingresos",15}");
        Console.WriteLine(new string('-', 61));

        var posicion = 1;
        foreach (var p in lista)
            Console.WriteLine($"{posicion++,3} {p.Codigo,-8} {Formato.Recortar(p.Nombre, 25),-25} {p.UnidadesVendidas,6} {Formato.Moneda(p.Ingresos),15}");

        if (lista.Count == 0)
            Pantalla.Info("(sin ventas registradas)");
    }

    private void ResumenClientes()
    {
        Console.WriteLine($"{"ID",4} {"Cliente",-25} {"Compras",8} {"Total comprado",16}");
        Console.WriteLine(new string('-', 56));

        foreach (var r in _consultas.ResumenPorCliente())
            Console.WriteLine($"{r.ClienteId,4} {Formato.Recortar(r.Nombre, 25),-25} {r.CantidadCompras,8} {Formato.Moneda(r.TotalComprado),16}");
    }

    private void VentasPorMes()
    {
        Console.WriteLine($"{"Mes",-16} {"Ventas",7} {"Total",16}");
        Console.WriteLine(new string('-', 41));

        foreach (var m in _consultas.VentasPorMes())
        {
            var mes = $"{m.NombreMes} {m.Anio}";
            Console.WriteLine($"{mes,-16} {m.CantidadVentas,7} {Formato.Moneda(m.Total),16}");
        }
    }

    private void VentasEntreFechas()
    {
        var desde = Entrada.Fecha("Desde");
        var hasta = Entrada.Fecha("Hasta");
        if (hasta < desde)
            (desde, hasta) = (hasta, desde);

        var ventas = _consultas.VentasEntreFechas(desde, hasta);
        MenuVentas.ImprimirTabla(ventas);
        Console.WriteLine();
        Console.WriteLine($"Total del período: {Formato.Moneda(ventas.Sum(v => v.Total))}");
    }

    private void Estadisticas()
    {
        var e = _consultas.ObtenerEstadisticas();

        Console.WriteLine($"Cantidad de ventas:       {e.CantidadVentas}");
        Console.WriteLine($"Total vendido:            {Formato.Moneda(e.TotalVendido)}");
        Console.WriteLine($"Promedio por venta:       {Formato.Moneda(e.PromedioVenta)}");
        Console.WriteLine($"Venta más alta:           {Formato.Moneda(e.VentaMayor)}");
        Console.WriteLine($"Venta más baja:           {Formato.Moneda(e.VentaMenor)}");

        foreach (var (tasa, monto) in _consultas.ImpuestoPorTasa())
            Console.WriteLine($"IVA cobrado al {tasa,-4:P0}:     {Formato.Moneda(monto)}");

        Console.WriteLine($"Valor del inventario:     {Formato.Moneda(_consultas.ValorTotalInventario())}");
        foreach (var (tipo, cantidad) in _consultas.CantidadPorTipo())
            Console.WriteLine($"Productos ({tipo}): {cantidad}");

        Console.WriteLine($"Medicamentos vencidos:    {_consultas.MedicamentosVencidos().Count}");
        Console.WriteLine($"Productos con stock ≤ 5:  {_consultas.ProductosConStockBajo().Count}");
    }
}
