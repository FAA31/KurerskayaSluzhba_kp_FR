using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KurerskayaSluzhba.Api.Dannye;
using KurerskayaSluzhba.Api.Modeli;
using KurerskayaSluzhba_kp_FR.Entity;
namespace KurerskayaSluzhba.Api.Controllers;
[ApiController, Authorize, Route("api/klienty")]
public class KlientyController : ControllerBase
{
    private readonly Kontekst context;
    public KlientyController(Kontekst context)
    {
        this.context = context;
    }

    /// <summary>Получить клиентов с поиском по ФИО, не более 100 записей за запрос.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<KlientOtvet>),200)]
    [ProducesResponseType(typeof(OshibkaOtvet),400)]
    public async Task<IActionResult> Spisok(string poisk = "", [FromQuery] int propustit = 0)
    {
        if (propustit < 0) return BadRequest(new { soobshchenie = "Смещение должно быть неотрицательным." });
        return Ok(await context.Klienty.AsNoTracking().Where(k => k.FIO.Contains(poisk))
            .OrderBy(k => k.id_klienta).Skip(propustit).Take(100)
            .Select(k => new { k.id_klienta, k.FIO, k.Telefon, k.Adres }).ToListAsync());
    }
    /// <summary>Получить одного клиента по идентификатору.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(KlientOtvet),200)]
    [ProducesResponseType(typeof(ProblemDetails),404)]
    public async Task<IActionResult> Poluchit(int id)
    {
        var klient = await context.Klienty.AsNoTracking().Where(k => k.id_klienta == id)
            .Select(k => new { k.id_klienta, k.FIO, k.Telefon, k.Adres }).SingleOrDefaultAsync();
        return klient == null ? NotFound() : Ok(klient);
    }
    /// <summary>Создать карточку клиента.</summary>
    [HttpPost, Authorize(Roles="Dispetcher")]
    [ProducesResponseType(typeof(NovyyKlientOtvet),201)]
    [ProducesResponseType(typeof(ValidationProblemDetails),400)]
    [ProducesResponseType(typeof(ProblemDetails),409)]
    public async Task<IActionResult> Dobavit(KlientZapros zapros)
    {
        var klient = new Klienty_kp { FIO=zapros.Fio.Trim(), Telefon=zapros.Telefon.Trim(), Adres=zapros.Adres.Trim() };
        context.Klienty.Add(klient); await context.SaveChangesAsync();
        return CreatedAtAction(nameof(Poluchit), new { id=klient.id_klienta }, new { klient.id_klienta });
    }
    /// <summary>Изменить ФИО, телефон и адрес клиента.</summary>
    [HttpPut("{id:int}"), Authorize(Roles="Dispetcher")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ValidationProblemDetails),400)]
    [ProducesResponseType(typeof(ProblemDetails),404)]
    [ProducesResponseType(typeof(ProblemDetails),409)]
    public async Task<IActionResult> Izmenit(int id, KlientZapros zapros)
    {
        var klient = await context.Klienty.FindAsync(id);
        if (klient == null) return NotFound();
        klient.FIO=zapros.Fio.Trim(); klient.Telefon=zapros.Telefon.Trim(); klient.Adres=zapros.Adres.Trim();
        await context.SaveChangesAsync(); return NoContent();
    }
    /// <summary>Удалить клиента. Доступно диспетчеру при отсутствии связанных заказов.</summary>
    [HttpDelete("{id:int}"), Authorize(Roles="Dispetcher")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails),404)]
    [ProducesResponseType(typeof(OshibkaOtvet),409)]
    public async Task<IActionResult> Udalit(int id)
    {
        var klient = await context.Klienty.FindAsync(id);
        if (klient == null) return NotFound();
        if (await context.Zakazy.AnyAsync(z => z.id_klienta == id))
            return Conflict(new { soobshchenie="У клиента есть заказы." });
        context.Klienty.Remove(klient); await context.SaveChangesAsync(); return NoContent();
    }
}
