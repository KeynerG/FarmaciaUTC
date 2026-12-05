using System.Text.Json;
using System.Text.Json.Serialization;
using FarmaciaUTC.Datos.Repositorios;
using FarmaciaUTC.Entidades;

namespace FarmaciaUTC.Datos.Json;

/// <summary>
/// Guarda y lee cualquier entidad en un archivo <c>.json</c> usando <see cref="System.Text.Json"/>.
/// Soporta la herencia de <see cref="Producto"/> y reconstruye los detalles de <see cref="Venta"/>.
/// </summary>
public class RepositorioJson<T> : IRepositorio<T> where T : EntidadBase
{
    private readonly string _rutaArchivo;
    private readonly Dictionary<int, T> _datos = new();
    private readonly JsonSerializerOptions _opciones;
    private int _siguienteId = 1;

    /// <summary>Crea el repositorio apuntando al archivo JSON indicado y carga sus datos si ya existe.</summary>
    public RepositorioJson(string rutaArchivo)
    {
        if (string.IsNullOrWhiteSpace(rutaArchivo))
            throw new ArgumentException("La ruta del archivo es obligatoria.", nameof(rutaArchivo));

        _rutaArchivo = rutaArchivo;
        _opciones = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            AllowOutOfOrderMetadataProperties = true,
            Converters = { new VentaJsonConverter() }
        };
        Cargar();
    }

    /// <summary>Asigna un Id nuevo, guarda en el archivo JSON y revierte en memoria si falla el disco.</summary>
    public T Agregar(T entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);
        var (idAnt, sigAnt) = (entidad.Id, _siguienteId);
        entidad.Id = _siguienteId++;
        _datos.Add(entidad.Id, entidad);

        try { Guardar(); return entidad; }
        catch { _datos.Remove(entidad.Id); entidad.Id = idAnt; _siguienteId = sigAnt; throw; }
    }

    /// <summary>Busca una entidad por su Id en los datos cargados.</summary>
    public T? ObtenerPorId(int id) => _datos.TryGetValue(id, out var entidad) ? entidad : null;

    /// <summary>Devuelve todas las entidades ordenadas por Id.</summary>
    public IReadOnlyList<T> ObtenerTodos() => _datos.Values.OrderBy(e => e.Id).ToList();

    /// <summary>Reemplaza la entidad con el mismo Id y actualiza el archivo JSON.</summary>
    public bool Actualizar(T entidad)
    {
        ArgumentNullException.ThrowIfNull(entidad);
        if (!_datos.TryGetValue(entidad.Id, out var anterior)) return false;

        _datos[entidad.Id] = entidad;
        try { Guardar(); return true; }
        catch { _datos[entidad.Id] = anterior; throw; }
    }

    /// <summary>Quita la entidad con el Id indicado y actualiza el archivo JSON.</summary>
    public bool Eliminar(int id)
    {
        if (!_datos.Remove(id, out var anterior)) return false;

        try { Guardar(); return true; }
        catch { _datos[id] = anterior; throw; }
    }

    private void Cargar()
    {
        if (!File.Exists(_rutaArchivo)) return;

        try
        {
            var json = File.ReadAllText(_rutaArchivo);
            var lista = JsonSerializer.Deserialize<List<T>>(json, _opciones);
            if (lista is null) return;

            foreach (var item in lista.Where(x => x is not null))
            {
                _datos[item.Id] = item;
                if (item.Id >= _siguienteId) _siguienteId = item.Id + 1;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            throw new InvalidOperationException($"Error al leer el archivo JSON '{_rutaArchivo}': {ex.Message}", ex);
        }
    }

    private void Guardar()
    {
        var json = JsonSerializer.Serialize(_datos.Values.OrderBy(e => e.Id).ToList(), _opciones);
        try
        {
            var carpeta = Path.GetDirectoryName(_rutaArchivo);
            if (!string.IsNullOrWhiteSpace(carpeta)) Directory.CreateDirectory(carpeta);
            File.WriteAllText(_rutaArchivo, json);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new InvalidOperationException($"Error al guardar el archivo JSON '{_rutaArchivo}': {ex.Message}", ex);
        }
    }

    /// <summary>Convertidor auxiliar porque <c>Venta.Detalles</c> es de solo lectura y se llena con <c>CargarDetalle</c>.</summary>
    private sealed class VentaJsonConverter : JsonConverter<Venta>
    {
        public override Venta? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var aux = JsonSerializer.Deserialize<VentaAuxiliar>(ref reader, options);
            if (aux is null) return null;

            var venta = new Venta
            {
                Id = aux.Id,
                Fecha = aux.Fecha,
                ClienteId = aux.ClienteId,
                NombreCliente = aux.NombreCliente,
                NumeroComprobante = aux.NumeroComprobante,
                Receta = aux.Receta
            };
            foreach (var d in aux.Detalles ?? [])
                if (d is not null) venta.CargarDetalle(d);
            return venta;
        }

        public override void Write(Utf8JsonWriter writer, Venta value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, new VentaAuxiliar
            {
                Id = value.Id,
                Fecha = value.Fecha,
                ClienteId = value.ClienteId,
                NombreCliente = value.NombreCliente,
                NumeroComprobante = value.NumeroComprobante,
                Receta = value.Receta,
                Detalles = value.Detalles.ToList()
            }, options);

        private sealed class VentaAuxiliar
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
