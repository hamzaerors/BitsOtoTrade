namespace BitsOtoTrade.Domain.Piyasa;

/// <summary>İşlem gören bir pay: kodu, pazarı ve o an geçerli tedbirleri.</summary>
public sealed record Pay(Sembol Sembol, Pazar Pazar, PayTedbiri Tedbirler = PayTedbiri.Yok)
{
    public bool TedbirliMi => Tedbirler != PayTedbiri.Yok;

    /// <summary>Pazar ve tedbir açısından otomatik alıma uygun mu (likidite ve fiyat filtreleri ayrıca uygulanır).</summary>
    public bool OtomatikAlimaUygun => PazarKurallari.OtomatikAlimaUygun(Pazar) && !TedbirliMi;
}
