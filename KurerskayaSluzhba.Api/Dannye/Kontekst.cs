using Microsoft.EntityFrameworkCore;
using KurerskayaSluzhba_kp_FR.Entity;
namespace KurerskayaSluzhba.Api.Dannye;
public class Kontekst : DbContext
{
    public Kontekst(DbContextOptions<Kontekst> options) : base(options) { }
    public DbSet<Klienty_kp> Klienty => Set<Klienty_kp>();
    public DbSet<Kurery_kp> Kurery => Set<Kurery_kp>();
    public DbSet<Zakazy_kp> Zakazy => Set<Zakazy_kp>();
    public DbSet<Tarify_kp> Tarify => Set<Tarify_kp>();
    public DbSet<Zony_kp> Zony => Set<Zony_kp>();
    public DbSet<Polzovateli_kp> Polzovateli => Set<Polzovateli_kp>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Klienty_kp>().ToTable("Klienty_kp", "dbo").HasKey(x => x.id_klienta);
        model.Entity<Kurery_kp>().ToTable("Kurery_kp", "dbo").HasKey(x => x.id_kurera);
        model.Entity<Zakazy_kp>().ToTable("Zakazy_kp", "dbo").HasKey(x => x.id_zakaza);
        model.Entity<Tarify_kp>().ToTable("Tarify_kp", "dbo").HasKey(x => x.id_tarifa);
        model.Entity<Zony_kp>().ToTable("Zony_kp", "dbo").HasKey(x => x.id_zony);
        model.Entity<Polzovateli_kp>().ToTable("Polzovateli_kp", "dbo").HasKey(x => x.id_polzovatelya);
        model.Entity<Roli_kp>().ToTable("Roli_kp", "dbo").HasKey(x => x.id_roli);
        model.Entity<Statusy_kp>().ToTable("Statusy_kp", "dbo").HasKey(x => x.id_statusa);

        model.Entity<Statusy_kp>().Property(x => x.id_statusa).ValueGeneratedNever();
        model.Entity<Zakazy_kp>().HasOne(x => x.Klienty_kp).WithMany(x => x.Zakazy_kp).HasForeignKey(x => x.id_klienta).OnDelete(DeleteBehavior.NoAction);
        model.Entity<Zakazy_kp>().HasOne(x => x.Kurery_kp).WithMany(x => x.Zakazy_kp).HasForeignKey(x => x.id_kurera).OnDelete(DeleteBehavior.NoAction);
        model.Entity<Zakazy_kp>().HasOne(x => x.Tarify_kp).WithMany(x => x.Zakazy_kp).HasForeignKey(x => x.id_tarifa).OnDelete(DeleteBehavior.NoAction);
        model.Entity<Zakazy_kp>().HasOne(x => x.Statusy_kp).WithMany(x => x.Zakazy_kp).HasForeignKey(x => x.id_statusa).OnDelete(DeleteBehavior.NoAction);
        model.Entity<Zakazy_kp>().HasOne(x => x.Polzovateli_kp).WithMany(x => x.Zakazy_kp).HasForeignKey(x => x.id_polzovatelya).OnDelete(DeleteBehavior.NoAction);
        model.Entity<Kurery_kp>().HasOne(x => x.Zony_kp).WithMany(x => x.Kurery_kp).HasForeignKey(x => x.id_zony).OnDelete(DeleteBehavior.NoAction);
        model.Entity<Tarify_kp>().HasOne(x => x.Zony_kp).WithMany(x => x.Tarify_kp).HasForeignKey(x => x.id_zony).OnDelete(DeleteBehavior.NoAction);
        model.Entity<Polzovateli_kp>().HasOne(x => x.Roli_kp).WithMany(x => x.Polzovateli_kp).HasForeignKey(x => x.id_roli).OnDelete(DeleteBehavior.NoAction);
        model.Entity<Tarify_kp>().Property(x => x.VesOt).HasPrecision(8,3);
        model.Entity<Tarify_kp>().Property(x => x.VesDo).HasPrecision(8,3);
        model.Entity<Tarify_kp>().Property(x => x.Stoimost).HasPrecision(10,2);
        model.Entity<Zakazy_kp>().Property(x => x.Ves).HasPrecision(8,3);
        model.Entity<Zakazy_kp>().Property(x => x.ItogovayaStoimost).HasPrecision(10,2);
        model.Entity<Zakazy_kp>().Property(x => x.DataSozdaniya).HasColumnType("datetime2(0)");
        model.Entity<Zakazy_kp>().Property(x => x.PlanDostavkiDo).HasColumnType("datetime2(0)");
        model.Entity<Zakazy_kp>().Property(x => x.DataVypolneniya).HasColumnType("datetime2(0)");
    }
}
