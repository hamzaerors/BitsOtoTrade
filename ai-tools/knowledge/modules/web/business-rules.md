---
module: web
source_paths:
  - src/BitsOtoTrade.Ui/**
  - src/BitsOtoTrade.Web/**
  - src/BitsOtoTrade.Contracts/**
owner: frontend-specialist
last_verified_commit: c29c2f6
last_verified_at: 2026-12-01
staleness_policy: update-when-source-path-changes
---

# Ekran İş Kuralları

| Kural | Ekran | Kaynak |
|---|---|---|
| Yapay veri her ekranda açıkça etiketlenir; gerçek veri gibi sunulmaz | Pano, Hisse, Demo, Uyarı başarısı | Kırmızı çizgi 7 |
| Demo verisi "Demo · sanal para" etiketiyle gösterilir | Pano, Demo | G-11 |
| Gerçek hesap ekrandan açılamaz; yalnız Demo hesabı açılır | Pano | Kırmızı çizgi 1 |
| İzleme listesinde en çok 50 pay; alım oranlarının toplamı %100'ü aşamaz | Pano | R-02, R-12 |
| Demo'da elde ya da emirde olan pay izleme listesinden çıkarılamaz (gerekçeli hata) | Pano | R-10, inceleme bulgusu 1 |
| Sanal tutar 1.000 ₺ – 100 milyon ₺; çalışan deneme varken yenisi başlatılamaz | Demo | G-09, G-10 |
| Para çekme nakitten fazla olamaz ve yatırım tutarını 1.000 ₺ altına indiremez | Demo | R-15 |
| Durdurma seçimle yapılır: alımı durdur (pozisyon korunur), hepsini sat ve durdur, denemeyi bitir; bitince sonuç saklanır | Demo | G-10, K-033 |
| Bilinçli yeniden başlatma yalnız toplam kayıp sınırından sonra görünür; alım ertesi işlem günü açılır | Demo | R-04, K-034 |
| Her alım kararı ve ret gerekçesiyle listelenir | Demo | N-08 |
| Dışa aktarılan CSV'de formül gibi başlayan hücreye (=, +, -, @) ' eklenir; yalnız kendi hesabının verisi indirilir (başkasınınki 404) | Demo | Güvenlik, PRJ-0004 T09 |
| Bildirim kanalları varsayılan kapalı; SMS sağlayıcı seçilene kadar açılamaz | Bildirim ayarları | G-07, Q-012 |
| Hatalı girişte hangi bilginin yanlış olduğu söylenmez | Giriş | G-17 |

## Bilinen notlar

- Hisse grafiğinde aynı mumdaki birden çok formasyon etiketi üst üste binebilir (okunurluk; iyileştirme önerildi, karar bekliyor).
- İzleme listesi değişince yeni payın canlı uyarıları sayfa yenilenene kadar gelmez (canlı grup bağlantıda kurulur).
