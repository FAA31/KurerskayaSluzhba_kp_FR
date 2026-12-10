namespace KurerskayaSluzhba.Api.Modeli;

/// <summary>Токен сотрудника и время окончания его действия в UTC.</summary>
public class VhodOtvet
{
    public string Token { get; set; }
    public DateTime ExpiresUtc { get; set; }
}
public class KlientOtvet
{
    public int id_klienta { get; set; }
    public string Fio { get; set; }
    public string Telefon { get; set; }
    public string Adres { get; set; }
}
public class NovyyKlientOtvet
{
    public int id_klienta { get; set; }
}
public class KurerOtvet
{
    public int id_kurera { get; set; }
    public string Fio { get; set; }
    public string Telefon { get; set; }
    public string Transport { get; set; }
    public int id_zony { get; set; }
    public string Zona { get; set; }
}
public class ZonaOtvet
{
    public int id_zony { get; set; }
    public string NazvanieZony { get; set; }
    /// <summary>Норматив доставки в обычных минутах от регистрации.</summary>
    public int SrokDostavkiMinut { get; set; }
}
public class TarifOtvet
{
    public int id_tarifa { get; set; }
    public int id_zony { get; set; }
    /// <summary>Нижняя граница веса в кг, не включается.</summary>
    public decimal VesOt { get; set; }
    /// <summary>Верхняя граница веса в кг, включается.</summary>
    public decimal VesDo { get; set; }
    public decimal Stoimost { get; set; }
}
public class ZakazOtvet
{
    public int id_zakaza { get; set; }
    public int id_klienta { get; set; }
    public string AdresOtpravitelya { get; set; }
    public string AdresPoluchatelya { get; set; }
    public decimal Ves { get; set; }
    public decimal ItogovayaStoimost { get; set; }
    public DateTime DataSozdaniya { get; set; }
    public DateTime? DataVypolneniya { get; set; }
    /// <summary>Ориентировочная дата доставки по времени сервера. У старых заявок без расчёта — null.</summary>
    public DateTime? PlanDostavkiDo { get; set; }
    public string Status { get; set; }
    public int? id_kurera { get; set; }
}
public class StatusZakazaOtvet
{
    public int id_zakaza { get; set; }
    public int id_statusa { get; set; }
    public string Status { get; set; }
    public DateTime? DataVypolneniya { get; set; }
    public DateTime? PlanDostavkiDo { get; set; }
}
public class NovyyZakazOtvet
{
    public int id_zakaza { get; set; }
    public decimal ItogovayaStoimost { get; set; }
    public DateTime? PlanDostavkiDo { get; set; }
    public string Status { get; set; }
}
public class OshibkaOtvet
{
    public string Soobshchenie { get; set; }
}
