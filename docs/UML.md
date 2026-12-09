# Documentación de Arquitectura, Diagramas UML e Integración — Farmacia UTC

> Los diagramas de este archivo están escritos en formato **Mermaid**. GitHub los dibuja automáticamente y también puedes abrirlos o exportarlos a imagen en <https://mermaid.live>.

---

## 1. Explicación General del Proyecto

**Farmacia UTC** es un sistema de escritorio para la gestión completa de ventas e inventario de una farmacia, desarrollado en **C# (.NET 10)** con interfaz gráfica **WinForms**, persistencia en **MySQL 8** y pruebas automatizadas en **MSTest**.

### ¿Qué hace el sistema?
- **Productos e Inventario:** Administra dos tipos de productos mediante herencia y polimorfismo:
  - **Medicamentos:** Pagan IVA reducido del **2 %**, tienen principio activo, concentración, presentación, laboratorio, fecha de vencimiento (el sistema bloquea la venta de medicamentos vencidos) y condición de venta (*Libre*, *Bajo receta* o *Controlado*).
  - **Artículos de cuidado personal:** Pagan IVA general del **13 %**, con marca y categoría.
- **Clientes:** Registra y administra clientes validando cédula única (9 a 12 dígitos), teléfono (8 a 15 dígitos) y formato de correo. Impide eliminar clientes que ya tengan ventas registradas.
- **Ventas y Facturación (Cabecera–Detalle):** Permite armar un carrito de productos, calcula automáticamente subtotal, IVA separado por tasa (2 % y 13 %) y total, exige receta médica vigente (máximo 30 días) cuando la venta incluye medicamentos *Rx*, genera consecutivos desde MySQL y maneja **Facturas** (descuentan stock y guardan en BD) y **Proformas** (cotizaciones sin descontar stock). Al **anular** una factura, el stock se devuelve automáticamente dentro de una transacción.
- **Consultas LINQ, Reportes y Dashboard:** Ejecuta 14 consultas LINQ sobre productos, clientes y ventas, genera 3 reportes generales usando DTOs, muestra un dashboard gráfico de barras con los productos más vendidos y exporta cualquier consulta o reporte a **PDF (`.pdf`)** y **Excel (`.xlsx`)**.
- **Manejo de Errores y Validaciones:** Combina validaciones gráficas (`ErrorProvider` en WinForms), validaciones de dominio en las entidades, excepciones propias y registro automático de errores técnicos en `errores.txt`.

### Patrones de diseño y arquitectura aplicados
| Patrón | Dónde se aplica | Para qué sirve en el proyecto |
|---|---|---|
| **Arquitectura en Capas** | `WinForms` → `Negocio` → `Datos` → `Entidades` | Separa interfaz gráfica, lógica de negocio, acceso SQL y dominio. |
| **Repositorio** | `IRepositorio<T>`, `IRepositorioProductos` | Desacopla los servicios de negocio de MySQL mediante contratos CRUD. |
| **DAO** | `ProductoDao`, `ClienteDao`, `VentaDao` | Encapsula las consultas SQL parametrizadas (anti-SQL Injection) y transacciones. |
| **Factory** | `RepositorioFactory` | Centraliza la lectura de `conexion.local.json`, valida MySQL y crea los 3 DAO. |
| **DTO + Mappers** | `Dtos.cs` + `Mapeadores.cs` | Transfiere objetos planos hacia reportes y pantallas sin exponer lógica interna. |
| **Template Method y Polimorfismo** | `Comprobante` (`Factura`/`Proforma`), `Producto` (`Medicamento`/`Articulo`) | Reutiliza el formato común de impresión y cambia comportamiento según el tipo concreto. |

---

## 2. Diagrama de Capas

