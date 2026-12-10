# FarmaciaUTC — Sistema Completo de Ventas

Proyecto final del curso **Programación 5** (Ing. Pablo Cordero Vega), desarrollado en **C# (.NET 10)** con arquitectura en capas, interfaz gráfica **WinForms**, persistencia en **MySQL 8** y pruebas unitarias en **MSTest**.

## Funcionalidades principales

- **Productos e Inventario:** administración de **Medicamentos** (IVA 2 %, vencimiento y condición *Libre / Bajo receta / Controlado*) y **Artículos de cuidado personal** (IVA 13 %). Al agotarse un producto su stock queda en `0` sin eliminarlo del catálogo.
- **Clientes:** CRUD completo con validación de cédula única, teléfono y correo electrónico.
- **Ventas y Facturación (Cabecera–Detalle):** carrito de compras, cálculo automático de subtotal e IVA diferenciado por tasa, validación de receta médica vigente (máx. 30 días), emisión de **Factura** (guarda en MySQL y descuenta stock en una sola transacción) o **Proforma** (cotización sin tocar stock), y botón **Ver historial** para consultar o anular facturas devolviendo el stock al producto existente.
- **Consultas, Reportes y Dashboard:** 14 consultas LINQ, 3 reportes generales con DTOs, dashboard gráfico de productos más vendidos y exportación nativa a **PDF (`.pdf`)** y **Excel (`.xlsx`)**.
- **Testing:** 15 pruebas unitarias de caja negra en MSTest (`Escenario` + `SistemaTests`) que validan todo el sistema sin modificar MySQL.

## Cómo configurar y ejecutar

1. **Base de datos MySQL 8:**
   - En MySQL Workbench 8.0, abrir y ejecutar `database/farmacia.sql`.
   - Opcionalmente, ejecutar `database/datos_prueba.sql` para cargar productos, clientes, recetas y ventas de ejemplo.
2. **Contraseña local:**
   - Copiar `conexion.ejemplo.json` como `conexion.local.json` en la raíz del proyecto y cambiar `TU_CONTRASENA` por su clave real de MySQL (`root`). *(Este archivo está en `.gitignore` y no se sube a GitHub).*
3. **Ejecutar la aplicación WinForms:**
   ```bash
   dotnet run --project FarmaciaUTC.WinForms
   ```
   *(O abrir `FarmaciaUTC.slnx` en Visual Studio y presionar **F5** con `FarmaciaUTC.WinForms` como proyecto de inicio).*
4. **Ejecutar las pruebas unitarias:**
   ```bash
   dotnet test FarmaciaUTC.slnx
   ```

## Estructura de la solución (5 proyectos, 30 archivos `.cs`)

| Proyecto | Capa | Archivos principales |
|---|---|---|
| `FarmaciaUTC.WinForms` (7) | Presentación | `Program`, `Ui`, `FrmPrincipal`, `FrmProductos`, `FrmClientes`, `FrmVentas`, `FrmConsultas` |
| `FarmaciaUTC.Negocio` (8) | Negocio | `ServicioProductos`, `ServicioClientes`, `ServicioVentas`, `ServicioConsultas`, `Facturacion`, `Dtos`, `Mapeadores`, `ExportadorReportes` |
| `FarmaciaUTC.Datos` (7) | Datos | `IRepositorio`, `RepositorioFactory`, `ConexionMySql`, `ProductoDao`, `ClienteDao`, `VentaDao`, `RegistroErrores` |
| `FarmaciaUTC.Entidades` (6) | Dominio | `EntidadBase`, `Cliente`, `Producto`, `Venta`, `Excepciones`, `Utilidades` |
| `FarmaciaUTC.Tests` (2) | Testing | `Escenario`, `SistemaTests` (15 pruebas de caja negra en MSTest) |

## Documentación y Diagramas UML

Consulta los diagramas completos de clases, capas, entidad–relación, flujos de secuencia y la guía de arquitectura en [docs/UML.md](docs/UML.md).
