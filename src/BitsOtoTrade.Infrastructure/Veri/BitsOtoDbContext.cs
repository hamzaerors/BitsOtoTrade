using BitsOtoTrade.Infrastructure.Veri.Kayitlar;
using Microsoft.EntityFrameworkCore;

namespace BitsOtoTrade.Infrastructure.Veri;

/// <summary>
/// Veritabanı bağlamı. Kısa ömürlüdür; <see cref="VeriTabaniFabrikasi"/> ile hesap kapsamı verilerek açılır.
/// Tablo ve sütun adları snake_case (database-rules).
/// </summary>
public sealed class BitsOtoDbContext(DbContextOptions<BitsOtoDbContext> options) : DbContext(options)
{
    public DbSet<KullaniciKaydi> Kullanicilar => Set<KullaniciKaydi>();
    public DbSet<HesapKaydi> Hesaplar => Set<HesapKaydi>();
    public DbSet<IzlemeKaydi> IzlemeListesi => Set<IzlemeKaydi>();
    public DbSet<PayKaydi> Paylar => Set<PayKaydi>();
    public DbSet<MumKaydi> Mumlar => Set<MumKaydi>();
    public DbSet<FormasyonKaydi> Formasyonlar => Set<FormasyonKaydi>();
    public DbSet<UyariKaydi> Uyarilar => Set<UyariKaydi>();
    public DbSet<AyarKaydi> Ayarlar => Set<AyarKaydi>();
    public DbSet<AyarGecmisiKaydi> AyarGecmisi => Set<AyarGecmisiKaydi>();
    public DbSet<KullaniciAyarKaydi> KullaniciAyarlari => Set<KullaniciAyarKaydi>();
    public DbSet<OturumKaydi> Oturumlar => Set<OturumKaydi>();
    public DbSet<KullaniciAyarGecmisiKaydi> KullaniciAyarGecmisi => Set<KullaniciAyarGecmisiKaydi>();
    public DbSet<ServisDurumuKaydi> ServisDurumu => Set<ServisDurumuKaydi>();
    public DbSet<BildirimTercihiKaydi> BildirimTercihleri => Set<BildirimTercihiKaydi>();
    public DbSet<TarayiciAboneligiKaydi> TarayiciAbonelikleri => Set<TarayiciAboneligiKaydi>();
    public DbSet<BildirimKaydi> BildirimKuyrugu => Set<BildirimKaydi>();
    public DbSet<DemoOturumuKaydi> DemoOturumlari => Set<DemoOturumuKaydi>();
    public DbSet<IslemDurumuKaydi> IslemDurumlari => Set<IslemDurumuKaydi>();
    public DbSet<IslemGecmisiKaydi> Islemler => Set<IslemGecmisiKaydi>();
    public DbSet<RiskOlayiKaydi> RiskOlaylari => Set<RiskOlayiKaydi>();
    public DbSet<ParaHareketiKaydi> ParaHareketleri => Set<ParaHareketiKaydi>();
    public DbSet<GunlukSonucKaydi> GunlukSonuclar => Set<GunlukSonucKaydi>();
    public DbSet<GeriTestKaydi> GeriTestler => Set<GeriTestKaydi>();

