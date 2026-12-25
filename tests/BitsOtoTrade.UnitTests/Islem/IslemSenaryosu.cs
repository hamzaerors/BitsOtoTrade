using BitsOtoTrade.Adapters.Simulation.Islem;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.UnitTests.Islem;

/// <summary>İşlem motoru testleri için kurgulanmış gün: mumlar İstanbul saatiyle verilir, emirler sanal aracı kurumla doldurulur.</summary>
internal sealed class IslemSenaryosu
{
    public static readonly DateOnly Gun1 = new(2026, 12, 1);
    public static readonly Sembol Thy = new("THYAO");

    public RiskAyarlari Ayar { get; }
    public IslemMotoru Motor { get; }
    public SanalAraciKurum Kurum { get; }
    public HesapDurumu Durum { get; }
    public List<RiskOlayi> Olaylar { get; } = [];
    public List<BekleyenEmir> Emirler { get; } = [];
    public List<Gerceklesme> Dolumlar { get; } = [];

    public DateOnly Gun { get; set; } = Gun1;
    public SeansGunuTuru Tur { get; set; } = SeansGunuTuru.TamGun;
    public SiraDurumu Sira { get; set; } = SiraDurumu.SurekliIslem;
    public Pazar Pazar { get; set; } = Pazar.YildizPazar;
    public PayTedbiri Tedbir { get; set; } = PayTedbiri.Yok;
    public decimal? Likidite { get; set; } = 100_000_000m;
    public FiyatLimiti? Limit { get; set; }
    public UstTrend Trend { get; set; } = new(false, false);
    public decimal? AlimOrani { get; set; } = 0.25m;
    public EndeksDurumu? Endeks { get; set; }
    public ModulOlcumu? Moduller { get; set; }

    public IslemSenaryosu(decimal tutar = 100_000m, RiskAyarlari? ayar = null, StratejiAyarlari? strateji = null)
    {
        Ayar = ayar ?? RiskAyarlari.Varsayilan;
        Motor = new IslemMotoru(Ayar, strateji);
        Kurum = new SanalAraciKurum(Ayar);
        Durum = HesapDurumu.Yeni(Guid.NewGuid(), tutar);
    }

    public static Mum M(Sembol s, DateOnly gun, int saat, int dakika, decimal kapanis, decimal? acilis = null, decimal? dusuk = null, decimal? yuksek = null)
    {
        var a = acilis ?? kapanis;
        return new Mum(s, ZamanDilimi.BesDakika, IstanbulSaati.Utc(gun, new TimeOnly(saat, dakika)),
            a, yuksek ?? Math.Max(a, kapanis), dusuk ?? Math.Min(a, kapanis), kapanis, 10_000);
    }

    /// <summary>Önce bekleyen emirler bu mumla doldurulur, sonra mum kapanışında motor çalışır.</summary>
    public MotorSonucu Mum(int saat, int dakika, decimal kapanis, IslemYonu? uyari = null, decimal? stop = null, Sembol? sembol = null,
        decimal? acilis = null, decimal? dusuk = null, bool gecikmis = false, decimal puan = 100m, bool guclu = true, decimal? vwap = null, decimal? atr = null)
    {
        var s = sembol ?? Thy;
        var mum = M(s, Gun, saat, dakika, kapanis, acilis, dusuk);
        foreach (var g in Kurum.Doldur(Durum, mum, Sira, Limit))
        {
            Motor.Gerceklesti(Durum, g);
            Dolumlar.Add(g);
        }
        var uyarilar = uyari is { } y ? new[] { new UyariGirdisi(y, stop ?? kapanis * 0.98m, gecikmis, 1, puan, guclu) } : [];
        var guncelleme = new MumGuncellemesi(mum, SeansSaatleri.Olustur(Gun, Tur, OtomatikIslemSaatAyarlari.Varsayilan),
            new PayBilgisi(new Pay(s, Pazar, Tedbir), Sira, Limit, Likidite), uyarilar, Trend, AlimOrani, vwap, atr, Endeks, Moduller);
        var sonuc = Motor.MumKapandi(Durum, guncelleme);
        Olaylar.AddRange(sonuc.Olaylar);
        Emirler.AddRange(sonuc.YeniEmirler);
        return sonuc;
    }

    /// <summary>Doğrudan pozisyon kurar (nakit düşülerek), alım akışından bağımsız kural testleri için.</summary>
    public void PozisyonKur(Sembol s, long adet, decimal fiyat, decimal stop)
    {
        Durum.Nakit -= adet * fiyat;
        Durum.Pozisyonlar[s] = new Pozisyon { Sembol = s, Adet = adet, OrtalamaMaliyet = fiyat, SonFiyat = fiyat, Stop = stop, IlkStop = stop, EnYuksekKapanis = fiyat };
    }

    public RiskOlayi? Son(RiskOlayiTuru tur) => Olaylar.LastOrDefault(o => o.Tur == tur);
    public string? Ret => Son(RiskOlayiTuru.AlimReddedildi)?.Aciklama;
}
