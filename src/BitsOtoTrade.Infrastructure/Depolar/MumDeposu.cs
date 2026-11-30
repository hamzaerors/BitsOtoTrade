using BitsOtoTrade.Application.Bakim;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Infrastructure.Veri;
using BitsOtoTrade.Infrastructure.Veri.Kayitlar;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

namespace BitsOtoTrade.Infrastructure.Depolar;

/// <summary>
/// Mum kaydı ve okuması. Toplu yazma tek parametreli komutla yapılır (unnest); aynı mum yeniden gelirse
/// düzeltme olarak üzerine yazılır. Yazmadan önce ilgili ayların bölümleri hazırlanır.
/// </summary>
public sealed class MumDeposu(VeriTabaniFabrikasi fabrika) : IMumDeposu, IBakimDeposu
{
    /// <summary>Saklama süresi dolan 5 dakikalık mumlar (saatlik ve günlük kalır). Ortak piyasa verisi; hesap verisi değil.</summary>
    public async Task<long> EskiBesDakikalikMumlariSilAsync(DateTimeOffset oncesi, CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        return await db.Mumlar.Where(m => m.Dilim == (short)ZamanDilimi.BesDakika && m.Baslangic < oncesi).ExecuteDeleteAsync(iptal);
    }

    private const string EkleSql = """
        INSERT INTO mumlar (sembol, dilim, baslangic, acilis, en_yuksek, en_dusuk, kapanis, hacim, duzeltilmis)
        SELECT * FROM unnest(@sembol, @dilim, @baslangic, @acilis, @yuksek, @dusuk, @kapanis, @hacim, @duzeltilmis)
        ON CONFLICT (sembol, dilim, baslangic) DO UPDATE SET
            acilis = EXCLUDED.acilis, en_yuksek = EXCLUDED.en_yuksek, en_dusuk = EXCLUDED.en_dusuk,
            kapanis = EXCLUDED.kapanis, hacim = EXCLUDED.hacim, duzeltilmis = EXCLUDED.duzeltilmis
        """;

    public async Task KaydetAsync(IReadOnlyCollection<Mum> mumlar, CancellationToken iptal)
    {
        if (mumlar.Count == 0) return;
        await using var db = fabrika.AcPiyasa();
        var baglanti = (NpgsqlConnection)db.Database.GetDbConnection();
        await baglanti.OpenAsync(iptal);
        await using var islem = await baglanti.BeginTransactionAsync(iptal);

        foreach (var ay in mumlar.Select(m => new DateOnly(m.Baslangic.UtcDateTime.Year, m.Baslangic.UtcDateTime.Month, 1)).Distinct())
        {
            await using var bolum = new NpgsqlCommand("SELECT mum_bolumu_hazirla(@ay)", baglanti, islem);
            bolum.Parameters.AddWithValue("ay", ay);
            await bolum.ExecuteNonQueryAsync(iptal);
        }

        await using var komut = new NpgsqlCommand(EkleSql, baglanti, islem);
        komut.Parameters.Add(new NpgsqlParameter("sembol", NpgsqlDbType.Array | NpgsqlDbType.Varchar) { Value = mumlar.Select(m => m.Sembol.Kod).ToArray() });
        komut.Parameters.Add(new NpgsqlParameter("dilim", NpgsqlDbType.Array | NpgsqlDbType.Smallint) { Value = mumlar.Select(m => (short)m.Dilim).ToArray() });
        komut.Parameters.Add(new NpgsqlParameter("baslangic", NpgsqlDbType.Array | NpgsqlDbType.TimestampTz) { Value = mumlar.Select(m => m.Baslangic.UtcDateTime).ToArray() });
        komut.Parameters.Add(new NpgsqlParameter("acilis", NpgsqlDbType.Array | NpgsqlDbType.Numeric) { Value = mumlar.Select(m => m.Acilis).ToArray() });
        komut.Parameters.Add(new NpgsqlParameter("yuksek", NpgsqlDbType.Array | NpgsqlDbType.Numeric) { Value = mumlar.Select(m => m.EnYuksek).ToArray() });
        komut.Parameters.Add(new NpgsqlParameter("dusuk", NpgsqlDbType.Array | NpgsqlDbType.Numeric) { Value = mumlar.Select(m => m.EnDusuk).ToArray() });
        komut.Parameters.Add(new NpgsqlParameter("kapanis", NpgsqlDbType.Array | NpgsqlDbType.Numeric) { Value = mumlar.Select(m => m.Kapanis).ToArray() });
        komut.Parameters.Add(new NpgsqlParameter("hacim", NpgsqlDbType.Array | NpgsqlDbType.Bigint) { Value = mumlar.Select(m => m.Hacim).ToArray() });
        komut.Parameters.Add(new NpgsqlParameter("duzeltilmis", NpgsqlDbType.Array | NpgsqlDbType.Boolean) { Value = mumlar.Select(m => m.Duzeltilmis).ToArray() });
        await komut.ExecuteNonQueryAsync(iptal);
        await islem.CommitAsync(iptal);
    }

    /// <summary>[başlangıç, bitiş) aralığındaki mumlar, zamana göre artan.</summary>
    public async Task<IReadOnlyList<Mum>> OkuAsync(Sembol sembol, ZamanDilimi dilim, DateTimeOffset baslangic, DateTimeOffset bitis, CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        var (kod, d, bas, son) = (sembol.Kod, (short)dilim, baslangic.ToUniversalTime(), bitis.ToUniversalTime());
        var kayitlar = await db.Mumlar.AsNoTracking()
            .Where(m => m.Sembol == kod && m.Dilim == d && m.Baslangic >= bas && m.Baslangic < son)
            .OrderBy(m => m.Baslangic)
            .ToListAsync(iptal);
        return [.. kayitlar.Select(Donustur)];
    }

    /// <summary>Son <paramref name="adet"/> mum (göstergelerin ısınması için geçmiş), zamana göre artan.</summary>
    public async Task<IReadOnlyList<Mum>> SonMumlarAsync(Sembol sembol, ZamanDilimi dilim, int adet, DateTimeOffset oncesi, CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        var (kod, d, son) = (sembol.Kod, (short)dilim, oncesi.ToUniversalTime());
        var kayitlar = await db.Mumlar.AsNoTracking()
            .Where(m => m.Sembol == kod && m.Dilim == d && m.Baslangic < son)
            .OrderByDescending(m => m.Baslangic).Take(adet)
            .ToListAsync(iptal);
        kayitlar.Reverse();
        return [.. kayitlar.Select(Donustur)];
    }

    private static Mum Donustur(MumKaydi k) => new(new Sembol(k.Sembol), (ZamanDilimi)k.Dilim, k.Baslangic,
        k.Acilis, k.EnYuksek, k.EnDusuk, k.Kapanis, k.Hacim, k.Duzeltilmis);
}