    protected override void OnModelCreating(ModelBuilder m)
    {
        m.Entity<KullaniciKaydi>(e =>
        {
            e.ToTable("kullanicilar");
            e.HasKey(x => x.Id);
            e.Property(x => x.Ad).HasMaxLength(100);
            e.Property(x => x.EPosta).HasMaxLength(254);
            e.HasIndex(x => x.EPosta).IsUnique();
        });
        m.Entity<HesapKaydi>(e =>
        {
            e.ToTable("hesaplar");
            e.HasKey(x => x.Id);
            e.Property(x => x.Ad).HasMaxLength(100);
            e.Property(x => x.YatirimTutari).HasPrecision(20, 6);
            e.HasOne<KullaniciKaydi>().WithMany().HasForeignKey(x => x.KullaniciId).OnDelete(DeleteBehavior.Restrict);
        });
        m.Entity<IzlemeKaydi>(e =>
        {
            e.ToTable("izleme_listesi");
            e.HasKey(x => new { x.HesapId, x.Sembol });
            e.Property(x => x.Sembol).HasMaxLength(6);
            e.Property(x => x.AlimOrani).HasPrecision(9, 6);
            e.HasOne<HesapKaydi>().WithMany().HasForeignKey(x => x.HesapId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<PayKaydi>(e =>
        {
            e.ToTable("paylar");
            e.HasKey(x => x.Sembol);
            e.Property(x => x.Sembol).HasMaxLength(6);
        });
        m.Entity<MumKaydi>(e =>
        {
            // Bölümlenmiş tablo migration'da elle kurulur; EF yalnız eşler.
            e.ToTable("mumlar", t => t.ExcludeFromMigrations());
            e.HasKey(x => new { x.Sembol, x.Dilim, x.Baslangic });
            e.Property(x => x.Sembol).HasMaxLength(6);
            foreach (var p in new[] { nameof(MumKaydi.Acilis), nameof(MumKaydi.EnYuksek), nameof(MumKaydi.EnDusuk), nameof(MumKaydi.Kapanis) })
                e.Property(p).HasPrecision(20, 6);
        });
        m.Entity<FormasyonKaydi>(e =>
        {
            e.ToTable("formasyon_tespitleri");
            e.HasKey(x => x.Id);
            e.Property(x => x.Sembol).HasMaxLength(6);
            e.Property(x => x.Noktalar).HasColumnType("jsonb");
            e.Property(x => x.Guven).HasPrecision(6, 4);
            foreach (var p in new[] { nameof(FormasyonKaydi.Hedef), nameof(FormasyonKaydi.Gecersizlik), nameof(FormasyonKaydi.KirilanSeviye) })
                e.Property(p).HasPrecision(20, 6);
            e.HasIndex(x => new { x.Sembol, x.Dilim, x.Tur, x.Tamamlanma }).IsUnique();
        });
        m.Entity<UyariKaydi>(e =>
        {
            e.ToTable("uyarilar");
            e.HasKey(x => x.Id);
            e.Property(x => x.Sembol).HasMaxLength(6);
            e.Property(x => x.Bilesenler).HasColumnType("jsonb");
            e.Property(x => x.Tetikler).HasColumnType("jsonb");
            e.Property(x => x.Puan).HasPrecision(6, 2);
            foreach (var p in new[] { nameof(UyariKaydi.Giris), nameof(UyariKaydi.Stop), nameof(UyariKaydi.IlkHedef) })
                e.Property(p).HasPrecision(20, 6);
            e.HasIndex(x => new { x.Sembol, x.Dilim, x.Yon, x.MumBaslangici }).IsUnique();
            e.HasIndex(x => x.Olusturma);
            e.Property(x => x.SonucGetiri).HasPrecision(12, 6);
            e.Property(x => x.SonucR).HasPrecision(12, 4);
            e.HasIndex(x => x.SonucTur).HasFilter("sonuc_tur IS NULL").HasDatabaseName("ix_uyarilar_acik");
        });
        m.Entity<AyarKaydi>(e =>
        {
            e.ToTable("ayarlar");
            e.HasKey(x => new { x.HesapId, x.Anahtar });
            e.Property(x => x.Anahtar).HasMaxLength(100);
            e.Property(x => x.Deger).HasColumnType("jsonb");
            e.HasOne<HesapKaydi>().WithMany().HasForeignKey(x => x.HesapId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<AyarGecmisiKaydi>(e =>
        {
            e.ToTable("ayar_gecmisi");
            e.HasKey(x => x.Id);
            e.Property(x => x.Anahtar).HasMaxLength(100);
            e.Property(x => x.EskiDeger).HasColumnType("jsonb");
            e.Property(x => x.YeniDeger).HasColumnType("jsonb");
            e.HasOne<HesapKaydi>().WithMany().HasForeignKey(x => x.HesapId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<OturumKaydi>(e =>
        {
            e.ToTable("oturumlar");
            e.HasKey(x => x.Id);
            e.Property(x => x.Istemci).HasMaxLength(10);
            e.HasIndex(x => new { x.KullaniciId, x.Olusturma });
            e.HasOne<KullaniciKaydi>().WithMany().HasForeignKey(x => x.KullaniciId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<GeriTestKaydi>(e =>
        {
            e.ToTable("geri_testler");
            e.HasKey(x => x.Id);
            e.Property(x => x.Paylar).HasMaxLength(100);
            e.Property(x => x.Tutar).HasPrecision(20, 6);
            e.Property(x => x.AlimOrani).HasPrecision(9, 6);
            e.Property(x => x.Hata).HasMaxLength(500);
            e.Property(x => x.Moduller).HasMaxLength(120);
            e.Property(x => x.Sonuc).HasColumnType("jsonb");
            e.HasIndex(x => new { x.KullaniciId, x.Id });
            // Kullanıcı başına tek bekleyen/çalışan test (GeriTestKurallari.EnCokBekleyen).
            e.HasIndex(x => x.KullaniciId).IsUnique().HasFilter("durum IN (0, 1)").HasDatabaseName("ux_geri_testler_bekleyen");
            e.HasOne<KullaniciKaydi>().WithMany().HasForeignKey(x => x.KullaniciId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<KullaniciAyarKaydi>(e =>
        {
            e.ToTable("kullanici_ayarlari");
            e.HasKey(x => new { x.KullaniciId, x.Anahtar });
            e.Property(x => x.Anahtar).HasMaxLength(100);
            e.Property(x => x.Deger).HasColumnType("jsonb");
            e.HasOne<KullaniciKaydi>().WithMany().HasForeignKey(x => x.KullaniciId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<KullaniciAyarGecmisiKaydi>(e =>
        {
            e.ToTable("kullanici_ayar_gecmisi");
            e.HasKey(x => x.Id);
            e.Property(x => x.Anahtar).HasMaxLength(100);
            e.Property(x => x.EskiDeger).HasColumnType("jsonb");
            e.Property(x => x.YeniDeger).HasColumnType("jsonb");
            e.HasIndex(x => new { x.KullaniciId, x.Anahtar, x.Id });
            e.HasOne<KullaniciKaydi>().WithMany().HasForeignKey(x => x.KullaniciId).OnDelete(DeleteBehavior.Cascade);
        });

        m.Entity<ServisDurumuKaydi>(e =>
        {
            e.ToTable("servis_durumu");
            e.HasKey(x => x.Ad);
            e.Property(x => x.Ad).HasMaxLength(50);
            e.Property(x => x.Durum).HasMaxLength(200);
        });

        m.Entity<BildirimTercihiKaydi>(e =>
        {
            e.ToTable("bildirim_tercihleri");
            e.HasKey(x => new { x.KullaniciId, x.Kanal });
            e.Property(x => x.Kanal).HasMaxLength(20);
            e.HasOne<KullaniciKaydi>().WithMany().HasForeignKey(x => x.KullaniciId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<TarayiciAboneligiKaydi>(e =>
        {
            e.ToTable("tarayici_abonelikleri");
            e.HasKey(x => x.Id);
            e.Property(x => x.Adres).HasMaxLength(1000);
            e.Property(x => x.P256dh).HasMaxLength(200);
            e.Property(x => x.Auth).HasMaxLength(100);
            // Aynı tarayıcıyı farklı kullanıcılar kaydedebilir (paylaşılan cihaz); çıkışta istemci kendi aboneliğini siler.
            e.HasIndex(x => new { x.KullaniciId, x.Adres }).IsUnique();
            e.HasOne<KullaniciKaydi>().WithMany().HasForeignKey(x => x.KullaniciId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<BildirimKaydi>(e =>
        {
            e.ToTable("bildirim_kuyrugu");
            e.HasKey(x => x.Id);
            e.Property(x => x.Kanal).HasMaxLength(20);
            e.Property(x => x.SonHata).HasMaxLength(500);
            e.HasIndex(x => new { x.UyariId, x.KullaniciId, x.Kanal }).IsUnique();
            e.HasIndex(x => new { x.KullaniciId, x.Durum });
            e.HasOne<KullaniciKaydi>().WithMany().HasForeignKey(x => x.KullaniciId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<UyariKaydi>().WithMany().HasForeignKey(x => x.UyariId).OnDelete(DeleteBehavior.Cascade);
        });

        m.Entity<DemoOturumuKaydi>(e =>
        {
            e.ToTable("demo_oturumlari");
            e.HasKey(x => x.Id);
            e.Property(x => x.BaslangicTutari).HasPrecision(20, 6);
            e.Property(x => x.SonucTutari).HasPrecision(20, 6);
            e.Property(x => x.BitisNedeni).HasMaxLength(200);
            e.Property(x => x.Moduller).HasMaxLength(120);
            // Hesapta aynı anda tek çalışan oturum.
            e.HasIndex(x => x.HesapId).IsUnique().HasFilter("bitis IS NULL").HasDatabaseName("ix_demo_oturumlari_calisan");
            e.HasIndex(x => new { x.HesapId, x.Baslangic });
            e.HasOne<HesapKaydi>().WithMany().HasForeignKey(x => x.HesapId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<IslemDurumuKaydi>(e =>
        {
            e.ToTable("islem_durumlari");
            e.HasKey(x => x.HesapId);
            e.Property(x => x.Durum).HasColumnType("jsonb");
            e.HasOne<HesapKaydi>().WithMany().HasForeignKey(x => x.HesapId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<DemoOturumuKaydi>().WithMany().HasForeignKey(x => x.OturumId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<IslemGecmisiKaydi>(e =>
        {
            e.ToTable("islemler");
            e.HasKey(x => x.Id);
            e.Property(x => x.Sembol).HasMaxLength(6);
            e.Property(x => x.Neden).HasMaxLength(200);
            e.Property(x => x.Fiyat).HasPrecision(20, 6);
            e.Property(x => x.Komisyon).HasPrecision(20, 6);
            e.HasIndex(x => new { x.HesapId, x.OturumId, x.Zaman });
            e.HasOne<HesapKaydi>().WithMany().HasForeignKey(x => x.HesapId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<DemoOturumuKaydi>().WithMany().HasForeignKey(x => x.OturumId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<RiskOlayiKaydi>(e =>
        {
            e.ToTable("risk_olaylari");
            e.HasKey(x => x.Id);
            e.Property(x => x.Sembol).HasMaxLength(6);
            e.Property(x => x.Aciklama).HasMaxLength(500);
            e.Property(x => x.Tutar).HasPrecision(20, 6);
            e.Property(x => x.Sinir).HasPrecision(20, 6);
            e.HasIndex(x => new { x.HesapId, x.OturumId, x.Zaman });
            e.HasOne<HesapKaydi>().WithMany().HasForeignKey(x => x.HesapId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<DemoOturumuKaydi>().WithMany().HasForeignKey(x => x.OturumId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<ParaHareketiKaydi>(e =>
        {
            e.ToTable("para_hareketleri");
            e.HasKey(x => x.Id);
            e.Property(x => x.Tutar).HasPrecision(20, 6);
            e.HasIndex(x => new { x.HesapId, x.Zaman });
            e.HasOne<HesapKaydi>().WithMany().HasForeignKey(x => x.HesapId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<DemoOturumuKaydi>().WithMany().HasForeignKey(x => x.OturumId).OnDelete(DeleteBehavior.Cascade);
        });

        m.Entity<GunlukSonucKaydi>(e =>
        {
            e.ToTable("gunluk_sonuclar");
            e.HasKey(x => new { x.HesapId, x.Gun });
            foreach (var p in new[] { nameof(GunlukSonucKaydi.GunBasi), nameof(GunlukSonucKaydi.Son), nameof(GunlukSonucKaydi.EnYuksek), nameof(GunlukSonucKaydi.EnDusuk), nameof(GunlukSonucKaydi.Zirve) })
                e.Property(p).HasPrecision(20, 6);
            e.HasIndex(x => new { x.HesapId, x.OturumId, x.Gun });
            e.HasOne<HesapKaydi>().WithMany().HasForeignKey(x => x.HesapId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<DemoOturumuKaydi>().WithMany().HasForeignKey(x => x.OturumId).OnDelete(DeleteBehavior.Cascade);
        });

        // Sütun, anahtar ve indeks adları snake_case: EPosta → e_posta, YatirimTutari → yatirim_tutari.
        foreach (var varlik in m.Model.GetEntityTypes())
        {
            foreach (var ozellik in varlik.GetProperties())
                ozellik.SetColumnName(YilanBicimi(ozellik.Name));
            foreach (var anahtar in varlik.GetKeys())
                anahtar.SetName(YilanBicimi(anahtar.GetName() ?? ""));
            foreach (var yabanci in varlik.GetForeignKeys())
                yabanci.SetConstraintName(YilanBicimi(yabanci.GetConstraintName() ?? ""));
            foreach (var indeks in varlik.GetIndexes())
                indeks.SetDatabaseName(YilanBicimi(indeks.GetDatabaseName() ?? ""));
        }
    }

    internal static string YilanBicimi(string ad)
    {
        var sb = new System.Text.StringBuilder(ad.Length + 8);
        for (var i = 0; i < ad.Length; i++)
        {
            var c = ad[i];
            if (char.IsUpper(c))
            {
                if (i > 0 && ad[i - 1] != '_' && (char.IsLower(ad[i - 1]) || (i + 1 < ad.Length && char.IsLower(ad[i + 1]))))
                    sb.Append('_');
                sb.Append(char.ToLowerInvariant(c));
            }
            else sb.Append(c);
        }
        return sb.ToString();
    }
}
