# Guía Completa de Arquitectura, Diagramas UML y Defensa — Farmacia UTC

> Documento diseñado para **entender, estudiar y defender** todo el proyecto **Farmacia UTC** de principio a fin.
> Todos los diagramas están en formato **Mermaid**: GitHub los renderiza automáticamente y también puedes abrirlos o exportarlos a imagen en <https://mermaid.live>.

---

## 1. Resumen Ejecutivo (Entiende el Proyecto en 2 Minutos)

**Farmacia UTC** es un sistema de escritorio para administrar el inventario, los clientes, la facturación y los reportes de una farmacia. Está construido en **C# (.NET 10)** con interfaz gráfica **WinForms**, persistencia en **MySQL 8** y pruebas unitarias de caja negra en **MSTest**, organizado en **5 proyectos (30 archivos `.cs`)**.

### 1.1 Flujo de funcionamiento del usuario (las 4 fases)

```mermaid
flowchart LR
    F1["1. Inventario - Productos\n(Medicamentos IVA 2% y\nCuidado personal IVA 13%)"]
    F2["2. Cartera - Clientes\n(Cédula, nombre,\nteléfono y correo)"]
    F3["3. Facturación - Ventas\n(Carrito, Receta Rx, Proforma,\nFactura, Historial y Anulación)"]
    F4["4. Consultas y Reportes\n(14 LINQ, 3 reportes DTO,\nDashboard, PDF y Excel)"]

    F1 --> F3
    F2 --> F3
    F3 --> F4
```

- **Prerrequisitos para vender:** antes de facturar deben existir al menos **1 producto disponible** (no vencido y con stock > 0) y **1 cliente registrado**. Entre Productos y Clientes no importa cuál se cree primero.
- **Facturación:** el sistema arma un carrito (cabecera–detalle), calcula automáticamente **Subtotal + IVA separado por tasa (2 % / 13 %) + Total**, exige **receta médica vigente (máx. 30 días)** si hay medicamentos *Bajo receta* o *Controlados*, y permite emitir **Proforma** (cotización sin tocar stock) o **Factura** (guarda en MySQL y descuenta stock en una sola transacción).
- **Stock en cero y Anulación:** vender la última unidad deja el producto con `stock = 0` sin eliminarlo del catálogo. En **Ventas**, el historial está oculto bajo el botón **Ver historial**; desde ahí se puede consultar cualquier factura o **anularla**, devolviendo las unidades al mismo producto existente (si algún producto de la venta ya no existiera, la anulación se bloquea y hace *rollback*).

### 1.2 Mapa de Criterios de Evaluación vs. Clases del Proyecto

| Criterio (Peso) | Qué pide el enunciado | Dónde está implementado en el proyecto |
|---|---|---|
| **Funcionalidad (20 %)** | CRUD de productos y clientes, ventas cabecera–detalle, totales y stock automáticos | `ServicioProductos`, `ServicioClientes`, `ServicioVentas`, `Venta`, `DetalleVenta`, `Factura`, `Proforma` |
| **Arquitectura en capas (20 %)** | Presentación, Negocio y Datos con patrones DAO, DTO, Repositorio y Factory | 4 capas + `IRepositorio<T>`, `ProductoDao`/`ClienteDao`/`VentaDao`, `RepositorioFactory`, `Dtos.cs`, `Mapeadores.cs` |
| **Base de datos (15 %)** | Modelo relacional MySQL, consultas parametrizadas, integridad y transacciones | `database/farmacia.sql`, `ConexionMySql` (`@parametros` + `EjecutarTransaccion`), `VentaDao` |
| **Interfaz gráfica (15 %)** | WinForms claros, `DataGridView`, validaciones gráficas | `FrmPrincipal`, `FrmProductos`, `FrmClientes`, `FrmVentas`, `FrmConsultas`, `Ui`, `ErrorProvider` |
| **Reportes (15 %)** | Listados, consultas LINQ, exportación PDF/Excel y dashboard gráfico | `ServicioConsultas` (14 consultas LINQ), `ExportadorReportes` (PDF 1.4 y XLSX), `FrmConsultas.DibujarDashboard` |
| **Buenas prácticas (10 %)** | Nombres claros, comentarios XML, POO y SOLID | Comentarios XML `///` en todo el código, herencia/polimorfismo, inyección por interfaces, `RegistroErrores` |
| **Testing (5 %)** | Pruebas unitarias en MSTest | `FarmaciaUTC.Tests`: `Escenario.cs` + `SistemaTests.cs` (15 pruebas de caja negra, 0 omitidas) |

