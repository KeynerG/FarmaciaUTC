using FarmaciaUTC.Consola.Utilidades;
using FarmaciaUTC.Datos;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Entidades.Excepciones;
using FarmaciaUTC.Negocio.Servicios;
using FarmaciaUTC.Entidades.Utilidades;

namespace FarmaciaUTC.Consola.Menus;

/// <summary>
/// Menú de consola para el CRUD de productos (medicamentos y artículos de cuidado personal).
/// </summary>
internal class MenuProductos
{
    private readonly ServicioProductos _servicio;

    public MenuProductos(ServicioProductos servicio)
    {
        _servicio = servicio;
    }

    /// <summary>Muestra el menú hasta que el usuario elija volver.</summary>
    public void Mostrar()
    {
        var opciones = new[] { "Listar productos", "Agregar producto", "Editar producto", "Eliminar producto", "Ver producto por código" };

        while (true)
        {
            var opcion = Pantalla.Menu("PRODUCTOS", opciones);
            if (opcion == 0)
                return;

            try
            {
                switch (opcion)
                {
                    case 1: Listar(); break;
                    case 2: Agregar(); break;
                    case 3: Editar(); break;
                    case 4: Eliminar(); break;
                    case 5: VerPorCodigo(); break;
                }
            }
            catch (Exception ex) when (ex is ValidacionException or StockInsuficienteException or MedicamentoVencidoException or RecetaRequeridaException or InvalidOperationException or ArgumentException)
            {
                Pantalla.Error(ex.Message);
            }
            catch (DatosException ex)
            {
                RegistroErrores.Registrar(ex, "MenuProductos - Opción " + opciones[opcion - 1]);
                Pantalla.Error($"Error en base de datos: {ex.Message}");
            }
            catch (Exception ex)
            {
                RegistroErrores.Registrar(ex, "MenuProductos - Opción " + opciones[opcion - 1]);
                Pantalla.Error("Ocurrió un error inesperado. Se registró el detalle en el log.");
            }

            Pantalla.Pausa();
        }
    }

    /// <summary>
    /// Imprime una tabla de productos. Para medicamentos muestra el vencimiento y la condición de venta.
    /// </summary>
    public static void ImprimirTabla(IEnumerable<Producto> productos)
    {
        Console.WriteLine($"{"Código",-6} {"Tipo",-4} {"Nombre",-26} {"Precio",13} {"Stock",5} {"Vence",-11} {"Venta",-8}");
        Console.WriteLine(new string('-', 79));

        var hayFilas = false;
        foreach (var p in productos)
        {
            var (tipo, vence, venta) = p switch
            {
                Medicamento m => ("MED", m.FechaVencimiento.ToString("dd/MM/yyyy") + (m.EstaVencido() ? "!" : ""), DescribirCondicion(m.Condicion)),
                _ => ("ART", "-", "Libre")
            };

            Console.WriteLine($"{p.Codigo,-6} {tipo,-4} {Formato.Recortar(p.Nombre, 26),-26} {Formato.Moneda(p.Precio),13} {p.Stock,5} {vence,-11} {venta,-8}");
            hayFilas = true;
        }

        if (!hayFilas)
            Pantalla.Info("(sin resultados)");
        else
            Console.WriteLine("MED = medicamento (IVA 2 %), ART = cuidado personal (IVA 13 %), ! = vencido");
    }

    /// <summary>Texto corto para la condición de venta.</summary>
    public static string DescribirCondicion(CondicionVenta condicion) => condicion switch
    {
        CondicionVenta.BajoReceta => "Receta",
        CondicionVenta.Controlado => "Control.",
        _ => "Libre"
    };

    private void Listar()
    {
        Pantalla.Titulo("LISTADO DE PRODUCTOS");
        ImprimirTabla(_servicio.Listar());
    }

    private void Agregar()
    {
        Pantalla.Titulo("AGREGAR PRODUCTO");

        Console.WriteLine("Tipo de producto:  1) Medicamento   2) Artículo de cuidado personal");
        Producto producto = Entrada.Entero("Tipo", 1, 2) == 1 ? new Medicamento() : new ArticuloCuidadoPersonal();

        LeerDatosComunes(producto, null);
        LeerDatosEspecificos(producto, null);

        _servicio.Agregar(producto);
        Pantalla.Exito($"{producto.Tipo} '{producto.Nombre}' registrado con ID {producto.Id}.");
    }

    private void Editar()
    {
        Pantalla.Titulo("EDITAR PRODUCTO");
        var actual = BuscarPorCodigo();
        Pantalla.Info($"{actual.Tipo}. Presione ENTER para conservar el valor actual.");

        // Se crea un objeto nuevo del mismo tipo para que el servicio valide antes de reemplazar el original.
        Producto editado = actual is Medicamento ? new Medicamento() : new ArticuloCuidadoPersonal();
        editado.Id = actual.Id;

        LeerDatosComunes(editado, actual);
        LeerDatosEspecificos(editado, actual);

        _servicio.Actualizar(editado);
        Pantalla.Exito("Producto actualizado.");
    }

