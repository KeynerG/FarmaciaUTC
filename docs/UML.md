# Diagramas UML — Sistema de Ventas para Farmacia

> GitHub muestra estos diagramas automáticamente (formato Mermaid).
> También se pueden pegar en <https://mermaid.live> para verlos o exportarlos como imagen.

## 1. Diagrama de clases — Entidades

```mermaid
classDiagram
    direction TB

    class EntidadBase {
        <<abstract>>
        +int Id
        +bool EsValida
        +ObtenerErrores()* IReadOnlyList~string~
        +AsegurarValida() void
    }

    class Persona {
        <<abstract>>
        +string Nombre
        +string Telefono
        +string Correo
        +ObtenerErrores() IReadOnlyList~string~
    }

    class Cliente {
        +string Cedula
        +DateTime FechaRegistro
        +ObtenerErrores() IReadOnlyList~string~
    }

    class Producto {
        <<abstract>>
        +string Codigo
        +string Nombre
        +string Descripcion
        +decimal Precio
        +int Stock
        +decimal TasaImpuesto*
        +string Tipo*
        +HayStock(int cantidad) bool
        +DescontarStock(int cantidad) void
        +AumentarStock(int cantidad) void
        +PuedeVenderse() bool
        +ObtenerErrores() IReadOnlyList~string~
    }

    class Medicamento {
        +string PrincipioActivo
        +string Concentracion
        +string Presentacion
        +string Laboratorio
        +CondicionVenta Condicion
        +DateTime FechaVencimiento
        +decimal TasaImpuesto = 0.02
        +RequiereReceta() bool
        +EstaVencido() bool
        +DiasParaVencer() int
        +PuedeVenderse() bool
        +ObtenerErrores() IReadOnlyList~string~
    }

    class ArticuloCuidadoPersonal {
        +string Marca
        +string Categoria
        +decimal TasaImpuesto = 0.13
    }

    class CondicionVenta {
        <<enumeration>>
        Libre
        BajoReceta
        Controlado
    }

    class Receta {
        +const int DiasVigencia = 30
        +string Numero
        +string NombreMedico
        +string CodigoMedico
        +DateTime FechaEmision
        +EstaVigente(DateTime fecha) bool
        +ObtenerErrores() IReadOnlyList~string~
    }

    class Venta {
        +DateTime Fecha
        +int ClienteId
        +string NombreCliente
        +string NumeroComprobante
        +Receta Receta
        +IReadOnlyList~DetalleVenta~ Detalles
        +decimal Subtotal
        +decimal Impuesto
        +decimal Total
        +AgregarProducto(Producto p, int cantidad) void
        +CargarDetalle(DetalleVenta detalle) void
        +QuitarProducto(int productoId) bool
        +RequiereReceta() bool
        +ObtenerErrores() IReadOnlyList~string~
    }

    class DetalleVenta {
        +int ProductoId
        +string CodigoProducto
        +string NombreProducto
        +int Cantidad
        +decimal PrecioUnitario
        +decimal TasaImpuesto
        +bool RequiereReceta
        +decimal Subtotal
        +decimal Impuesto
        +decimal Total
    }

    EntidadBase <|-- Persona
    Persona <|-- Cliente
    EntidadBase <|-- Producto
    Producto <|-- Medicamento
    Producto <|-- ArticuloCuidadoPersonal
    EntidadBase <|-- Venta
    EntidadBase <|-- DetalleVenta
    EntidadBase <|-- Receta

    Medicamento --> CondicionVenta : tiene
    Venta "1" *-- "1..*" DetalleVenta : contiene
    Venta "1" *-- "0..1" Receta : respalda
    Cliente "1" <-- "0..*" Venta : realiza
    Producto "1" <-- "0..*" DetalleVenta : referencia
```

### Reglas de negocio de la farmacia

