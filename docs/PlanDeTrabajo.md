# Plan de trabajo: semanas 7 a 9

La base ya trae las semanas 1 a 6 separadas en capas, el script de MySQL y `ProductoDao` como ejemplo.
Cada persona toma un paquete, lo hace en su rama y lo integra con un pull request.

## Antes de empezar

1. Instalar .NET 10 SDK y Visual Studio 2026.
2. Instalar MySQL 8 y ejecutar `database/farmacia.sql`.
3. Copiar `conexion.ejemplo.json` como `conexion.local.json` en la raíz y poner su contraseña.
   Git ignora ese archivo: nunca debe subirse.
4. Verificar que todo funcione:

```bash
dotnet test FarmaciaUTC.slnx
```

Para correr también las pruebas de MySQL, definir la variable `FARMACIA_CONEXION_PRUEBAS`
con la misma cadena de conexión. Sin esa variable, esas pruebas aparecen como omitidas.

## Reglas para no chocar

- Crear la rama desde `main` actualizado: `paquete-a-excepciones`, `paquete-c-cliente-dao`, etc.
- Tocar solo los archivos del paquete. Si hay que cambiar otra cosa, avisar al grupo primero.
- Solo una persona cambia `FarmaciaUTC.slnx`, los `.csproj` y `database/farmacia.sql`.
  Responsable: ________
- No hacer push directo a `main`. Cada pull request lo revisa otra persona.
- Antes de abrir el pull request, `dotnet test FarmaciaUTC.slnx` debe pasar.

## Paquetes

| Paquete | Semana | Responsable | Depende de |
|---|---|---|---|
| A. Excepciones y log | 7 | ________ | Base |
| B. Archivos y JSON | 7 | ________ | Base |
| C. `ClienteDao` | 8 | ________ | Base |
| D. `VentaDao` y transacción | 8 | ________ | Base |
| E. DTO | 9 | ________ | Base |
| F. Integración final | 8–9 | ________ | A, C y D |

A, B, C, D y E pueden avanzar al mismo tiempo.

### A. Excepciones y log (semana 7)

- **Archivos:** `FarmaciaUTC.Entidades/Excepciones/` (nuevo), `FarmaciaUTC.Datos/RegistroErrores.cs` (nuevo),
  `ServicioProductos.cs`, `ServicioClientes.cs` y los menús de consola.
- **Hacer:** crear `ValidacionException`, `StockInsuficienteException`, `MedicamentoVencidoException` y
  `RecetaRequeridaException`. Usarlas en lugar de `ArgumentException` e `InvalidOperationException`.
  Registrar los errores inesperados en un `.txt`.
- **Cuidado:** ya se probó contra MySQL que un nombre de más de 100 caracteres, un precio enorme o el servidor
  apagado lanzan `MySqlException`. Los menús solo capturan `ArgumentException` e `InvalidOperationException`,
  y `MenuConsultas` no captura nada, así que el programa se cerraría de golpe.
  - Validar en `ObtenerErrores()` los largos máximos de `database/farmacia.sql`.
  - Convertir los errores de MySQL en una excepción propia dentro de los DAO, para que la consola no dependa de MySQL.
- **Coordinar con D:** `ServicioVentas.cs` lo cambia solo el paquete D. Acuerden quién integra primero.
- **Listo cuando:** los menús muestran un mensaje claro, el log guarda fecha y detalle, y las pruebas
  están actualizadas a las excepciones nuevas.

### B. Archivos y JSON (semana 7)

- **Archivos:** `FarmaciaUTC.Datos/Json/RepositorioJson.cs` (nuevo), `RepositorioJsonTests.cs` (nuevo).
- **Hacer:** implementar `IRepositorio<T>` guardando en un `.json` con `System.Text.Json`.
- **Cuidado:**
  - `Producto` es abstracta. Hay que agregarle `[JsonPolymorphic]` y `[JsonDerivedType]`.
  - `Venta.Detalles` es de solo lectura. Al leer, usar `Venta.CargarDetalle()`.
  - `EsValida`, `Subtotal` y `Total` son calculadas: no deben guardarse como datos.
- **Hacer también:** manejar archivo inexistente, JSON dañado (`JsonException`) y errores de disco (`IOException`).
- **Listo cuando:** una prueba guarda, crea un repositorio nuevo sobre el mismo archivo y recupera los
  mismos datos, incluyendo el tipo correcto de cada producto.

### C. `ClienteDao` (semana 8)

- **Archivos:** `FarmaciaUTC.Datos/MySql/ClienteDao.cs` y `ClienteDaoTests.cs` (nuevos).
- **Hacer:** implementar `IRepositorio<Cliente>` copiando la forma de `ProductoDao.cs`.
- **Cuidado:** usar siempre parámetros (`@cedula`), nunca concatenar texto en el SQL.
  Un cliente con ventas no se puede borrar: traducir el error 1451 a un mensaje claro, igual que `ProductoDao`.
- **Listo cuando:** las pruebas cubren guardar, leer, actualizar y eliminar contra MySQL real.

### D. `VentaDao` y transacción (semana 8)

- **Archivos:** `FarmaciaUTC.Datos/MySql/VentaDao.cs`, `VentaDaoTests.cs` (nuevos), `ServicioVentas.cs`.
- **Hacer:** implementar `IRepositorio<Venta>` guardando receta, venta y detalles.
- **Cuidado:** estos dos puntos hoy solo funcionan bien en memoria.
  1. `ServicioVentas.Emitir` descuenta stock y guarda la venta en pasos separados. Con MySQL, si algo falla
     a la mitad, el stock queda mal. Todo debe ir en una sola transacción, con `Commit` y `Rollback`.
     Lo mismo aplica a `Anular`.
  2. Los consecutivos están en un `Dictionary` y vuelven a 1 al reiniciar el programa. Con MySQL eso repetiría
     `F-000001` y chocaría con la columna única. El número debe salir de la base de datos.
- **Listo cuando:** una prueba fuerza un error a la mitad y confirma que ni el stock ni la venta cambiaron,
  y otra confirma que el consecutivo sigue después de reiniciar.

### E. DTO (semana 9)

- **Archivos:** `FarmaciaUTC.Negocio/Dtos/` y `FarmaciaUTC.Negocio/Mapeadores/` (nuevos), `MapeadoresTests.cs` (nuevo),
  sección de capas de `docs/UML.md`.
- **Hacer:** crear `ProductoDto`, `ClienteDto`, `VentaDto` y `DetalleVentaDto` con los datos que necesita la pantalla,
  más sus conversiones desde y hacia las entidades. Incluir medicamentos y artículos.
- **Listo cuando:** las pruebas confirman las conversiones y el UML muestra DAO, DTO y capas.

### F. Integración final (semanas 8–9)

- **Archivos:** `FarmaciaUTC.Consola/Program.cs`, `database/datos_prueba.sql` (nuevo), `FlujoCompletoTests.cs` (nuevo).
- **Hacer:** si existe `conexion.local.json`, usar los DAO en lugar de los repositorios en memoria y no
  cargar `DatosSemilla`. Crear datos de prueba en SQL.
- **Hacer también:** si MySQL está apagado o la contraseña es incorrecta, mostrar un mensaje claro al iniciar.
- **Listo cuando:** se puede crear un cliente, vender, cerrar el programa, abrirlo y ver la venta y el stock correctos.

## Para el examen de la semana 10

Cada persona debería poder explicar su paquete y, al menos, cómo pasa una venta por las capas:
menú → `ServicioVentas` → repositorio → MySQL.
