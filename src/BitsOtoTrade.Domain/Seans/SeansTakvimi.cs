namespace BitsOtoTrade.Domain.Seans;

/// <summary>
/// İşlem günlerinin takvimi. Hafta sonu her zaman tatildir; resmî tatiller ve yarım günler
/// (arifeler) her yıl Borsa İstanbul duyurusundan girilir (GAP-003) ve ayar olarak saklanır.
/// </summary>
public sealed class SeansTakvimi
{
    private readonly HashSet<DateOnly> _tatiller;
    private readonly HashSet<DateOnly> _yarimGunler;
    private readonly OtomatikIslemSaatAyarlari _ayar;

    public SeansTakvimi(IEnumerable<DateOnly> tatiller, IEnumerable<DateOnly> yarimGunler, OtomatikIslemSaatAyarlari? ayar = null)
    {
        _tatiller = [.. tatiller];
        _yarimGunler = [.. yarimGunler];
        var cakisan = _tatiller.Intersect(_yarimGunler).ToList();
        if (cakisan.Count > 0)
            throw new ArgumentException($"Aynı gün hem tatil hem yarım gün olamaz: {string.Join(", ", cakisan)}");
        _ayar = ayar ?? OtomatikIslemSaatAyarlari.Varsayilan;
    }

    /// <summary>Yılın tatil listesi girilmiş mi (her yıl en az bir resmî tatil vardır).</summary>
    public bool YilTanimli(int yil) => _tatiller.Any(t => t.Year == yil);

    public SeansGunuTuru GunTuru(DateOnly tarih)
    {
        if (tarih.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday || _tatiller.Contains(tarih))
            return SeansGunuTuru.Tatil;
        return _yarimGunler.Contains(tarih) ? SeansGunuTuru.YarimGun : SeansGunuTuru.TamGun;
    }

    /// <summary>İşlem günüyse seans saatleri, tatilse null.</summary>
    public SeansSaatleri? Saatler(DateOnly tarih)
    {
        var tur = GunTuru(tarih);
        return tur == SeansGunuTuru.Tatil ? null : SeansSaatleri.Olustur(tarih, tur, _ayar);
    }

    /// <summary>Verilen tarihten sonraki ilk işlem günü.</summary>
    public DateOnly SonrakiIslemGunu(DateOnly tarih)
    {
        var gun = tarih.AddDays(1);
        for (var i = 0; i < 30; i++, gun = gun.AddDays(1))
            if (GunTuru(gun) != SeansGunuTuru.Tatil) return gun;
        throw new InvalidOperationException($"{tarih} sonrasında 30 gün içinde işlem günü yok; takvim hatalı olabilir.");
    }
}
