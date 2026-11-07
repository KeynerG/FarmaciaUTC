using FarmaciaUTC.Entidades;
using FarmaciaUTC.Negocio.Facturacion;
using FarmaciaUTC.Negocio.Servicios;

namespace FarmaciaUTC.Negocio.Datos;

/// <summary>
/// Carga datos de ejemplo de la farmacia para poder probar el sistema sin capturar todo a mano.
/// Las fechas son relativas a hoy, así siempre hay un medicamento vencido y otro por vencer.
/// </summary>
public static class DatosSemilla
{
    /// <summary>Registra medicamentos, artículos, clientes y ventas de ejemplo usando los servicios.</summary>
    public static void Cargar(ServicioProductos productos, ServicioClientes clientes, ServicioVentas ventas)
    {
        var hoy = DateTime.Today;

        // Medicamentos (IVA 2 %)
        var acetaminofen = productos.Agregar(NuevoMedicamento("M001", "Acetaminofén 500 mg", "Acetaminofén", "500 mg", "Tabletas x 10", "Laboratorios Stein", CondicionVenta.Libre, 1500m, 100, hoy.AddYears(2)));
        var ibuprofeno = productos.Agregar(NuevoMedicamento("M002", "Ibuprofeno 400 mg", "Ibuprofeno", "400 mg", "Tabletas x 10", "Laboratorios Stein", CondicionVenta.Libre, 2200m, 80, hoy.AddMonths(18)));
        var amoxicilina = productos.Agregar(NuevoMedicamento("M003", "Amoxicilina 500 mg", "Amoxicilina", "500 mg", "Cápsulas x 21", "Gutis", CondicionVenta.BajoReceta, 6500m, 25, hoy.AddYears(1)));
        var loratadina = productos.Agregar(NuevoMedicamento("M004", "Loratadina 10 mg", "Loratadina", "10 mg", "Tabletas x 10", "Calox", CondicionVenta.Libre, 1800m, 40, hoy.AddMonths(14)));
        var omeprazol = productos.Agregar(NuevoMedicamento("M005", "Omeprazol 20 mg", "Omeprazol", "20 mg", "Cápsulas x 14", "Gutis", CondicionVenta.Libre, 3500m, 4, hoy.AddMonths(10)));
        var clonazepam = productos.Agregar(NuevoMedicamento("M006", "Clonazepam 2 mg", "Clonazepam", "2 mg", "Tabletas x 30", "Roche", CondicionVenta.Controlado, 9800m, 10, hoy.AddYears(1)));
        productos.Agregar(NuevoMedicamento("M007", "Jarabe para la tos", "Dextrometorfano", "15 mg/5 ml", "Frasco 120 ml", "Calox", CondicionVenta.Libre, 4200m, 15, hoy.AddDays(20)));   // por vencer
        productos.Agregar(NuevoMedicamento("M008", "Diclofenaco gel 1 %", "Diclofenaco", "1 %", "Tubo 60 g", "Stein", CondicionVenta.Libre, 3900m, 12, hoy.AddDays(-10)));               // vencido

        // Artículos de cuidado personal (IVA 13 %)
        var bloqueador = productos.Agregar(NuevoArticulo("A001", "Bloqueador solar FPS 50", "SolarMax", "Protección solar", 9500m, 20));
        var alcoholGel = productos.Agregar(NuevoArticulo("A002", "Alcohol en gel 250 ml", "CleanHands", "Higiene", 2500m, 50));
        var panales = productos.Agregar(NuevoArticulo("A003", "Pañales etapa 3 x 30", "BebéFeliz", "Bebé", 8900m, 3));
        productos.Agregar(NuevoArticulo("A004", "Cepillo dental suave", "DentiPro", "Higiene oral", 1200m, 60));

        var ana = clientes.Agregar(NuevoCliente("1-1234-0567", "Ana Rodríguez", "8888-1234", "ana.rodriguez@correo.com"));
        var carlos = clientes.Agregar(NuevoCliente("2-0456-0789", "Carlos Jiménez", "8777-5678", "carlos.jimenez@correo.com"));
        var maria = clientes.Agregar(NuevoCliente("1-0987-0654", "María Fernández", "8666-9012", "maria.fernandez@correo.com"));
        var jose = clientes.Agregar(NuevoCliente("3-0321-0123", "José Vargas", "8555-3456", "jose.vargas@correo.com"));
        clientes.Agregar(NuevoCliente("4-0111-0222", "Laura Mora", "8444-7890", "laura.mora@correo.com"));

        RegistrarFactura(ventas, ana, 40, null, (acetaminofen, 2), (alcoholGel, 1));
        RegistrarFactura(ventas, carlos, 32, NuevaReceta("R-1001", "Dr. Luis Solís", "MED-4521", hoy.AddDays(-33)), (amoxicilina, 1), (acetaminofen, 1));
        RegistrarFactura(ventas, ana, 20, null, (loratadina, 4));
        RegistrarFactura(ventas, maria, 10, null, (bloqueador, 1), (ibuprofeno, 2));
        RegistrarFactura(ventas, jose, 4, NuevaReceta("R-1002", "Dra. Paula Castro", "MED-3310", hoy.AddDays(-5)), (clonazepam, 1), (omeprazol, 1));
        RegistrarFactura(ventas, carlos, 1, null, (panales, 2), (ibuprofeno, 1));
    }

    private static Medicamento NuevoMedicamento(string codigo, string nombre, string principioActivo, string concentracion,
        string presentacion, string laboratorio, CondicionVenta condicion, decimal precio, int stock, DateTime vencimiento) =>
        new()
        {
            Codigo = codigo,
            Nombre = nombre,
            PrincipioActivo = principioActivo,
            Concentracion = concentracion,
            Presentacion = presentacion,
            Laboratorio = laboratorio,
            Condicion = condicion,
            Precio = precio,
            Stock = stock,
            FechaVencimiento = vencimiento
        };

    private static ArticuloCuidadoPersonal NuevoArticulo(string codigo, string nombre, string marca, string categoria, decimal precio, int stock) =>
        new() { Codigo = codigo, Nombre = nombre, Marca = marca, Categoria = categoria, Precio = precio, Stock = stock };

    private static Cliente NuevoCliente(string cedula, string nombre, string telefono, string correo) =>
        new() { Cedula = cedula, Nombre = nombre, Telefono = telefono, Correo = correo };

    private static Receta NuevaReceta(string numero, string medico, string codigoMedico, DateTime emision) =>
        new() { Numero = numero, NombreMedico = medico, CodigoMedico = codigoMedico, FechaEmision = emision };

    private static void RegistrarFactura(ServicioVentas ventas, Cliente cliente, int diasAtras, Receta? receta,
        params (Producto Producto, int Cantidad)[] lineas)
    {
        var venta = new Venta(cliente) { Fecha = DateTime.Now.AddDays(-diasAtras), Receta = receta };
        foreach (var (producto, cantidad) in lineas)
            venta.AgregarProducto(producto, cantidad);

        ventas.Emitir(new Factura(venta));
    }
}
