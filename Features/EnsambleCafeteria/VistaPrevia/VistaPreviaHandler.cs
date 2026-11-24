using MediatR;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Domain.Calculo.VistaPrevia;
using mix4_product_assembly_service.Domain.Puertos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.VistaPrevia;

/// <summary>
/// Calcula la vista previa sin escribir nada: lee los renglones guardados por proyección, reutiliza
/// <see cref="Renglon.ItemsDe"/>, <see cref="ReglasRenglon.Validar"/> y el cálculo. No instancia
/// el agregado ni guarda cambios.
/// </summary>
public class VistaPreviaHandler(
    IAutorizacionCafeteria autorizacion,
    IConfiguracionOpciones configuracionOpciones,
    ServicioCalculoEnsamble calculo,
    EnsambleCafDbContext db) : IRequestHandler<VistaPreviaQuery, VistaPreviaDto>
{
    private sealed record OpcionGuardada(string IdOpcionTipo, int IdArticulo);
    private sealed record RenglonGuardado(int IdRenglon, int IdPlatillo, decimal Cantidad, List<OpcionGuardada> Opciones);

    public async Task<VistaPreviaDto> Handle(VistaPreviaQuery request, CancellationToken ct)
    {
        var (idBodega, enRevision) = await ValidarEnsamblePosAsync(request.IdEnsamblePos, request.ParaRevision, ct);

        // Un ensamble en revisión ya no se captura: se calcula sobre lo guardado y se ignora lo que mande el cliente.
        var renglonEnCaptura = enRevision ? null : request.Renglon;
        var idRenglonEditado = enRevision ? null : request.IdRenglonEditado;

        var guardados = await LeerRenglonesGuardadosAsync(request.IdEnsamblePos, ct);
        if (idRenglonEditado is { } idEditado && guardados.All(r => r.IdRenglon != idEditado))
            throw new ReglaNegocioException($"El renglón {idEditado} no existe en el ensamble {request.IdEnsamblePos}.");

        // El renglón en captura reemplaza al guardado que se está editando.
        var vigentes = guardados.Where(r => r.IdRenglon != idRenglonEditado).ToList();

        var itemsEnsamblePos = vigentes
            .SelectMany(r => Renglon.ItemsDe(
                r.IdPlatillo, new Cantidad(r.Cantidad), r.Opciones.Select(o => new OpcionElegida(o.IdOpcionTipo, o.IdArticulo))))
            .ToList();

        var (itemsRenglon, renglonCapturado) = await ItemsDelRenglonEnCapturaAsync(renglonEnCaptura, ct);

        var (ensamblePos, total) = await calculo.CalcularVistaPreviaAsync(idBodega, itemsEnsamblePos, itemsRenglon, ct);

        var renglones = vigentes
            .Select(r => new RenglonSolicitado(
                r.IdRenglon, r.IdPlatillo, new Cantidad(r.Cantidad),
                r.Opciones.Select(o => new OpcionDeRenglon(o.IdOpcionTipo, o.IdArticulo)).ToList()))
            .Concat(renglonCapturado is null ? [] : [renglonCapturado])
            .ToList();

        var vista = ConstructorVistaPrevia.Construir(
            ensamblePos, total, itemsRenglon.Select(i => i.IdArticulo).Distinct().ToList(), renglones);

        var idsAcumulado = vista.Acumulado.Select(f => f.IdArticulo);
        var idsInsumos = vista.PorItem.SelectMany(p => p.Insumos.Select(i => i.IdArticulo));
        var idsFaltantes = vista.Faltantes.Select(f => f.IdArticulo);
        var idsArticulo = idsAcumulado.Concat(idsInsumos).Concat(idsFaltantes).Distinct().ToList();

        var unidades = await UnidadesArticulo.NombresAsync(db, idsArticulo, ct);

        return VistaPreviaDto.Desde(vista, unidades);
    }

    /// <summary>
    /// Ensamble existente, de una bodega del usuario (404 si no) y sin aplicar (422 si está aplicado). Indica si está en
    /// revisión.
    /// </summary>
    private async Task<(int IdBodega, bool EnRevision)> ValidarEnsamblePosAsync(int idEnsamblePos, bool paraRevision, CancellationToken ct)
    {
        // El revisor la pide por su propio camino: rol, destino asignado y En revisión; no necesita la bodega de origen.
        if (paraRevision)
            return (await autorizacion.ValidarEnsamblePosParaRevisionAsync(idEnsamblePos, ct), true);

        var (idBodega, estado) = await autorizacion.ValidarEnsamblePosAsync(idEnsamblePos, ct);

        if (estado == EstadoEnsamblePos.Aplicado)
            throw new ReglaNegocioException("La vista previa solo está disponible para ensambles sin aplicar.");

        return (idBodega, estado == EstadoEnsamblePos.EnRevision);
    }

    private async Task<List<RenglonGuardado>> LeerRenglonesGuardadosAsync(int idEnsamblePos, CancellationToken ct)
    {
        var filas = await db.EnsamblesPos.AsNoTracking()
            .Where(d => d.IdEnsamblePos == idEnsamblePos)
            .SelectMany(d => d.Renglones)
            .OrderBy(r => r.IdRenglon)
            .Select(r => new
            {
                r.IdRenglon,
                r.IdPlatillo,
                r.Cantidad,
                Opciones = r.Opciones.Select(o => new { o.IdOpcionTipo, o.IdArticulo }).ToList()
            })
            .ToListAsync(ct);

        return filas
            .Select(f => new RenglonGuardado(
                f.IdRenglon, f.IdPlatillo, f.Cantidad.Valor,
                f.Opciones.Select(o => new OpcionGuardada(o.IdOpcionTipo, o.IdArticulo)).ToList()))
            .ToList();
    }

    private async Task<(IReadOnlyList<ItemSolicitado> Items, RenglonSolicitado? Renglon)> ItemsDelRenglonEnCapturaAsync(
        RenglonEnCapturaDto? renglon, CancellationToken ct)
    {
        if (renglon is null)
            return ([], null);

        var config = await configuracionOpciones.ObtenerAsync(renglon.IdPlatillo, ct);
        var opciones = renglon.Opciones.Select(o => new OpcionElegida(o.IdOpcionTipo, o.IdArticulo)).ToList();

        ReglasRenglon.Validar(renglon.IdPlatillo, opciones, config);

        var cantidad = new Cantidad(renglon.Cantidad);
        var enCaptura = new RenglonSolicitado(
            null, renglon.IdPlatillo, cantidad, opciones.Select(o => new OpcionDeRenglon(o.IdOpcionTipo, o.IdArticulo)).ToList());

        return (Renglon.ItemsDe(renglon.IdPlatillo, cantidad, opciones), enCaptura);
    }
}
