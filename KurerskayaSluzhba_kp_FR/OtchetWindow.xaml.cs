using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using Microsoft.Win32;
using KurerskayaSluzhba_kp_FR.Entity;
namespace KurerskayaSluzhba_kp_FR
{
    public partial class OtchetWindow : Window
    {
        private int idSotrudnika;
        private List<StrokaOtcheta> stroki = new List<StrokaOtcheta>();
        private DateTime nachalo, konec;
        public OtchetWindow(int id) { InitializeComponent(); idSotrudnika = id; }
        private void Okno_Loaded(object sender, RoutedEventArgs e)
        {
            dpNachalo.SelectedDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            dpKonec.SelectedDate = DateTime.Today;
            BtnSformirovat_Click(sender, e);
        }
        private void BtnSformirovat_Click(object sender, RoutedEventArgs e)
        {
            btnSohranit.IsEnabled = false; dgOtchet.ItemsSource = null; txtItog.Text = "";
            if (!dpNachalo.SelectedDate.HasValue || !dpKonec.SelectedDate.HasValue ||
                dpNachalo.SelectedDate > dpKonec.SelectedDate || dpKonec.SelectedDate.Value.Date == DateTime.MaxValue.Date)
            { txtSoobshchenie.Text = "Выберите корректный период: начальная дата не позже конечной."; return; }
            try
            {
                nachalo = dpNachalo.SelectedDate.Value.Date;
                konec = dpKonec.SelectedDate.Value.Date;
                DateTime posleKonca = konec.AddDays(1);
                using (var context = new user61_dbEntities())
                {
                    Dostup.ProveritSotrudnika(context, idSotrudnika);
                    stroki = context.Zakazy_kp.Where(z => z.id_statusa == 4 &&
                        z.DataVypolneniya >= nachalo && z.DataVypolneniya < posleKonca)
                        .OrderBy(z => z.DataVypolneniya).ThenBy(z => z.id_zakaza)
                        .Select(z => new StrokaOtcheta
                        {
                            Nomer = z.id_zakaza, Klient = z.Klienty_kp.FIO,
                            Kurer = z.Kurery_kp.FIO, Data = z.DataVypolneniya.Value,
                            Stoimost = z.ItogovayaStoimost
                        }).ToList();
                }
                dgOtchet.ItemsSource = stroki;
                txtItog.Text = "С " + nachalo.ToString("dd.MM.yyyy") + " по " + konec.ToString("dd.MM.yyyy") +
                    "  |  Доставок: " + stroki.Count + "  |  Сумма: " + stroki.Sum(s => s.Stoimost).ToString("F2") + " ₽";
                txtSoobshchenie.Text = stroki.Count == 0 ? "За выбранный период выполненных доставок нет." : "";
                btnSohranit.IsEnabled = true;
            }
            catch (Exception) { txtSoobshchenie.Text = "Не удалось сформировать отчёт. Проверьте подключение."; }
        }
        private string PoleCsv(string tekst)
        {
            if (!string.IsNullOrEmpty(tekst) && "=+-@\t\r".Contains(tekst[0]))
                tekst = "'" + tekst;
            return "\"" + (tekst ?? "").Replace("\"", "\"\"") + "\"";
        }
        private void BtnSohranit_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "Dostavki_" + nachalo.ToString("yyyyMMdd") + "_" + konec.ToString("yyyyMMdd") + ".csv" };
            if (dialog.ShowDialog() != true) return;
            try
            {
                using (var fail = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true)))
                {
                    fail.WriteLine("Выполненные доставки;" + nachalo.ToString("dd.MM.yyyy") + ";" + konec.ToString("dd.MM.yyyy"));
                    fail.WriteLine("Номер;Клиент;Курьер;Дата выполнения;Стоимость");
                    foreach (var s in stroki)
                        fail.WriteLine(s.Nomer + ";" + PoleCsv(s.Klient) + ";" + PoleCsv(s.Kurer) + ";" +
                            s.Data.ToString("dd.MM.yyyy HH:mm") + ";" + s.Stoimost.ToString("F2", CultureInfo.GetCultureInfo("ru-RU")));
                    fail.WriteLine("Итого;" + stroki.Count + ";;;" + stroki.Sum(s => s.Stoimost).ToString("F2", CultureInfo.GetCultureInfo("ru-RU")));
                }
                txtSoobshchenie.Text = "Отчёт сохранён.";
            }
            catch (Exception) { txtSoobshchenie.Text = "Не удалось записать файл. Проверьте путь и доступ к файлу."; }
        }
        private void BtnNazad_Click(object sender, RoutedEventArgs e) { Close(); }
    }
    public class StrokaOtcheta
    {
        public int Nomer { get; set; }
        public string Klient { get; set; }
        public string Kurer { get; set; }
        public DateTime Data { get; set; }
        public decimal Stoimost { get; set; }
    }
}
