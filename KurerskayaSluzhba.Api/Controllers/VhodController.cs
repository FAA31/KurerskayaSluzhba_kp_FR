using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KurerskayaSluzhba.Api.Dannye;
using KurerskayaSluzhba.Api.Modeli;
using KurerskayaSluzhba.Api.Bezopasnost;
using KurerskayaSluzhba_kp_FR;
namespace KurerskayaSluzhba.Api.Controllers;
[ApiController, Route("api/vhod")]
public class VhodController : ControllerBase
{
    private readonly Kontekst context;
    private readonly Tokeny tokeny;
    public VhodController(Kontekst context, Tokeny tokeny)
    {
        this.context = context; this.tokeny = tokeny;
    }

    /// <summary>Проверить логин и пароль сотрудника и получить JWT на один час.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(VhodOtvet),200)]
    [ProducesResponseType(typeof(ValidationProblemDetails),400)]
    [ProducesResponseType(typeof(OshibkaOtvet),401)]
    public async Task<IActionResult> Vhod(VhodZapros zapros)
    {
        var polzovatel = await context.Polzovateli.AsNoTracking().SingleOrDefaultAsync(p => p.Login == zapros.Login.Trim());
        if (polzovatel == null || !Paroli.Proverit(zapros.Parol,polzovatel.KheshParolya))
            return Unauthorized(new { soobshchenie = "Неверный логин или пароль." });
        return Ok(tokeny.Sozdat(polzovatel));
    }
}
