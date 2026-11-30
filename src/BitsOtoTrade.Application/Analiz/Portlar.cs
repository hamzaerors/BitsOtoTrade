using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Application.Analiz;

/// <summary>Formasyon tespitlerinin kaydı (uyarıya dönüşmese de kaydedilir).</summary>
public interface IFormasyonDeposu
{
    Task KaydetAsync(IReadOnlyCollection<FormasyonTespiti> tespitler, CancellationToken iptal);
}

/// <summary>Kaydedilmiş bir uyarının tekrar engeli için gereken özü.</summary>
public sealed record UyariOzeti(Sembol Sembol, ZamanDilimi Dilim, Yon Yon, DateTimeOffset MumBaslangici);

public interface IUyariDeposu
{
    /// <summary>Uyarıyı kaydeder; aynı (pay, dilim, yön, mum) zaten varsa false.</summary>
    Task<bool> KaydetAsync(Uyari uyari, bool gecikmis, DateTimeOffset an, CancellationToken iptal);

    /// <summary>Verilen andan sonraki mumlara ait uyarılar (yeniden başlatmada tekrar engelini kurmak için).</summary>
    Task<IReadOnlyList<UyariOzeti>> SonrakilerAsync(DateTimeOffset sonra, CancellationToken iptal);

    /// <summary>Kaydedilmiş uyarının kimliği (işlem kaydında tetikleyen uyarıyı göstermek için); yoksa null.</summary>
    Task<long?> KimlikAsync(Sembol sembol, ZamanDilimi dilim, Yon yon, DateTimeOffset mumBaslangici, CancellationToken iptal);
}

/// <summary>Panelin servis gecikmesini gösterebilmesi için sağlık kaydı (N-04).</summary>
public sealed record ServisDurumu(string Ad, DateTimeOffset? SonMum, DateTimeOffset SonCalisma, string Durum);

public interface IServisDurumuDeposu
{
    Task YazAsync(ServisDurumu durum, CancellationToken iptal);
    Task<ServisDurumu?> OkuAsync(string ad, CancellationToken iptal);
}

/// <summary>Hesapların izleme listelerindeki payların birleşimi (hangi hesaba ait olduğu açığa çıkmadan).</summary>
public interface IIzlenenSemboller
{
    Task<IReadOnlyList<Sembol>> OkuAsync(CancellationToken iptal);
}

/// <summary>Sonucu henüz belli olmayan uyarı (G-19).</summary>
public sealed record AcikUyari(long Id, Sembol Sembol, ZamanDilimi Dilim, Yon Yon, DateTimeOffset MumBaslangici, decimal Giris, decimal Stop, decimal IlkHedef);

public interface IUyariSonucDeposu
{
    /// <summary>Sonucu yazılmamış, mumu verilen andan önce olan uyarılar (eskiden yeniye).</summary>
    Task<IReadOnlyList<AcikUyari>> AciklarAsync(DateTimeOffset oncesi, int adet, CancellationToken iptal);

    Task YazAsync(long uyariId, UyariSonucu sonuc, CancellationToken iptal);
}
