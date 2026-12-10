using System;
using System.Linq;
using System.Data.Entity;
using System.Globalization;
using System.Windows;
using KurerskayaSluzhba_kp_FR.Entity;
namespace KurerskayaSluzhba_kp_FR
{
    public partial class KlientWindow : Window
    {
        private int idSotrudnika;
        private int? idZapisi;
        private user61_dbEntities context = new user61_dbEntities();
        private Klienty_kp zapis;
        public int IdSohranennoyZapisi { get; private set; }
        public KlientWindow(int id, int? kod)
        {
            InitializeComponent(); idSotrudnika = id; idZapisi = kod;
            Closed += (s, e) => context.Dispose();
        }
        private void Okno_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                Dostup.ProveritDispetchera(context, idSotrudnika);
                zapis = idZapisi.HasValue ? context.Klienty_kp.Single(x => x.id_klienta == idZapisi.Value) : new Klienty_kp();
                txtZagolovok.Text = idZapisi.HasValue ? "Клиент — изменение" : "Клиент — добавление";
                txtFio.Text = zapis.FIO; txtTelefon.Text = zapis.Telefon; txtAdres.Text = zapis.Adres;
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
                    Dostup.ProveritDispetchera(context, idSotrudnika);
                    if (string.IsNullOrWhiteSpace(txtFio.Text) || string.IsNullOrWhiteSpace(txtTelefon.Text) || string.IsNullOrWhiteSpace(txtAdres.Text))
                throw new InvalidOperationException("Заполните ФИО, телефон и адрес.");
                    zapis.FIO = txtFio.Text.Trim(); zapis.Telefon = txtTelefon.Text.Trim(); zapis.Adres = txtAdres.Text.Trim();
                    if (!idZapisi.HasValue) context.Klienty_kp.Add(zapis);
                    context.SaveChanges();
                    tranzakciya.Commit();
                }
                IdSohranennoyZapisi = zapis.id_klienta;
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