```mermaid
flowchart TB
    W["1. FarmaciaUTC.WinForms (Presentación) - Formularios, DataGridView, ErrorProvider, Dashboard"]
    N["2. FarmaciaUTC.Negocio (Negocio) - Servicios, Consultas LINQ, Facturación, DTOs, PDF/Excel"]
    D["3. FarmaciaUTC.Datos (Datos) - IRepositorio, RepositorioFactory, DAOs MySQL, RegistroErrores"]
    E["4. FarmaciaUTC.Entidades (Dominio) - Entidades POO, Validaciones, Excepciones"]
    T["5. FarmaciaUTC.Tests (Testing) - Pruebas MSTest"]
    B[("MySQL 8 - Base de datos farmacia_utc")]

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

## 3. Diagrama de Clases — Capa de Dominio (`FarmaciaUTC.Entidades`)

### 3.1 Entidades del negocio, herencia y relaciones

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
        +ToString() string
    }

    class CondicionVenta {
        <<enumeration>>
        Libre = 0
        BajoReceta = 1
        Controlado = 2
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
        +PuedeVenderse() bool
        +HayStock(int cantidad) bool
        +DescontarStock(int cantidad) void
        +AumentarStock(int cantidad) void
        +ObtenerErrores() IReadOnlyList~string~
        +ToString() string
    }

    class Medicamento {
        +decimal TasaIvaMedicamentos$
        +string PrincipioActivo
        +string Concentracion
        +string Presentacion
        +string Laboratorio
        +CondicionVenta Condicion
        +DateTime FechaVencimiento
        +decimal TasaImpuesto
        +string Tipo
        +RequiereReceta() bool
        +EstaVencido() bool
        +DiasParaVencer() int
        +PuedeVenderse() bool
        +ObtenerErrores() IReadOnlyList~string~
    }

    class ArticuloCuidadoPersonal {
        +decimal TasaIvaGeneral$
        +string Marca
        +string Categoria
        +decimal TasaImpuesto
        +string Tipo
        +ObtenerErrores() IReadOnlyList~string~
    }

    class Venta {
        -List~DetalleVenta~ _detalles
        +DateTime Fecha
        +int ClienteId
        +string NombreCliente
        +string NumeroComprobante
        +Receta? Receta
        +IReadOnlyList~DetalleVenta~ Detalles
        +decimal Subtotal
        +decimal Impuesto
        +decimal Total
        +int CantidadArticulos
        +RequiereReceta() bool
        +AgregarProducto(Producto producto, int cantidad) void
        +CargarDetalle(DetalleVenta detalle) void
        +QuitarProducto(int productoId) bool
        +CantidadDe(int productoId) int
        +ObtenerErrores() IReadOnlyList~string~
        +AsegurarValida() void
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
        +ObtenerErrores() IReadOnlyList~string~
    }

    class Receta {
        +int DiasVigencia$
        +string Numero
        +string NombreMedico
        +string CodigoMedico
        +DateTime FechaEmision
        +EstaVigente(DateTime fecha) bool
        +ObtenerErrores() IReadOnlyList~string~
        +ToString() string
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

### 3.2 Excepciones propias y Utilidades (`Excepciones.cs`, `Utilidades.cs`)

```mermaid
classDiagram
    direction LR

    class Exception {
        +string Message
    }

    class ValidacionException {
        +IReadOnlyList~string~ Errores
    }

    class RecetaRequeridaException {
    }

    class StockInsuficienteException {
        +string? NombreProducto
        +int? Disponible
        +int? Solicitado
    }

    class MedicamentoVencidoException {
        +string? NombreMedicamento
        +DateTime? FechaVencimiento
    }

    class Formato {
        <<static>>
        +CultureInfo Cultura$
        +Moneda(decimal monto)$ string
        +Recortar(string texto, int largoMaximo)$ string
    }

    class Validaciones {
        <<static>>
        -Regex PatronCorreo$
        +EsCorreoValido(string? correo)$ bool
        +EsTelefonoValido(string? telefono)$ bool
        +EsCedulaValida(string? cedula)$ bool
        -ContarDigitos(string texto, bool permitirEspacios)$ int
    }

    Exception <|-- ValidacionException
    ValidacionException <|-- RecetaRequeridaException
    Exception <|-- StockInsuficienteException
    Exception <|-- MedicamentoVencidoException
