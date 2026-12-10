using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using KurerskayaSluzhba_kp_FR.Entity;

namespace KurerskayaSluzhba_kp_FR
{
    public partial class ZakazyWindow : Window
    {
        private int idSotrudnika;
        public ZakazyWindow(int id, string login)
        {
            InitializeComponent();
            idSotrudnika = id;
            txtSotrudnik.Text = "Заказы — " + login;
        }
        private void Okno_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                using (var context = new user61_dbEntities())
                {
                    var sotrudnik = context.Polzovateli_kp.Include(p => p.Roli_kp).Single(p => p.id_polzovatelya == idSotrudnika);
                    btnNovyy.IsEnabled = panelIzmeneniya.IsEnabled = sotrudnik.id_roli == 2;
                    txtPrava.Text = sotrudnik.id_roli == 2
                        ? "Диспетчер — заявки, клиенты и выполнение доставок."
                        : "Администратор — настройки и сотрудники. Заявки доступны для просмотра.";
                    txtSotrudnik.Text = sotrudnik.Login + " — " + sotrudnik.Roli_kp.NazvanieRoli;
                    cmbFiltrStatus.ItemsSource = context.Statusy_kp.OrderBy(s => s.id_statusa).ToList();
                    cmbStatus.ItemsSource = context.Statusy_kp.OrderBy(s => s.id_statusa).ToList();
                }
                ObnovitZakazy();
            }
            catch (Exception) { txtSoobshchenie.Text = "Не удалось загрузить данные из базы."; }
        }
        private void ObnovitZakazy()
        {
            int nomer = 0;
            if (txtNomer.Text.Trim() != "" && (!int.TryParse(txtNomer.Text, out nomer) || nomer <= 0))
            {
                txtSoobshchenie.Text = "Номер заказа должен быть положительным целым числом.";
                return;
            }
            using (var context = new user61_dbEntities())
            {
                Dostup.ProveritSotrudnika(context, idSotrudnika);
                var zapros = context.Zakazy_kp.Include(z => z.Klienty_kp)
                    .Include(z => z.Kurery_kp).Include(z => z.Statusy_kp).Include(z => z.Tarify_kp);
                if (nomer > 0) zapros = zapros.Where(z => z.id_zakaza == nomer);
                string klient = txtKlient.Text.Trim();
                if (klient != "") zapros = zapros.Where(z => z.Klienty_kp.FIO.Contains(klient));
                var status = cmbFiltrStatus.SelectedItem as Statusy_kp;
                if (status != null) zapros = zapros.Where(z => z.id_statusa == status.id_statusa);
                dgZakazy.ItemsSource = zapros.AsNoTracking().OrderByDescending(z => z.id_zakaza).ToList();
                txtSoobshchenie.Text = "Найдено заказов: " + dgZakazy.Items.Count;
            }
        }
        private void BtnNayti_Click(object sender, RoutedEventArgs e)
        {
            try { ObnovitZakazy(); }
            catch (Exception) { txtSoobshchenie.Text = "Не удалось загрузить заказы."; }
        }
        private void BtnSbros_Click(object sender, RoutedEventArgs e)
        {
            txtNomer.Clear(); txtKlient.Clear(); cmbFiltrStatus.SelectedIndex = -1;
            BtnNayti_Click(sender, e);
        }
        private void BtnNovyy_Click(object sender, RoutedEventArgs e)
        {
            new ZakazWindow(idSotrudnika) { Owner = this }.ShowDialog();
            BtnNayti_Click(sender, e);
        }
        private void DgZakazy_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            cmbKurer.ItemsSource = null; cmbStatus.SelectedIndex = -1;
            var zakaz = dgZakazy.SelectedItem as Zakazy_kp;
            if (zakaz == null) return;
            try
            {
                using (var context = new user61_dbEntities())
                {
                    int zona = zakaz.Tarify_kp.id_zony;
                    cmbKurer.ItemsSource = context.Kurery_kp.Where(k => k.id_zony == zona).OrderBy(k => k.FIO).ToList();
                    cmbKurer.SelectedValuePath = "id_kurera"; cmbKurer.SelectedValue = zakaz.id_kurera;
                    cmbStatus.SelectedValuePath = "id_statusa"; cmbStatus.SelectedValue = zakaz.id_statusa;
                }
            }
            catch (Exception) { txtSoobshchenie.Text = "Не удалось подобрать курьеров."; }
        }
        private void BtnSohranit_Click(object sender, RoutedEventArgs e)
        {
            var vybrannyy = dgZakazy.SelectedItem as Zakazy_kp;
            var kurer = cmbKurer.SelectedItem as Kurery_kp;
            var status = cmbStatus.SelectedItem as Statusy_kp;
            if (vybrannyy == null || status == null)
            { txtSoobshchenie.Text = "Выберите заказ и статус."; return; }
            if (new[] { 2, 3, 4, 7, 8, 9, 10 }.Contains(status.id_statusa) && kurer == null)
            { txtSoobshchenie.Text = "Для этого статуса сначала выберите курьера."; return; }
            if (vybrannyy.id_statusa == 4 || vybrannyy.id_statusa == 5)
            { txtSoobshchenie.Text = "Завершённый или отменённый заказ закрыт для изменений."; return; }
            if (status.id_statusa == 5 && MessageBox.Show("Отменить заказ № " + vybrannyy.id_zakaza + "?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            try
            {
                using (var context = new user61_dbEntities())
                {
                    using (var tranzakciya = context.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
                    {
                        Dostup.ProveritDispetchera(context, idSotrudnika);
                        var zakaz = context.Zakazy_kp.Include(z => z.Tarify_kp).Single(z => z.id_zakaza == vybrannyy.id_zakaza);
                        if (zakaz.id_statusa == 4 || zakaz.id_statusa == 5)
                        { txtSoobshchenie.Text = "Завершённый или отменённый заказ закрыт для изменений."; return; }
                        if (zakaz.id_statusa != vybrannyy.id_statusa || zakaz.id_kurera != vybrannyy.id_kurera)
                        { txtSoobshchenie.Text = "Заказ изменён другим сотрудником. Обновите список."; return; }
                        if (kurer != null && !context.Kurery_kp.Any(k => k.id_kurera == kurer.id_kurera && k.id_zony == zakaz.Tarify_kp.id_zony))
                        { txtSoobshchenie.Text = "Зона курьера не совпадает с зоной заказа."; return; }
                        if (zakaz.id_statusa != 1 && zakaz.id_statusa != 2 && zakaz.id_statusa != 6 &&
                            (status.id_statusa == 1 || status.id_statusa == 2 || status.id_statusa == 6))
                        { txtSoobshchenie.Text = "После начала доставки нельзя вернуть заказ на этап регистрации."; return; }
                        if (status.id_statusa == 1 && kurer != null)
                        { txtSoobshchenie.Text = "Для заказа с исполнителем выберите статус «Назначен»."; return; }
                        if (status.id_statusa == 4 && zakaz.DataSozdaniya > DateTime.Now)
                        { txtSoobshchenie.Text = "Дата выполнения не может быть раньше даты создания."; return; }
                        zakaz.id_kurera = kurer == null ? (int?)null : kurer.id_kurera;
                        zakaz.id_statusa = status.id_statusa;
                        zakaz.DataVypolneniya = status.id_statusa == 4 ? (DateTime?)DateTime.Now : null;
                        context.SaveChanges();
                        tranzakciya.Commit();
                    }
                }
                ObnovitZakazy();
                txtSoobshchenie.Text = "Изменения сохранены.";
            }
            catch (Exception) { txtSoobshchenie.Text = "Не удалось сохранить изменения. Обновите список и повторите."; }
        }
        private void BtnKartochka_Click(object sender, RoutedEventArgs e)
        {
            var zakaz = dgZakazy.SelectedItem as Zakazy_kp;
            if (zakaz == null) { txtSoobshchenie.Text = "Выберите заказ."; return; }
            new ZakazWindow(idSotrudnika, zakaz.id_zakaza) { Owner = this }.ShowDialog();
            BtnNayti_Click(sender, e);
        }
        private void BtnSnyat_Click(object sender, RoutedEventArgs e)
        {
            cmbKurer.SelectedIndex = -1;
            cmbStatus.SelectedValue = 1;
            txtSoobshchenie.Text = "Нажмите «Сохранить изменения», чтобы снять назначение.";
        }
        private void BtnSpravochniki_Click(object sender, RoutedEventArgs e)
        {
            new SpravochnikiWindow(idSotrudnika) { Owner = this }.ShowDialog();
            BtnNayti_Click(sender, e);
        }
        private void BtnOtchet_Click(object sender, RoutedEventArgs e)
        {
            new OtchetWindow(idSotrudnika) { Owner = this }.ShowDialog();
        }
        private void BtnVyhod_Click(object sender, RoutedEventArgs e)
        {
            new VhodWindow().Show();
            Close();
        }
    }
}
