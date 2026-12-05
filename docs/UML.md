# Diagramas de Clases y Guía de Integración — Farmacia UTC

Este documento resume todas las clases que componen la solución final, cómo se dividen en capas y cómo se comunican entre sí de principio a fin.

---

## 1. Arquitectura en Capas (5 Proyectos)

La solución tiene únicamente los proyectos necesarios para el sistema final:

```mermaid
flowchart TB
    W["1. FarmaciaUTC.WinForms<br/>(Capa de Presentación)<br/>FrmPrincipal · FrmProductos · FrmClientes · FrmVentas · FrmConsultas"]
    N["2. FarmaciaUTC.Negocio<br/>(Capa de Negocio)<br/>Servicios · Consultas LINQ · Facturación · DTO/Mappers · Exportador PDF/Excel"]
    D["3. FarmaciaUTC.Datos<br/>(Capa de Datos)<br/>IRepositorio · RepositorioFactory · DAOs MySQL · RepositorioJson · RegistroErrores"]
    E["4. FarmaciaUTC.Entidades<br/>(Dominio)<br/>Producto · Medicamento · ArticuloCuidadoPersonal · Cliente · Venta · Receta · Excepciones"]
    T["5. FarmaciaUTC.Tests<br/>(Pruebas MSTest)"]
    B[("Base de Datos MySQL 8<br/>farmacia_utc")]

    W --> N
    W --> D
    W --> E
    N --> D
    N --> E
    D --> E
    D --> B
    T --> N
    T --> D
    T --> E
```

---

## 2. Diagrama de Clases — Dominio (`FarmaciaUTC.Entidades`)

