using FarmaciaUTC.Consola.Utilidades;
using FarmaciaUTC.Datos;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Entidades.Excepciones;
using FarmaciaUTC.Negocio.Facturacion;
using FarmaciaUTC.Negocio.Servicios;
using FarmaciaUTC.Entidades.Utilidades;

namespace FarmaciaUTC.Consola.Menus;

/// <summary>
/// Menú de consola para registrar ventas y emitir comprobantes (mini-módulo de facturación).
/// </summary>
internal class MenuVentas
{
    private readonly ServicioVentas _servicioVentas;
    private readonly ServicioProductos _servicioProductos;
    private readonly ServicioClientes _servicioClientes;

    public MenuVentas(ServicioVentas servicioVentas, ServicioProductos servicioProductos, ServicioClientes servicioClientes)
    {
        _servicioVentas = servicioVentas;
        _servicioProductos = servicioProductos;
        _servicioClientes = servicioClientes;
    }

    /// <summary>Muestra el menú hasta que el usuario elija volver.</summary>
    public void Mostrar()
    {
        var opciones = new[] { "Nueva venta (factura o proforma)", "Listar ventas", "Ver / reimprimir factura", "Anular venta" };

        while (true)
        {
            var opcion = Pantalla.Menu("VENTAS Y FACTURACIÓN", opciones);
            if (opcion == 0)
                return;

            try
            {
                switch (opcion)
                {
                    case 1: NuevaVenta(); break;
                    case 2: Listar(); break;
                    case 3: VerFactura(); break;
                    case 4: Anular(); break;
                }
            }
            catch (Exception ex) when (ex is ValidacionException or StockInsuficienteException or MedicamentoVencidoException or RecetaRequeridaException or InvalidOperationException or ArgumentException)
            {
                Pantalla.Error(ex.Message);
            }
            catch (DatosException ex)
            {
                RegistroErrores.Registrar(ex, "MenuVentas - Opción " + opciones[opcion - 1]);
                Pantalla.Error($"Error en base de datos: {ex.Message}");
            }
            catch (Exception ex)
            {
                RegistroErrores.Registrar(ex, "MenuVentas - Opción " + opciones[opcion - 1]);
                Pantalla.Error("Ocurrió un error inesperado. Se registró el detalle en el log.");
            }

            Pantalla.Pausa();
        }
    }

    /// <summary>Imprime una tabla de ventas.</summary>
    public static void ImprimirTabla(IEnumerable<Venta> ventas)
    {
        Console.WriteLine($"{"ID",4} {"Número",-10} {"Fecha",-10} {"Cliente",-20} {"Art.",4} {"Rx",3} {"Total",14}");
        Console.WriteLine(new string('-', 71));

        var hayFilas = false;
        foreach (var v in ventas)
        {
            var conReceta = v.Receta is null ? "" : "Sí";
            Console.WriteLine($"{v.Id,4} {v.NumeroComprobante,-10} {v.Fecha,-10:dd/MM/yyyy} " +
                              $"{Formato.Recortar(v.NombreCliente, 20),-20} {v.CantidadArticulos,4} {conReceta,3} {Formato.Moneda(v.Total),14}");
            hayFilas = true;
        }

        if (!hayFilas)
            Pantalla.Info("(sin resultados)");
    }

