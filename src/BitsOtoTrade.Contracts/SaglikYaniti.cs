namespace BitsOtoTrade.Contracts;

/// <summary>API sağlık ucunun yanıtı. Web ve mobil istemciler bağlantıyı bununla dener.</summary>
/// <param name="Durum">"hazir" ya da hata durumu.</param>
/// <param name="ApiSurumu">İstemcinin konuştuğu API sürümü (ör. "v1").</param>
public sealed record SaglikYaniti(string Durum, string ApiSurumu);
