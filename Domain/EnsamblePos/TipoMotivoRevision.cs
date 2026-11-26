namespace mix4_product_assembly_service.Domain.EnsamblePos;

public enum TipoMotivoRevision : byte
{
    Platillo = 1,
    Guarnicion = 2,
    Motivo = 3,
    ProcesoEquivocado = 4
}

public static class TipoMotivoRevisionTexto
{
    public static string Etiqueta(TipoMotivoRevision tipo) => tipo switch
    {
        TipoMotivoRevision.Platillo => "Platillo",
        TipoMotivoRevision.Guarnicion => "Guarnición",
        TipoMotivoRevision.Motivo => "Motivo",
        TipoMotivoRevision.ProcesoEquivocado => "Proceso equivocado",
        _ => tipo.ToString()
    };
}
