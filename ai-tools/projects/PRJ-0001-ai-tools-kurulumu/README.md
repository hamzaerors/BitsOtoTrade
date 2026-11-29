# ai-tools kurulumu

## Proje Hafızası
- ID: `PRJ-0001` | Ana Task: `KB-0001` | Durum: `in-progress` | Öncelik: `P1` | Workstream: `knowledge`
- Created / Updated: `2026-11-29 16:20` / `2026-11-29 17:40`. Owner: `project-planner`
- İlerleme: `Tasks: 4/9`
- 2026-11-29: Aşama 1–6 yazıldı ve yama olarak teslim edildi (16cb579 … 595188a). Aşama 4 kullanıcının bilgisayarında testlerle doğrulandı.
- 2026-11-29: KB-0002 ile açık soru kararları işlendi (9d3b450). İlerleme panosu eklendi.

## Hedef
AI ajanının bu projede nasıl çalışacağını belirleyen `ai-tools/` yapısını "AI Tools Kurulum Rehberi"ne göre, BitsOtoTrade'e uyarlayarak kurmak.

## Kapsam
Aşama 1–6 (`knowledge/tools/ai-tools-kurulum-rehberi.md` §11), kararların işlenmesi, ilerleme panosu.

## Kapsam Dışı
Aşama 7 (çok oturumlu çalışma), ürün kodu.

## Bağlı Gereksinimler
- N-06, N-09, N-10 (izlenebilirlik, test edilebilirlik, kalite)

## Stratejik Hizalama
- Sonuç: `Go` (K-004)

## Uygulama Task Listesi
- [x] T01 Aşama 1: iskelet ve giriş zinciri -> Rol: architect -> Skill: bitsoto-plan -> Kontrol: dosyalar mevcut
- [x] T02 Aşama 2: kurallar ve roller -> Rol: architect -> Kontrol: üst veri ve bağlantı denetimi
- [x] T03 Aşama 3: skill'ler, registry, setup.ps1 -> Rol: devops-engineer -> Kontrol: registry tutarlılığı
- [x] T04 Aşama 4: bilgi tabanı ve kb betikleri -> Rol: architect -> Kontrol: kb testleri, kb-audit
- [ ] T05 Aşama 5: strateji, backlog, projeler -> Kontrol: kullanıcıda ağaç değeri
- [ ] T06 Aşama 6: validator, testler, pre-commit -> Kontrol: kullanıcıda validator ve testler
- [ ] T07 KB-0002: açık soru kararları -> Kontrol: kullanıcıda ağaç değeri
- [ ] T08 İlerleme panosu -> Kontrol: pano testleri, kullanıcı görsel onayı
- [ ] T09 Git kapanışı -> Kontrol: tüm yamalar kullanıcıda, ağaç değerleri eşleşti

## Durum Ledger
| # | Alt madde | Ön koşul | Kabul kriteri / doğrulama | Risk | A | T | K | D |
|---|---|---|---|---|---|---|---|---|
| T01 | Aşama 1: iskelet ve giriş zinciri | - | Dosyalar kullanıcının deposunda (Aşama 4 yaması bunun üstüne uygulandı) | Düşük | [x] | [x] | [x] | [x] |
| T02 | Aşama 2: kurallar ve roller | T01 | Üst veri ve INDEX denetimi temiz; kullanıcıda uygulandı | Düşük | [x] | [x] | [x] | [x] |
| T03 | Aşama 3: skill'ler, registry, setup.ps1 | T02 | Registry tutarlılığı temiz; kullanıcıda uygulandı | Düşük | [x] | [x] | [x] | [x] |
| T04 | Aşama 4: bilgi tabanı ve kb betikleri | T03 | Kullanıcıda `py -3 -m unittest` geçti | Düşük | [x] | [x] | [x] | [x] |
| T05 | Aşama 5: strateji, backlog, projeler | T04 | Kullanıcıda ağaç `aaa89bed…`, 22 test | Düşük | [x] | [x] | [x] | [ ] |
| T06 | Aşama 6: validator, testler, pre-commit | T05 | Kullanıcıda ağaç `b39bc8dd…`, validator 0 hata, 38 test, pre-commit Windows'ta çalışıyor | Orta | [x] | [x] | [x] | [ ] |
| T07 | KB-0002: açık soru kararları işlendi | T06 | Kullanıcıda ağaç `ec31fc57…` | Düşük | [x] | [x] | [x] | [ ] |
| T08 | İlerleme panosu (build_pano.py + görünüm) | T07 | Pano testleri geçer; kullanıcı görünümü onaylar | Düşük | [x] | [x] | [x] | [ ] |
| T09 | Git kapanışı: commit-only, tüm yamalar kullanıcıda | T01-T08 | Kullanıcı `git log` ve ağaç değerleri eşleşti | Düşük | [x] | [x] | [ ] | [ ] |
| T10 | (ertelendi) Aşama 7: çok oturumlu çalışma | - | Kullanıcı isteyene kadar kurulmaz (K-004) | Düşük | [ ] | [ ] | [ ] | [ ] |

## D Kanıt Planı
| Task | D-Min (zorunlu) | D-Plus önerisi | D-Plus kararı |
|---|---|---|---|
| T05–T08 | Kullanıcının bilgisayarında `git rev-parse "HEAD^{tree}"` beklenenle aynı ve testler geçti | — | — |

## Riskler ve Açık Sorular
- Windows'a özgü yollar (junction, pre-commit, DPAPI) yalnız kullanıcının bilgisayarında doğrulanabilir.