### 1.3 Mapa rápido de los archivos del proyecto

| Proyecto / Carpeta | Archivos | Responsabilidad principal |
|---|---|---|
| `FarmaciaUTC.Entidades` (6 `.cs`) | `EntidadBase.cs`, `Cliente.cs`, `Producto.cs`, `Venta.cs`, `Excepciones.cs`, `Utilidades.cs` | Reglas del dominio, herencia POO, cálculos de totales/IVA, validaciones y excepciones propias. No depende de ninguna otra capa. |
| `FarmaciaUTC.Datos` (7 `.cs`) | `IRepositorio.cs`, `RepositorioFactory.cs`, `ConexionMySql.cs`, `ProductoDao.cs`, `ClienteDao.cs`, `VentaDao.cs`, `RegistroErrores.cs` | Contratos de repositorio, lectura de `conexion.local.json`, consultas SQL parametrizadas, transacciones MySQL y bitácora `errores.txt`. |
| `FarmaciaUTC.Negocio` (8 `.cs`) | `ServicioProductos.cs`, `ServicioClientes.cs`, `ServicioVentas.cs`, `ServicioConsultas.cs`, `Facturacion.cs`, `Dtos.cs`, `Mapeadores.cs`, `ExportadorReportes.cs` | Orquestación de casos de uso, polimorfismo de Factura/Proforma, 14 consultas LINQ, DTOs/Mappers y generación nativa de PDF y Excel. |
| `FarmaciaUTC.WinForms` (7 `.cs`) | `Program.cs`, `Ui.cs`, `FrmPrincipal.cs`, `FrmProductos.cs`, `FrmClientes.cs`, `FrmVentas.cs`, `FrmConsultas.cs` | Interfaz de escritorio escalable por DPI, validaciones visuales (`ErrorProvider`), tablas autoajustables y dashboard gráfico. |
| `FarmaciaUTC.Tests` (2 `.cs`) | `Escenario.cs`, `SistemaTests.cs` | 15 pruebas unitarias de caja negra en MSTest sobre todos los módulos usando repositorios fake en memoria. |
| `database/` + raíz | `farmacia.sql`, `datos_prueba.sql`, `conexion.ejemplo.json`, `conexion.local.json` | Esquema relacional de 5 tablas, datos iniciales opcionales y configuración local de MySQL (no se sube a Git). |

---

## 2. Arquitectura en Capas y Patrones de Diseño

