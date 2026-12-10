using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using KurerskayaSluzhba_kp_FR.Entity;
namespace KurerskayaSluzhba_kp_FR
{
    public partial class SpravochnikiWindow : Window
    {
        private int idSotrudnika;
        public SpravochnikiWindow(int id) { InitializeComponent(); idSotrudnika = id; }
        private DataGrid TekushchayaTablica()
        {
            return (DataGrid)((TabItem)tabSpravochniki.SelectedItem).Content;
        }
        private void Okno_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                if (Dostup.Administrator(idSotrudnika))
                    tabSpravochniki.SelectedIndex = 2;
                else
                    BtnNayti_Click(sender, e);
            }
            catch (Exception) { txtSoobshchenie.Text = "Не удалось загрузить справочники."; }
        }
        private void ObnovitSpisok()
        {
            using (var context = new user61_dbEntities())
            {
                Dostup.ProveritSotrudnika(context, idSotrudnika);
                bool administrator = context.Polzovateli_kp.Any(p => p.id_polzovatelya == idSotrudnika && p.id_roli == 1);
                tabPolzovateli.Visibility = administrator ? Visibility.Visible : Visibility.Collapsed;
                if (tabSpravochniki.SelectedIndex == 4 && !administrator)
                    throw new InvalidOperationException("Список пользователей доступен администратору.");
                btnDobavit.IsEnabled = btnIzmenit.IsEnabled = btnUdalit.IsEnabled =
                    tabSpravochniki.SelectedIndex == 0 ? !administrator : administrator;
                string poisk = txtPoisk.Text.Trim();
                var tablica = TekushchayaTablica();
                switch (tabSpravochniki.SelectedIndex)
                {
                    case 0:
                        tablica.ItemsSource = context.Klienty_kp.Where(k => k.FIO.Contains(poisk) || k.Telefon.Contains(poisk)).OrderBy(k => k.FIO).AsNoTracking().ToList();
                        break;
                    case 1:
                        tablica.ItemsSource = context.Kurery_kp.Include(k => k.Zony_kp).Where(k => k.FIO.Contains(poisk) || k.Telefon.Contains(poisk)).OrderBy(k => k.FIO).AsNoTracking().ToList();
                        break;
                    case 2:
                        tablica.ItemsSource = context.Zony_kp.Where(z => z.NazvanieZony.Contains(poisk)).OrderBy(z => z.NazvanieZony).AsNoTracking().ToList();
                        break;
                    case 3:
                        tablica.ItemsSource = context.Tarify_kp.Include(t => t.Zony_kp).Where(t => t.Zony_kp.NazvanieZony.Contains(poisk)).OrderBy(t => t.id_zony).ThenBy(t => t.VesOt).AsNoTracking().ToList();
                        break;
                    case 4:
                        tablica.ItemsSource = context.Polzovateli_kp.Include(p => p.Roli_kp).Where(p => p.Login.Contains(poisk)).OrderBy(p => p.Login).AsNoTracking().ToList();
                        break;
                }
                txtSoobshchenie.Text = "Записей: " + tablica.Items.Count;
            }
        }
        private void TabSpravochniki_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded || e.Source != tabSpravochniki) return;
            txtPoisk.Clear(); BtnNayti_Click(sender, e);
        }
        private void BtnNayti_Click(object sender, RoutedEventArgs e)
        {
            try { ObnovitSpisok(); }
            catch (Exception) { txtSoobshchenie.Text = "Не удалось обновить справочник. Проверьте права и соединение."; }
        }
        private void BtnSbros_Click(object sender, RoutedEventArgs e)
        {
            txtPoisk.Clear(); BtnNayti_Click(sender, e);
        }
        private void OtkrytKartochku(int? id)
        {
            Window okno;
            switch (tabSpravochniki.SelectedIndex)
            {
                case 0: okno = new KlientWindow(idSotrudnika, id); break;
                case 1: okno = new KurerWindow(idSotrudnika, id); break;
                case 2: okno = new ZonaWindow(idSotrudnika, id); break;
                case 3: okno = new TarifWindow(idSotrudnika, id); break;
                case 4: okno = new PolzovatelWindow(idSotrudnika, id); break;
                default: return;
            }
            okno.Owner = this;
            okno.ShowDialog();
            ObnovitSpisok();
        }
        private void BtnDobavit_Click(object sender, RoutedEventArgs e)
        {
            try { OtkrytKartochku(null); }
            catch (Exception) { txtSoobshchenie.Text = "Не удалось открыть карточку."; }
        }
        private void BtnIzmenit_Click(object sender, RoutedEventArgs e)
        {
            var id = TekushchayaTablica().SelectedValue as int?;
            if (!id.HasValue) { txtSoobshchenie.Text = "Выберите запись."; return; }
            try { OtkrytKartochku(id); }
            catch (Exception) { txtSoobshchenie.Text = "Не удалось открыть карточку."; }
        }
        private void BtnUdalit_Click(object sender, RoutedEventArgs e)
        {
            var kod = TekushchayaTablica().SelectedValue as int?;
            if (!kod.HasValue) { txtSoobshchenie.Text = "Выберите запись."; return; }
            if (MessageBox.Show("Удалить выбранную запись?", "Подтверждение", MessageBoxButton.YesNo,
                MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            try
            {
                int id = kod.Value;
                using (var context = new user61_dbEntities())
                {
                    Dostup.ProveritSotrudnika(context, idSotrudnika);
                    if (tabSpravochniki.SelectedIndex == 0) Dostup.ProveritDispetchera(context, idSotrudnika);
                    else Dostup.ProveritAdministratora(context, idSotrudnika);
                    if (tabSpravochniki.SelectedIndex == 4 && id == idSotrudnika)
                        throw new InvalidOperationException("Нельзя удалить собственную учётную запись.");
                    switch (tabSpravochniki.SelectedIndex)
                    {
                        case 0:
                            var zapis0 = context.Klienty_kp.Single(x => x.id_klienta == id);
                            context.Klienty_kp.Remove(zapis0);
                            break;
                        case 1:
                            var zapis1 = context.Kurery_kp.Single(x => x.id_kurera == id);
                            context.Kurery_kp.Remove(zapis1);
                            break;
                        case 2:
                            var zapis2 = context.Zony_kp.Single(x => x.id_zony == id);
                            context.Zony_kp.Remove(zapis2);
                            break;
                        case 3:
                            var zapis3 = context.Tarify_kp.Single(x => x.id_tarifa == id);
                            context.Tarify_kp.Remove(zapis3);
                            break;
                        case 4:
                            var zapis4 = context.Polzovateli_kp.Single(x => x.id_polzovatelya == id);
                            context.Polzovateli_kp.Remove(zapis4);
                            break;
                    }
                    context.SaveChanges();
                }
                ObnovitSpisok();
            }
            catch (InvalidOperationException ex) { txtSoobshchenie.Text = ex.Message; }
            catch (Exception) { txtSoobshchenie.Text = "Не удалось удалить запись. Связанные с заказами и справочниками данные нужно сохранить."; }
        }
        private void BtnNazad_Click(object sender, RoutedEventArgs e) { Close(); }
    }
}
