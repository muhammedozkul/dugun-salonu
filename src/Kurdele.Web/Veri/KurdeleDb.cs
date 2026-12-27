using Kurdele.Web.Modeller;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Kurdele.Web.Veri;

public class KurdeleDb(DbContextOptions<KurdeleDb> secenekler) : DbContext(secenekler)
{
    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<Bildirim> Bildirimler => Set<Bildirim>();
    public DbSet<Salon> Salonlar => Set<Salon>();
    public DbSet<Paket> Paketler => Set<Paket>();
    public DbSet<Ekstra> Ekstralar => Set<Ekstra>();
    public DbSet<SalonFoto> Fotolar => Set<SalonFoto>();
    public DbSet<KapaliGun> KapaliGunler => Set<KapaliGun>();
    public DbSet<Yorum> Yorumlar => Set<Yorum>();
    public DbSet<Talep> Talepler => Set<Talep>();
    public DbSet<Rezervasyon> Rezervasyonlar => Set<Rezervasyon>();
    public DbSet<Taksit> Taksitler => Set<Taksit>();
    public DbSet<KasaHareketi> Hareketler => Set<KasaHareketi>();
    public DbSet<Masa> Masalar => Set<Masa>();
    public DbSet<Davetli> Davetliler => Set<Davetli>();
    public DbSet<AkisAdimi> AkisAdimlari => Set<AkisAdimi>();
    public DbSet<Personel> Personeller => Set<Personel>();
    public DbSet<Gorevlendirme> Gorevlendirmeler => Set<Gorevlendirme>();

    protected override void ConfigureConventions(ModelConfigurationBuilder ayar)
    {
        // SQLite'ta ondalık sayı türü yok. Para kuruş olarak tam sayı saklanır, yuvarlama hatası olmaz.
        ayar.Properties<decimal>().HaveConversion<KurusCevirici>();
    }

    protected override void OnModelCreating(ModelBuilder m)
    {
        m.Entity<Kullanici>().HasIndex(k => k.Eposta).IsUnique();
        m.Entity<Bildirim>().HasIndex(b => new { b.KullaniciId, b.Okundu });

        m.Entity<Salon>(s =>
        {
            s.HasIndex(x => x.Slug).IsUnique();
            s.HasIndex(x => x.SahipId).IsUnique();   // ilk sürümde bir hesap = bir salon
            s.HasOne(x => x.Sahip).WithMany().HasForeignKey(x => x.SahipId).OnDelete(DeleteBehavior.Restrict);
        });
        m.Entity<KapaliGun>().HasIndex(k => new { k.SalonId, k.Tarih, k.Seans }).IsUnique();

        m.Entity<Talep>(t =>
        {
            t.HasOne(x => x.Salon).WithMany().HasForeignKey(x => x.SalonId);
            t.HasOne(x => x.Cift).WithMany().HasForeignKey(x => x.CiftId).OnDelete(DeleteBehavior.Restrict);
        });

        m.Entity<Rezervasyon>(r =>
        {
            // Çifte rezervasyona karşı son kilit: aynı salon + gün + seansta yalnız bir geçerli kayıt olabilir.
            // 0,1,2 = Opsiyon, Kesin, Tamamlandi (iptal ve süresi dolanlar sayılmaz).
            r.HasIndex(x => new { x.SalonId, x.Tarih, x.Seans }).IsUnique()
             .HasFilter("\"Durum\" IN (0, 1, 2)").HasDatabaseName("IX_TekRezervasyon");
            r.HasOne(x => x.Salon).WithMany(s => s.Rezervasyonlar).HasForeignKey(x => x.SalonId);
            r.HasOne(x => x.Cift).WithMany().HasForeignKey(x => x.CiftId).OnDelete(DeleteBehavior.Restrict);
            r.HasOne(x => x.Yorum).WithOne().HasForeignKey<Yorum>(y => y.RezervasyonId);
        });
        m.Entity<Yorum>().HasOne(y => y.Salon).WithMany(s => s.Yorumlar).HasForeignKey(y => y.SalonId);
        m.Entity<KasaHareketi>().HasIndex(h => new { h.SalonId, h.Tarih });

        // Masa silinince davetliler silinmez, yalnız yersiz kalır.
        m.Entity<Davetli>().HasOne(d => d.Masa).WithMany(x => x.Davetliler)
            .HasForeignKey(d => d.MasaId).OnDelete(DeleteBehavior.SetNull);
        m.Entity<Gorevlendirme>().HasIndex(g => new { g.RezervasyonId, g.PersonelId }).IsUnique();
    }
}

public class KurusCevirici() : ValueConverter<decimal, long>(
    lira => (long)Math.Round(lira * 100, MidpointRounding.AwayFromZero),
    kurus => kurus / 100m);