| Regla | Dónde se aplica |
|---|---|
| Los **medicamentos** pagan IVA reducido del **2 %**; los **artículos de cuidado personal** (champú, bloqueador, pañales…) pagan **13 %**. | `TasaImpuesto` es abstracta en `Producto` y cada subclase la define (**polimorfismo**). `DetalleVenta` guarda la tasa al momento de la venta. |
| No se puede vender un medicamento **vencido**. | `Producto.PuedeVenderse()` es virtual: siempre `true` en la base y `Medicamento` lo sobrescribe para revisar `FechaVencimiento`. |
| Si la venta incluye un medicamento **bajo receta** o **controlado**, la venta debe tener una **receta** vigente (número, médico, código del médico y máximo 30 días desde su emisión). | `Venta.RequiereReceta()`, `Venta.ObtenerErrores()` y `Receta.EstaVigente()`. |
| El cliente se identifica con **cédula** única (necesaria para facturación y medicamentos controlados). | `Cliente.ObtenerErrores()` agrega la validación a la de `Persona`; `ServicioClientes` impide cédulas repetidas. |
| Un producto no puede cambiar de tipo (medicamento ↔ cuidado personal) al editarlo. | `ServicioProductos.Actualizar()`. |
| Los medicamentos deben tener **principio activo** y **fecha de vencimiento**. | `Medicamento.ObtenerErrores()` llama a `base.ObtenerErrores()` y agrega sus propias validaciones. |

## 2. Diagrama de clases — Facturación (herencia y polimorfismo)

```mermaid
classDiagram
    direction LR

    class IImprimible {
        <<interface>>
        +Imprimir() string
    }

    class Comprobante {
        <<abstract>>
        +Venta Venta
        +string Numero
        +string Titulo*
        +string Prefijo*
        +bool RegistraVenta*
        +Imprimir() string
        #ObtenerPiePagina()* string
    }

    class Factura {
        +Titulo = FACTURA
        +Prefijo = F
        +RegistraVenta = true
    }

    class Proforma {
        +int DiasValidez
        +DateTime FechaVencimiento
        +Titulo = PROFORMA
        +Prefijo = P
        +RegistraVenta = false
    }

    IImprimible <|.. Comprobante
    Comprobante <|-- Factura
    Comprobante <|-- Proforma
    Comprobante --> Venta
```

`ServicioVentas.Emitir(Comprobante)` recibe cualquier comprobante. Según el valor
polimórfico de `RegistraVenta`, descuenta inventario y guarda la venta (factura) o
solo la numera (proforma, útil para cotizar una receta). `Imprimir()` es un *Template Method*:
el formato es común y cada subclase aporta título y pie de página. En la farmacia, la factura
muestra el IVA separado por tasa (2 % y 13 %) y el número de receta cuando aplica.

## 3. Repositorios y servicios

```mermaid
classDiagram
    direction LR

    class IRepositorio~T~ {
        <<interface>>
        +Agregar(T) T
        +ObtenerPorId(int) T
        +ObtenerTodos() IReadOnlyList~T~
        +Actualizar(T) bool
        +Eliminar(int) bool
    }
    class IRepositorioProductos {
        <<interface>>
        +ObtenerPorCodigo(string) Producto
    }
    class RepositorioMemoria~T~ {
        #Dictionary~int,T~ Datos
    }
    class RepositorioProductosMemoria {
        -Dictionary~string,Producto~ _porCodigo
    }
    class ProductoDao {
        -ConexionMySql _conexion
    }
    class ConexionMySql {
        +DesdeArchivo(string ruta) ConexionMySql
        +Abrir() MySqlConnection
    }
    class ServicioConsultas {
        +MedicamentosVencidos() List~Medicamento~
        +MedicamentosPorVencer(int dias) List~Medicamento~
        +BuscarPorPrincipioActivo(string texto) List~Medicamento~
        +MedicamentosConReceta() List~Medicamento~
        +VentasConReceta() List~Venta~
        +ImpuestoPorTasa() Dictionary~decimal,decimal~
        +CantidadPorTipo() Dictionary~string,int~
        +ProductosMasVendidos(int n) List~ProductoVendido~
        +ResumenPorCliente() List~ResumenCliente~
    }

    IRepositorio <|-- IRepositorioProductos
    IRepositorio <|.. RepositorioMemoria
    RepositorioMemoria <|-- RepositorioProductosMemoria
    IRepositorioProductos <|.. RepositorioProductosMemoria
    IRepositorioProductos <|.. ProductoDao
    ProductoDao --> ConexionMySql

    ServicioProductos --> IRepositorioProductos
    ServicioClientes --> IRepositorio
    ServicioVentas --> IRepositorio
    ServicioVentas --> IRepositorioProductos
    ServicioConsultas --> IRepositorio
    ServicioConsultas --> IRepositorioProductos
```

