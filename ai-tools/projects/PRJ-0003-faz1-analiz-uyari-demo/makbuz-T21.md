# PRJ-0003 Git Kapanış Makbuzu (T21)

Tarih: 2026-11-30 · Dal: `gelistirme` · Uzak: `origin/gelistirme` · `main`e birleştirme yapılmadı (kullanıcı onayı bekler, kırmızı çizgi 5).

## Durum

- Bu makbuzdan önceki son commit: `25fd248`. `git status` temiz; uzak dal ile eşit.
- `origin/main` (`c508212`) üzerinde `gelistirme`'de 24 commit (T01–T20 ve bilgi tabanı güncellemeleri) + bu makbuz.
- Teslim şekli: commit'ler `gelistirme` dalında. Kendi bilgisayarınızda: `git fetch origin && git checkout gelistirme && git pull`,
  sonra `git log --oneline -1` çıktısı bu makbuzu ekleyen commit'le eşleşmeli.

## Testler (bu ortamda, PostgreSQL 16 ile)

| Takım | Sonuç |
|---|---|
| Birim (`BitsOtoTrade.UnitTests`) | 309 geçti, 0 başarısız, 0 atlandı |
| Entegrasyon (`BitsOtoTrade.IntegrationTests`, veritabanı ortam değişkenleriyle) | 51 geçti, 0 başarısız, 0 atlandı |
| `dotnet list package --vulnerable --include-transitive` | açık yok |
| Bilgi tabanı denetimi | 0 hata, 0 uyarı |

Kullanıcının bilgisayarında (PostgreSQL 17) aynı sayılar beklenir; rehber: `KURULUM.md`.

## Görevler

| Görev | Durum |
|---|---|
| T01, T02 | Kullanıcı onaylı |
| T03–T18, T20 | Geliştirildi ve doğrulandı; kullanıcı onayı (T kutusu) bekliyor |
| T19 gerçek veri adaptörü | Q-001 (aracı kurum) bekliyor; yapılmadı |
| T21 | Bu makbuz; kullanıcının `git log` eşleşmesi ve onayı bekliyor |

## Açık kalanlar

- Q-001 aracı kurum seçimi (T19, gerçek veri; 2. faz).
- Q-016 5 dakikalık mum saklama süresi (varsayılan 24 ay).
- GAP-007 sınırdan sarkma ölçümü yapay veride ölçülemedi; gerçek veriyle Demo'da ölçülecek.
- Kullanıcıda yapılacaklar: `KURULUM.md` kabul kontrolü (8 adım), yedekten geri yükleme denemesi, Demo ekranlarının kontrolü.

## Onay öncesi inceleme

Tüm kod incelendi; 1 kritik ve 5 uyarı bulgusu ile 2 bilgi bulgusu düzeltildi, testlerle ve mutasyon kontrolüyle doğrulandı.
Ayrıntı: `inceleme-raporu.md`. Test sayıları yukarıda inceleme düzeltmelerinden sonraki hâlidir.
