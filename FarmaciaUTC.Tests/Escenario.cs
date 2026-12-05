using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Negocio.Consultas;
using FarmaciaUTC.Negocio.Facturacion;
using FarmaciaUTC.Negocio.Servicios;

namespace FarmaciaUTC.Tests;

/// <summary>
/// Arma repositorios simulados (fakes) exclusivamente para pruebas unitarias sin tocar MySQL.
/// </summary>
internal sealed class Escenario
{
    public RepoProductosFake RepoProductos { get; } = new();
    public RepoFake<Cliente> RepoClientes { get; } = new();
    public RepoFake<Venta> RepoVentas { get; } = new();

    public ServicioProductos Productos { get; }
    public ServicioClientes Clientes { get; }
    public ServicioVentas Ventas { get; }
    public ServicioConsultas Consultas { get; }

    public Escenario(bool conDatosSemilla = false)
    {
        Productos = new ServicioProductos(RepoProductos);
        Clientes = new ServicioClientes(RepoClientes);
        Ventas = new ServicioVentas(RepoVentas, RepoProductos, RepoClientes);
        Consultas = new ServicioConsultas(RepoProductos, RepoClientes, RepoVentas);

        if (conDatosSemilla)
            CargarEscenarioConsultas();
    }

    public static Medicamento NuevoMedicamento(string codigo = "M100", decimal precio = 1000m, int stock = 10,
        CondicionVenta condicion = CondicionVenta.Libre, int diasParaVencer = 365) => new()
        {
            Codigo = codigo,
            Nombre = $"Medicamento {codigo}",
            PrincipioActivo = "Principio de prueba",
            Condicion = condicion,
            Precio = precio,
            Stock = stock,
            FechaVencimiento = DateTime.Today.AddDays(diasParaVencer)
        };

    public static ArticuloCuidadoPersonal NuevoArticulo(string codigo = "A100", decimal precio = 1000m, int stock = 10) =>
        new() { Codigo = codigo, Nombre = $"Artículo {codigo}", Marca = "Marca", Categoria = "Higiene", Precio = precio, Stock = stock };

    public static Cliente NuevoCliente(string cedula = "1-1111-1111") =>
        new() { Cedula = cedula, Nombre = "Cliente Prueba", Telefono = "8888-0000", Correo = "prueba@correo.com" };

    public static Receta NuevaReceta(int diasDesdeEmision = 0) =>
        new() { Numero = "R-1", NombreMedico = "Dr. Prueba", CodigoMedico = "MED-1", FechaEmision = DateTime.Today.AddDays(-diasDesdeEmision) };