```

---

## 4. Diagrama de Clases — Capa de Datos (`FarmaciaUTC.Datos`)

```mermaid
classDiagram
    direction TB

    class IRepositorio~T~ {
        <<interface>>
        +Agregar(T entidad) T
        +ObtenerPorId(int id) T?
        +ObtenerTodos() IReadOnlyList~T~
        +Actualizar(T entidad) bool
        +Eliminar(int id) bool
    }

    class IRepositorioProductos {
        <<interface>>
        +ObtenerPorCodigo(string codigo) Producto?
    }

    class RepositoriosMySql {
        <<record>>
        +IRepositorioProductos Productos
        +IRepositorio~Cliente~ Clientes
        +IRepositorio~Venta~ Ventas
    }

    class RepositorioFactory {
        <<static>>
        +CrearMySql(string? rutaArchivo)$ RepositoriosMySql
        -BuscarArchivoConexion()$ string?
    }

    class ConexionMySql {
        -string _cadenaConexion
        +DesdeArchivo(string rutaArchivo)$ ConexionMySql
        +Abrir() MySqlConnection
        ~Ejecutar~T~(string mensajeError, Func accion) T
        ~EjecutarTransaccion(string mensajeError, Action accion) void
        ~CrearComando(string sql, MySqlConnection con, MySqlTransaction? tx, parametros)$ MySqlCommand
    }

    class ProductoDao {
        -string TipoMedicamento$
        -string TipoArticulo$
        -int ErrorFilaReferenciada$
        -ConexionMySql _conexion
        +Agregar(Producto entidad) Producto
        +ObtenerPorId(int id) Producto?
        +ObtenerPorCodigo(string codigo) Producto?
        +ObtenerTodos() IReadOnlyList~Producto~
        +Actualizar(Producto entidad) bool
        +Eliminar(int id) bool
        -Parametros(Producto p)$ array
        -Mapear(DbDataReader f)$ Producto
    }

    class ClienteDao {
        -int ErrorFilaReferenciada$
        -ConexionMySql _conexion
        +Agregar(Cliente entidad) Cliente
        +ObtenerPorId(int id) Cliente?
        +ObtenerTodos() IReadOnlyList~Cliente~
        +Actualizar(Cliente entidad) bool
        +Eliminar(int id) bool
        -Parametros(Cliente c)$ array
        -Mapear(DbDataReader f)$ Cliente
    }

    class VentaDao {
        -string SqlSelectVentas$
        -ConexionMySql _conexion
        +Agregar(Venta entidad) Venta
        +RegistrarConStock(Venta venta) Venta
        +AnularConStock(int ventaId) bool
        +ObtenerUltimoConsecutivo(string prefijo) int
        +ObtenerPorId(int id) Venta?
        +ObtenerTodos() IReadOnlyList~Venta~
        +Actualizar(Venta entidad) bool
        +Eliminar(int id) bool
        -InsertarVentaCompleta(Venta v, MySqlConnection con, MySqlTransaction tx)$ void
        -EliminarEnTransaccion(int id, MySqlConnection con, MySqlTransaction tx)$ bool
        -MapearVenta(DbDataReader f)$ Venta
        -MapearDetalle(DbDataReader f)$ DetalleVenta
    }

    class DatosException {
        +string Message
    }

    class RegistroErrores {
        <<static>>
        -object _bloqueo$
        -string _rutaArchivo$
        +string RutaArchivo$
        +Registrar(Exception excepcion, string? contexto)$ void
        +Registrar(string mensaje, string? contexto)$ void
        -EscribirBloque(string cuerpo, string? contexto)$ void
    }

    IRepositorio <|-- IRepositorioProductos
    IRepositorioProductos <|.. ProductoDao
    IRepositorio <|.. ClienteDao
    IRepositorio <|.. VentaDao

    ProductoDao --> ConexionMySql : usa
    ClienteDao --> ConexionMySql : usa
    VentaDao --> ConexionMySql : usa
    ConexionMySql ..> DatosException : lanza

    RepositorioFactory ..> ConexionMySql : lee JSON y abre
    RepositorioFactory ..> RepositoriosMySql : retorna
    RepositorioFactory ..> ProductoDao : crea
    RepositorioFactory ..> ClienteDao : crea
    RepositorioFactory ..> VentaDao : crea
