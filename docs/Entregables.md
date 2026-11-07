# Entregables por semana — Farmacia

| Semana | Tema | Qué se entregó | Dónde está |
|---|---|---|---|
| 1 | Ecosistema .NET | Solución de Visual Studio con 5 proyectos, `.gitignore`, README | `FarmaciaUTC.slnx`, `.gitignore`, `README.md` |
| 2 | Tipos y estructuras básicas | Clases `Producto` y `Cliente` con propiedades, validaciones (cédula, teléfono, correo) y métodos simples (`HayStock`, `DescontarStock`) | `FarmaciaUTC.Entidades/` · pruebas en `FarmaciaUTC.Tests/EntidadesTests.cs` |
| 3 | POO I | Clases `Venta`, `DetalleVenta` (cabecera-detalle) y `Receta`; cálculo de subtotal, IVA y total; diagramas UML | `FarmaciaUTC.Entidades/`, `docs/UML.md` |
| 4 | POO II | Herencia: `EntidadBase → Persona → Cliente` y `Producto (abstracta) → Medicamento / ArticuloCuidadoPersonal`. Polimorfismo: `TasaImpuesto` (2 % / 13 %) y `PuedeVenderse()` (vencimiento). Clase abstracta `Comprobante` con `Factura` y `Proforma`; interfaz `IImprimible`; mini-módulo de facturación en consola | `FarmaciaUTC.Entidades/`, `FarmaciaUTC.Negocio/Facturacion/`, menú *Ventas y facturación* |
| 5 | Parcial práctico | CRUD en memoria de productos, clientes y ventas (registrar con receta, listar, ver, anular con devolución de stock) | `FarmaciaUTC.Datos/Repositorios/`, `FarmaciaUTC.Negocio/Servicios/`, `FarmaciaUTC.Consola/Menus/` |
| 6 | Colecciones y LINQ | `Dictionary` (repositorios e índice por código), `HashSet`, `List`; 18 consultas LINQ (`Where`, `OrderBy`, `GroupBy`, `GroupJoin`, `SelectMany`, `OfType`, `Sum`, `Average`, `ToDictionary`, sintaxis de consulta) | `FarmaciaUTC.Negocio/Consultas/`, menú *Consultas (LINQ)* · pruebas en `ConsultasTests.cs` |
| 7–9 | Errores, JSON, MySQL y capas | En progreso: ver [PlanDeTrabajo.md](PlanDeTrabajo.md) | `database/farmacia.sql`, `FarmaciaUTC.Datos/MySql/` |

## Consultas LINQ incluidas (semana 6)

| Consulta | Operadores LINQ |
|---|---|
| Medicamentos vencidos | `OfType<Medicamento>`, `Where`, `OrderBy` |
| Medicamentos por vencer | `OfType`, `Where` con dos condiciones |
| Buscar por principio activo | sintaxis de consulta `from … where … orderby … select` |
| Medicamentos que requieren receta | `Where`, `OrderBy`, `ThenBy` |
| Productos con stock bajo | `Where`, `OrderBy`, `ThenBy` |
| Buscar productos por texto | `Where` con `Contains` |
| Productos por rango de precio | sintaxis de consulta |
| Valor total del inventario | `Sum` |
| Inventario por código | `ToDictionary` |
| Cantidad de productos por tipo | `GroupBy` + `ToDictionary` |
| Productos más vendidos | `SelectMany`, `GroupBy`, `Select`, `OrderByDescending`, `Take` |
| Resumen de compras por cliente | `GroupJoin`, `Count`, `Sum` |
| Clientes sin compras | `ToHashSet` + sintaxis de consulta |
| Ventas entre fechas | `Where`, `OrderByDescending` |
| Ventas con receta | `Where` |
| Ventas por mes | `GroupBy` con clave anónima |
| IVA cobrado por tasa | `SelectMany`, `GroupBy`, `ToDictionary` |
| Estadísticas | `Count`, `Sum`, `Average`, `Max`, `Min` |

## Próximo: semana 7 — Errores, archivos y JSON

Ideas para la siguiente entrega:
- Excepciones propias (por ejemplo `ValidacionException`, `StockInsuficienteException`, `MedicamentoVencidoException`,
  `RecetaRequeridaException`) en lugar de `ArgumentException`/`InvalidOperationException`.
- Repositorios `RepositorioJson<T>` que implementen `IRepositorio<T>` y guarden en archivos `.json` con `System.Text.Json`
  (con soporte de herencia para `Medicamento` y `ArticuloCuidadoPersonal` usando `[JsonDerivedType]`).
- Manejo de errores de archivo (`IOException`, `JsonException`) y un log de errores en `.txt`.
