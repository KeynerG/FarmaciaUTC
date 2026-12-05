# FarmaciaUTC — Sistema Completo de Ventas

Proyecto final del curso **Programación 5** (Ing. Pablo Cordero Vega), desarrollado en C# con .NET 10, arquitectura en capas, WinForms y MySQL 8.

## Cómo ejecutar

### Interfaz gráfica (WinForms)
```bash
dotnet run --project FarmaciaUTC.WinForms
```
En Visual Studio, abrir `FarmaciaUTC.slnx`, clic derecho sobre **FarmaciaUTC.WinForms** → **Establecer como proyecto de inicio** y presionar **F5**.

### Base de datos MySQL 8
1. En MySQL Workbench 8.0, abrir y ejecutar `database/farmacia.sql` (y opcionalmente `database/datos_prueba.sql` para poblar datos iniciales).
2. Editar `conexion.local.json` en la raíz con su contraseña de `root`.
   - Si `conexion.local.json` tiene la contraseña configurada, el sistema se conecta automáticamente a **MySQL (`farmacia_utc`)**.
   - Si aún conserva `TU_CONTRASENA`, inicia en **Modo Memoria** con `DatosSemilla`.

### Pruebas unitarias
```bash
dotnet test FarmaciaUTC.slnx
```

## Arquitectura en capas y patrones implementados

| Proyecto | Capa | Patrones y contenido |
|---|---|---|
| `FarmaciaUTC.WinForms` | Presentación | Formularios WinForms, `DataGridView`, `ErrorProvider`, Dashboard gráfico |
| `FarmaciaUTC.Consola` | Presentación (alterna) | Menús de consola |
| `FarmaciaUTC.Negocio` | Negocio | Servicios, 18 consultas LINQ, Facturación polimórfica, **DTO + Mappers**, Exportación **PDF y Excel (`.xlsx`)** |
| `FarmaciaUTC.Datos` | Datos | **Repositorio**, **DAO MySQL** (`ProductoDao`, `ClienteDao`, `VentaDao` transaccional), **Factory** (`RepositorioFactory`), JSON y Log (`RegistroErrores`) |
| `FarmaciaUTC.Entidades` | Dominio | Jerarquía POO (`Producto` / `Persona` / `Venta` / `Receta`), validaciones y excepciones propias |
| `FarmaciaUTC.Tests` | Testing | Pruebas unitarias y de integración con MSTest |

Diagramas detallados en [docs/UML.md](docs/UML.md).
