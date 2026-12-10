using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Negocio.Consultas;
using FarmaciaUTC.Negocio.Servicios;

namespace FarmaciaUTC.Tests;

/// <summary>
/// Prepara los servicios del sistema con repositorios en memoria (fakes)
/// para ejecutar pruebas unitarias rápidas sin tocar la base de datos MySQL.
/// </summary>
internal sealed class Escenario
{
    public ServicioProductos Productos { get; }
    public ServicioClientes Clientes { get; }
    public ServicioVentas Ventas { get; }
    public ServicioConsultas Consultas { get; }

    public Escenario()
    {
        var repoProductos = new RepoProductosFake();
        var repoClientes = new RepoFake<Cliente>();
        var repoVentas = new RepoFake<Venta>();

        Productos = new ServicioProductos(repoProductos);
        Clientes = new ServicioClientes(repoClientes);
        Ventas = new ServicioVentas(repoVentas, repoProductos, repoClientes);
        Consultas = new ServicioConsultas(repoProductos, repoClientes, repoVentas);
    }

    public static Medicamento NuevoMedicamento(
        string codigo = "M100",
        decimal precio = 1000m,
        int stock = 10,
        CondicionVenta condicion = CondicionVenta.Libre,
        int diasParaVencer = 365) => new()
        {
            Codigo = codigo,
            Nombre = $"Medicamento {codigo}",
            PrincipioActivo = "Principio activo",
            Condicion = condicion,
            Precio = precio,
            Stock = stock,
            FechaVencimiento = DateTime.Today.AddDays(diasParaVencer)
        };

    public static ArticuloCuidadoPersonal NuevoArticulo(string codigo = "A100", decimal precio = 1000m, int stock = 10) => new()
    {
        Codigo = codigo,
        Nombre = $"Artículo {codigo}",
        Marca = "Marca",
        Categoria = "Higiene",
        Precio = precio,
        Stock = stock
    };

    public static Cliente NuevoCliente(string cedula = "1-1111-1111", string nombre = "Cliente Prueba") => new()
    {
        Cedula = cedula,
        Nombre = nombre,
        Telefono = "8888-0000",
        Correo = "prueba@correo.com"
    };

    public static Receta NuevaReceta(int diasDesdeEmision = 0) => new()
    {
        Numero = "R-001",
        NombreMedico = "Dr. Prueba",
        CodigoMedico = "MED-01",
        FechaEmision = DateTime.Today.AddDays(-diasDesdeEmision)
    };

    private class RepoFake<T> : IRepositorio<T> where T : EntidadBase
    {
        protected readonly Dictionary<int, T> Datos = new();
        private int _siguienteId = 1;

        public T Agregar(T entidad) { entidad.Id = _siguienteId++; Datos[entidad.Id] = entidad; return entidad; }
        public T? ObtenerPorId(int id) => Datos.TryGetValue(id, out var entidad) ? entidad : null;
        public IReadOnlyList<T> ObtenerTodos() => Datos.Values.OrderBy(e => e.Id).ToList();
        public bool Actualizar(T entidad) { if (!Datos.ContainsKey(entidad.Id)) return false; Datos[entidad.Id] = entidad; return true; }
        public bool Eliminar(int id) => Datos.Remove(id);
    }

    private sealed class RepoProductosFake : RepoFake<Producto>, IRepositorioProductos
    {
        public Producto? ObtenerPorCodigo(string codigo) =>
            Datos.Values.FirstOrDefault(p => p.Codigo.Equals(codigo.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
