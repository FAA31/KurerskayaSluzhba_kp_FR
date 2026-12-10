using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using KurerskayaSluzhba.Api.Modeli;
namespace KurerskayaSluzhba.Api.Bezopasnost;
public class SwaggerPrava : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        bool zakryto = context.MethodInfo.DeclaringType.IsDefined(typeof(AuthorizeAttribute),true) ||
            context.MethodInfo.IsDefined(typeof(AuthorizeAttribute),true);
        if (zakryto) operation.Security = new List<OpenApiSecurityRequirement> {
            new() { [new OpenApiSecurityScheme { Reference=new OpenApiReference { Type=ReferenceType.SecurityScheme,Id="Bearer" } }]=Array.Empty<string>() }
        };
        if (zakryto)
            operation.Responses["401"] = new OpenApiResponse { Description="Токен отсутствует, недействителен или просрочен. Тело ответа пустое." };
        var pravo = context.MethodInfo.GetCustomAttributes(typeof(AuthorizeAttribute),true).Cast<AuthorizeAttribute>();
        if (pravo.Any(p => !string.IsNullOrEmpty(p.Roles)))
            operation.Responses["403"] = new OpenApiResponse { Description="Действие доступно диспетчеру. Тело ответа пустое." };

        var problem = context.SchemaGenerator.GenerateSchema(typeof(ProblemDetails),context.SchemaRepository);
        operation.Responses["503"] = new OpenApiResponse {
            Description="Ошибка подключения или выполнения операции.",
            Content=new Dictionary<string,OpenApiMediaType> {
                ["application/problem+json"]=new() { Schema=problem,
                    Example=OpenApiAnyFactory.CreateFromJson("{\"title\":\"Не удалось выполнить запрос. Проверьте подключение к базе.\",\"status\":503}") }
            }
        };
        string metod = context.MethodInfo.DeclaringType.Name + "." + context.MethodInfo.Name;
        var oshibka = context.SchemaGenerator.GenerateSchema(typeof(OshibkaOtvet),context.SchemaRepository);
        var proverka = context.SchemaGenerator.GenerateSchema(typeof(ValidationProblemDetails),context.SchemaRepository);
        if (operation.Responses.TryGetValue("400",out var neverno))
        {
            string pole = metod switch {
                "VhodController.Vhod" => "Login",
                "KlientyController.Spisok" => "propustit",
                "KlientyController.Dobavit" or "KlientyController.Izmenit" => "Fio",
                "ZakazyController.Dobavit" => "Ves",
                _ => "idZony"
            };
            string tekstProverki = pole switch {
                "Login" => "The Login field is required.",
                "Fio" => "The Fio field is required.",
                "Ves" => "The field Ves must be between 0,001 and 99999,999.",
                _ => "The value 'abc' is not valid."
            };
            neverno.Content = new Dictionary<string,OpenApiMediaType> {
                ["application/problem+json"]=new() { Schema=proverka, Example=new OpenApiObject {
                    ["title"]=new OpenApiString("One or more validation errors occurred."),
                    ["status"]=new OpenApiInteger(400),
                    ["errors"]=new OpenApiObject { [pole]=new OpenApiArray { new OpenApiString(tekstProverki) } }
                } }
            };
            if (metod=="ZakazyController.Dobavit" || metod=="KlientyController.Spisok")
                neverno.Content["application/json"] = new OpenApiMediaType { Schema=oshibka,
                    Example=OpenApiAnyFactory.CreateFromJson(metod=="ZakazyController.Dobavit"
                        ? "{\"soobshchenie\":\"Вес указывается с точностью до 0,001 кг.\"}"
                        : "{\"soobshchenie\":\"Смещение должно быть неотрицательным.\"}") };
        }
        if (operation.Responses.TryGetValue("409",out var konflikt))
        {
            konflikt.Content = new Dictionary<string,OpenApiMediaType> {
                ["application/problem+json"]=new() { Schema=problem,
                    Example=OpenApiAnyFactory.CreateFromJson("{\"title\":\"Изменение нарушает связи или ограничения базы данных.\",\"status\":409}") }
            };
            string tekst = metod switch {
                "KlientyController.Udalit" => "У клиента есть заказы.",
                "ZakazyController.Dobavit" => "Для зоны и веса нет единственного активного тарифа.",
                "ZakazyController.Udalit" => "Удалить можно только новый заказ без курьера.",
                _ => null
            };
            if (tekst!=null) konflikt.Content["application/json"]=new OpenApiMediaType {
                Schema=oshibka,Example=new OpenApiObject { ["soobshchenie"]=new OpenApiString(tekst) }
            };
        }
        if (operation.Responses.TryGetValue("404",out var netZapisi))
            netZapisi.Content = new Dictionary<string,OpenApiMediaType> {
                [metod=="ZakazyController.Dobavit" ? "application/json" : "application/problem+json"]=new() {
                    Schema=metod=="ZakazyController.Dobavit" ? oshibka : problem,
                    Example=OpenApiAnyFactory.CreateFromJson(metod=="ZakazyController.Dobavit"
                        ? "{\"soobshchenie\":\"Клиент или зона не найдены.\"}"
                        : "{\"title\":\"Not Found\",\"status\":404}")
                }
            };
        if (!zakryto && operation.Responses.TryGetValue("401",out var nevernyyParol))
            nevernyyParol.Content=new Dictionary<string,OpenApiMediaType> {
                ["application/json"]=new() { Schema=oshibka,
                    Example=OpenApiAnyFactory.CreateFromJson("{\"soobshchenie\":\"Неверный логин или пароль.\"}") }
            };
        if (operation.RequestBody!=null)
            foreach(var media in operation.RequestBody.Content.Values)
            {
                string primer=Primer(media.Schema.Reference?.Id);
                if (primer!=null) media.Example=OpenApiAnyFactory.CreateFromJson(primer);
            }
        foreach (var response in operation.Responses)
        {
            response.Value.Description = response.Key switch {
                "200" => "Операция выполнена. Данные в JSON.",
                "201" => "Запись создана. Location содержит адрес карточки.",
                "204" => "Изменение выполнено. Тело ответа отсутствует.",
                "400" => "Неверные параметры или поля запроса.",
                "404" => "Указанная запись не найдена.",
                "409" => "Операция нарушает связи или текущее состояние данных.",
                _ => response.Value.Description
            };
            if (response.Key=="200" || response.Key=="201")
            {
                var schema=response.Value.Content.Values.First().Schema;
                bool spisok=schema.Type=="array";
                string model=spisok ? schema.Items?.Reference?.Id : schema.Reference?.Id;
                string primer=Primer(model);
                response.Value.Content=new Dictionary<string,OpenApiMediaType> {
                    ["application/json"]=new() { Schema=schema,
                        Example=primer==null ? null : OpenApiAnyFactory.CreateFromJson(spisok ? "["+primer+"]" : primer) }
                };
            }
            if (response.Key=="201") response.Value.Headers["Location"]=new OpenApiHeader {
                Description="Адрес созданной карточки.",Schema=new OpenApiSchema { Type="string",Format="uri" }
            };
        }
    }
    private static string Primer(string model) => model switch {
        "VhodZapros" => "{\"login\":\"d1\",\"parol\":\"<пароль сотрудника>\"}",
        "KlientZapros" => "{\"fio\":\"Иванов Алексей Сергеевич\",\"telefon\":\"+79990000001\",\"adres\":\"Ярославль, ул. Свободы, 10\"}",
        "ZakazZapros" => "{\"idKlienta\":1,\"idZony\":1,\"adresOtpravitelya\":\"Ярославль, ул. Свободы, 10\",\"adresPoluchatelya\":\"Ярославль, ул. Победы, 15\",\"ves\":2.5}",
        "VhodOtvet" => "{\"token\":\"<JWT после входа>\",\"expiresUtc\":\"2026-12-08T10:00:00Z\"}",
        "KlientOtvet" => "{\"id_klienta\":1,\"fio\":\"Иванов Алексей Сергеевич\",\"telefon\":\"+79990000001\",\"adres\":\"Ярославль, ул. Свободы, 10\"}",
        "NovyyKlientOtvet" => "{\"id_klienta\":1}",
        "KurerOtvet" => "{\"id_kurera\":1,\"fio\":\"Петров Иван Сергеевич\",\"telefon\":\"+79990000002\",\"transport\":\"Автомобиль\",\"id_zony\":1,\"zona\":\"Центр\"}",
        "ZonaOtvet" => "{\"id_zony\":1,\"nazvanieZony\":\"Центр\",\"srokDostavkiMinut\":30}",
        "TarifOtvet" => "{\"id_tarifa\":1,\"id_zony\":1,\"vesOt\":0,\"vesDo\":5,\"stoimost\":250}",
        "ZakazOtvet" => "{\"id_zakaza\":25,\"id_klienta\":1,\"adresOtpravitelya\":\"Ярославль, ул. Свободы, 10\",\"adresPoluchatelya\":\"Ярославль, ул. Победы, 15\",\"ves\":2.5,\"itogovayaStoimost\":250,\"dataSozdaniya\":\"2026-12-08T12:00:00\",\"dataVypolneniya\":null,\"planDostavkiDo\":\"2026-12-08T12:30:00\",\"status\":\"Новый\",\"id_kurera\":null}",
        "StatusZakazaOtvet" => "{\"id_zakaza\":25,\"id_statusa\":1,\"status\":\"Новый\",\"dataVypolneniya\":null,\"planDostavkiDo\":\"2026-12-08T12:30:00\"}",
        "NovyyZakazOtvet" => "{\"id_zakaza\":25,\"itogovayaStoimost\":250,\"planDostavkiDo\":\"2026-12-08T12:30:00\",\"status\":\"Новый\"}",
        _ => null
    };

}
