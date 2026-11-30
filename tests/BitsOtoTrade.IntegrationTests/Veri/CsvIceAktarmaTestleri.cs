using BitsOtoTrade.Adapters.Simulation.Veri;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Infrastructure.Depolar;

namespace BitsOtoTrade.IntegrationTests.Veri;

[Collection(VeriTabaniKoleksiyonu.Ad)]
public sealed class CsvIceAktarmaTestleri(VeriTabaniOrtami ortam)
{
    [VeriTabaniFact]
    public async Task Csv_dosyasi_veritabanina_aktarilir()
    {
        var kod = "C" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant().Replace('0', 'A');
        var csv = $"""
            sembol;dilim;baslangic;acilis;yuksek;dusuk;kapanis;hacim;duzeltilmis
            {kod};1g;2026-11-26;130,10;132,00;129,50;131,40;45000000;evet
            {kod};1g;2026-11-27;131,40;133,00;131,00;132,90;51000000;evet
            """;
        var sonuc = CsvIceAktarici.Oku(new StringReader(csv));
        Assert.True(sonuc.Gecerli);
        IMumDeposu depo = new MumDeposu(ortam.Fabrika);
        await depo.KaydetAsync(sonuc.Mumlar, default);

        var okunan = await depo.OkuAsync(new Sembol(kod), ZamanDilimi.BirGun, new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero), default);
        Assert.Equal([131.40m, 132.90m], okunan.Select(m => m.Kapanis));
        Assert.All(okunan, m => Assert.True(m.Duzeltilmis));
    }
}