```

---

## 5. Diagrama de Clases — Capa de Negocio (`FarmaciaUTC.Negocio`)

### 5.1 Servicios, Facturación, Consultas LINQ y Exportación

```mermaid
classDiagram
    direction TB

    class ServicioProductos {
        -IRepositorioProductos _repositorio
        +Listar() IReadOnlyList~Producto~
        +ObtenerPorId(int id) Producto?
        +ObtenerPorCodigo(string codigo) Producto?
        +Agregar~T~(T producto) T
        +Actualizar(Producto producto) void
        +Eliminar(int id) void
        -Normalizar(Producto producto)$ void
    }

    class ServicioClientes {
        -IRepositorio~Cliente~ _repositorio
        +Listar() IReadOnlyList~Cliente~
        +ObtenerPorId(int id) Cliente?
        +Agregar(Cliente cliente) Cliente
        +Actualizar(Cliente cliente) void
        +Eliminar(int id) void
        -VerificarCedulaUnica(Cliente cliente) void
        -Normalizar(Cliente cliente)$ void
    }

    class ServicioVentas {
        -IRepositorio~Venta~ _ventas
        -IRepositorioProductos _productos
        -IRepositorio~Cliente~ _clientes
        -Dictionary~string,int~ _consecutivos
        +Listar() IReadOnlyList~Venta~
        +ObtenerPorId(int id) Venta?
        +Emitir(Comprobante comprobante) Comprobante
        +Anular(int ventaId) void
        -GenerarNumero(string prefijo) string
    }

    class IImprimible {
        <<interface>>
        +Imprimir() string
    }

    class Comprobante {
        <<abstract>>
        #int Ancho$
        +string NombreComercio$
        +Venta Venta
        +string Numero
        +string Titulo*
        +string Prefijo*
        +bool RegistraVenta*
        +Imprimir() string
        #ObtenerPiePagina()* string
        #Centrar(string texto)$ string
    }

    class Factura {
        +string Titulo
        +string Prefijo
        +bool RegistraVenta
        #ObtenerPiePagina() string
    }

    class Proforma {
        +int DiasValidez
        +DateTime FechaVencimiento
        +string Titulo
        +string Prefijo
        +bool RegistraVenta
        #ObtenerPiePagina() string
    }

    class ServicioConsultas {
        -IRepositorioProductos _productos
        -IRepositorio~Cliente~ _clientes
        -IRepositorio~Venta~ _ventas
        +ProductosConStockBajo(int umbral) List~Producto~
        +BuscarProductos(string texto) List~Producto~
        +ProductosPorRangoDePrecio(decimal min, decimal max) List~Producto~
        +ValorTotalInventario() decimal
        +InventarioPorCodigo() Dictionary~string,int~
        +CantidadPorTipo() Dictionary~string,int~
        +ProductosMasVendidos(int cantidad) List~ProductoVendido~
        +MedicamentosVencidos() List~Medicamento~
        +MedicamentosPorVencer(int dias) List~Medicamento~
        +BuscarPorPrincipioActivo(string texto) List~Medicamento~
        +MedicamentosConReceta() List~Medicamento~
        +ResumenPorCliente() List~ResumenCliente~
        +ClientesSinCompras() List~Cliente~
        +VentasEntreFechas(DateTime desde, DateTime hasta) List~Venta~
        +VentasConReceta() List~Venta~
        +VentasPorMes() List~VentasMensuales~
        +ImpuestoPorTasa() Dictionary~decimal,decimal~
        +ObtenerEstadisticas() EstadisticasVentas
    }

    class ProductoVendido {
        <<record>>
        +string Codigo
        +string Nombre
        +int UnidadesVendidas
        +decimal Ingresos
    }

    class ResumenCliente {
        <<record>>
        +int ClienteId
        +string Nombre
        +int CantidadCompras
        +decimal TotalComprado
    }

    class VentasMensuales {
        <<record>>
        +int Anio
        +int Mes
        +int CantidadVentas
        +decimal Total
        +string NombreMes
    }

    class EstadisticasVentas {
        <<record>>
        +int CantidadVentas
        +decimal TotalVendido
        +decimal PromedioVenta
        +decimal VentaMayor
        +decimal VentaMenor
    }

    class ExportadorReportes {
        <<static>>
        +ExportarExcel(string ruta, string titulo, IReadOnlyList~string~ cols, IReadOnlyList~string[]~ filas)$ void
        +ExportarPdf(string ruta, string titulo, IReadOnlyList~string~ cols, IReadOnlyList~string[]~ filas)$ void
        -EscribirEntrada(ZipArchive zip, string nombre, string contenido)$ void
        -AgregarFilaXml(StringBuilder sb, int numFila, IReadOnlyList~string~ valores)$ void
        -FormatearLinea(IReadOnlyList~string~ celdas, int ancho)$ string
        -EscaparPdf(string texto)$ string
    }

    IImprimible <|.. Comprobante
    Comprobante <|-- Factura
    Comprobante <|-- Proforma
    ServicioVentas ..> Comprobante : procesa polimórficamente
    ServicioConsultas ..> ProductoVendido : genera
    ServicioConsultas ..> ResumenCliente : genera
    ServicioConsultas ..> VentasMensuales : genera
    ServicioConsultas ..> EstadisticasVentas : genera