    private void CargarEscenarioConsultas()
    {
        var hoy = DateTime.Today;
        var m1 = Productos.Agregar(new Medicamento { Codigo = "M001", Nombre = "Acetaminofén 500 mg", PrincipioActivo = "Acetaminofén", Condicion = CondicionVenta.Libre, Precio = 1500m, Stock = 100, FechaVencimiento = hoy.AddYears(2) });
        var m2 = Productos.Agregar(new Medicamento { Codigo = "M002", Nombre = "Ibuprofeno 400 mg", PrincipioActivo = "Ibuprofeno", Condicion = CondicionVenta.Libre, Precio = 2200m, Stock = 80, FechaVencimiento = hoy.AddMonths(18) });
        var m3 = Productos.Agregar(new Medicamento { Codigo = "M003", Nombre = "Amoxicilina 500 mg", PrincipioActivo = "Amoxicilina", Condicion = CondicionVenta.BajoReceta, Precio = 6500m, Stock = 25, FechaVencimiento = hoy.AddYears(1) });
        var m4 = Productos.Agregar(new Medicamento { Codigo = "M004", Nombre = "Loratadina 10 mg", PrincipioActivo = "Loratadina", Condicion = CondicionVenta.Libre, Precio = 1800m, Stock = 40, FechaVencimiento = hoy.AddMonths(14) });
        var m5 = Productos.Agregar(new Medicamento { Codigo = "M005", Nombre = "Omeprazol 20 mg", PrincipioActivo = "Omeprazol", Condicion = CondicionVenta.Libre, Precio = 3500m, Stock = 4, FechaVencimiento = hoy.AddMonths(10) });
        var m6 = Productos.Agregar(new Medicamento { Codigo = "M006", Nombre = "Clonazepam 2 mg", PrincipioActivo = "Clonazepam", Condicion = CondicionVenta.Controlado, Precio = 9800m, Stock = 10, FechaVencimiento = hoy.AddYears(1) });
        Productos.Agregar(new Medicamento { Codigo = "M007", Nombre = "Jarabe para la tos", PrincipioActivo = "Dextrometorfano", Condicion = CondicionVenta.Libre, Precio = 4200m, Stock = 15, FechaVencimiento = hoy.AddDays(20) });
        Productos.Agregar(new Medicamento { Codigo = "M008", Nombre = "Diclofenaco gel 1 %", PrincipioActivo = "Diclofenaco", Condicion = CondicionVenta.Libre, Precio = 3900m, Stock = 12, FechaVencimiento = hoy.AddDays(-10) });

        var a1 = Productos.Agregar(new ArticuloCuidadoPersonal { Codigo = "A001", Nombre = "Bloqueador solar FPS 50", Marca = "SolarMax", Categoria = "Protección solar", Precio = 9500m, Stock = 20 });
        var a2 = Productos.Agregar(new ArticuloCuidadoPersonal { Codigo = "A002", Nombre = "Alcohol en gel 250 ml", Marca = "CleanHands", Categoria = "Higiene", Precio = 2500m, Stock = 50 });
        var a3 = Productos.Agregar(new ArticuloCuidadoPersonal { Codigo = "A003", Nombre = "Pañales etapa 3 x 30", Marca = "BebéFeliz", Categoria = "Bebé", Precio = 8900m, Stock = 3 });
        Productos.Agregar(new ArticuloCuidadoPersonal { Codigo = "A004", Nombre = "Cepillo dental suave", Marca = "DentiPro", Categoria = "Higiene oral", Precio = 1200m, Stock = 60 });

        var ana = Clientes.Agregar(new Cliente { Cedula = "1-1234-0567", Nombre = "Ana Rodríguez", Telefono = "8888-1234", Correo = "ana@correo.com" });
        var carlos = Clientes.Agregar(new Cliente { Cedula = "2-0456-0789", Nombre = "Carlos Jiménez", Telefono = "8777-5678", Correo = "carlos@correo.com" });
        var maria = Clientes.Agregar(new Cliente { Cedula = "1-0987-0654", Nombre = "María Fernández", Telefono = "8666-9012", Correo = "maria@correo.com" });
        var jose = Clientes.Agregar(new Cliente { Cedula = "3-0321-0123", Nombre = "José Vargas", Telefono = "8555-3456", Correo = "jose@correo.com" });
        Clientes.Agregar(new Cliente { Cedula = "4-0111-0222", Nombre = "Laura Mora", Telefono = "8444-7890", Correo = "laura@correo.com" });

        Facturar(ana, 40, null, (m1, 2), (a2, 1));
        Facturar(carlos, 32, new Receta { Numero = "R-1001", NombreMedico = "Dr. Solís", CodigoMedico = "MED-1", FechaEmision = hoy.AddDays(-33) }, (m3, 1), (m1, 1));
        Facturar(ana, 20, null, (m4, 4));
        Facturar(maria, 10, null, (a1, 1), (m2, 2));
        Facturar(jose, 4, new Receta { Numero = "R-1002", NombreMedico = "Dra. Castro", CodigoMedico = "MED-2", FechaEmision = hoy.AddDays(-5) }, (m6, 1), (m5, 1));
        Facturar(carlos, 1, null, (a3, 2), (m2, 1));
    }

    private void Facturar(Cliente cliente, int diasAtras, Receta? receta, params (Producto Producto, int Cantidad)[] lineas)
    {
        var venta = new Venta(cliente) { Fecha = DateTime.Now.AddDays(-diasAtras), Receta = receta };
        foreach (var (producto, cantidad) in lineas) venta.AgregarProducto(producto, cantidad);
        Ventas.Emitir(new Factura(venta));
    }

    internal class RepoFake<T> : IRepositorio<T> where T : EntidadBase
    {
        protected readonly Dictionary<int, T> Datos = new();
        private int _sig = 1;

        public T Agregar(T e) { e.Id = _sig++; Datos[e.Id] = e; return e; }
        public T? ObtenerPorId(int id) => Datos.TryGetValue(id, out var e) ? e : null;
        public IReadOnlyList<T> ObtenerTodos() => Datos.Values.OrderBy(e => e.Id).ToList();
        public bool Actualizar(T e) { if (!Datos.ContainsKey(e.Id)) return false; Datos[e.Id] = e; return true; }
        public bool Eliminar(int id) => Datos.Remove(id);
    }

    internal sealed class RepoProductosFake : RepoFake<Producto>, IRepositorioProductos
    {
        public Producto? ObtenerPorCodigo(string codigo) =>
            Datos.Values.FirstOrDefault(p => p.Codigo.Equals(codigo.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