```mermaid
flowchart TB
    W["1. FarmaciaUTC.WinForms (Presentación)\nProgram, Ui, FrmPrincipal, FrmProductos,\nFrmClientes, FrmVentas, FrmConsultas"]
    N["2. FarmaciaUTC.Negocio (Lógica de Negocio)\nServicios CRUD/Ventas, ServicioConsultas (LINQ),\nFacturacion, DTOs, Mapeadores, ExportadorReportes"]
    D["3. FarmaciaUTC.Datos (Acceso a Datos)\nIRepositorio, RepositorioFactory, ConexionMySql,\nProductoDao, ClienteDao, VentaDao, RegistroErrores"]
    E["4. FarmaciaUTC.Entidades (Dominio)\nEntidades POO, Validaciones, Formato, Excepciones"]
    T["5. FarmaciaUTC.Tests (Testing MSTest)\nEscenario (RepoFake) + SistemaTests (15 pruebas)"]
    B[("MySQL 8\nBase de datos: farmacia_utc")]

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

### Regla clave de la arquitectura
- **Las capas superiores llaman a las inferiores, nunca al revés.** `Entidades` está en el centro y no conoce ni WinForms ni MySQL.
- **Inversión de dependencias (DIP de SOLID):** `ServicioProductos`, `ServicioClientes`, `ServicioVentas` y `ServicioConsultas` reciben interfaces (`IRepositorio<T>` / `IRepositorioProductos`) por constructor. En producción reciben los DAO de MySQL (creados por `RepositorioFactory`); en las pruebas unitarias reciben `RepoFake` en memoria **sin cambiar ni una línea del negocio**.

### Patrones de diseño y conceptos POO aplicados

| Concepto / Patrón | Dónde se aplica | Cómo explicarlo en la defensa |
|---|---|---|
| **Herencia** | `EntidadBase` → `Persona` → `Cliente`; `EntidadBase` → `Producto` → `Medicamento` / `ArticuloCuidadoPersonal` | Evita repetir propiedades comunes (`Id`, `Nombre`, `Precio`, `Stock`, validaciones base). |
| **Polimorfismo** | `Producto.TasaImpuesto` (2 % vs 13 %), `Producto.PuedeVenderse()`, `Comprobante` (`Factura` vs `Proforma`) | `Venta` y `ServicioVentas` trabajan con la clase base sin usar `if` por cada tipo concreto. |
| **Template Method** | `Comprobante.Imprimir()` delega el pie de página a `ObtenerPiePagina()` | El encabezado y cuerpo del recibo se escriben una sola vez; `Factura` y `Proforma` solo personalizan su cierre y si registran venta. |
| **Repositorio** | `IRepositorio<T>` y `IRepositorioProductos` | Contrato CRUD que desacopla los servicios de negocio del motor de base de datos. |
| **DAO** | `ProductoDao`, `ClienteDao`, `VentaDao` | Cada DAO encapsula el SQL de su tabla/agregado, evitando mezclar SQL en formularios o servicios. |
| **Factory** | `RepositorioFactory.CrearMySql()` | Centraliza la lectura de `conexion.local.json`, prueba la conexión MySQL y construye los 3 DAO listos para usar. |
| **DTO + Mapper** | `ProductoDto`, `ClienteDto`, `VentaDto`, `DetalleVentaDto` + sus `Mapper` | Objetos planos para reportes y transporte de datos sin exponer la lógica interna de las entidades. |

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

**Reglas de dominio clave que conviene recordar:**
- `Medicamento` sobrescribe `TasaImpuesto = 0.02m` (2 %) y `PuedeVenderse() => !EstaVencido()`.
- `ArticuloCuidadoPersonal` sobrescribe `TasaImpuesto = 0.13m` (13 %) y siempre puede venderse si hay stock.
- `Producto.DescontarStock(cantidad)` permite llegar exactamente a `Stock = 0` (el producto **no se elimina** del inventario).
- `DetalleVenta` guarda una "foto" del precio, tasa de IVA y nombre al momento de la venta, así cambios futuros de precio en el catálogo no alteran facturas históricas.
- `Venta.AsegurarValida()` exige cliente válido, al menos una línea de detalle y, si algún medicamento es *BajoReceta* o *Controlado*, una `Receta` emitida hace máximo **30 días** (si falta, lanza `RecetaRequeridaException`).

### 3.2 Excepciones personalizadas y Utilidades (`Excepciones.cs`, `Utilidades.cs`)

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
        -BuscarRecetaActual(int ventaId, MySqlConnection con, MySqlTransaction tx, out int? recetaId)$ bool
        -InsertarReceta(Receta r, MySqlConnection con, MySqlTransaction tx)$ int
        -InsertarDetalle(int ventaId, DetalleVenta d, MySqlConnection con, MySqlTransaction tx)$ void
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

**Puntos clave de esta capa:**
- **Anti-SQL Injection:** todas las sentencias pasan por `ConexionMySql.CrearComando` usando parámetros (`@codigo`, `@cedula`, `@id`, etc.), nunca concatenando texto del usuario.
- **Transacciones atómicas (`EjecutarTransaccion`):**
  - `RegistrarConStock` descuenta el stock de cada línea (`WHERE id = @id AND stock >= @c`), inserta `recetas` (si aplica), `ventas` y `detalle_venta`. Si algo falla, hace `Rollback` completo.
  - `AnularConStock` suma de vuelta el stock a cada producto **verificando que exista** (`ExecuteNonQuery() == 0` → lanza error y hace `Rollback`), borra la venta (y sus detalles en cascada) y borra la receta asociada.
- **Integridad referencial amigable:** `ProductoDao.Eliminar` y `ClienteDao.Eliminar` capturan el error MySQL `1451` (clave foránea referenciada en ventas) y muestran un mensaje claro al usuario.

---

## 5. Diagrama de Clases — Capa de Negocio (`FarmaciaUTC.Negocio`)

### 5.1 Servicios, Facturación, Consultas LINQ y Exportador PDF/Excel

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
        -LineaTotal(string etiqueta, decimal monto)$ string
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

### 5.3 Catálogo de las 17 opciones en Consultas y Reportes (`FrmConsultas`)

| # | Opción en pantalla | Método llamado | Operadores LINQ / Patrón usado |
|---|---|---|---|
| 1 | Medicamentos vencidos | `MedicamentosVencidos()` | `OfType<Medicamento>`, `Where`, `OrderBy` |
| 2 | Medicamentos por vencer (días) | `MedicamentosPorVencer(n)` | `OfType<Medicamento>`, `Where`, `OrderBy` |
| 3 | Buscar por principio activo | `BuscarPorPrincipioActivo(txt)` | Sintaxis de consulta (`from ... where ... orderby ... select`) |
| 4 | Medicamentos que requieren receta | `MedicamentosConReceta()` | `OfType<Medicamento>`, `Where`, `OrderBy`, `ThenBy` |
| 5 | Productos con stock bajo | `ProductosConStockBajo(n)` | `Where`, `OrderBy`, `ThenBy` |
| 6 | Buscar productos por texto | `BuscarProductos(txt)` | `Where` (código, nombre o descripción), `OrderBy` |
| 7 | Productos por rango de precio | `ProductosPorRangoDePrecio(min, max)` | Sintaxis de consulta (`from ... where ... orderby ... select`) |
| 8 | Productos más vendidos | `ProductosMasVendidos(n)` | `SelectMany`, `GroupBy`, `Sum`, `OrderByDescending`, `Take` |
| 9 | Resumen de compras por cliente | `ResumenPorCliente()` | `GroupJoin` (incluye clientes sin compras), `Count`, `Sum` |
| 10 | Clientes sin compras | `ClientesSinCompras()` | `Select`, `ToHashSet`, consulta `where !Contains` |
| 11 | Ventas con receta | `VentasConReceta()` | `Where`, `OrderByDescending` |
| 12 | Ventas por mes | `VentasPorMes()` | `GroupBy(Year, Month)`, `Count`, `Sum`, `OrderBy` |
| 13 | Ventas entre fechas | `VentasEntreFechas(desde, hasta)` | `Where`, `OrderByDescending` |
| 14 | Estadísticas generales | `ObtenerEstadisticas()`, `ImpuestoPorTasa()`, `ValorTotalInventario()`, `CantidadPorTipo()` | `Sum`, `Average`, `Max`, `Min`, `GroupBy`, `ToDictionary` |
| 15 | Reporte general de Productos | `ProductoMapper.MapearADto` | Patrón **DTO + Mapper** |
| 16 | Reporte general de Clientes | `ClienteMapper.MapearADto` | Patrón **DTO + Mapper** |
| 17 | Reporte general de Ventas | `VentaMapper.MapearADto` | Patrón **DTO + Mapper** |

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
        -string[] ColumnasAnchas$
        +float Escala$
        +Px(int valor)$ int
        +Etiqueta(string texto)$ Label
        +Titulo(string texto)$ Label
        +Boton(string texto, Color color, Action accion, int minAncho)$ Button
        +PintarBoton(Button boton, Color color)$ void
        +FilaBotones(Button[] botones)$ FlowLayoutPanel
        +ConfigurarTabla(DataGridView tabla)$ void
        -AjustarColumnas(DataGridView tabla)$ void
        -ObtenerEscalaDpi()$ float
        +Info(string mensaje)$ void
        +Error(Exception ex)$ void
        +Confirmar(string pregunta)$ bool
    }

    class FrmPrincipal {
        -Panel _pnlContenido
        -Button[] _botones
        -Form? _actual
        -CrearBotonMenu(string texto, Func~Form~ fabrica) Button
        -Abrir(Form formulario, Button activo) void
    }

    class FrmProductos {
        -ServicioProductos _servicio
        -DataGridView _tabla
        -ErrorProvider _errores
        -int? _idActual
        -CrearTablaDosColumnas()$ TableLayoutPanel
        -AgregarSpan(TableLayoutPanel tbl, Control control, int fila)$ void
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
        -Panel _pnlHistorial
        -Button _btnHistorial
        -TextBox _txtComprobante
        -Venta _actual
        -CargarCombos() void
        -AlternarHistorial() void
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
        -TablaProductos(IEnumerable~Producto~ lista)$ object
        -TablaVentas(IEnumerable~Venta~ lista)$ object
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

**Detalles clave de la interfaz WinForms:**
- **Diseño adaptable al zoom de Windows (DPI):** `Ui.Px(...)`, `FlowLayoutPanel`, `TableLayoutPanel` y botones con `AutoSize = true` garantizan que textos, tablas y recibos no se recorten en pantallas con 100 %, 125 % o 150 % de escala.
- **Tablas inteligentes (`Ui.AjustarColumnas`):** ajustan cada columna a su contenido real y expanden la columna descriptiva principal (`Detalle`, `Nombre`, `Producto`, `Cliente`, `Correo`, `Indicador`).
- **Historial bajo demanda en Ventas:** `_pnlHistorial` arranca oculto (`Visible = false`); al pulsar **Ver historial** (`AlternarHistorial()`), se despliega en la parte inferior de `FrmVentas` con el botón **Anular venta seleccionada** y al hacer clic en una venta muestra la factura alineada en `_txtComprobante` (`Consolas`, `WordWrap = false`).
- **Manejo centralizado de errores (`Ui.Error`):** las validaciones y reglas de negocio se muestran como aviso (`Warning`); los errores técnicos inesperados se registran automáticamente en `errores.txt` mediante `RegistroErrores.Registrar(...)`.

---

## 7. Diagrama de Clases — Capa de Pruebas (`FarmaciaUTC.Tests`)

```mermaid
classDiagram
    direction LR

    class Escenario {
        +ServicioProductos Productos
        +ServicioClientes Clientes
        +ServicioVentas Ventas
        +ServicioConsultas Consultas
        +NuevoMedicamento(...)$ Medicamento
        +NuevoArticulo(...)$ ArticuloCuidadoPersonal
        +NuevoCliente(...)$ Cliente
        +NuevaReceta(...)$ Receta
    }

    class RepoFake~T~ {
        #Dictionary~int,T~ Datos
        -int _siguienteId
        +Agregar(T entidad) T
        +ObtenerPorId(int id) T?
        +ObtenerTodos() IReadOnlyList~T~
        +Actualizar(T entidad) bool
        +Eliminar(int id) bool
    }

    class RepoProductosFake {
        +ObtenerPorCodigo(string codigo) Producto?
    }

    class SistemaTests {
        +Productos_AgregarYConsultarPorCodigo_FuncionaCorrectamente() void
        +Productos_CodigoRepetido_LanzaError() void
        +Productos_DatosInvalidos_LanzaValidacionException() void
        +Clientes_AgregarYConsultar_FuncionaCorrectamente() void
        +Clientes_CedulaRepetidaOFormatoInvalido_LanzaError() void
        +Ventas_EmitirFactura_CalculaIvaDiferenciadoDescuentaStockYNumera() void
        +Ventas_EmitirProforma_NoDescuentaStockNiGuardaVenta() void
        +Ventas_SinStockSuficiente_RechazaYNoModificaInventario() void
        +Ventas_MedicamentoVencido_BloqueaLaVenta() void
        +Ventas_MedicamentoBajoReceta_ExigeRecetaVigente() void
        +Ventas_VenderTodoElStockDejaCeroYAlAnularDevuelveAlMismoProducto() void
        +Ventas_AnularSinProductoExistente_NoPermiteAnular() void
        +Consultas_DetectanVencidosStockBajoMasVendidoYSinCompras() void
        +Reportes_ExportarPdfYExcel_GeneranArchivosConContenido() void
        +FlujoCompleto_CrearVenderConsultarYAnular_FuncionaDePuntaAPunta() void
    }

    RepoFake <|-- RepoProductosFake
    Escenario *-- RepoFake : usa en memoria
    Escenario *-- RepoProductosFake : usa en memoria
    SistemaTests ..> Escenario : crea en cada prueba