```

### 5.2 DTOs y Mapeadores (`Dtos.cs`, `Mapeadores.cs`)

```mermaid
classDiagram
    direction TB

    class ClienteDto {
        +int Id
        +string Cedula
        +string Nombre
        +string Telefono
        +string Correo
        +DateTime FechaRegistro
    }

    class ProductoDto {
        +int Id
        +string Codigo
        +string Nombre
        +string Descripcion
        +decimal Precio
        +int Stock
        +string Tipo
        +decimal TasaImpuesto
        +string? PrincipioActivo
        +string? Concentracion
        +string? Presentacion
        +string? Laboratorio
        +CondicionVenta? Condicion
        +DateTime? FechaVencimiento
        +string? Marca
        +string? Categoria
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

    class VentaDto {
        +int Id
        +DateTime Fecha
        +int ClienteId
        +string NombreCliente
        +string NumeroComprobante
        +string? NumeroReceta
        +string? NombreMedico
        +string? CodigoMedico
        +DateTime? FechaEmisionReceta
        +int? DiasVigenciaReceta
        +List~DetalleVentaDto~ Detalles
        +decimal Subtotal
        +decimal Impuesto
        +decimal Total
    }

    class ClienteMapper {
        <<static>>
        +MapearADto(Cliente c)$ ClienteDto
        +MapearDesdeDto(ClienteDto dto)$ Cliente
    }

    class ProductoMapper {
        <<static>>
        +MapearADto(Producto p)$ ProductoDto
        +MapearDesdeDto(ProductoDto dto)$ Producto
    }

    class DetalleVentaMapper {
        <<static>>
        +MapearADto(DetalleVenta d)$ DetalleVentaDto
        +MapearDesdeDto(DetalleVentaDto dto)$ DetalleVenta
    }

    class VentaMapper {
        <<static>>
        +MapearADto(Venta v)$ VentaDto
        +MapearDesdeDto(VentaDto dto)$ Venta
    }

    VentaDto "1" *-- "0..*" DetalleVentaDto : contiene
    ClienteMapper ..> ClienteDto : convierte
    ProductoMapper ..> ProductoDto : convierte
    DetalleVentaMapper ..> DetalleVentaDto : convierte
    VentaMapper ..> VentaDto : convierte
    VentaMapper ..> DetalleVentaMapper : usa
```

---

## 6. Diagrama de Clases — Capa de Presentación (`FarmaciaUTC.WinForms`)

```mermaid
classDiagram
    direction TB

    class Program {
        <<static>>
        -Main()$ void
    }

    class Ui {
        <<static>>
        +Color Primario$
        +Color Oscuro$
        +Color Peligro$
        +Color Gris$
        +Etiqueta(string texto, int x, int y)$ Label
        +Titulo(string texto, int x, int y)$ Label
        +Boton(string texto, int x, int y, int ancho, Color color, Action accion, int alto)$ Button
        +PintarBoton(Button boton, Color color)$ void
        +ConfigurarTabla(DataGridView tabla)$ void
        +Info(string mensaje)$ void
        +Error(Exception ex)$ void
        +Confirmar(string pregunta)$ bool
    }

    class FrmPrincipal {
        -Panel _pnlContenido
        -Button[] _botones
        -Form? _actual
        -CrearBotonMenu(string texto, int x, Func~Form~ fabrica, int ancho) Button
        -Abrir(Form formulario, Button activo) void
    }

    class FrmProductos {
        -ServicioProductos _servicio
        -DataGridView _tabla
        -ErrorProvider _errores
        -int? _idActual
        -CargarTabla() void
        -Tabla_CellClick(object sender, DataGridViewCellEventArgs e) void
        -Guardar() void
        -Eliminar() void
        -Limpiar() void
    }

    class FrmClientes {
        -ServicioClientes _servicio
        -DataGridView _tabla
        -ErrorProvider _errores
        -int? _idActual
        -DateTime _fechaRegistro
        -CargarTabla() void
        -Tabla_CellClick(object sender, DataGridViewCellEventArgs e) void
        -Guardar() void
        -Eliminar() void
        -Limpiar() void
    }

    class FrmVentas {
        -ServicioVentas _ventas
        -ServicioProductos _productos
        -ServicioClientes _clientes
        -ErrorProvider _errores
        -Venta _actual
        -CargarCombos() void
        -AgregarLinea() void
        -QuitarLinea() void
        -Emitir(bool esFactura) void
        -Historial_CellClick(object sender, DataGridViewCellEventArgs e) void
        -Anular() void
        -RefrescarLineas() void
        -CargarHistorial() void
        -ReiniciarVenta() void
    }

    class FrmConsultas {
        -ServicioConsultas _consultas
        -ServicioProductos _productos
        -ServicioClientes _clientes
        -ServicioVentas _ventas
        -DataGridView _tabla
        -Panel _pnlGrafico
        -ConfigurarParametros() void
        -Ejecutar() void
        -ConstruirEstadisticas() object
        -Exportar(bool esPdf) void
        -DibujarDashboard(object sender, PaintEventArgs e) void
    }

    Program --> FrmPrincipal : inicia
    FrmPrincipal --> FrmProductos : incrusta
    FrmPrincipal --> FrmClientes : incrusta
    FrmPrincipal --> FrmVentas : incrusta
    FrmPrincipal --> FrmConsultas : incrusta
    FrmProductos ..> Ui : usa
    FrmClientes ..> Ui : usa
    FrmVentas ..> Ui : usa
    FrmConsultas ..> Ui : usa
```

---

## 7. Modelo de Base de Datos (`database/farmacia.sql`)

```mermaid
erDiagram
    clientes ||--o{ ventas : realiza
    recetas ||--o| ventas : respalda
    ventas ||--|{ detalle_venta : contiene
    productos ||--o{ detalle_venta : vendido_en

    clientes {
        int id PK
        varchar cedula UK
        varchar nombre
        varchar telefono
        varchar correo
        date fecha_registro
    }

    productos {
        int id PK
        enum tipo
        varchar codigo UK
        varchar nombre
        varchar descripcion
        decimal precio
        int stock
        varchar principio_activo
        varchar concentracion
        varchar presentacion
        varchar laboratorio
        tinyint condicion_venta
        date fecha_vencimiento
        varchar marca
        varchar categoria
    }

    recetas {
        int id PK
        varchar numero
        varchar nombre_medico
        varchar codigo_medico
        date fecha_emision
    }

    ventas {
        int id PK
        varchar numero_comprobante UK
        datetime fecha
        int cliente_id FK
        varchar nombre_cliente
        int receta_id FK
    }

    detalle_venta {
        int id PK
        int venta_id FK
        int producto_id FK
        varchar codigo_producto
        varchar nombre_producto
        int cantidad
        decimal precio_unitario
        decimal tasa_impuesto
        boolean requiere_receta
    }
```

---

## 8. Cómo se Integra Todo el Sistema (Flujo de Principio a Fin)

### 8.1 Arranque del sistema (`Program.cs` + `RepositorioFactory`)
1. Al ejecutar `FarmaciaUTC.WinForms`, `Program.Main()` llama a **`RepositorioFactory.CrearMySql()`**.
2. `RepositorioFactory` busca `conexion.local.json`, comprueba que tenga una contraseña configurada y crea un objeto `ConexionMySql`.
3. `ConexionMySql.Abrir()` prueba de inmediato la conexión con MySQL 8 (`farmacia_utc`). Si el servidor está apagado o la clave es incorrecta, lanza `DatosException`, `RegistroErrores` guarda el detalle en `errores.txt` y el programa avisa con un `MessageBox` claro.
4. Con la conexión lista, el Factory instancia **`ProductoDao`**, **`ClienteDao`** y **`VentaDao`** y los devuelve envueltos como interfaces **`IRepositorio` / `IRepositorioProductos`**.
5. `Program` inyecta esos repositorios en los 4 servicios (`ServicioProductos`, `ServicioClientes`, `ServicioVentas`, `ServicioConsultas`) y abre **`FrmPrincipal`**.

### 8.2 Flujo completo de una venta (Diagrama de Secuencia)

```mermaid
sequenceDiagram
    actor Usuario
    participant FV as FrmVentas
    participant SV as ServicioVentas
    participant V as Venta / Factura
    participant VD as VentaDao
    participant CM as ConexionMySql
    participant DB as MySQL 8

    Usuario->>FV: Selecciona cliente, agrega productos y pulsa "Emitir Factura"
    FV->>V: Asigna Cliente, Receta (si Rx) y crea Factura(venta)
    FV->>SV: Emitir(factura)
    SV->>V: AsegurarValida() (valida cliente, detalles y receta vigente)
    SV->>SV: Verifica existencia, vencimiento y stock disponible
    SV->>VD: ObtenerUltimoConsecutivo("F")
    VD->>DB: SELECT MAX(...) FROM ventas
    DB-->>VD: Último número (ej. 3)
    SV->>V: Asigna Numero = "F-000004"
    SV->>VD: RegistrarConStock(venta)
    VD->>CM: EjecutarTransaccion(...)
    CM->>DB: BEGIN TRANSACTION
    VD->>DB: UPDATE productos SET stock = stock - @c (por cada línea)
    VD->>DB: INSERT INTO recetas (si aplica)
    VD->>DB: INSERT INTO ventas
    VD->>DB: INSERT INTO detalle_venta (por cada línea)
    CM->>DB: COMMIT (o ROLLBACK si cualquier paso falla)
    SV-->>FV: Devuelve factura emitida
    FV->>V: factura.Imprimir()
    FV-->>Usuario: Muestra comprobante impreso y actualiza stock e historial
```

### 8.3 Flujo de Productos y Clientes (CRUD)
- **Pantalla (`FrmProductos` / `FrmClientes`):** Al presionar *Guardar*, primero ejecuta las validaciones visuales con `ErrorProvider`. Si están completas, construye la entidad (`Medicamento`, `ArticuloCuidadoPersonal` o `Cliente`) y llama al servicio correspondiente.
- **Negocio (`ServicioProductos` / `ServicioClientes`):** Normaliza textos (mayúsculas en código, minúsculas en correo, `Trim()`), llama a `AsegurarValida()` y revisa unicidad (código de producto único, cédula única, y no cambiar el tipo de un producto existente).
- **Datos (`ProductoDao` / `ClienteDao`):** Ejecuta el SQL con parámetros (`@codigo`, `@cedula`, etc.) a través de `ConexionMySql.Ejecutar(...)`. Al eliminar, si MySQL devuelve el error `1451` (clave foránea referenciada en ventas), lo traduce a un mensaje amigable.

### 8.4 Flujo de Consultas LINQ, DTOs, Dashboard y Exportación PDF/Excel
- **Consultas (`FrmConsultas` → `ServicioConsultas`):** Las opciones 1 a 14 llaman directamente a los métodos LINQ (`Where`, `GroupBy`, `GroupJoin`, `SelectMany`, `OfType`, `Sum`, `Average`, `OrderBy`) y cargan el resultado en el `DataGridView`.
- **Reportes con DTOs (opciones 15 a 17):** Toman las listas de los servicios CRUD y las convierten mediante `ProductoMapper`, `ClienteMapper` y `VentaMapper` hacia `ProductoDto`, `ClienteDto` y `VentaDto`.
- **Dashboard gráfico:** Cada vez que se actualiza la pantalla, `DibujarDashboard` consulta estadísticas y el top de productos más vendidos y dibuja las barras proporcionales en el panel inferior.
- **Exportación (`ExportadorReportes`):** Los botones **Exportar PDF** y **Exportar Excel** leen las columnas y filas actualmente visibles en el `DataGridView` y generan archivos `.pdf` (PDF 1.4 multipágina) o `.xlsx` (OpenXML) listos para abrir.
