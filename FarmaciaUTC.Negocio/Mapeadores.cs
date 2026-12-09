using FarmaciaUTC.Entidades;
using FarmaciaUTC.Negocio.Dtos;

namespace FarmaciaUTC.Negocio.Mapeadores;

/// <summary>Convierte entre <see cref="Cliente"/> y <see cref="ClienteDto"/>.</summary>
public static class ClienteMapper
{
    /// <summary>Pasa una entidad Cliente a DTO.</summary>
    public static ClienteDto MapearADto(Cliente c) => new()
    {
        Id = c.Id, Cedula = c.Cedula, Nombre = c.Nombre,
        Telefono = c.Telefono, Correo = c.Correo, FechaRegistro = c.FechaRegistro
    };

    /// <summary>Reconstruye una entidad Cliente desde un DTO.</summary>
    public static Cliente MapearDesdeDto(ClienteDto dto) => new()
    {
        Id = dto.Id, Cedula = dto.Cedula, Nombre = dto.Nombre,
        Telefono = dto.Telefono, Correo = dto.Correo, FechaRegistro = dto.FechaRegistro
    };
}

/// <summary>Convierte entre <see cref="Producto"/> (medicamento o artículo) y <see cref="ProductoDto"/>.</summary>
public static class ProductoMapper
{
    /// <summary>Pasa un Producto a DTO incluyendo campos de Medicamento o Cuidado Personal.</summary>
    public static ProductoDto MapearADto(Producto p)
    {
        var dto = new ProductoDto
        {
            Id = p.Id, Codigo = p.Codigo, Nombre = p.Nombre, Descripcion = p.Descripcion,
            Precio = p.Precio, Stock = p.Stock, Tipo = p.Tipo, TasaImpuesto = p.TasaImpuesto
        };

        if (p is Medicamento m)
        {
            dto.PrincipioActivo = m.PrincipioActivo; dto.Concentracion = m.Concentracion;
            dto.Presentacion = m.Presentacion; dto.Laboratorio = m.Laboratorio;
            dto.Condicion = m.Condicion; dto.FechaVencimiento = m.FechaVencimiento;
        }
        else if (p is ArticuloCuidadoPersonal a)
        {
            dto.Marca = a.Marca; dto.Categoria = a.Categoria;
        }
        return dto;
    }

    /// <summary>Reconstruye un <see cref="Medicamento"/> o <see cref="ArticuloCuidadoPersonal"/> desde un DTO.</summary>
    public static Producto MapearDesdeDto(ProductoDto dto) => dto.Tipo switch
    {
        "Medicamento" => new Medicamento
        {
            Id = dto.Id, Codigo = dto.Codigo, Nombre = dto.Nombre, Descripcion = dto.Descripcion,
            Precio = dto.Precio, Stock = dto.Stock, PrincipioActivo = dto.PrincipioActivo!,
            Concentracion = dto.Concentracion!, Presentacion = dto.Presentacion!, Laboratorio = dto.Laboratorio!,
            Condicion = dto.Condicion ?? CondicionVenta.Libre,
            FechaVencimiento = dto.FechaVencimiento ?? throw new InvalidOperationException("El medicamento debe tener fecha de vencimiento.")
        },
        "Cuidado personal" => new ArticuloCuidadoPersonal
        {
            Id = dto.Id, Codigo = dto.Codigo, Nombre = dto.Nombre, Descripcion = dto.Descripcion,
            Precio = dto.Precio, Stock = dto.Stock, Marca = dto.Marca!, Categoria = dto.Categoria!
        },
        _ => throw new InvalidOperationException("El tipo de producto no es válido: " + dto.Tipo)
    };
}

/// <summary>Convierte entre <see cref="DetalleVenta"/> y <see cref="DetalleVentaDto"/>.</summary>
public static class DetalleVentaMapper
{
    /// <summary>Pasa un DetalleVenta a DTO.</summary>
    public static DetalleVentaDto MapearADto(DetalleVenta d) => new()
    {
        Id = d.Id, ProductoId = d.ProductoId, CodigoProducto = d.CodigoProducto, NombreProducto = d.NombreProducto,
        Cantidad = d.Cantidad, PrecioUnitario = d.PrecioUnitario, TasaImpuesto = d.TasaImpuesto,
        RequiereReceta = d.RequiereReceta, Subtotal = d.Subtotal, Impuesto = d.Impuesto, Total = d.Total
    };

    /// <summary>Reconstruye un DetalleVenta desde un DTO.</summary>
    public static DetalleVenta MapearDesdeDto(DetalleVentaDto dto) => new()
    {
        Id = dto.Id, ProductoId = dto.ProductoId, CodigoProducto = dto.CodigoProducto, NombreProducto = dto.NombreProducto,
        Cantidad = dto.Cantidad, PrecioUnitario = dto.PrecioUnitario, TasaImpuesto = dto.TasaImpuesto, RequiereReceta = dto.RequiereReceta
    };
}

/// <summary>Convierte entre <see cref="Venta"/> y <see cref="VentaDto"/>.</summary>
public static class VentaMapper
{
    /// <summary>Pasa una Venta completa (con receta y detalles) a DTO.</summary>
    public static VentaDto MapearADto(Venta v) => new()
    {
        Id = v.Id, Fecha = v.Fecha, ClienteId = v.ClienteId, NombreCliente = v.NombreCliente,
        NumeroComprobante = v.NumeroComprobante, NumeroReceta = v.Receta?.Numero, NombreMedico = v.Receta?.NombreMedico,
        CodigoMedico = v.Receta?.CodigoMedico, FechaEmisionReceta = v.Receta?.FechaEmision,
        DiasVigenciaReceta = v.Receta != null ? Receta.DiasVigencia : null,
        Detalles = v.Detalles.Select(DetalleVentaMapper.MapearADto).ToList(),
        Subtotal = v.Subtotal, Impuesto = v.Impuesto, Total = v.Total
    };

    /// <summary>Reconstruye una Venta completa desde un DTO.</summary>
    public static Venta MapearDesdeDto(VentaDto dto)
    {
        var venta = new Venta
        {
            Id = dto.Id, Fecha = dto.Fecha, ClienteId = dto.ClienteId,
            NombreCliente = dto.NombreCliente, NumeroComprobante = dto.NumeroComprobante
        };

        if (!string.IsNullOrWhiteSpace(dto.NumeroReceta))
        {
            venta.Receta = new Receta
            {
                Numero = dto.NumeroReceta,
                NombreMedico = dto.NombreMedico ?? string.Empty,
                CodigoMedico = dto.CodigoMedico ?? string.Empty,
                FechaEmision = dto.FechaEmisionReceta ?? DateTime.Today
            };
        }

        foreach (var d in dto.Detalles)
            venta.CargarDetalle(DetalleVentaMapper.MapearDesdeDto(d));

        return venta;
    }
}