```

**Resumen de las 15 pruebas de caja negra (MSTest):**
- Prueban **entradas → resultados esperados** sobre los servicios reales sin depender de MySQL (corren en ~300 ms, **15 aprobadas, 0 fallidas, 0 omitidas**).
- Cubren CRUD y validaciones de **Productos (3)** y **Clientes (2)**, reglas críticas de **Ventas y Anulación (7)**, **Consultas LINQ (1)**, **Exportación PDF/Excel (1)** y **Flujo completo de punta a punta (1)**.

---

## 8. Modelo de Base de Datos (`database/farmacia.sql`)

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

**Decisiones de diseño del esquema SQL:**
- **Herencia en tabla única (`productos`):** la columna `tipo` (`'MEDICAMENTO'` o `'ARTICULO'`) le dice a `ProductoDao.Mapear` qué subclase C# instanciar (`Medicamento` o `ArticuloCuidadoPersonal`).
- **Unicidad garantizada en BD:** `productos.codigo`, `clientes.cedula` y `ventas.numero_comprobante` tienen índice `UNIQUE`.
- **Integridad de claves foráneas:**
  - `ventas.cliente_id` y `detalle_venta.producto_id` usan **`ON DELETE RESTRICT`**: MySQL impide borrar clientes o productos que tengan ventas registradas.
  - `detalle_venta.venta_id` usa **`ON DELETE CASCADE`**: al anular una venta, MySQL elimina automáticamente todas sus líneas de detalle.

---

## 9. Cómo se Conectan Todas las Fases (Flujos de Ejecución)

### 9.1 Arranque del sistema (`Program.cs` + `RepositorioFactory`)
1. `Program.Main()` llama a **`RepositorioFactory.CrearMySql()`**.
2. `RepositorioFactory` busca `conexion.local.json`, comprueba que no tenga el texto de ejemplo `TU_CONTRASENA`, crea `ConexionMySql` y abre una conexión de prueba (`Abrir()`). Si MySQL está apagado o la clave está mal, lanza `DatosException`, guarda el detalle en `errores.txt` y avisa con un `MessageBox`.
3. Crea **`ProductoDao`**, **`ClienteDao`** y **`VentaDao`** y los devuelve agrupados como interfaces (`RepositoriosMySql`).
4. `Program` inyecta esos repositorios en los 4 servicios (`ServicioProductos`, `ServicioClientes`, `ServicioVentas`, `ServicioConsultas`) y abre **`FrmPrincipal`**.

### 9.2 Flujo de emisión de una Factura o Proforma

```mermaid
sequenceDiagram
    actor Usuario
    participant FV as FrmVentas
    participant SV as ServicioVentas
    participant V as Venta / Comprobante
    participant VD as VentaDao
    participant CM as ConexionMySql
    participant DB as MySQL 8

    Usuario->>FV: Elige cliente, agrega productos y pulsa "Emitir Factura" (o "Proforma")
    FV->>V: Asigna Cliente, Receta (si Rx) y crea Factura(venta) o Proforma(venta)
    FV->>SV: Emitir(comprobante)
    SV->>V: AsegurarValida() (cliente, detalles y receta vigente <= 30 días)
    SV->>SV: Verifica existencia del cliente, vencimientos y stock disponible
    SV->>VD: ObtenerUltimoConsecutivo("F" o "P")
    VD->>DB: SELECT MAX(...) FROM ventas
    DB-->>VD: Último consecutivo
    SV->>V: Asigna Numero (ej. "F-000004" o "P-000001")

    alt Es Factura (RegistraVenta == true)
        SV->>VD: RegistrarConStock(venta)
        VD->>CM: EjecutarTransaccion(...)
        CM->>DB: BEGIN TRANSACTION
        VD->>DB: UPDATE productos SET stock = stock - @c WHERE id = @id AND stock >= @c
        VD->>DB: INSERT INTO recetas (si aplica)
        VD->>DB: INSERT INTO ventas
        VD->>DB: INSERT INTO detalle_venta (por cada línea)
        CM->>DB: COMMIT (o ROLLBACK si cualquier paso falla)
    else Es Proforma (RegistraVenta == false)
        Note over SV: No modifica stock ni guarda registro en MySQL
    end

    SV-->>FV: Devuelve comprobante emitido
    FV->>V: comprobante.Imprimir()
    FV-->>Usuario: Muestra comprobante alineado y actualiza combos/historial
