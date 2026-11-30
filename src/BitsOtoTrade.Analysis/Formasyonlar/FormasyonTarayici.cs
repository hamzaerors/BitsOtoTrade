namespace BitsOtoTrade.Analysis.Formasyonlar;

/// <summary>Kayıtlı dedektörleri bir seride çalıştırır.</summary>
public sealed class FormasyonTarayici(IEnumerable<IFormasyonDedektoru> dedektorler)
{
    private readonly IReadOnlyList<IFormasyonDedektoru> _dedektorler = [.. dedektorler];

    /// <summary>Yalnız mum formasyonları (T05). Grafik formasyonları eklendikçe <see cref="Tumu"/> genişler.</summary>
    public static FormasyonTarayici MumFormasyonlari() => new(
    [
        new CekicDedektoru(), new YutanDedektoru(Yon.Al), new YutanDedektoru(Yon.Sat),
        new YildizDedektoru(Yon.Al), new YildizDedektoru(Yon.Sat),
    ]);

    public static FormasyonTarayici Tumu() => MumFormasyonlari();

    /// <summary>Son kapanan mumda tamamlanan formasyonlar (canlı akış).</summary>
    public IReadOnlyList<FormasyonTespiti> SonMumdaTara(AnalizSerisi seri) =>
        seri.Sayi == 0 ? [] : IndekseKadar(seri, seri.Sayi - 1);

    public IReadOnlyList<FormasyonTespiti> IndekseKadar(AnalizSerisi seri, int indeks) =>
        [.. _dedektorler.Select(d => d.Tara(seri, indeks)).OfType<FormasyonTespiti>()];

    /// <summary>Tüm seride tarama (geriye dönük test ve grafik geçmişi).</summary>
    public IReadOnlyList<FormasyonTespiti> TumSeri(AnalizSerisi seri) =>
        [.. Enumerable.Range(0, seri.Sayi).SelectMany(i => IndekseKadar(seri, i))];
}
