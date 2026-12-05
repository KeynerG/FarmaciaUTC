# FarmaciaUTC — Sistema Completo de Ventas

Proyecto final del curso **Programación 5** (Ing. Pablo Cordero Vega), desarrollado en C# con .NET 10, arquitectura en capas, WinForms y MySQL 8.

## Cómo configurar y ejecutar

1. **Base de datos MySQL 8:**
   - En MySQL Workbench 8.0, abrir y ejecutar `database/farmacia.sql`.
   - Para poblar la base con clientes, productos, recetas y ventas de demostración, ejecutar enseguida `database/datos_prueba.sql`.
2. **Contraseña local:**
   - Editar `conexion.local.json` en la raíz del proyecto reemplazando `TU_CONTRASENA` por su clave de `root`.
3. **Ejecutar la aplicación WinForms:**
   ```bash
   dotnet run --project FarmaciaUTC.WinForms
   ```
   *(O abrir `FarmaciaUTC.slnx` en Visual Studio y presionar **F5** con `FarmaciaUTC.WinForms` como proyecto de inicio).*
4. **Ejecutar las pruebas unitarias:**
   ```bash
   dotnet test FarmaciaUTC.slnx
   ```

## Estructura de la solución (5 proyectos)

| Proyecto | Capa | Responsabilidad |
|---|---|---|
| `FarmaciaUTC.WinForms` | Presentación | Formularios (`FrmPrincipal`, `FrmProductos`, `FrmClientes`, `FrmVentas`, `FrmConsultas`), `DataGridView`, `ErrorProvider` y Dashboard gráfico |
| `FarmaciaUTC.Negocio` | Negocio | Servicios CRUD y facturación polimórfica, 14 consultas LINQ, **DTOs + Mappers**, y exportación a **PDF y Excel (`.xlsx`)** |
| `FarmaciaUTC.Datos` | Datos | Patrones **Repositorio**, **DAO MySQL** transaccional (`ProductoDao`, `ClienteDao`, `VentaDao`), **Factory** (`RepositorioFactory`), persistencia JSON y `RegistroErrores` |
| `FarmaciaUTC.Entidades` | Dominio | Clases con herencia y polimorfismo (`Producto`, `Medicamento`, `ArticuloCuidadoPersonal`, `Persona`, `Cliente`, `Venta`, `DetalleVenta`, `Receta`) y excepciones propias |
| `FarmaciaUTC.Tests` | Testing | Pruebas unitarias y de flujo completo en MSTest |

Consulta el **Diagrama de Clases completo y la Guía paso a paso de Integración** en [docs/UML.md](docs/UML.md).
