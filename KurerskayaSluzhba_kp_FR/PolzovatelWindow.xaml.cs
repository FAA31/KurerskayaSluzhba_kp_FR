using System;
using System.Linq;
using System.Data.Entity;
using System.Globalization;
using System.Windows;
using KurerskayaSluzhba_kp_FR.Entity;
namespace KurerskayaSluzhba_kp_FR
{
    public partial class PolzovatelWindow : Window
    {
        private int idSotrudnika;
        private int? idZapisi;
        private user61_dbEntities context = new user61_dbEntities();
        private Polzovateli_kp zapis;
        public int IdSohranennoyZapisi { get; private set; }
        public PolzovatelWindow(int id, int? kod)
        {
            InitializeComponent(); idSotrudnika = id; idZapisi = kod;
            Closed += (s, e) => context.Dispose();
        }
        private void Okno_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                Dostup.ProveritAdministratora(context, idSotrudnika);
                zapis = idZapisi.HasValue ? context.Polzovateli_kp.Single(x => x.id_polzovatelya == idZapisi.Value) : new Polzovateli_kp();
                txtZagolovok.Text = idZapisi.HasValue ? "Пользователь — изменение" : "Пользователь — добавление";
                cmbRol.SelectedValuePath = "id_roli";
                cmbRol.ItemsSource = context.Roli_kp.OrderBy(r => r.id_roli).ToList();
                txtLogin.Text = zapis.Login;
                if (idZapisi.HasValue) cmbRol.SelectedValue = zapis.id_roli;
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
                    if (string.IsNullOrWhiteSpace(txtLogin.Text) || cmbRol.SelectedItem == null)
                    throw new InvalidOperationException("Введите логин и выберите роль.");
                if ((!idZapisi.HasValue || pwdParol.Password.Length > 0) && pwdParol.Password.Length < 8)
                    throw new InvalidOperationException("Новый пароль должен содержать не менее 8 символов.");
                string login = txtLogin.Text.Trim();
                if (context.Polzovateli_kp.Any(p => p.Login == login && p.id_polzovatelya != zapis.id_polzovatelya))
                    throw new InvalidOperationException("Этот логин уже занят.");
                int rol = ((Roli_kp)cmbRol.SelectedItem).id_roli;
                if (zapis.id_polzovatelya == idSotrudnika && rol != 1)
                    throw new InvalidOperationException("Для собственной учётной записи нужно сохранить роль администратора.");
                    zapis.Login = login; zapis.id_roli = rol;
                if (pwdParol.Password.Length > 0) zapis.KheshParolya = Paroli.SozdatKhesh(pwdParol.Password);
                    if (!idZapisi.HasValue) context.Polzovateli_kp.Add(zapis);
                    context.SaveChanges();
                    tranzakciya.Commit();
                }
                IdSohranennoyZapisi = zapis.id_polzovatelya;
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
