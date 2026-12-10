using System;
using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Win32;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using KurerskayaSluzhba_kp_FR.Entity;

namespace KurerskayaSluzhba_kp_FR
{
    public partial class ZakazWindow : Window
    {
        private int idSotrudnika;
        public int? NomerZakaza { get { return idZakaza; } }
        private bool mozhnoIzmenit;
        private int? idZakaza;
        private Zakazy_kp iskhodnyyZakaz;
        private decimal rasschitannayaStoimost;
        public ZakazWindow(int id, int? nomer = null)
        { InitializeComponent(); idSotrudnika = id; idZakaza = nomer; }
        private void Okno_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                using (var context = new user61_dbEntities())
                {
                    Dostup.ProveritSotrudnika(context, idSotrudnika);
                    cmbKlient.ItemsSource = context.Klienty_kp.OrderBy(k => k.FIO).ToList();
                    cmbZona.ItemsSource = context.Zony_kp.OrderBy(z => z.NazvanieZony).ToList();
                    mozhnoIzmenit = context.Polzovateli_kp.Any(p => p.id_polzovatelya == idSotrudnika && p.id_roli == 2);
                    if (idZakaza.HasValue)
                    {
                        iskhodnyyZakaz = context.Zakazy_kp.Include(z => z.Tarify_kp).Include(z => z.Klienty_kp)
                            .Include(z => z.Kurery_kp).Include(z => z.Statusy_kp).Include(z => z.Polzovateli_kp).AsNoTracking().Single(z => z.id_zakaza == idZakaza.Value);
                        mozhnoIzmenit = mozhnoIzmenit && (iskhodnyyZakaz.id_statusa == 1 || iskhodnyyZakaz.id_statusa == 6);
                        txtZagolovok.Text = "Заказ № " + idZakaza;
                        Title = "Карточка заказа № " + idZakaza;
                        cmbKlient.SelectedValuePath = "id_klienta"; cmbKlient.SelectedValue = iskhodnyyZakaz.id_klienta;
                        cmbZona.SelectedValuePath = "id_zony"; cmbZona.SelectedValue = iskhodnyyZakaz.Tarify_kp.id_zony;
                        txtOtpravitel.Text = iskhodnyyZakaz.AdresOtpravitelya;
                        txtPoluchatel.Text = iskhodnyyZakaz.AdresPoluchatelya;
                        txtVes.Text = iskhodnyyZakaz.Ves.ToString();
                        rasschitannayaStoimost = iskhodnyyZakaz.ItogovayaStoimost;
                        txtStoimost.Text = "Стоимость: " + rasschitannayaStoimost.ToString("F2") + " ₽";
                        txtSvedeniya.Text = "Телефон клиента: " + iskhodnyyZakaz.Klienty_kp.Telefon +
                            "\nСтатус: " + iskhodnyyZakaz.Statusy_kp.NazvanieStatusa +
                            "\nКурьер: " + (iskhodnyyZakaz.Kurery_kp == null ? "не назначен" : iskhodnyyZakaz.Kurery_kp.FIO + ", " + iskhodnyyZakaz.Kurery_kp.Telefon) +
                            "\nЗарегистрировал: " + (iskhodnyyZakaz.Polzovateli_kp == null ? "внешнее приложение" : iskhodnyyZakaz.Polzovateli_kp.Login) +
                            "\nСоздан: " + iskhodnyyZakaz.DataSozdaniya.ToString("dd.MM.yyyy HH:mm") +
                            "\nВыполнен: " + (iskhodnyyZakaz.DataVypolneniya.HasValue ? iskhodnyyZakaz.DataVypolneniya.Value.ToString("dd.MM.yyyy HH:mm") : "—");
                        btnTekst.IsEnabled = true;
                        txtSrok.Text = "Ориентировочная доставка до: " + (iskhodnyyZakaz.PlanDostavkiDo.HasValue ?
                            iskhodnyyZakaz.PlanDostavkiDo.Value.ToString("dd.MM.yyyy HH:mm") : "уточняется диспетчером");
                        btnSohranit.Content = "Сохранить изменения";
                        cmbKlient.IsEnabled = cmbZona.IsEnabled = txtVes.IsEnabled = txtOtpravitel.IsEnabled =
                            txtPoluchatel.IsEnabled = btnKlient.IsEnabled = btnRasschitat.IsEnabled = btnSohranit.IsEnabled = mozhnoIzmenit;
                        btnSohranit.Visibility = mozhnoIzmenit ? Visibility.Visible : Visibility.Collapsed;
                    }
                }
            }
            catch (Exception)
            {
                mozhnoIzmenit = false; btnTekst.IsEnabled = btnSohranit.IsEnabled = btnRasschitat.IsEnabled = false;
                txtSoobshchenie.Text = "Не удалось загрузить карточку. Проверьте соединение и номер заказа.";
            }
        }
        private void Dannye_Changed(object sender, RoutedEventArgs e)
        {
            if (btnSohranit == null) return;
            btnSohranit.IsEnabled = false;
            txtStoimost.Text = "Стоимость ещё не рассчитана";
        }
        private Tarify_kp PodobratTarif(user61_dbEntities context)
        {
            decimal ves;
            var zona = cmbZona.SelectedItem as Zony_kp;
            if (zona == null || !decimal.TryParse(txtVes.Text.Trim().Replace(',', '.'),
                NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out ves) ||
                ves <= 0 || ves > 99999.999m || decimal.Round(ves, 3) != ves)
                throw new InvalidOperationException("Выберите зону и укажите положительный вес с точностью до 0,001 кг.");
            if (iskhodnyyZakaz != null && iskhodnyyZakaz.Ves == ves &&
                iskhodnyyZakaz.Tarify_kp.id_zony == zona.id_zony)
            {
                var staryy = context.Tarify_kp.AsNoTracking().Single(t => t.id_tarifa == iskhodnyyZakaz.id_tarifa);
                staryy.Stoimost = iskhodnyyZakaz.ItogovayaStoimost;
                return staryy;
            }
            var tarify = context.Tarify_kp.Where(t => t.id_zony == zona.id_zony &&
                t.Aktiven && ves > t.VesOt && ves <= t.VesDo).ToList();
            if (tarify.Count != 1)
                throw new InvalidOperationException("Для этого веса и зоны нет единственного активного тарифа.");
            return tarify[0];
        }
        private void BtnRasschitat_Click(object sender, RoutedEventArgs e)
        {
            if (!mozhnoIzmenit) return;
            try
            {
                using (var context = new user61_dbEntities())
                {
                    var tarif = PodobratTarif(context);
                    rasschitannayaStoimost = tarif.Stoimost;
                    txtStoimost.Text = "Стоимость: " + tarif.Stoimost.ToString("F2") + " ₽";
                    btnSohranit.IsEnabled = true; txtSoobshchenie.Text = "";
                    int srok = context.Zony_kp.Where(z => z.id_zony == tarif.id_zony).Select(z => z.SrokDostavkiMinut).Single();
                    txtSrok.Text = "Ориентировочный срок по зоне: " + srok + " мин. от регистрации.";
                }
            }
            catch (InvalidOperationException ex) { txtSoobshchenie.Text = ex.Message; }
            catch (Exception) { txtSoobshchenie.Text = "Не удалось рассчитать стоимость."; }
        }
        private void BtnSohranit_Click(object sender, RoutedEventArgs e)
        {
            if (!mozhnoIzmenit) return;
            var klient = cmbKlient.SelectedItem as Klienty_kp;
            if (klient == null || string.IsNullOrWhiteSpace(txtOtpravitel.Text) ||
                string.IsNullOrWhiteSpace(txtPoluchatel.Text))
            { txtSoobshchenie.Text = "Выберите клиента и заполните оба адреса."; return; }
            btnSohranit.IsEnabled = false;
            try
            {
                using (var context = new user61_dbEntities())
                using (var tranzakciya = context.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    Dostup.ProveritDispetchera(context, idSotrudnika);
                    var tarif = PodobratTarif(context);
                    if (tarif.Stoimost != rasschitannayaStoimost)
                    { txtSoobshchenie.Text = "Тариф изменился. Рассчитайте стоимость повторно."; return; }
                    var zakaz = idZakaza.HasValue ? context.Zakazy_kp.Single(z => z.id_zakaza == idZakaza.Value) : new Zakazy_kp();
                    if (idZakaza.HasValue)
                    {
                        if (zakaz.id_statusa != 1 && zakaz.id_statusa != 6)
                            throw new InvalidOperationException("Данные заказа уже закрыты для изменения.");
                        if (zakaz.id_statusa != iskhodnyyZakaz.id_statusa || zakaz.id_kurera != iskhodnyyZakaz.id_kurera ||
                            zakaz.id_tarifa != iskhodnyyZakaz.id_tarifa || zakaz.Ves != iskhodnyyZakaz.Ves ||
                            zakaz.AdresOtpravitelya != iskhodnyyZakaz.AdresOtpravitelya ||
                            zakaz.AdresPoluchatelya != iskhodnyyZakaz.AdresPoluchatelya || zakaz.id_klienta != iskhodnyyZakaz.id_klienta)
                            throw new InvalidOperationException("Заказ изменён другим сотрудником. Откройте карточку заново.");
                        if (zakaz.id_kurera.HasValue && !context.Kurery_kp.Any(k => k.id_kurera == zakaz.id_kurera && k.id_zony == tarif.id_zony))
                            throw new InvalidOperationException("Назначенный курьер работает в другой зоне. Сначала снимите назначение в списке заказов.");
                    }
                    else
                    {
                        zakaz.id_statusa = 1; zakaz.DataSozdaniya = DateTime.Now;
                        zakaz.id_polzovatelya = idSotrudnika;
                        context.Zakazy_kp.Add(zakaz);
                    }
                    zakaz.id_klienta = klient.id_klienta; zakaz.id_tarifa = tarif.id_tarifa;
                    zakaz.AdresOtpravitelya = txtOtpravitel.Text.Trim();
                    zakaz.AdresPoluchatelya = txtPoluchatel.Text.Trim();
                    zakaz.Ves = decimal.Parse(txtVes.Text.Trim().Replace(',', '.'), CultureInfo.InvariantCulture);
                    zakaz.ItogovayaStoimost = tarif.Stoimost;
                    if (!zakaz.PlanDostavkiDo.HasValue || iskhodnyyZakaz == null || iskhodnyyZakaz.Tarify_kp.id_zony != tarif.id_zony)
                    {
                        int srok = context.Zony_kp.Where(z => z.id_zony == tarif.id_zony).Select(z => z.SrokDostavkiMinut).Single();
                        zakaz.PlanDostavkiDo = zakaz.DataSozdaniya.AddMinutes(srok);
                    }
                    context.SaveChanges(); tranzakciya.Commit();
                    idZakaza = zakaz.id_zakaza;
                    Okno_Loaded(sender, e);
                    txtSoobshchenie.Text = "Заявка № " + idZakaza + " сохранена. Можно сохранить документ TXT.";

                }
            }
            catch (InvalidOperationException ex) { txtSoobshchenie.Text = ex.Message; btnSohranit.IsEnabled = true; }
            catch (Exception) { txtSoobshchenie.Text = "Сохранение не подтверждено. Проверьте список перед повторным созданием."; }
        }
        private void BtnKlient_Click(object sender, RoutedEventArgs e)
        {
            var okno = new KlientWindow(idSotrudnika, null) { Owner = this };
            if (okno.ShowDialog() != true) return;
            try
            {
                using (var context = new user61_dbEntities())
                {
                    cmbKlient.ItemsSource = context.Klienty_kp.OrderBy(k => k.FIO).ToList();
                    cmbKlient.SelectedValuePath = "id_klienta";
                    cmbKlient.SelectedValue = okno.IdSohranennoyZapisi;
                }
            }
            catch (Exception) { txtSoobshchenie.Text = "Клиент сохранён, но список не обновлён. Откройте форму заново."; }
        }
        private void BtnTekst_Click(object sender, RoutedEventArgs e)
        {
            if (!idZakaza.HasValue) return;
            var dialog = new SaveFileDialog { Filter = "Текстовый документ (*.txt)|*.txt",
                FileName = "Заявка_" + idZakaza.Value + ".txt", DefaultExt = ".txt" };
            if (dialog.ShowDialog() != true) return;
            try
            {
                string tekst = KvitanciyaZakaza.SozdatTekst(idZakaza.Value, idSotrudnika);
                File.WriteAllText(dialog.FileName, tekst, new UTF8Encoding(true));
                txtSoobshchenie.Text = "Документ заявки сохранён.";
            }
            catch (Exception) { txtSoobshchenie.Text = "Не удалось сохранить документ. Проверьте путь и подключение к базе."; }
        }
        private void BtnNazad_Click(object sender, RoutedEventArgs e) { Close(); }
    }
}
