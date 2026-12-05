using System.Text.Json;
using System.Text.Json.Serialization;
using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Entidades;

namespace FarmaciaUTC.Datos.Json;

/// <summary>
/// Implementación genérica de <see cref="IRepositorio{T}"/> que persiste las entidades
/// en un archivo JSON usando <see cref="System.Text.Json"/>.
/// </summary>
/// <typeparam name="T">Tipo de entidad.</typeparam>
public class RepositorioJson<T> : IRepositorio<T> where T : EntidadBase
{
    private readonly string _rutaArchivo;
    private readonly Dictionary<int, T> _datos = new();
    private readonly JsonSerializerOptions _opciones;
    private int _siguienteId = 1;

    /// <summary>
    /// Crea el repositorio sobre el archivo JSON indicado.
    /// Si el archivo no existe, inicia vacío y se crea al guardar cambios.
    /// </summary>
    /// <param name="rutaArchivo">Ruta del archivo JSON.</param>
    /// <exception cref="ArgumentException">Si la ruta está vacía.</exception>
    /// <exception cref="InvalidOperationException">
    /// Si el archivo existe pero tiene JSON inválido o ocurre un error de disco al leerlo.
    /// </exception>
    public RepositorioJson(string rutaArchivo)
    {
        if (string.IsNullOrWhiteSpace(rutaArchivo))
            throw new ArgumentException("La ruta del archivo es obligatoria.", nameof(rutaArchivo));

        _rutaArchivo = rutaArchivo;
        _opciones = CrearOpciones();
        Cargar();
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">Si ocurre un error de disco al guardar el archivo.</exception>
    public T Agregar(T entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);

        var idOriginal = entidad.Id;
        var siguienteIdAnterior = _siguienteId;

        entidad.Id = _siguienteId++;
        _datos.Add(entidad.Id, entidad);

        try
        {
            Guardar();
        }
        catch
        {
            _datos.Remove(entidad.Id);
            entidad.Id = idOriginal;
            _siguienteId = siguienteIdAnterior;
            throw;
        }

        return entidad;
    }

    /// <inheritdoc />
    public T? ObtenerPorId(int id) => _datos.TryGetValue(id, out var entidad) ? entidad : null;

    /// <inheritdoc />
    public IReadOnlyList<T> ObtenerTodos() => _datos.Values.OrderBy(e => e.Id).ToList();

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">Si ocurre un error de disco al guardar el archivo.</exception>
    public bool Actualizar(T entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);

        if (!_datos.TryGetValue(entidad.Id, out var anterior))
            return false;

        _datos[entidad.Id] = entidad;

        try
        {
            Guardar();
        }
        catch
        {
            _datos[entidad.Id] = anterior;
            throw;
        }

        return true;
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">Si ocurre un error de disco al guardar el archivo.</exception>
    public bool Eliminar(int id)
    {
        if (!_datos.Remove(id, out var anterior))
            return false;

        try
        {
            Guardar();
        }
        catch
        {
            _datos[id] = anterior;
            throw;
        }

        return true;
    }

    private static JsonSerializerOptions CrearOpciones()
    {
        var opciones = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            AllowOutOfOrderMetadataProperties = true
        };
        opciones.Converters.Add(new VentaJsonConverter());
        return opciones;
    }

    private void Cargar()
    {
        if (!File.Exists(_rutaArchivo))
            return;

        string json;
        try
        {
            json = File.ReadAllText(_rutaArchivo);
        }
        catch (IOException ex)
        {
            throw new InvalidOperationException($"No se pudo leer el archivo '{_rutaArchivo}': {ex.Message}", ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new InvalidOperationException($"No se tiene permiso para leer el archivo '{_rutaArchivo}': {ex.Message}", ex);
        }

        List<T>? entidades;
        try
        {
            entidades = JsonSerializer.Deserialize<List<T>>(json, _opciones);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                $"El archivo JSON '{_rutaArchivo}' está dañado o no tiene un formato válido.", ex);
        }

        if (entidades is null)
            return;

        foreach (var entidad in entidades)
        {
            if (entidad is null)
                continue;

            _datos[entidad.Id] = entidad;
            if (entidad.Id >= _siguienteId)
                _siguienteId = entidad.Id + 1;
        }
    }

    private void Guardar()
    {
        var entidades = _datos.Values.OrderBy(e => e.Id).ToList();
        var json = JsonSerializer.Serialize(entidades, _opciones);

        try
        {
            var directorio = Path.GetDirectoryName(_rutaArchivo);
            if (!string.IsNullOrWhiteSpace(directorio))
                Directory.CreateDirectory(directorio);

            File.WriteAllText(_rutaArchivo, json);
        }
        catch (IOException ex)
        {
            throw new InvalidOperationException($"No se pudo guardar el archivo '{_rutaArchivo}': {ex.Message}", ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new InvalidOperationException($"No se tiene permiso para guardar el archivo '{_rutaArchivo}': {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Convierte <see cref="Venta"/> desde y hacia JSON reconstruyendo <see cref="Venta.Detalles"/>
    /// mediante <see cref="Venta.CargarDetalle(DetalleVenta)"/>, ya que la propiedad es de solo lectura.
    /// </summary>
    private sealed class VentaJsonConverter : JsonConverter<Venta>
    {
        public override Venta? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var dto = JsonSerializer.Deserialize<VentaSerializada>(ref reader, options);
            if (dto is null)
                return null;

            var venta = new Venta
            {
                Id = dto.Id,
                Fecha = dto.Fecha,
                ClienteId = dto.ClienteId,
                NombreCliente = dto.NombreCliente,
                NumeroComprobante = dto.NumeroComprobante,
                Receta = dto.Receta
            };

            if (dto.Detalles is not null)
            {
                foreach (var detalle in dto.Detalles)
                {
                    if (detalle is not null)
                        venta.CargarDetalle(detalle);
                }
            }

            return venta;
        }

        public override void Write(Utf8JsonWriter writer, Venta value, JsonSerializerOptions options)
        {
            var dto = new VentaSerializada
            {
                Id = value.Id,
                Fecha = value.Fecha,
                ClienteId = value.ClienteId,
                NombreCliente = value.NombreCliente,
                NumeroComprobante = value.NumeroComprobante,
                Receta = value.Receta,
                Detalles = value.Detalles.ToList()
            };

            JsonSerializer.Serialize(writer, dto, options);
        }

        private sealed class VentaSerializada
        {
            public int Id { get; set; }
            public DateTime Fecha { get; set; }
            public int ClienteId { get; set; }
            public string NombreCliente { get; set; } = string.Empty;
            public string NumeroComprobante { get; set; } = string.Empty;
            public Receta? Receta { get; set; }
            public List<DetalleVenta>? Detalles { get; set; }
        }
    }
}