## 4. Diagrama de capas

Cada flecha indica de qué proyecto depende cada capa. En la semana 11 la consola se reemplaza por WinForms.

```mermaid
flowchart TB
    P[FarmaciaUTC.Consola<br/>Presentación: menús y lectura de datos]
    N[FarmaciaUTC.Negocio<br/>Servicios · Consultas LINQ · Facturación]
    D[FarmaciaUTC.Datos<br/>Interfaces de repositorio · Memoria · DAO MySQL]
    E[FarmaciaUTC.Entidades<br/>Clases del dominio · Validaciones]
    T[FarmaciaUTC.Tests<br/>MSTest]
    B[(MySQL<br/>farmacia_utc)]

    P --> N
    P --> D
    P --> E
    N --> D
    N --> E
    D --> E
    D --> B
    T --> N
    T --> D
    T --> E
```


## 5. Diagrama de clases — DTO y Mapeadores

```mermaid
classDiagram
    direction TB

    class ProductoDto {
        +int Id
        +string Codigo
        +string Nombre
        +string Descripcion
        +decimal Precio
        +int Stock
        +string Tipo
        +decimal TasaImpuesto
        +string PrincipioActivo
        +string Concentracion
        +string Presentacion
        +string Laboratorio
        +CondicionVenta Condicion
        +DateTime FechaVencimiento
        +string Marca
        +string Categoria
    }

    class ClienteDto {
        +int Id
        +string Cedula
        +string Nombre
        +string Telefono
        +string Correo
        +DateTime FechaRegistro
    }

    class VentaDto {
        +int Id
        +DateTime Fecha
        +int ClienteId
        +string NombreCliente
        +string NumeroComprobante
        +string NumeroReceta
        +string NombreMedico
        +string CodigoMedico
        +DateTime FechaEmisionReceta
        +int DiasVigenciaReceta
        +List~DetalleVentaDto~ Detalles
        +decimal Subtotal
        +decimal Impuesto
        +decimal Total
    }

    class DetalleVentaDto {
        +int Id
        +int ProductoId
        +string CodigoProducto
        +string NombreProducto
        +int Cantidad
        +decimal PrecioUnitario
        +decimal TasaImpuesto
        +bool RequiereReceta
        +decimal Subtotal
        +decimal Impuesto
        +decimal Total
    }

    class ProductoMapper {
        +MapearADto(Producto) ProductoDto
        +MapearDesdeDto(ProductoDto) Producto
    }

    class ClienteMapper {
        +MapearADto(Cliente) ClienteDto
        +MapearDesdeDto(ClienteDto) Cliente
    }

    class VentaMapper {
        +MapearADto(Venta) VentaDto
        +MapearDesdeDto(VentaDto) Venta
    }

    class DetalleVentaMapper {
        +MapearADto(DetalleVenta) DetalleVentaDto
        +MapearDesdeDto(DetalleVentaDto) DetalleVenta
    }

    VentaDto "1" *-- "0..*" DetalleVentaDto : contiene

    ProductoMapper ..> ProductoDto : convierte
    ProductoMapper ..> Producto : convierte

    ClienteMapper ..> ClienteDto : convierte
    ClienteMapper ..> Cliente : convierte

    VentaMapper ..> VentaDto : convierte
    VentaMapper ..> Venta : convierte

    DetalleVentaMapper ..> DetalleVentaDto : convierte
    DetalleVentaMapper ..> DetalleVenta : convierte
```