Aquí viven los objetos del negocio, su herencia, polimorfismo y sus propias reglas de validación (`ObtenerErrores()`):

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
    }

    class Cliente {
        +string Cedula
        +DateTime FechaRegistro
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
        +HayStock(int) bool
        +DescontarStock(int) void
        +AumentarStock(int) void
        +PuedeVenderse() bool
    }

    class Medicamento {
        +string PrincipioActivo
        +string Concentracion
        +string Presentacion
        +string Laboratorio
        +CondicionVenta Condicion
        +DateTime FechaVencimiento
        +TasaImpuesto = 0.02
        +RequiereReceta() bool
        +EstaVencido() bool
        +PuedeVenderse() bool
    }

    class ArticuloCuidadoPersonal {
        +string Marca
        +string Categoria
        +TasaImpuesto = 0.13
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
        +AgregarProducto(Producto, int) void
        +CargarDetalle(DetalleVenta) void
        +QuitarProducto(int) bool
        +RequiereReceta() bool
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

    class Receta {
        +string Numero
        +string NombreMedico
        +string CodigoMedico
        +DateTime FechaEmision
        +EstaVigente(DateTime) bool
    }

    EntidadBase <|-- Persona
    Persona <|-- Cliente
    EntidadBase <|-- Producto
    Producto <|-- Medicamento
    Producto <|-- ArticuloCuidadoPersonal
    EntidadBase <|-- Venta
    EntidadBase <|-- DetalleVenta
    EntidadBase <|-- Receta

    Venta "1" *-- "1..*" DetalleVenta : contiene
    Venta "1" *-- "0..1" Receta : respalda
    Cliente "1" <-- "0..*" Venta : compra
    Producto "1" <-- "0..*" DetalleVenta : referencia
```

---

## 3. Diagrama de Clases — Persistencia y Patrones (`FarmaciaUTC.Datos`)

Implementa los patrones **Repositorio**, **DAO** y **Factory**:

```mermaid
classDiagram
    direction TB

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

    class RepositorioFactory {
        <<static>>
        +CrearAutomatico() ConjuntoRepositorios
        +CrearEnMemoria() ConjuntoRepositorios
        +CrearJson~T~(string) IRepositorio~T~
    }

    class ConexionMySql {
        +DesdeArchivo(string) ConexionMySql
        +Abrir() MySqlConnection
    }

    class ProductoDao {
        +Agregar(Producto) Producto
        +ObtenerPorCodigo(string) Producto
        +Actualizar(Producto) bool
        +Eliminar(int) bool
    }

    class ClienteDao {
        +Agregar(Cliente) Cliente
        +Actualizar(Cliente) bool
        +Eliminar(int) bool
    }

    class VentaDao {
        +RegistrarConStock(Venta) Venta
        +AnularConStock(int) bool
        +ObtenerUltimoConsecutivo(string) int
    }

    class RepositorioJson~T~ {
        +Agregar(T) T
        +Actualizar(T) bool
        +Eliminar(int) bool
    }

    class RegistroErrores {
        <<static>>
        +Registrar(Exception, string) void
    }

    IRepositorio <|-- IRepositorioProductos
    IRepositorioProductos <|.. ProductoDao
    IRepositorio <|.. ClienteDao
    IRepositorio <|.. VentaDao
    IRepositorio <|.. RepositorioJson
    ProductoDao --> ConexionMySql
    ClienteDao --> ConexionMySql
    VentaDao --> ConexionMySql
    RepositorioFactory ..> ProductoDao : crea
    RepositorioFactory ..> ClienteDao : crea
    RepositorioFactory ..> VentaDao : crea
    RepositorioFactory ..> RepositorioJson : crea
```

---

## 4. Diagrama de Clases — Negocio, Facturación, DTOs y Reportes (`FarmaciaUTC.Negocio`)

```mermaid
classDiagram
    direction LR

    class ServicioProductos {
        +Listar() IReadOnlyList~Producto~
        +Agregar(Producto) Producto
        +Actualizar(Producto) void
        +Eliminar(int) void
    }

    class ServicioClientes {
        +Listar() IReadOnlyList~Cliente~
        +Agregar(Cliente) Cliente
        +Actualizar(Cliente) void
        +Eliminar(int) void
    }

    class ServicioVentas {
        +Listar() IReadOnlyList~Venta~
        +Emitir(Comprobante) Comprobante
        +Anular(int) void
    }

    class ServicioConsultas {
        +MedicamentosVencidos() List~Medicamento~
        +MedicamentosPorVencer(int) List~Medicamento~
        +ProductosMasVendidos(int) List~ProductoVendido~
        +ResumenPorCliente() List~ResumenCliente~
        +VentasPorMes() List~VentasMensuales~
        +ObtenerEstadisticas() EstadisticasVentas
    }

    class Comprobante {
        <<abstract>>
        +Venta Venta
        +string Numero
        +bool RegistraVenta*
        +Imprimir() string
    }
    class Factura {
        +Prefijo = "F"
        +RegistraVenta = true
    }
    class Proforma {
        +Prefijo = "P"
        +RegistraVenta = false
    }

    class ExportadorReportes {
        <<static>>
        +ExportarPdf(ruta, titulo, cols, filas) void
        +ExportarExcel(ruta, titulo, cols, filas) void
    }

    Comprobante <|-- Factura
    Comprobante <|-- Proforma
    ServicioVentas ..> Comprobante : recibe polimórficamente
```

---

## 5. Diagrama de Clases — Presentación (`FarmaciaUTC.WinForms`)

```mermaid
classDiagram
    direction TB

    class Program {
        +Main() void
    }
    class FrmPrincipal {
        -Abrir(Form, Button) void
    }
    class FrmProductos {
        -Guardar() void
        -Eliminar() void
    }
    class FrmClientes {
        -Guardar() void
        -Eliminar() void
    }
    class FrmVentas {
        -AgregarLinea() void
        -Emitir(bool) void
        -Anular() void
    }
    class FrmConsultas {
        -Ejecutar() void
        -Exportar(bool) void
        -DibujarDashboard() void
    }
    class Ui {
        <<static>>
        +ConfigurarTabla(DataGridView) void
        +Error(Exception) void
    }

    Program --> FrmPrincipal : inicia
    FrmPrincipal --> FrmProductos : muestra
    FrmPrincipal --> FrmClientes : muestra
    FrmPrincipal --> FrmVentas : muestra
    FrmPrincipal --> FrmConsultas : muestra
    FrmProductos --> ServicioProductos
    FrmClientes --> ServicioClientes
    FrmVentas --> ServicioVentas
    FrmConsultas --> ServicioConsultas
    FrmConsultas --> ExportadorReportes
```

---

## 6. Cómo funciona toda la integración paso a paso (Guía para exponer)

### Paso A: ¿Qué pasa cuando abres el programa? (`Program.cs`)
1. `Program.Main()` llama a **`RepositorioFactory.CrearAutomatico()`** (Patrón **Factory**).
2. El Factory busca `conexion.local.json`:
   - Si tiene tu contraseña de MySQL, abre una conexión de prueba y crea **`ProductoDao`**, **`ClienteDao`** y **`VentaDao`** (Patrón **DAO**).
   - Si aún dice `TU_CONTRASENA`, crea repositorios vacíos en memoria (`RepositorioMemoria`).
3. Como todos implementan **`IRepositorio`** (Patrón **Repositorio**), `Program` crea `ServicioProductos`, `ServicioClientes`, `ServicioVentas` y `ServicioConsultas` sin que ellos sepan qué base de datos hay detrás.
4. Finalmente abre **`FrmPrincipal`**.

### Paso B: ¿Cómo viaja una venta desde la pantalla hasta MySQL?
1. **Pantalla (`FrmVentas`):** El usuario elige el cliente, agrega medicamentos/artículos al objeto `Venta`, llena la `Receta` si algún medicamento es bajo receta (`Rx`), y presiona **Emitir Factura**.
2. **Polimorfismo (`Factura` / `Proforma`):** `FrmVentas` envuelve la venta en `new Factura(venta)` (o `new Proforma(venta)`) y llama a `ServicioVentas.Emitir(comprobante)`.
3. **Validaciones (`Entidades` + `ServicioVentas`):**
   - `venta.AsegurarValida()` verifica cliente, productos y vigencia de receta (30 días); si falta receta lanza `RecetaRequeridaException`.
   - `ServicioVentas` revisa que ningún medicamento esté vencido (`MedicamentoVencidoException`) y que alcance el stock (`StockInsuficienteException`).
4. **Consecutivo y Transacción (`VentaDao`):**
   - `ServicioVentas` pide a `VentaDao.ObtenerUltimoConsecutivo("F")` el último número en MySQL para generar el siguiente (`F-000004`).
   - Si es `Factura` (`RegistraVenta == true`), llama a `VentaDao.RegistrarConStock(venta)`.
   - `VentaDao` abre **una sola transacción SQL (`BeginTransaction`)**: descuenta el stock en `productos`, inserta en `recetas` (si aplica), inserta en `ventas` y guarda cada línea en `detalle_venta`. Si todo sale bien ejecuta **`Commit()`**; si algo falla ejecuta **`Rollback()`** para no dejar el inventario descuadrado.
5. **Respuesta visual:** `FrmVentas` imprime el recibo con `comprobante.Imprimir()` (IVA separado al 2 % y 13 %) y refresca las tablas.

### Paso C: ¿Cómo funcionan las Consultas, DTOs y Reportes PDF/Excel? (`FrmConsultas`)
1. Cuando eliges cualquiera de las **14 consultas LINQ**, `FrmConsultas` llama a `ServicioConsultas` (`Where`, `GroupBy`, `SelectMany`, `GroupJoin`, `OfType`, `Sum`, `Average`) y muestra el resultado en el `DataGridView`.
2. Cuando eliges los **Reportes generales** (opciones 15, 16 y 17), convierte las entidades usando **`ProductoMapper`**, **`ClienteMapper`** y **`VentaMapper`** hacia sus **DTOs** (`ProductoDto`, `ClienteDto`, `VentaDto`).
3. Debajo de la tabla, el método `DibujarDashboard` dibuja automáticamente las barras de los productos más vendidos y el resumen financiero.
4. Al presionar **Exportar PDF** o **Exportar Excel**, `FrmConsultas` toma las columnas y filas visibles de la tabla y llama a **`ExportadorReportes`**, creando el archivo `.pdf` o `.xlsx` listo para abrir.
