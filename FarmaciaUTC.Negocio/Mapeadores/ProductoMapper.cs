using FarmaciaUTC.Entidades;
using FarmaciaUTC.Negocio.Dtos;

namespace FarmaciaUTC.Negocio.Mapeadores;

/// <summary>Convierte entre <see cref="Producto"/> y <see cref="ProductoDto"/>.</summary>
public static class ProductoMapper
{
    /// <summary>Convierte un <see cref="Producto"/> (medicamento o artículo) a su DTO.</summary>
    public static ProductoDto MapearADto(Producto producto)
    {
        var dto = new ProductoDto
        {
            Id = producto.Id,
            Codigo = producto.Codigo,
            Nombre = producto.Nombre,
            Descripcion = producto.Descripcion,
            Precio = producto.Precio,
            Stock = producto.Stock,
            Tipo = producto.Tipo,
            TasaImpuesto = producto.TasaImpuesto
        };

        if (producto is Medicamento medicamento)
        {
            dto.PrincipioActivo = medicamento.PrincipioActivo;
            dto.Concentracion = medicamento.Concentracion;
            dto.Presentacion = medicamento.Presentacion;
            dto.Laboratorio = medicamento.Laboratorio;
            dto.Condicion = medicamento.Condicion;
            dto.FechaVencimiento = medicamento.FechaVencimiento;
        }
        else if (producto is ArticuloCuidadoPersonal articulo)
        {
            dto.Marca = articulo.Marca;
            dto.Categoria = articulo.Categoria;
        }

        return dto;
    }

    /// <summary>Reconstruye un <see cref="Producto"/> del subtipo correspondiente desde su DTO.</summary>
    public static Producto MapearDesdeDto(ProductoDto dto)
    {
        if (dto.Tipo == "Medicamento")
        {
            return new Medicamento
            {
                Id = dto.Id,
                Codigo = dto.Codigo,
                Nombre = dto.Nombre,
                Descripcion = dto.Descripcion,
                Precio = dto.Precio,
                Stock = dto.Stock,
                PrincipioActivo = dto.PrincipioActivo!,
                Concentracion = dto.Concentracion!,
                Presentacion = dto.Presentacion!,
                Laboratorio = dto.Laboratorio!,
                Condicion = dto.Condicion ?? CondicionVenta.Libre,
                FechaVencimiento = dto.FechaVencimiento ?? throw new InvalidOperationException("El medicamento debe tener fecha de vencimiento.")
            };
        }

        if (dto.Tipo == "Cuidado personal")
        {
            return new ArticuloCuidadoPersonal
            {
                Id = dto.Id,
                Codigo = dto.Codigo,
                Nombre = dto.Nombre,
                Descripcion = dto.Descripcion,
                Precio = dto.Precio,
                Stock = dto.Stock,
                Marca = dto.Marca!,
                Categoria = dto.Categoria!
            };
        }

        throw new InvalidOperationException("El tipo de producto no es válido: " + dto.Tipo);
    }
}