    private void NuevaVenta()
    {
        Pantalla.Titulo("NUEVA VENTA");

        var clientes = _servicioClientes.Listar();
        if (clientes.Count == 0)
            throw new InvalidOperationException("Primero debe registrar al menos un cliente.");

        MenuClientes.ImprimirTabla(clientes);
        Console.WriteLine();
        var idCliente = Entrada.Entero("ID del cliente", 1);
        var cliente = _servicioClientes.ObtenerPorId(idCliente)
            ?? throw new InvalidOperationException($"No existe un cliente con ID {idCliente}.");

        Console.WriteLine();
        Console.WriteLine("Tipo de comprobante:  1) Factura   2) Proforma (cotización)");
        var esFactura = Entrada.Entero("Tipo", 1, 2) == 1;

        var venta = new Venta(cliente);
        AgregarLineas(venta, esFactura);

        if (venta.Detalles.Count == 0)
        {
            Pantalla.Info("Venta cancelada: no se agregaron productos.");
            return;
        }

        if (venta.RequiereReceta())
        {
            Console.WriteLine();
            Pantalla.Info("La venta incluye medicamentos bajo receta o controlados (marcados Rx). Ingrese la receta:");
            venta.Receta = LeerReceta();
        }

        var tipo = esFactura ? "factura" : "proforma";
        if (!Entrada.Confirmar($"¿Emitir {tipo} por {Formato.Moneda(venta.Total)}?"))
        {
            Pantalla.Info("Operación cancelada.");
            return;
        }

        // Polimorfismo: el servicio recibe un Comprobante sin importar si es Factura o Proforma.
        Comprobante comprobante = esFactura ? new Factura(venta) : new Proforma(venta);
        _servicioVentas.Emitir(comprobante);

        Console.WriteLine();
        Console.WriteLine(comprobante.Imprimir());
        Pantalla.Exito($"{comprobante.Titulo} {comprobante.Numero} emitida correctamente.");
    }

    private void AgregarLineas(Venta venta, bool validarStock)
    {
        while (true)
        {
            Console.WriteLine();
            MenuProductos.ImprimirTabla(_servicioProductos.Listar());
            Console.WriteLine();

            var codigo = Entrada.Texto("Código del producto (ENTER para terminar)", obligatorio: false);
            if (codigo.Length == 0)
                return;

            var producto = _servicioProductos.ObtenerPorCodigo(codigo);
            if (producto is null)
            {
                Pantalla.Error($"No existe un producto con el código '{codigo}'.");
                continue;
            }

            var cantidad = Entrada.Entero("Cantidad", 1);
            var disponible = producto.Stock - venta.CantidadDe(producto.Id);
            if (validarStock && cantidad > disponible)
            {
                Pantalla.Error($"Stock insuficiente. Disponible: {disponible}.");
                continue;
            }

            try
            {
                venta.AgregarProducto(producto, cantidad);
            }
            catch (Exception ex) when (ex is MedicamentoVencidoException or StockInsuficienteException or InvalidOperationException)
            {
                Pantalla.Error(ex.Message); // Por ejemplo, un medicamento vencido.
                continue;
            }

            Pantalla.Exito($"Agregado. Artículos: {venta.CantidadArticulos} | Total parcial: {Formato.Moneda(venta.Total)}");
        }
    }

    private static Receta LeerReceta() => new()
    {
        Numero = Entrada.Texto("Número de receta"),
        NombreMedico = Entrada.Texto("Nombre del médico"),
        CodigoMedico = Entrada.Texto("Código del médico"),
        FechaEmision = Entrada.Fecha("Fecha de emisión", DateTime.Today)
    };

    private void Listar()
    {
        Pantalla.Titulo("LISTADO DE VENTAS");
        ImprimirTabla(_servicioVentas.Listar());
    }

    private void VerFactura()
    {
        Pantalla.Titulo("VER FACTURA");
        var venta = BuscarVenta();

        var factura = new Factura(venta) { Numero = venta.NumeroComprobante };
        Console.WriteLine(factura.Imprimir());
    }

    private void Anular()
    {
        Pantalla.Titulo("ANULAR VENTA");
        var venta = BuscarVenta();
        Console.WriteLine($"Venta {venta.NumeroComprobante} - {venta.NombreCliente} - {Formato.Moneda(venta.Total)}");

        if (Entrada.Confirmar("¿Seguro que desea anularla? El stock se devolverá al inventario"))
        {
            _servicioVentas.Anular(venta.Id);
            Pantalla.Exito("Venta anulada y stock restaurado.");
        }
    }

    private Venta BuscarVenta()
    {
        var id = Entrada.Entero("ID de la venta", 1);
        return _servicioVentas.ObtenerPorId(id)
            ?? throw new InvalidOperationException($"No existe una venta con ID {id}.");
    }
}
