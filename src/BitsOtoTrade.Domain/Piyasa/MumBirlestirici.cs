namespace BitsOtoTrade.Domain.Piyasa;

/// <summary>Mumları daha büyük dilime birleştirir ve seans işlemlerini mumlara katar.</summary>
public static class MumBirlestirici
{
    /// <summary>
    /// Sıralı parçalardan tek mum: açılış ilkin, kapanış sonun; en yüksek ve en düşük uçlar; hacim toplam.
    /// Parçalardan biri düzeltilmemişse sonuç da düzeltilmemiş sayılır.
    /// </summary>
    public static Mum Birlestir(IReadOnlyList<Mum> parcalar, ZamanDilimi hedef, DateTimeOffset baslangic)
    {
        ArgumentNullException.ThrowIfNull(parcalar);
        if (parcalar.Count == 0) throw new ArgumentException("Birleştirilecek mum yok.", nameof(parcalar));
        var sembol = parcalar[0].Sembol;
        if (parcalar.Any(m => m.Sembol != sembol))
            throw new ArgumentException("Farklı payların mumları birleştirilemez.", nameof(parcalar));
        for (var i = 1; i < parcalar.Count; i++)
            if (parcalar[i].Baslangic <= parcalar[i - 1].Baslangic)
                throw new ArgumentException("Parçalar başlangıç zamanına göre artan sırada olmalı.", nameof(parcalar));

        return new Mum(sembol, hedef, baslangic,
            acilis: parcalar[0].Acilis,
            enYuksek: parcalar.Max(m => m.EnYuksek),
            enDusuk: parcalar.Min(m => m.EnDusuk),
            kapanis: parcalar[^1].Kapanis,
            hacim: parcalar.Sum(m => m.Hacim),
            duzeltilmis: parcalar.All(m => m.Duzeltilmis));
    }

    /// <summary>Açılış seansı işlemini günün ilk mumuna katar: açılış fiyatı seans fiyatı olur.</summary>
    public static Mum AcilisIslemiKat(Mum ilkMum, SeansIslemi islem)
    {
        islem.Dogrula();
        return new Mum(ilkMum.Sembol, ilkMum.Dilim, ilkMum.Baslangic,
            acilis: islem.Fiyat,
            enYuksek: Math.Max(ilkMum.EnYuksek, islem.Fiyat),
            enDusuk: Math.Min(ilkMum.EnDusuk, islem.Fiyat),
            kapanis: ilkMum.Kapanis,
            hacim: ilkMum.Hacim + islem.Hacim,
            duzeltilmis: ilkMum.Duzeltilmis);
    }

    /// <summary>Kapanış seansı işlemini günün son mumuna katar: kapanış fiyatı seans fiyatı olur.</summary>
    public static Mum KapanisIslemiKat(Mum sonMum, SeansIslemi islem)
    {
        islem.Dogrula();
        return new Mum(sonMum.Sembol, sonMum.Dilim, sonMum.Baslangic,
            acilis: sonMum.Acilis,
            enYuksek: Math.Max(sonMum.EnYuksek, islem.Fiyat),
            enDusuk: Math.Min(sonMum.EnDusuk, islem.Fiyat),
            kapanis: islem.Fiyat,
            hacim: sonMum.Hacim + islem.Hacim,
            duzeltilmis: sonMum.Duzeltilmis);
    }
}
