using System;
using System.Data.Entity;
using System.Linq;
using System.Text;
using KurerskayaSluzhba_kp_FR.Entity;
namespace KurerskayaSluzhba_kp_FR
{
    internal static class KvitanciyaZakaza
    {
        public static string SozdatTekst(int id, int idSotrudnika)
        {
            using (var context = new user61_dbEntities())
            {
                Dostup.ProveritSotrudnika(context, idSotrudnika);
                var z = context.Zakazy_kp.Include(x => x.Klienty_kp).Include(x => x.Kurery_kp)
                    .Include(x => x.Tarify_kp.Zony_kp).Include(x => x.Statusy_kp)
                    .Single(x => x.id_zakaza == id);
                var tekst = new StringBuilder();
                tekst.AppendLine("КУРЬЕРСКАЯ СЛУЖБА — ЗАЯВКА № " + z.id_zakaza);
                tekst.AppendLine("Дата регистрации: " + z.DataSozdaniya.ToString("dd.MM.yyyy HH:mm"));
                tekst.AppendLine("Клиент: " + z.Klienty_kp.FIO);
                tekst.AppendLine("Телефон клиента: " + z.Klienty_kp.Telefon);
                tekst.AppendLine("Отправление: " + z.AdresOtpravitelya);
                tekst.AppendLine("Вручение: " + z.AdresPoluchatelya);
                tekst.AppendLine("Зона: " + z.Tarify_kp.Zony_kp.NazvanieZony);
                tekst.AppendLine("Вес: " + z.Ves.ToString("0.###") + " кг");
                tekst.AppendLine("Стоимость: " + z.ItogovayaStoimost.ToString("F2") + " руб.");
                tekst.AppendLine("Ориентировочная доставка до: " +
                    (z.PlanDostavkiDo.HasValue ? z.PlanDostavkiDo.Value.ToString("dd.MM.yyyy HH:mm") : "уточняется диспетчером"));
                tekst.AppendLine("Статус: " + z.Statusy_kp.NazvanieStatusa);
                tekst.AppendLine("Курьер: " + (z.Kurery_kp == null ? "ещё не назначен" : z.Kurery_kp.FIO + ", " + z.Kurery_kp.Telefon));
                tekst.AppendLine();
                tekst.AppendLine("Время доставки ориентировочное. Для уточнения сообщите диспетчеру номер заявки.");
                return tekst.ToString();
            }
        }
    }
}
