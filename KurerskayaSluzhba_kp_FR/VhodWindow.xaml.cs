using System;
using System.Linq;
using System.Security.Cryptography;
using System.Windows;
using KurerskayaSluzhba_kp_FR.Entity;

namespace KurerskayaSluzhba_kp_FR
{
    public partial class VhodWindow : Window
    {
        public VhodWindow() { InitializeComponent(); }
        private void BtnVhod_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtLogin.Text) || txtParol.Password.Length == 0)
            {
                txtSoobshchenie.Text = "Введите логин и пароль.";
                return;
            }
            try
            {
                using (var context = new user61_dbEntities())
                {
                    var polzovatel = context.Polzovateli_kp.FirstOrDefault(p => p.Login == txtLogin.Text.Trim());
                    if (polzovatel == null || !ProveritParol(txtParol.Password, polzovatel.KheshParolya))
                    {
                        txtSoobshchenie.Text = "Неверный логин или пароль.";
                        return;
                    }
                    var okno = new ZakazyWindow(polzovatel.id_polzovatelya, polzovatel.Login);
                    okno.Show();
                    Close();
                }
            }
            catch (Exception)
            {
                txtSoobshchenie.Text = "Не удалось подключиться к базе. Проверьте соединение и App.config.";
            }
        }
        private bool ProveritParol(string parol, string khesh)
        {
            return Paroli.Proverit(parol, khesh);
        }
    }
}