```

### 9.3 Flujo de consulta de historial y Anulación de una venta

```mermaid
sequenceDiagram
    actor Usuario
    participant FV as FrmVentas
    participant SV as ServicioVentas
    participant VD as VentaDao
    participant CM as ConexionMySql
    participant DB as MySQL 8

    Usuario->>FV: Pulsa "Ver historial" y selecciona una factura
    FV->>SV: ObtenerPorId(id)
    SV-->>FV: Venta completa (cabecera, receta y detalles)
    FV-->>Usuario: Muestra factura impresa a la derecha

    Usuario->>FV: Pulsa "Anular venta seleccionada" y confirma
    FV->>SV: Anular(ventaId)
    SV->>VD: AnularConStock(ventaId)
    VD->>CM: EjecutarTransaccion(...)
    CM->>DB: BEGIN TRANSACTION
    loop Por cada detalle de la venta
        VD->>DB: UPDATE productos SET stock = stock + @c WHERE id = @id
        alt Filas afectadas == 0 (el producto ya no existe)
            VD--xCM: Lanza InvalidOperationException
            CM->>DB: ROLLBACK (no cambia stock ni borra la venta)
        end
    end
    VD->>DB: DELETE FROM ventas WHERE id = @id (borra detalle_venta en cascada)
    VD->>DB: DELETE FROM recetas WHERE id = @recetaId (si tenía receta)
    CM->>DB: COMMIT
    SV-->>FV: Anulación exitosa
    FV-->>Usuario: Limpia recibo y recarga stock en combos e historial
