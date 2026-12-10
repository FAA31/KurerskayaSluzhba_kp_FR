using System;
using System.Linq;
using System.Data.Entity;
using System.Globalization;
using System.Windows;
using KurerskayaSluzhba_kp_FR.Entity;
namespace KurerskayaSluzhba_kp_FR
{
    public partial class TarifWindow : Window
    {
        private int idSotrudnika;
        private int? idZapisi;
        private user61_dbEntities context = new user61_dbEntities();
        private Tarify_kp zapis;
        public int IdSohranennoyZapisi { get; private set; }
        public TarifWindow(int id, int? kod)
        {
            InitializeComponent(); idSotrudnika = id; idZapisi = kod;
            Closed += (s, e) => context.Dispose();
        }
        private void Okno_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                Dostup.ProveritAdministratora(context, idSotrudnika);
                zapis = idZapisi.HasValue ? context.Tarify_kp.Single(x => x.id_tarifa == idZapisi.Value) : new Tarify_kp();
                txtZagolovok.Text = idZapisi.HasValue ? "Тариф — изменение" : "Тариф — добавление";
                cmbZona.ItemsSource = context.Zony_kp.OrderBy(z => z.NazvanieZony).ToList();
                if (idZapisi.HasValue)
                {
                    cmbZona.SelectedValue = zapis.id_zony; txtVesOt.Text = zapis.VesOt.ToString();
                    txtVesDo.Text = zapis.VesDo.ToString(); txtStoimost.Text = zapis.Stoimost.ToString();
                    chkAktiven.IsChecked = zapis.Aktiven;
                    if (context.Zakazy_kp.Any(z => z.id_tarifa == zapis.id_tarifa))
                    {
                        cmbZona.IsEnabled = txtVesOt.IsEnabled = txtVesDo.IsEnabled = txtStoimost.IsEnabled = false;
                        txtSoobshchenie.Text = "Тариф используется в заказах. Можно изменить активность. Для новых условий создайте новый тариф.";
                    }
                }
            }
            catch (Exception) { txtSoobshchenie.Text = "Не удалось открыть карточку. Проверьте права и подключение."; btnSohranit.IsEnabled = false; }
        }
        private void BtnSohranit_Click(object sender, RoutedEventArgs e)
        {
            if (zapis == null) return;
            try
            {
                using (var tranzakciya = context.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    Dostup.ProveritAdministratora(context, idSotrudnika);
                    decimal vesOt, vesDo, stoimost;
                if (cmbZona.SelectedItem == null ||
                    !decimal.TryParse(txtVesOt.Text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out vesOt) ||
                    !decimal.TryParse(txtVesDo.Text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out vesDo) ||
                    !decimal.TryParse(txtStoimost.Text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out stoimost) ||
                    vesOt < 0 || vesDo <= vesOt || vesDo > 99999.999m || decimal.Round(vesOt, 3) != vesOt ||
                    decimal.Round(vesDo, 3) != vesDo || stoimost < 0 || stoimost > 99999999.99m || decimal.Round(stoimost, 2) != stoimost)
                    throw new InvalidOperationException("Проверьте зону, границы веса (до 3 знаков) и стоимость (до 2 знаков).");
                int zona = ((Zony_kp)cmbZona.SelectedItem).id_zony;
                bool aktiven = chkAktiven.IsChecked == true;
                if (idZapisi.HasValue && context.Zakazy_kp.Any(z => z.id_tarifa == zapis.id_tarifa) &&
                    (zona != zapis.id_zony || vesOt != zapis.VesOt || vesDo != zapis.VesDo || stoimost != zapis.Stoimost))
                    throw new InvalidOperationException("Условия тарифа используются в заказах. Создайте новый тариф.");
                if (aktiven && context.Tarify_kp.Any(t => t.id_tarifa != zapis.id_tarifa && t.id_zony == zona &&
                    t.Aktiven && vesOt < t.VesDo && vesDo > t.VesOt))
                    throw new InvalidOperationException("В этой зоне уже есть активный тариф с пересекающимся интервалом веса.");
                    zapis.id_zony = zona; zapis.VesOt = vesOt; zapis.VesDo = vesDo; zapis.Stoimost = stoimost; zapis.Aktiven = aktiven;
                    if (!idZapisi.HasValue) context.Tarify_kp.Add(zapis);
                    context.SaveChanges();
                    tranzakciya.Commit();
                }
                IdSohranennoyZapisi = zapis.id_tarifa;
                DialogResult = true;
            }
            catch (System.Data.Entity.Infrastructure.DbUpdateConcurrencyException)
            { txtSoobshchenie.Text = "Запись изменена другим сотрудником. Закройте карточку и откройте её заново."; btnSohranit.IsEnabled = false; }
            catch (InvalidOperationException ex) { txtSoobshchenie.Text = ex.Message; }
            catch (Exception) { txtSoobshchenie.Text = "Не удалось сохранить запись. Проверьте данные и соединение."; }
        }
        private void BtnNazad_Click(object sender, RoutedEventArgs e) { Close(); }
    }
}
