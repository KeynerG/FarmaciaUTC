using FarmaciaUTC.Entidades.Utilidades;

namespace FarmaciaUTC.Entidades;

/// <summary>
/// Clase base abstracta con los datos de contacto comunes de una persona.
/// </summary>
public abstract class Persona : EntidadBase
{
    /// <summary>Nombre completo (máximo 100 caracteres).</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Teléfono (8 a 15 dígitos; permite espacios, guiones y "+").</summary>
    public string Telefono { get; set; } = string.Empty;

    /// <summary>Correo electrónico válido (máximo 100 caracteres).</summary>
    public string Correo { get; set; } = string.Empty;

    /// <summary>Valida nombre, teléfono y correo según los límites de la base de datos.</summary>
    public override IReadOnlyList<string> ObtenerErrores()
    {
        var errores = new List<string>();

        if (string.IsNullOrWhiteSpace(Nombre)) errores.Add("El nombre es obligatorio.");
        else if (Nombre.Length > 100) errores.Add("El nombre no puede superar los 100 caracteres.");

        if (!Validaciones.EsTelefonoValido(Telefono)) errores.Add("El teléfono no es válido (mínimo 8 dígitos).");
        else if (Telefono.Length > 20) errores.Add("El teléfono no puede superar los 20 caracteres.");

        if (!Validaciones.EsCorreoValido(Correo)) errores.Add("El correo electrónico no es válido.");
        else if (Correo.Length > 100) errores.Add("El correo electrónico no puede superar los 100 caracteres.");

        return errores;
    }
}

/// <summary>
/// Cliente de la farmacia. Hereda los datos de contacto de <see cref="Persona"/> y agrega cédula única.
/// </summary>
public class Cliente : Persona
{
    /// <summary>Cédula o DIMEX (9 a 12 dígitos; permite guiones).</summary>
    public string Cedula { get; set; } = string.Empty;

    /// <summary>Fecha en que se registró el cliente.</summary>
    public DateTime FechaRegistro { get; set; } = DateTime.Today;

    /// <summary>Valida los datos de persona más el formato de la cédula.</summary>
    public override IReadOnlyList<string> ObtenerErrores()
    {
        var errores = base.ObtenerErrores().ToList();

        if (!Validaciones.EsCedulaValida(Cedula)) errores.Add("La cédula no es válida (de 9 a 12 dígitos).");
        else if (Cedula.Length > 20) errores.Add("La cédula no puede superar los 20 caracteres.");

        return errores;
    }

    /// <summary>Texto corto para mostrar el cliente en listas desplegables.</summary>
    public override string ToString() => $"[{Id}] {Nombre} - Céd. {Cedula} - {Telefono}";
}
