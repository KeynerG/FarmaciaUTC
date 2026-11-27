using FarmaciaUTC.Consola.Utilidades;
using FarmaciaUTC.Datos;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Entidades.Excepciones;
using FarmaciaUTC.Negocio.Servicios;
using FarmaciaUTC.Entidades.Utilidades;

namespace FarmaciaUTC.Consola.Menus;

/// <summary>
/// Menú de consola para el CRUD de clientes.
/// </summary>
internal class MenuClientes
{
    private readonly ServicioClientes _servicio;

    public MenuClientes(ServicioClientes servicio)
    {
        _servicio = servicio;
    }

    /// <summary>Muestra el menú hasta que el usuario elija volver.</summary>
    public void Mostrar()
    {
        var opciones = new[] { "Listar clientes", "Agregar cliente", "Editar cliente", "Eliminar cliente" };

        while (true)
        {
            var opcion = Pantalla.Menu("CLIENTES", opciones);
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
                }
            }
            catch (Exception ex) when (ex is ValidacionException or StockInsuficienteException or MedicamentoVencidoException or RecetaRequeridaException or InvalidOperationException or ArgumentException)
            {
                Pantalla.Error(ex.Message);
            }
            catch (DatosException ex)
            {
                RegistroErrores.Registrar(ex, "MenuClientes - Opción " + opciones[opcion - 1]);
                Pantalla.Error($"Error en base de datos: {ex.Message}");
            }
            catch (Exception ex)
            {
                RegistroErrores.Registrar(ex, "MenuClientes - Opción " + opciones[opcion - 1]);
                Pantalla.Error("Ocurrió un error inesperado. Se registró el detalle en el log.");
            }

            Pantalla.Pausa();
        }
    }

    /// <summary>Imprime una tabla de clientes.</summary>
    public static void ImprimirTabla(IEnumerable<Cliente> clientes)
    {
        Console.WriteLine($"{"ID",4} {"Cédula",-13} {"Nombre",-20} {"Teléfono",-10} {"Correo",-26}");
        Console.WriteLine(new string('-', 77));

        var hayFilas = false;
        foreach (var c in clientes)
        {
            Console.WriteLine($"{c.Id,4} {c.Cedula,-13} {Formato.Recortar(c.Nombre, 20),-20} {c.Telefono,-10} {Formato.Recortar(c.Correo, 26),-26}");
            hayFilas = true;
        }

        if (!hayFilas)
            Pantalla.Info("(sin resultados)");
    }

    private void Listar()
    {
        Pantalla.Titulo("LISTADO DE CLIENTES");
        ImprimirTabla(_servicio.Listar());
    }

    private void Agregar()
    {
        Pantalla.Titulo("AGREGAR CLIENTE");

        var cliente = new Cliente
        {
            Cedula = Entrada.Texto("Cédula (ej. 1-1234-0567)"),
            Nombre = Entrada.Texto("Nombre"),
            Telefono = Entrada.Texto("Teléfono"),
            Correo = Entrada.Texto("Correo electrónico")
        };

        _servicio.Agregar(cliente);
        Pantalla.Exito($"Cliente '{cliente.Nombre}' registrado con ID {cliente.Id}.");
    }

    private void Editar()
    {
        Pantalla.Titulo("EDITAR CLIENTE");
        var actual = BuscarPorId();
        Pantalla.Info("Presione ENTER para conservar el valor actual.");

        var editado = new Cliente
        {
            Id = actual.Id,
            FechaRegistro = actual.FechaRegistro,
            Cedula = Entrada.Texto("Cédula", valorActual: actual.Cedula),
            Nombre = Entrada.Texto("Nombre", valorActual: actual.Nombre),
            Telefono = Entrada.Texto("Teléfono", valorActual: actual.Telefono),
            Correo = Entrada.Texto("Correo electrónico", valorActual: actual.Correo)
        };

        _servicio.Actualizar(editado);
        Pantalla.Exito("Cliente actualizado.");
    }

    private void Eliminar()
    {
        Pantalla.Titulo("ELIMINAR CLIENTE");
        var cliente = BuscarPorId();
        Console.WriteLine(cliente);

        if (Entrada.Confirmar("¿Seguro que desea eliminarlo?"))
        {
            _servicio.Eliminar(cliente.Id);
            Pantalla.Exito("Cliente eliminado.");
        }
    }

    private Cliente BuscarPorId()
    {
        var id = Entrada.Entero("ID del cliente", 1);
        return _servicio.ObtenerPorId(id)
            ?? throw new InvalidOperationException($"No existe un cliente con ID {id}.");
    }
}
