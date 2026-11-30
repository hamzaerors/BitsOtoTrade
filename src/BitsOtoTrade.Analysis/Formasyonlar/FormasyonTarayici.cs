namespace BitsOtoTrade.Analysis.Formasyonlar;

/// <summary>Kayıtlı dedektörleri bir seride çalıştırır.</summary>
public sealed class FormasyonTarayici(IEnumerable<IFormasyonDedektoru> dedektorler)
{
    private readonly IReadOnlyList<IFormasyonDedektoru> _dedektorler = [.. dedektorler];

    /// <summary>Analiz dokümanındaki 11 formasyonun hepsi.</summary>
    public static FormasyonTarayici Tumu() => new(
    [
        new CekicDedektoru(), new YutanDedektoru(Yon.Al), new YutanDedektoru(Yon.Sat),
        new YildizDedektoru(Yon.Al), new YildizDedektoru(Yon.Sat),
        new IkiliDedektoru(Yon.Al), new IkiliDedektoru(Yon.Sat), new DirencKirilimiDedektoru(),
        new TersOboDedektoru(), new BogaBayragiDedektoru(), new YukselenUcgenDedektoru(),
    ]);

    /// <summary>Son kapanan mumda tamamlanan formasyonlar (canlı akış).</summary>
    public IReadOnlyList<FormasyonTespiti> SonMumdaTara(AnalizSerisi seri) =>
        seri.Sayi == 0 ? [] : IndekseKadar(seri, seri.Sayi - 1);

    public IReadOnlyList<FormasyonTespiti> IndekseKadar(AnalizSerisi seri, int indeks) =>
        [.. _dedektorler.Select(d => d.Tara(seri, indeks)).OfType<FormasyonTespiti>()];

    /// <summary>Tüm seride tarama (geriye dönük test ve grafik geçmişi).</summary>
    public IReadOnlyList<FormasyonTespiti> TumSeri(AnalizSerisi seri) =>
        [.. Enumerable.Range(0, seri.Sayi).SelectMany(i => IndekseKadar(seri, i))];
}
