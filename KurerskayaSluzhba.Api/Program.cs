using System.Security.Claims;
using System.Xml.Linq;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using KurerskayaSluzhba.Api.Dannye;
using KurerskayaSluzhba.Api.Bezopasnost;

var builder = WebApplication.CreateBuilder(args);
string stroka = builder.Configuration.GetConnectionString("Baza");
if (string.IsNullOrWhiteSpace(stroka))
{
    // Используется то же подключение к базе, что и в WPF.
    string put = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath,"..","KurerskayaSluzhba_kp_FR","App.config"));
    var xml = XDocument.Load(put);
    string entityStroka = xml.Descendants("add").Single(x => (string)x.Attribute("name") == "user61_dbEntities").Attribute("connectionString").Value;
    var parametry = new System.Data.Common.DbConnectionStringBuilder { ConnectionString=entityStroka };
    stroka = (string)parametry["provider connection string"];
}
var sqlParametry = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(stroka)
{
    MultipleActiveResultSets = false
};
builder.Services.AddDbContext<Kontekst>(o => o.UseSqlServer(sqlParametry.ConnectionString));
var tokeny = new Tokeny();
builder.Services.AddSingleton(tokeny);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.TokenValidationParameters = new TokenValidationParameters {
        ValidateIssuer=true, ValidIssuer="KurerskayaSluzhba",
        ValidateAudience=true, ValidAudience="KurerskayaSluzhba",
        ValidateLifetime=true, ClockSkew=TimeSpan.Zero, IssuerSigningKey=tokeny.Klyuch, ValidateIssuerSigningKey=true
    };
    o.Events = new JwtBearerEvents {
        OnTokenValidated = async c => {
            var db = c.HttpContext.RequestServices.GetRequiredService<Kontekst>();
            if (!int.TryParse(c.Principal.FindFirstValue(ClaimTypes.NameIdentifier),out int id)) { c.Fail("Неверный сотрудник."); return; }
            var p = await db.Polzovateli.AsNoTracking().SingleOrDefaultAsync(p => p.id_polzovatelya == id);
            string rol = p?.id_roli == 1 ? "Administrator" : "Dispetcher";
            if (p == null || c.Principal.FindFirstValue(ClaimTypes.Role) != rol) c.Fail("Войдите заново.");
        }
    };
});
builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o => {
    o.SwaggerDoc("v1",new OpenApiInfo { Title="Курьерская служба API",Version="v1" });
    o.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory,"KurerskayaSluzhba.Api.xml"));
    o.AddSecurityDefinition("Bearer",new OpenApiSecurityScheme { Type=SecuritySchemeType.Http,Scheme="bearer",BearerFormat="JWT",Description="Получите токен в POST /api/vhod и вставьте его сюда." });
    o.OperationFilter<SwaggerPrava>();
});
var app = builder.Build();
app.Use(async (http,next) => {
    try { await next(); }
    catch (DbUpdateException ex) {
        app.Logger.LogError(ex,"Ошибка изменения БД.");
        await Results.Problem(statusCode:409,title:"Изменение нарушает связи или ограничения базы данных.").ExecuteAsync(http);
    }
    catch (Exception ex) {
        app.Logger.LogError(ex,"Ошибка выполнения запроса.");
        await Results.Problem(statusCode:503,title:"Не удалось выполнить запрос. Проверьте подключение к базе.").ExecuteAsync(http);
    }
});
app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/",() => Results.Redirect("/swagger")).AllowAnonymous().ExcludeFromDescription();
app.Run();
