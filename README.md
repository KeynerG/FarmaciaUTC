# FarmaciaUTC

Sistema de ventas para una farmacia, del curso **Programación 5** (Ing. Pablo Cordero Vega).
Está hecho en C# con .NET 10 y se construye semana a semana.

**Estado actual:** semanas 1 a 6 completas y separadas en capas. Las semanas 7 a 9 están repartidas en
[docs/PlanDeTrabajo.md](docs/PlanDeTrabajo.md).

## Requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Visual Studio 2026
- MySQL 8

## Cómo ejecutar

La consola funciona hoy en memoria y carga datos de ejemplo al iniciar:

```bash
dotnet run --project FarmaciaUTC.Consola
```

```bash
dotnet test FarmaciaUTC.slnx
```

En Visual Studio, abrir `FarmaciaUTC.slnx`, hacer clic derecho sobre **FarmaciaUTC.Consola**, elegir
**Establecer como proyecto de inicio** y presionar F5.

Para preparar MySQL, ejecutar `database/farmacia.sql` y copiar `conexion.ejemplo.json` como
`conexion.local.json` con su contraseña. Ese archivo no se sube a Git.

## Estructura

| Carpeta | Capa | Contenido |
|---|---|---|
| `FarmaciaUTC.Consola` | Presentación | Menús y lectura de datos |
| `FarmaciaUTC.Negocio` | Negocio | Servicios, consultas LINQ, facturación, datos semilla |
| `FarmaciaUTC.Datos` | Datos | Interfaces de repositorio, repositorios en memoria y DAO MySQL |
| `FarmaciaUTC.Entidades` | Entidades | Clases del dominio y validaciones |
| `FarmaciaUTC.Tests` | Pruebas | MSTest |
| `database` | Base de datos | Script para crear MySQL |
| `docs` | Documentación | UML, entregables y plan de trabajo |

## Reglas de la farmacia

- Los medicamentos pagan IVA del 2 % y los artículos de cuidado personal, del 13 %.
- No se venden medicamentos vencidos.
- Los medicamentos bajo receta o controlados exigen una receta vigente (30 días).
- La factura registra la venta y descuenta el stock; la proforma no.

Más detalle en [docs/UML.md](docs/UML.md) y [docs/Entregables.md](docs/Entregables.md).