```

### 9.4 Flujo de CRUD (Productos / Clientes) y Reportes (PDF / Excel)
- **Productos y Clientes (`FrmProductos` / `FrmClientes`):** al pulsar *Guardar*, primero valida en pantalla con `ErrorProvider`; luego el servicio normaliza textos (`Trim`, código en mayúsculas, correo en minúsculas), ejecuta `AsegurarValida()`, verifica unicidad (código / cédula) y llama al DAO con SQL parametrizado.
- **Consultas, Dashboard y Exportación (`FrmConsultas`):** las opciones 1–14 consultan `ServicioConsultas` (LINQ) y las 15–17 usan los `Mapper` para producir DTOs; `DibujarDashboard` mide dinámicamente los textos para dibujar las barras proporcionales; **Exportar PDF** y **Exportar Excel** envían las columnas y filas actuales de la tabla a `ExportadorReportes`, generando un `.pdf` (PDF 1.4 multipágina) o un `.xlsx` (OpenXML en `ZipArchive`) sin depender de librerías externas de pago.

---

## 10. Guía Rápida de Preguntas y Respuestas para la Defensa

1. **¿Cómo está estructurada la arquitectura del sistema?**
   En 4 capas funcionales más pruebas: **WinForms** (presentación) → **Negocio** (servicios, LINQ, facturación, DTOs, reportes) → **Datos** (interfaces `IRepositorio`, `RepositorioFactory`, `ConexionMySql` y DAOs) → **Entidades** (dominio POO sin dependencias externas), más **Tests** (MSTest).

2. **¿Dónde aplicaron herencia y polimorfismo?**
   - **Herencia:** `EntidadBase` → `Persona` → `Cliente`; `EntidadBase` → `Producto` → `Medicamento` y `ArticuloCuidadoPersonal`; `Comprobante` → `Factura` y `Proforma`.
   - **Polimorfismo:** `Producto.TasaImpuesto` devuelve `2 %` en medicamentos y `13 %` en artículos; `Producto.PuedeVenderse()` bloquea medicamentos vencidos; `ServicioVentas.Emitir(Comprobante)` procesa tanto `Factura` como `Proforma` con el mismo método cambiando solo `RegistraVenta`, `Prefijo` y `ObtenerPiePagina()`.

3. **¿Para qué existe `IRepositorio<T>` si solo usan MySQL?**
   Aplica el principio de **Inversión de Dependencias (SOLID)** y el patrón **Repositorio**: los servicios de negocio no dependen directamente de `MySqlConnection`. Gracias a eso, en `FarmaciaUTC.Tests` se inyectan repositorios `RepoFake` en memoria para ejecutar las 15 pruebas sin modificar la base de datos real.

4. **¿Dónde están los patrones DAO, DTO y Factory?**
   - **DAO:** `ProductoDao`, `ClienteDao` y `VentaDao` encapsulan todo el SQL.
   - **DTO + Mapper:** `Dtos.cs` y `Mapeadores.cs` convierten entidades a objetos planos usados en los reportes generales (opciones 15–17 de Consultas).
   - **Factory:** `RepositorioFactory.CrearMySql()` lee `conexion.local.json`, valida la conexión y construye los 3 DAOs en un solo lugar.

5. **¿Cómo previenen SQL Injection?**
   Todas las consultas en los 3 DAOs usan `ConexionMySql.CrearComando`, que agrega los valores con `Parameters.AddWithValue("@nombre", valor)` en lugar de concatenar cadenas.

6. **¿Qué garantiza que no quede stock descontado si ocurre un fallo a mitad de una venta o anulación?**
   `ConexionMySql.EjecutarTransaccion` abre una transacción MySQL (`BeginTransaction`). En `VentaDao.RegistrarConStock` y `VentaDao.AnularConStock`, el ajuste de stock, la receta, la cabecera y los detalles se ejecutan juntos: si cualquier paso falla, se ejecuta `Rollback()` y la BD queda intacta.

7. **¿Qué pasa si se venden todas las unidades de un producto y luego se anula la factura?**
   Al vender la última unidad, el producto queda con `stock = 0` sin borrarse del catálogo (además MySQL protege con `ON DELETE RESTRICT` cualquier producto con ventas). Al anular la factura, el sistema verifica que el producto siga existiendo y le suma de vuelta la cantidad vendida; si no existiera, bloquea la anulación y revierte la transacción.

8. **¿Qué diferencia hay entre Factura y Proforma?**
   Ambas heredan de `Comprobante` y calculan exactamente igual subtotal, IVA por tasa y total, pero `Factura` tiene `RegistraVenta = true` (prefijo `F`, guarda en MySQL y descuenta stock) mientras `Proforma` tiene `RegistraVenta = false` (prefijo `P`, solo genera cotización con 15 días de validez sin afectar inventario).

9. **¿Cómo funcionan las exportaciones a PDF y Excel?**
   `ExportadorReportes` genera archivos nativos desde .NET sin paquetes externos: un `.xlsx` válido empaquetando hojas XML estándar con `System.IO.Compression.ZipArchive`, y un `.pdf` válido (especificación PDF 1.4 multipágina con tabla de referencias `xref`).

10. **¿Cómo manejan los errores y las pruebas?**
    - **Errores:** 3 niveles — validación visual en WinForms (`ErrorProvider`), excepciones de negocio (`ValidacionException`, `StockInsuficienteException`, `MedicamentoVencidoException`, `RecetaRequeridaException`) mostradas como aviso, y errores técnicos (`DatosException` u otros) guardados en `errores.txt` por `RegistroErrores`.
    - **Pruebas:** 15 pruebas unitarias de caja negra en `SistemaTests.cs` (MSTest) que validan productos, clientes, facturación, proforma, stock en cero, recetas, anulación, consultas LINQ, exportación PDF/Excel y flujo completo ejecutando `dotnet test FarmaciaUTC.slnx`.
