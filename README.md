# FarmaciaUTC — Sistema Completo de Ventas

Proyecto final del curso **Programación 5** (Ing. Pablo Cordero Vega), desarrollado en C# con .NET 10, arquitectura en capas, WinForms y MySQL 8.

## Cómo configurar y ejecutar

1. **Base de datos MySQL 8:**
   - En MySQL Workbench 8.0, abrir y ejecutar `database/farmacia.sql`.
   - Opcionalmente, ejecutar `database/datos_prueba.sql` para cargar clientes, productos, recetas y ventas de ejemplo.
2. **Contraseña local:**
   - Abrir `conexion.local.json` en la raíz del proyecto y cambiar `TU_CONTRASENA` por su clave real de MySQL (`root`).
3. **Ejecutar la aplicación WinForms:**
   ```bash
   dotnet run --project FarmaciaUTC.WinForms
   ```
   *(O abrir `FarmaciaUTC.slnx` en Visual Studio y presionar **F5** con `FarmaciaUTC.WinForms` como proyecto de inicio).*
4. **Ejecutar las pruebas unitarias:**
   ```bash
   dotnet test FarmaciaUTC.slnx
   ```

## Estructura de la solución (5 proyectos, 32 archivos `.cs`)

| Proyecto | Capa | Archivos principales |
|---|---|---|
| `FarmaciaUTC.WinForms` (7) | Presentación | `Program`, `Ui`, `FrmPrincipal`, `FrmProductos`, `FrmClientes`, `FrmVentas`, `FrmConsultas` |
| `FarmaciaUTC.Negocio` (8) | Negocio | `ServicioProductos`, `ServicioClientes`, `ServicioVentas`, `ServicioConsultas`, `Facturacion`, `Dtos`, `Mapeadores`, `ExportadorReportes` |
| `FarmaciaUTC.Datos` (7) | Datos | `IRepositorio`, `RepositorioFactory`, `ConexionMySql`, `ProductoDao`, `ClienteDao`, `VentaDao`, `RegistroErrores` |
| `FarmaciaUTC.Entidades` (6) | Dominio | `EntidadBase`, `Cliente`, `Producto`, `Venta`, `Excepciones`, `Utilidades` |
| `FarmaciaUTC.Tests` (4) | Testing | `Escenario`, `DominioTests`, `NegocioTests`, `DaosMySqlTests` |

Consulta el **Diagrama de Clases completo y la Guía de Integración** en [docs/UML.md](docs/UML.md).
