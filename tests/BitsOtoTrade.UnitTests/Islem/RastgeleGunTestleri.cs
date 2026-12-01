using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.UnitTests.Islem;

/// <summary>Rastgele fiyat yollarıyla değişmezler: sınırlar aşılmaz, kapanan günde alım yok, açığa satış yok.</summary>
public sealed class RastgeleGunTestleri
{
    private static readonly Sembol[] Paylar = [.. new[] { "THYAO", "GARAN", "ASELS", "BIMAS", "KCHOL", "SISE" }.Select(k => new Sembol(k))];

    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)]
    [InlineData(6)] [InlineData(7)] [InlineData(8)] [InlineData(9)] [InlineData(10)]
    public void Rastgele_gunlerde_risk_degismezleri_korunur(int tohum)
    {
        var r = new Random(tohum);
        var s = new IslemSenaryosu { AlimOrani = 0.3m };
        var fiyat = Paylar.ToDictionary(p => p, _ => 50m + r.Next(0, 100));
        for (var gun = 0; gun < 5; gun++)
        {
            s.Gun = IslemSenaryosu.Gun1.AddDays(gun);
            var kapandiktanSonraAlim = false;
            for (var dk = 10 * 60; dk < 18 * 60 - 5; dk += 5)
            {
                foreach (var p in Paylar)
                {
                    var eski = fiyat[p];
                    var yeni = FiyatAdimi.Yuvarla(Math.Max(1m, eski * (1 + (decimal)(r.NextDouble() - 0.5) * 0.02m)), YuvarlamaYonu.Asagi);
                    fiyat[p] = yeni;
                    var uyari = r.Next(0, 8) switch { 0 => IslemYonu.Al, 1 => IslemYonu.Sat, _ => (IslemYonu?)null };
                    var oncekiKapali = s.Durum.GunKapandi;
                    var sonuc = s.Mum(dk / 60, dk % 60, yeni, uyari, stop: FiyatAdimi.Yuvarla(yeni * 0.98m, YuvarlamaYonu.Asagi),
                        sembol: p, acilis: eski, dusuk: Math.Min(eski, yeni));
                    if (oncekiKapali && sonuc.YeniEmirler.Any(e => e.Yon == IslemYonu.Al)) kapandiktanSonraAlim = true;

                    Assert.True(s.Durum.Pozisyonlar.Count <= 4, "R-12: en çok 4 pozisyon");
                    Assert.True(s.Durum.BugunAlim <= 10, "R-13: günde en çok 10 alım");
                    Assert.True(s.Durum.Nakit >= 0, "nakit eksiye düşmez");
                    Assert.All(s.Durum.Pozisyonlar.Values, x => Assert.True(x.Adet > 0, "R-07: açığa satış yok"));
                    var maliyet = s.Durum.Pozisyonlar.Values.Sum(x => x.Adet * x.OrtalamaMaliyet);
                    Assert.True(maliyet <= s.Durum.YatirimTutari, "R-12: açık pozisyon toplamı yatırım tutarını aşmaz");
                    Assert.True(IslemMotoru.AcikRisk(s.Durum) <= s.Ayar.AcikRiskTavani * s.Durum.YatirimTutari, "K-032: açık risk %3'ü aşmaz");
                }
            }
            Assert.False(kapandiktanSonraAlim, "gün kapandıktan sonra alım emri verildi");
            // Gece pozisyon kalmaz: gün sonunda kalan her pozisyonun satış emri bekler (sonraki mumda dolar).
            Assert.All(s.Durum.Pozisyonlar.Values, x => Assert.Contains(s.Durum.Bekleyenler, e => e.Sembol == x.Sembol && e.Yon == IslemYonu.Sat));
        }
    }
}
