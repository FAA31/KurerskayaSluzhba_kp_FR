using System;
using System.Linq;
using System.Data.Entity;
using System.Globalization;
using System.Windows;
using KurerskayaSluzhba_kp_FR.Entity;
namespace KurerskayaSluzhba_kp_FR
{
    public partial class ZonaWindow : Window
    {
        private int idSotrudnika;
        private int? idZapisi;
        private user61_dbEntities context = new user61_dbEntities();
        private Zony_kp zapis;
        public int IdSohranennoyZapisi { get; private set; }
        public ZonaWindow(int id, int? kod)
        {
            InitializeComponent(); idSotrudnika = id; idZapisi = kod;
            Closed += (s, e) => context.Dispose();
        }
        private void Okno_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                Dostup.ProveritAdministratora(context, idSotrudnika);
                zapis = idZapisi.HasValue ? context.Zony_kp.Single(x => x.id_zony == idZapisi.Value) : new Zony_kp();
                txtZagolovok.Text = idZapisi.HasValue ? "Зона обслуживания — изменение" : "Зона обслуживания — добавление";
                txtNazvanie.Text = zapis.NazvanieZony;
                txtSrok.Text = idZapisi.HasValue ? zapis.SrokDostavkiMinut.ToString() : "60";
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
                    int srok;
                if (!int.TryParse(txtSrok.Text, out srok) || srok < 1 || srok > 1440)
                    throw new InvalidOperationException("Срок доставки должен быть от 1 до 1440 минут.");
                string nazvanie = txtNazvanie.Text.Trim();
                if (nazvanie.Length == 0) throw new InvalidOperationException("Введите название зоны.");
                if (context.Zony_kp.Any(z => z.NazvanieZony == nazvanie && z.id_zony != zapis.id_zony))
                    throw new InvalidOperationException("Зона с таким названием уже существует.");
                    zapis.NazvanieZony = nazvanie; zapis.SrokDostavkiMinut = srok;
                    if (!idZapisi.HasValue) context.Zony_kp.Add(zapis);
                    context.SaveChanges();
                    tranzakciya.Commit();
                }
                IdSohranennoyZapisi = zapis.id_zony;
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
