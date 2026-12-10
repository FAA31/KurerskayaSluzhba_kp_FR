using System;
using System.Linq;
using System.Data.Entity;
using System.Globalization;
using System.Windows;
using KurerskayaSluzhba_kp_FR.Entity;
namespace KurerskayaSluzhba_kp_FR
{
    public partial class KurerWindow : Window
    {
        private int idSotrudnika;
        private int? idZapisi;
        private user61_dbEntities context = new user61_dbEntities();
        private Kurery_kp zapis;
        public int IdSohranennoyZapisi { get; private set; }
        public KurerWindow(int id, int? kod)
        {
            InitializeComponent(); idSotrudnika = id; idZapisi = kod;
            Closed += (s, e) => context.Dispose();
        }
        private void Okno_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                Dostup.ProveritAdministratora(context, idSotrudnika);
                zapis = idZapisi.HasValue ? context.Kurery_kp.Single(x => x.id_kurera == idZapisi.Value) : new Kurery_kp();
                txtZagolovok.Text = idZapisi.HasValue ? "Курьер — изменение" : "Курьер — добавление";
                cmbZona.ItemsSource = context.Zony_kp.OrderBy(z => z.NazvanieZony).ToList();
                txtFio.Text = zapis.FIO; txtTelefon.Text = zapis.Telefon; txtTransport.Text = zapis.Transport;
                if (idZapisi.HasValue) cmbZona.SelectedValue = zapis.id_zony;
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
                    if (string.IsNullOrWhiteSpace(txtFio.Text) || string.IsNullOrWhiteSpace(txtTelefon.Text) ||
                    string.IsNullOrWhiteSpace(txtTransport.Text) || cmbZona.SelectedItem == null)
                    throw new InvalidOperationException("Заполните все поля и выберите зону.");
                int zona = ((Zony_kp)cmbZona.SelectedItem).id_zony;
                if (idZapisi.HasValue && context.Zakazy_kp.Any(z => z.id_kurera == zapis.id_kurera &&
                    z.id_statusa != 4 && z.id_statusa != 5 && z.Tarify_kp.id_zony != zona))
                    throw new InvalidOperationException("У курьера есть действующие заказы в другой зоне. Сначала переназначьте их.");
                    zapis.FIO = txtFio.Text.Trim(); zapis.Telefon = txtTelefon.Text.Trim(); zapis.Transport = txtTransport.Text.Trim(); zapis.id_zony = zona;
                    if (!idZapisi.HasValue) context.Kurery_kp.Add(zapis);
                    context.SaveChanges();
                    tranzakciya.Commit();
                }
                IdSohranennoyZapisi = zapis.id_kurera;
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
