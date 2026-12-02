
using FarmaciaUTC.Entidades;
using FarmaciaUTC.Negocio.Dtos;
using FarmaciaUTC.Negocio.Mapeadores;

namespace FarmaciaUTC.Tests;

[TestClass]
public class MapeadoresTests
{
    [TestMethod]
    public void ProductoMapper_Medicamento_ConvierteEnDtoYRegresaAEntidad()
    {
        var original = Escenario.NuevoMedicamento("M1", 1500.50m, 7, CondicionVenta.Controlado, 90);
        var dto = ProductoMapper.MapearADto(original);
        var resultado = ProductoMapper.MapearDesdeDto(dto);
        Assert.AreEqual(original.Codigo, dto.Codigo);
        Assert.AreEqual(original.Nombre, dto.Nombre);
        Assert.AreEqual(original.Precio, resultado.Precio);
        Assert.IsInstanceOfType<Medicamento>(resultado);
        Assert.AreEqual(original.Condicion, ((Medicamento)resultado).Condicion);
    }

    [TestMethod]
    public void ProductoMapper_Articulo_ConvierteEnDtoYRegresaAEntidad()
    {
        var original = Escenario.NuevoArticulo("A1");
        var dto = ProductoMapper.MapearADto(original);
        var resultado = ProductoMapper.MapearDesdeDto(dto);
        Assert.AreEqual(original.Codigo, dto.Codigo);
        Assert.IsInstanceOfType<ArticuloCuidadoPersonal>(resultado);
        Assert.AreEqual(((ArticuloCuidadoPersonal)original).Marca, ((ArticuloCuidadoPersonal)resultado).Marca);
    }

    [TestMethod]
    public void ClienteMapper_ConvierteEnDtoYRegresaAEntidad()
    {
        var original = Escenario.NuevoCliente();
        var dto = ClienteMapper.MapearADto(original);
        var resultado = ClienteMapper.MapearDesdeDto(dto);
        Assert.AreEqual(original.Cedula, dto.Cedula);
        Assert.AreEqual(original.Nombre, resultado.Nombre);
        Assert.AreEqual(original.Telefono, resultado.Telefono);
        Assert.AreEqual(original.Correo, resultado.Correo);
    }

    [TestMethod]
    public void DetalleVentaMapper_ConvierteEnDtoYRegresaAEntidad()
    {
        var producto = Escenario.NuevoMedicamento("M2");
        var original = new DetalleVenta(producto, 2);
        var dto = DetalleVentaMapper.MapearADto(original);
        var resultado = DetalleVentaMapper.MapearDesdeDto(dto);
        Assert.AreEqual(original.CodigoProducto, dto.CodigoProducto);
        Assert.AreEqual(original.Cantidad, resultado.Cantidad);
        Assert.AreEqual(original.PrecioUnitario, resultado.PrecioUnitario);
        Assert.AreEqual(original.Total, resultado.Total);
    }

    [TestMethod]
    public void VentaMapper_ConvierteEnDtoYRegresaAEntidad()
    {
        var cliente = Escenario.NuevoCliente();
        var producto = Escenario.NuevoMedicamento("M3");
        var original = new Venta(cliente);
        original.AgregarProducto(producto, 2);
        original.Receta = Escenario.NuevaReceta();
        var dto = VentaMapper.MapearADto(original);
        var resultado = VentaMapper.MapearDesdeDto(dto);
        Assert.AreEqual(original.NombreCliente, dto.NombreCliente);
        Assert.AreEqual(original.NumeroComprobante, resultado.NumeroComprobante);
        Assert.AreEqual(original.Detalles.Count, resultado.Detalles.Count);
        Assert.AreEqual(original.Detalles[0].Cantidad, resultado.Detalles[0].Cantidad);
        Assert.AreEqual(original.Receta!.Numero, resultado.Receta!.Numero);
    }
}
