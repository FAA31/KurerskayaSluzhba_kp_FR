using System.ComponentModel.DataAnnotations;
namespace KurerskayaSluzhba.Api.Modeli;
public class VhodZapros
{
    [Required, StringLength(50)] public string Login { get; set; }
    [Required, StringLength(128)] public string Parol { get; set; }
}
public class KlientZapros
{
    [Required, StringLength(150)] public string Fio { get; set; }
    [Required, StringLength(25)] public string Telefon { get; set; }
    [Required, StringLength(250)] public string Adres { get; set; }
}
public class ZakazZapros
{
    [Range(1,int.MaxValue)] public int IdKlienta { get; set; }
    [Range(1,int.MaxValue)] public int IdZony { get; set; }
    [Required, StringLength(250)] public string AdresOtpravitelya { get; set; }
    [Required, StringLength(250)] public string AdresPoluchatelya { get; set; }
    [Range(typeof(decimal),"0.001","99999.999", ParseLimitsInInvariantCulture=true)] public decimal Ves { get; set; }
}