    private static void LeerDatosComunes(Producto destino, Producto? actual)
    {
        destino.Codigo = Entrada.Texto("Código", valorActual: actual?.Codigo);
        destino.Nombre = Entrada.Texto("Nombre", valorActual: actual?.Nombre);
        destino.Descripcion = Entrada.Texto("Descripción (opcional)", obligatorio: false, valorActual: actual?.Descripcion);
        destino.Precio = Entrada.Decimal("Precio (sin IVA)", 0.01m, actual?.Precio);
        destino.Stock = Entrada.Entero("Stock", 0, valorActual: actual?.Stock);
    }

    private static void LeerDatosEspecificos(Producto destino, Producto? actual)
    {
        switch (destino)
        {
            case Medicamento m:
                var medActual = actual as Medicamento;
                m.PrincipioActivo = Entrada.Texto("Principio activo", valorActual: medActual?.PrincipioActivo);
                m.Concentracion = Entrada.Texto("Concentración (ej. 500 mg)", obligatorio: false, valorActual: medActual?.Concentracion);
                m.Presentacion = Entrada.Texto("Presentación (ej. Tabletas x 10)", obligatorio: false, valorActual: medActual?.Presentacion);
                m.Laboratorio = Entrada.Texto("Laboratorio", obligatorio: false, valorActual: medActual?.Laboratorio);

                Console.WriteLine("Condición de venta:  1) Libre   2) Bajo receta   3) Controlado");
                int? condicionActual = medActual is null ? null : (int)medActual.Condicion + 1;
                m.Condicion = (CondicionVenta)(Entrada.Entero("Condición", 1, 3, condicionActual) - 1);

                m.FechaVencimiento = Entrada.Fecha("Fecha de vencimiento", medActual?.FechaVencimiento);
                break;

            case ArticuloCuidadoPersonal a:
                var artActual = actual as ArticuloCuidadoPersonal;
                a.Marca = Entrada.Texto("Marca", obligatorio: false, valorActual: artActual?.Marca);
                a.Categoria = Entrada.Texto("Categoría (ej. Higiene, Bebé)", obligatorio: false, valorActual: artActual?.Categoria);
                break;
        }
    }

    private void Eliminar()
    {
        Pantalla.Titulo("ELIMINAR PRODUCTO");
        var producto = BuscarPorCodigo();
        Console.WriteLine(producto);

        if (Entrada.Confirmar("¿Seguro que desea eliminarlo?"))
        {
            _servicio.Eliminar(producto.Id);
            Pantalla.Exito("Producto eliminado.");
        }
    }

    private void VerPorCodigo()
    {
        Pantalla.Titulo("DETALLE DE PRODUCTO");
        var p = BuscarPorCodigo();

        Console.WriteLine($"ID:               {p.Id}");
        Console.WriteLine($"Tipo:             {p.Tipo}");
        Console.WriteLine($"Código:           {p.Codigo}");
        Console.WriteLine($"Nombre:           {p.Nombre}");
        Console.WriteLine($"Descripción:      {p.Descripcion}");
        Console.WriteLine($"Precio (sin IVA): {Formato.Moneda(p.Precio)}");
        Console.WriteLine($"IVA:              {p.TasaImpuesto:P0}");
        Console.WriteLine($"Stock:            {p.Stock}");

        switch (p)
        {
            case Medicamento m:
                Console.WriteLine($"Principio activo: {m.PrincipioActivo} {m.Concentracion}");
                Console.WriteLine($"Presentación:     {m.Presentacion}");
                Console.WriteLine($"Laboratorio:      {m.Laboratorio}");
                Console.WriteLine($"Condición venta:  {DescribirCondicion(m.Condicion)}");
                Console.WriteLine($"Vencimiento:      {m.FechaVencimiento:dd/MM/yyyy} " +
                                  (m.EstaVencido() ? "(VENCIDO)" : $"(faltan {m.DiasParaVencer()} días)"));
                break;
            case ArticuloCuidadoPersonal a:
                Console.WriteLine($"Marca:            {a.Marca}");
                Console.WriteLine($"Categoría:        {a.Categoria}");
                break;
        }
    }

    private Producto BuscarPorCodigo()
    {
        var codigo = Entrada.Texto("Código del producto");
        return _servicio.ObtenerPorCodigo(codigo)
            ?? throw new InvalidOperationException($"No existe un producto con el código '{codigo}'.");
    }
}
