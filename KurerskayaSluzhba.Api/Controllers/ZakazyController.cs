using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KurerskayaSluzhba.Api.Dannye;
using KurerskayaSluzhba.Api.Modeli;
using KurerskayaSluzhba_kp_FR.Entity;
namespace KurerskayaSluzhba.Api.Controllers;
[ApiController, Authorize, Route("api/zakazy")]
public class ZakazyController : ControllerBase
{
    private readonly Kontekst context;
    public ZakazyController(Kontekst context)
    {
        this.context = context;
    }

    /// <summary>Получить карточку заказа по его номеру.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ZakazOtvet),200)]
    [ProducesResponseType(typeof(ProblemDetails),404)]
    public async Task<IActionResult> Poluchit(int id)
    {
        var zakaz = await context.Zakazy.AsNoTracking().Where(z => z.id_zakaza == id)
            .Select(z => new { z.id_zakaza, z.id_klienta, z.AdresOtpravitelya, z.AdresPoluchatelya,
                z.Ves, z.ItogovayaStoimost, z.DataSozdaniya, z.DataVypolneniya, z.PlanDostavkiDo,
                status=z.Statusy_kp.NazvanieStatusa, z.id_kurera }).SingleOrDefaultAsync();
        return zakaz == null ? NotFound() : Ok(zakaz);
    }
    /// <summary>Отследить текущий статус заказа и дату выполнения.</summary>
    [HttpGet("{id:int}/status")]
    [ProducesResponseType(typeof(StatusZakazaOtvet),200)]
    [ProducesResponseType(typeof(ProblemDetails),404)]
    public async Task<IActionResult> Status(int id)
    {
        var status = await context.Zakazy.AsNoTracking().Where(z => z.id_zakaza == id)
            .Select(z => new { z.id_zakaza, z.id_statusa, status=z.Statusy_kp.NazvanieStatusa, z.DataVypolneniya, z.PlanDostavkiDo }).SingleOrDefaultAsync();
        return status == null ? NotFound() : Ok(status);
    }
    /// <summary>Создать заказ. Цена определяется активным тарифом по зоне и весу.</summary>
    [HttpPost, Authorize(Roles="Dispetcher")]
    [ProducesResponseType(typeof(NovyyZakazOtvet),201)]
    [ProducesResponseType(typeof(ValidationProblemDetails),400)]
    [ProducesResponseType(typeof(OshibkaOtvet),404)]
    [ProducesResponseType(typeof(OshibkaOtvet),409)]
    public async Task<IActionResult> Dobavit(ZakazZapros zapros)
    {
        if (decimal.Round(zapros.Ves,3) != zapros.Ves)
            return BadRequest(new { soobshchenie="Вес указывается с точностью до 0,001 кг." });
        using var tranzakciya = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (!await context.Klienty.AnyAsync(k => k.id_klienta == zapros.IdKlienta) ||
            !await context.Zony.AnyAsync(z => z.id_zony == zapros.IdZony))
            return NotFound(new { soobshchenie="Клиент или зона не найдены." });
        var tarify = await context.Tarify.Where(t => t.id_zony == zapros.IdZony && t.Aktiven &&
            zapros.Ves > t.VesOt && zapros.Ves <= t.VesDo).ToListAsync();
        if (tarify.Count != 1)
            return Conflict(new { soobshchenie="Для зоны и веса нет единственного активного тарифа." });
        var zakaz = new Zakazy_kp {
            id_klienta=zapros.IdKlienta, id_tarifa=tarify[0].id_tarifa, id_statusa=1,
            id_polzovatelya=int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)),
            AdresOtpravitelya=zapros.AdresOtpravitelya.Trim(), AdresPoluchatelya=zapros.AdresPoluchatelya.Trim(),
            Ves=zapros.Ves, ItogovayaStoimost=tarify[0].Stoimost, DataSozdaniya=DateTime.Now
        };
        int srok = await context.Zony.Where(z => z.id_zony == zapros.IdZony).Select(z => z.SrokDostavkiMinut).SingleAsync();
        zakaz.PlanDostavkiDo = zakaz.DataSozdaniya.AddMinutes(srok);
        context.Zakazy.Add(zakaz); await context.SaveChangesAsync(); await tranzakciya.CommitAsync();
        return CreatedAtAction(nameof(Poluchit),new { id=zakaz.id_zakaza },
            new { zakaz.id_zakaza, zakaz.ItogovayaStoimost, zakaz.PlanDostavkiDo, status="Новый" });
    }
    /// <summary>Удалить новую неназначенную заявку. Метод предназначен для диспетчера.</summary>
    [HttpDelete("{id:int}"), Authorize(Roles="Dispetcher")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails),404)]
    [ProducesResponseType(typeof(OshibkaOtvet),409)]
    public async Task<IActionResult> Udalit(int id)
    {
        using var tranzakciya = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var zakaz = await context.Zakazy.FindAsync(id);
        if (zakaz == null) return NotFound();
        if (zakaz.id_statusa != 1 || zakaz.id_kurera.HasValue)
            return Conflict(new { soobshchenie="Удалить можно только новый заказ без курьера." });
        context.Zakazy.Remove(zakaz); await context.SaveChangesAsync(); await tranzakciya.CommitAsync();
        return NoContent();
    }
}
