using KurerskayaSluzhba.Api.Modeli;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KurerskayaSluzhba.Api.Dannye;
namespace KurerskayaSluzhba.Api.Controllers;
[ApiController, Authorize, Route("api")]
public class SpravochnikiController : ControllerBase
{
    private readonly Kontekst context;
    public SpravochnikiController(Kontekst context)
    {
        this.context = context;
    }

    /// <summary>Получить курьеров. Необязательный параметр idZony ограничивает зону.</summary>
    [HttpGet("kurery")]
    [ProducesResponseType(typeof(List<KurerOtvet>),200)]
    [ProducesResponseType(typeof(ValidationProblemDetails),400)]
    public async Task<IActionResult> Kurery(int? idZony = null)
    {
        return Ok(await context.Kurery.AsNoTracking().Where(k => !idZony.HasValue || k.id_zony == idZony)
            .OrderBy(k => k.FIO).Select(k => new { k.id_kurera, k.FIO, k.Telefon, k.Transport,
                k.id_zony, zona=k.Zony_kp.NazvanieZony }).ToListAsync());
    }
    /// <summary>Получить зоны для оформления заказа.</summary>
    [HttpGet("zony")]
    [ProducesResponseType(typeof(List<ZonaOtvet>),200)]
    public async Task<IActionResult> Zony() => Ok(await context.Zony.AsNoTracking().OrderBy(z => z.id_zony)
        .Select(z => new { z.id_zony,z.NazvanieZony,z.SrokDostavkiMinut }).ToListAsync());
    /// <summary>Получить активные тарифы для выбора веса отправления.</summary>
    [HttpGet("tarify")]
    [ProducesResponseType(typeof(List<TarifOtvet>),200)]
    [ProducesResponseType(typeof(ValidationProblemDetails),400)]
    public async Task<IActionResult> Tarify(int? idZony = null) => Ok(await context.Tarify.AsNoTracking()
        .Where(t => t.Aktiven && (!idZony.HasValue || t.id_zony == idZony))
        .OrderBy(t => t.id_tarifa).Select(t => new { t.id_tarifa,t.id_zony,t.VesOt,t.VesDo,t.Stoimost }).ToListAsync());
}
