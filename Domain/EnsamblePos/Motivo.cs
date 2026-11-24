using mix4_product_assembly_service.Domain.Comun;

namespace mix4_product_assembly_service.Domain.EnsamblePos;

public enum MotivoConsumo
{
    ConsumoPersonal = 43,
    Capacitaciones = 46
}

/// <summary>
/// Motivo del ensamble: el id es el tipo de movimiento de MIX3. El nombre real vive en <c>Inv_TipoMov</c>; aquí solo se
/// conserva para armar la observación y puede estar vacío al reconstruir un motivo que no es de los dos conocidos.
/// </summary>
public sealed record Motivo
{
    public int Id { get; }
    public string Nombre { get; }

    /// <summary>Valor numérico del motivo; puede no corresponder a un miembro de <see cref="MotivoConsumo"/>.</summary>
    public MotivoConsumo Valor => (MotivoConsumo)Id;

    private Motivo(int id, string nombre)
    {
        Id = id;
        Nombre = nombre;
    }

    /// <summary>Motivo conocido por el dominio (43 o 46).</summary>
    public static Motivo De(int idMotivo) => NombreConocido(idMotivo) is { } nombre
        ? new Motivo(idMotivo, nombre)
        : throw new ReglaNegocioException($"El motivo {idMotivo} no es válido. Solo se permiten Consumo Personal (43) o Capacitaciones (46).");

    /// <summary>Motivo con el nombre que tiene su tipo de movimiento en MIX3; cuáles se ofrecen lo decide la configuración.</summary>
    public static Motivo De(int idMotivo, string nombre)
    {
        if (idMotivo <= 0)
            throw new ReglaNegocioException($"El motivo {idMotivo} no es válido.");
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ReglaNegocioException($"El motivo {idMotivo} no tiene nombre.");
        return new Motivo(idMotivo, nombre.Trim());
    }

    /// <summary>Motivo leído de la base: solo trae el id, así que el nombre queda vacío salvo en los conocidos.</summary>
    public static Motivo Reconstruir(int idMotivo) => new(idMotivo, NombreConocido(idMotivo) ?? string.Empty);

    public Motivo ConNombre(string nombre) => De(Id, nombre);

    private static string? NombreConocido(int idMotivo) => idMotivo switch
    {
        (int)MotivoConsumo.ConsumoPersonal => "Consumo Personal",
        (int)MotivoConsumo.Capacitaciones => "Capacitaciones",
        _ => null
    };
}
