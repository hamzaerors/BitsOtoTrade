namespace BitsOtoTrade.Analysis.Formasyonlar;

/// <summary>Analiz dokümanındaki 11 formasyon (G-04).</summary>
public enum FormasyonTuru
{
    Cekic,
    YutanBoga,
    YutanAyi,
    SabahYildizi,
    AksamYildizi,
    IkiliDip,
    IkiliTepe,
    DirencKirilimi,
    TersOmuzBasOmuz,
    BogaBayragi,
    YukselenUcgenKirilimi,
}

public enum Yon
{
    Al,
    Sat,
}

public static class FormasyonTuruUzantilari
{
    public static Yon Yon(this FormasyonTuru tur) =>
        tur is FormasyonTuru.YutanAyi or FormasyonTuru.AksamYildizi or FormasyonTuru.IkiliTepe ? Formasyonlar.Yon.Sat : Formasyonlar.Yon.Al;
}
