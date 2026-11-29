---
source_paths:
  - ai-tools/knowledge/GAP-INVENTORY.md
owner: product-owner
last_verified_commit: 3c8f0d4
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Vizyon

**Bugün kişisel bir araç, ileride bir ürün** (K-013). Önce proje sahibinin kendi kullanımında güvenilir uyarılar ve kanıtlanmış bir Demo; uyarılar başarılı olursa aracı kurumla otomatik işlem; bu da kanıtlanınca başkalarına sunulabilir bir ürün.

- **İlk sürüm:** Tek kullanıcı. Kullanıcı, hesap, izleme listesi, ayarlar ve Demo ilk günden ayrı kavramlar; her veri kullanıcıya ve hesaba bağlı (N-01). Çok kullanıcıya geçiş yeniden yazım değil ekleme olur.
- **Değiştirilebilir parçalar:** Veri kaynağı, aracı kurum, bildirim kanalı, gösterge ve formasyon; yenisi mevcut kodu değiştirmeden eklenir (N-02).
- **Ürünleşme koşulu:** Yasal çerçeve (SPK, veri lisansı, kişisel veri) ve çok kullanıcılı güvenlik ayrıca analiz edilir (Q-011).
- **Çalışma ortamı:** Geliştirme kişisel Windows bilgisayarında; uygulamanın sürekli çalışacağı yer sonra seçilir, kod ikisinde de çalışır (Q-006, N-12).
- **Web ve mobil:** Altyapı önce API olarak kurulur; web ve mobil istemciler aynı API'yi kullanır (K-025, N-13). 1. fazda web (telefona PWA olarak kurulabilir); yerel mobil uygulama sonra.
- **Kapsam dışı (şimdilik):** açığa satış, kaldıraç, VIOP, opsiyon, gece pozisyonu, çok kullanıcılı giriş/yetki kodu, makine öğrenmesiyle sinyal, 1. fazda yerel mobil uygulama.

Ürün hedefi ilk sürümün kararlarını değiştirmez: "basit olan önce" ilkesi geçerli.
