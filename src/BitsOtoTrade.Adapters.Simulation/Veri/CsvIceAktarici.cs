using System.Globalization;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.Adapters.Simulation.Veri;

public sealed record CsvHatasi(int Satir, string Mesaj);

public sealed record CsvSonucu(IReadOnlyList<Mum> Mumlar, IReadOnlyList<CsvHatasi> Hatalar)
{
    public bool Gecerli => Hatalar.Count == 0;
}

/// <summary>
/// Kullanıcının edindiği geçmiş veriyi içe aktarır (K-026): aracı kurum seçilene kadar gerçek fiyatlarla grafik ve
/// geriye dönük test için. Dosyada tek bir hata varsa dosyanın tamamı reddedilir (yarım veri göstergeleri bozar).
///
/// Biçim (başlık satırı zorunlu, ayırıcı ';' ya da ','; ondalık '.' ya da ';' ayırıcıyla ','):
///   sembol;dilim;baslangic;acilis;yuksek;dusuk;kapanis;hacim[;duzeltilmis]
///   THYAO;5dk;2026-11-30 10:00;287,50;288,00;287,25;287,75;125000;evet
/// dilim: 5dk | 1s | 1g. baslangic İstanbul saati (yyyy-MM-dd HH:mm; günlükte yyyy-MM-dd).
/// duzeltilmis: evet/hayır; yoksa "hayır" kabul edilir ve gösterge "düzeltilmemiş" işaretlenir.
/// </summary>
public static class CsvIceAktarici
{
    private static readonly string[] Basliklar = ["sembol", "dilim", "baslangic", "acilis", "yuksek", "dusuk", "kapanis", "hacim"];

    public static CsvSonucu Oku(TextReader okuyucu, int enCokHata = 50)
    {
        var hatalar = new List<CsvHatasi>();
        var mumlar = new List<Mum>();
        var baslik = okuyucu.ReadLine();
        if (baslik is null) return new([], [new(1, "Dosya boş.")]);
        var ayirici = baslik.Contains(';') ? ';' : ',';
        var kolonlar = baslik.Trim().TrimStart('﻿').Split(ayirici).Select(k => k.Trim().ToLowerInvariant()).ToArray();
        if (!Basliklar.SequenceEqual(kolonlar.Take(Basliklar.Length)) || kolonlar.Length is < 8 or > 9 || (kolonlar.Length == 9 && kolonlar[8] != "duzeltilmis"))
            return new([], [new(1, $"Başlık şu olmalı: {string.Join(ayirici, Basliklar)}[{ayirici}duzeltilmis]")]);
        var kultur = ayirici == ';' ? CultureInfo.GetCultureInfo("tr-TR") : CultureInfo.InvariantCulture;

        var gorulen = new HashSet<(Sembol, ZamanDilimi, DateTimeOffset)>();
        var no = 1;
        for (var satir = okuyucu.ReadLine(); satir is not null && hatalar.Count < enCokHata; satir = okuyucu.ReadLine())
        {
            no++;
            if (string.IsNullOrWhiteSpace(satir)) continue;
            var h = satir.Split(ayirici).Select(x => x.Trim()).ToArray();
            if (h.Length != kolonlar.Length) { hatalar.Add(new(no, $"{kolonlar.Length} alan bekleniyordu, {h.Length} var.")); continue; }
            try
            {
                var sembol = new Sembol(h[0]);
                var dilim = h[1].ToLowerInvariant() switch
                {
                    "5dk" => ZamanDilimi.BesDakika,
                    "1s" => ZamanDilimi.BirSaat,
                    "1g" => ZamanDilimi.BirGun,
                    _ => throw new FormatException($"Bilinmeyen dilim '{h[1]}' (5dk, 1s, 1g)."),
                };
                var an = Zaman(h[2], dilim);
                var d = (string s, string ad) => decimal.TryParse(s, NumberStyles.Number, kultur, out var v)
                    ? v : throw new FormatException($"{ad} sayı değil: '{s}'.");
                var hacim = long.TryParse(h[7], NumberStyles.Integer, kultur, out var hv) ? hv : throw new FormatException($"hacim tam sayı değil: '{h[7]}'.");
                var duzeltilmis = h.Length == 9 && h[8].ToLowerInvariant() switch
                {
                    "evet" or "e" or "1" or "true" => true,
                    "hayır" or "hayir" or "h" or "0" or "false" or "" => false,
                    _ => throw new FormatException($"duzeltilmis evet/hayır olmalı: '{h[8]}'."),
                };
                var mum = new Mum(sembol, dilim, an, d(h[3], "açılış"), d(h[4], "yüksek"), d(h[5], "düşük"), d(h[6], "kapanış"), hacim, duzeltilmis);
                if (!gorulen.Add((sembol, dilim, mum.Baslangic))) throw new FormatException("Aynı mum ikinci kez var.");
                mumlar.Add(mum);
            }
            catch (Exception e) when (e is FormatException or ArgumentException)
            {
                hatalar.Add(new(no, e.Message));
            }
        }
        return hatalar.Count > 0 ? new([], hatalar) : new([.. mumlar.OrderBy(m => m.Sembol.Kod).ThenBy(m => m.Dilim).ThenBy(m => m.Baslangic)], []);
    }

    private static DateTimeOffset Zaman(string metin, ZamanDilimi dilim)
    {
        if (dilim == ZamanDilimi.BirGun)
            return DateOnly.TryParseExact(metin, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var g)
                ? IstanbulSaati.Utc(g, TimeOnly.MinValue)
                : throw new FormatException($"Tarih yyyy-MM-dd olmalı: '{metin}'.");
        return DateTime.TryParseExact(metin, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)
            ? IstanbulSaati.Utc(DateOnly.FromDateTime(t), TimeOnly.FromDateTime(t))
            : throw new FormatException($"Zaman yyyy-MM-dd HH:mm olmalı: '{metin}'.");
    }
}
