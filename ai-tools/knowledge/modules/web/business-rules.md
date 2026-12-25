---
module: web
source_paths:
  - src/BitsOtoTrade.Ui/**
  - src/BitsOtoTrade.Web/**
  - src/BitsOtoTrade.Contracts/**
owner: frontend-specialist
last_verified_commit: 7b35f07
last_verified_at: 2026-12-07
staleness_policy: update-when-source-path-changes
---

# Ekran İş Kuralları

| Kural | Ekran | Kaynak |
|---|---|---|
| Yapay veri her ekranda açıkça etiketlenir; gerçek veri gibi sunulmaz | Pano, Hisse, Demo, Uyarı başarısı | Kırmızı çizgi 7 |
| Geri test sonucu her zaman "geriye dönük test · sanal para" ve "gecikmeli veri" etiketiyle gösterilir; kurallar ekrandan değiştirilemez (motor canlıdakiyle aynı) | Geriye dönük test | G-18, T26 |
| Yahoo verisi gerçek ama ~15 dk gecikmeli: Panoda "gecikmeli veri" bandı; "yapay" etiketi gösterilmez. Etiket, Worker'ın kaydettiği kaynağa göre (bilinmeyen kaynak yapay sayılır) | Pano | K-036, T25 |
| Demo verisi "Demo · sanal para" etiketiyle gösterilir | Pano, Demo | G-11 |
| Gerçek hesap ekrandan açılamaz; yalnız Demo hesabı açılır | Pano | Kırmızı çizgi 1 |
| İzleme listesinde en çok 50 pay; alım oranlarının toplamı %100'ü aşamaz | Pano | R-02, R-12 |
| Demo'da elde ya da emirde olan pay izleme listesinden çıkarılamaz (gerekçeli hata) | Pano | R-10, inceleme bulgusu 1 |
| Sanal tutar 1.000 ₺ – 100 milyon ₺; çalışan deneme varken yenisi başlatılamaz | Demo | G-09, G-10 |
| Para çekme nakitten fazla olamaz ve yatırım tutarını 1.000 ₺ altına indiremez | Demo | R-15 |
| Durdurma seçimle yapılır: alımı durdur (pozisyon korunur), hepsini sat ve durdur, denemeyi bitir; bitince sonuç saklanır | Demo | G-10, K-033 |
| Bilinçli yeniden başlatma yalnız toplam kayıp sınırından sonra görünür; alım ertesi işlem günü açılır | Demo | R-04, K-034 |
| Her alım kararı ve ret gerekçesiyle listelenir | Demo | N-08 |
| Uyarı filtresi yalnız gösterimi ve bildirimi süzer; uyarı üretimi, Demo ve risk kuralları etkilenmez | Ayarlar, Pano | P2-5 |
| Risk ve analiz parametreleri ekrandan değiştirilemez (salt okunur) | Ayarlar | Kırmızı çizgi 2 |
| Yön yalnız renkle değil ok simgesiyle de gösterilir (AL yukarı, SAT aşağı) | Pano, Hisse | Erişilebilirlik, P3-1 |
| Günlük değişim önceki İstanbul işlem gününün son 5 dk kapanışına göredir; okunan aralıkta yoksa boş gösterilir (tahmin edilmez) | Pano | P3-1 |
| Dışa aktarılan CSV'de formül gibi başlayan hücreye (=, +, -, @) ' eklenir; yalnız kendi hesabının verisi indirilir (başkasınınki 404) | Demo | Güvenlik, PRJ-0004 T09 |
| Bildirim kanalları varsayılan kapalı; SMS sağlayıcı seçilene kadar açılamaz | Bildirim ayarları | G-07, Q-012 |
| Hatalı girişte hangi bilginin yanlış olduğu söylenmez | Giriş | G-17 |
| 2FA yalnız geliştirmede herkes için zorunlu olmayabilir; kullanıcı açar/kapatır (parola + kod); açan kullanıcıdan girişte kod istenir; üretimde zorunlu ve kapatılamaz | Giriş, Profil | G-17, K-035 |

## Bilinen notlar

- Hisse grafiğinde aynı mumdaki etiketler tek işarette birleşir (`Servisler/GrafikIsaretleri.cs`); komşu mumlardaki etiketler sıkışık
  dönemde yine yakın durabilir, bu durumda "Formasyonlar" anahtarı kapatılır (uyarılar her zaman görünür). PRJ-0004 T10.
- İzleme listesi değişince yeni payın canlı uyarıları sayfa yenilenene kadar gelmez (canlı grup bağlantıda kurulur).
| Analiz ufku ve strateji seçimi yalnız alımı sıkılaştırır; pozisyonlar her zaman gün içinde kapanır, risk kuralları değişmez. Geçersiz kod API'de 400 döner | Demo, Geriye dönük test | PRJ-0004 T27 |
| BIST 100 filtresi ve gece taşıma yalnız geliştirilmiş stratejide seçilebilir (klasikte onay kutuları kapalı); API'de boş değer filtre açık, gece taşıma kapalı demektir | Demo, Geriye dönük test | PRJ-0004 T28, K-037 |
| Modüller yalnız geliştirilmiş stratejide seçilebilir; klasikte kutular kapalı ve istek modül taşımaz. Bilinmeyen ya da sınır dışı modül kodu API'de 400 döner | Demo, Geriye dönük test | PRJ-0004 T33 |
| Kârlı gün oranı hiçbir ekranda tek başına gösterilmez: başabaş oranı, en kötü gün ve t değeri yanındadır | Demo, Geriye dönük test | PRJ-0004 T33, K-039 |
| Ayarlar ekranı R-08 maliyetini kalemleriyle gösterir: komisyon, BSMV, borsa payı, bir yönde toplam ve fiyat adımı cinsinden kayma | Ayarlar | K-037 |
