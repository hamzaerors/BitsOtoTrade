#!/usr/bin/env python3
"""İlerleme panosunu depodaki kayıtlardan üretir. Veri elle girilmez:

  - proje defterleri (ai-tools/projects/PRJ-*/README.md, "## Durum Ledger" tablosu, A/T/K/D kutuları)
  - açık sorular ve kararlar (ai-tools/strategy/bitsoto-platform/07-open-questions.md)
  - yol haritası (ai-tools/strategy/bitsoto-platform/06-roadmap.md)

Durum kuralı (her defter satırı):
  bitti       T, K ve D işaretli
  dogrulama   K işaretli, D ya da T eksik (iş tamam; kanıt ya da kullanıcı onayı bekleniyor)
  ertelendi   Alt madde "(ertelendi)" ile başlıyor
  gelistirme  diğerleri (henüz yapılmadı ya da karar bekliyor)
Defter yüzdesi = bitti / (toplam - ertelendi).

Kullanım (repo kökünde):
  py -3 ai-tools/scripts/pano/build_pano.py                 # ai-tools/.temp/pano/index.html
  py -3 ai-tools/scripts/pano/build_pano.py --json          # yalnız veri
  py -3 ai-tools/scripts/pano/build_pano.py --cikti pano.html
"""
from __future__ import annotations

import argparse
import json
import re
import subprocess
import sys
from datetime import datetime, timedelta, timezone
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "kb"))
from kb_common import bolum, oku, tablo  # noqa: E402

SABLON = "ai-tools/templates/progress-board/index.html"
VARSAYILAN_CIKTI = "ai-tools/.temp/pano/index.html"
YER = "/*PANO_VERISI*/null"


def kutu(h: str) -> bool:
    return h.strip().lower() in ("[x]", "x", "✓")


def satir_durumu(madde: str, a: bool, t: bool, k: bool, d: bool) -> str:
    if madde.strip().lower().startswith("(ertelendi)"):
        return "ertelendi"
    if t and k and d:
        return "bitti"
    if k:
        return "dogrulama"
    return "gelistirme"


def defter_oku(yol: Path) -> dict | None:
    metin = oku(yol)
    baslik = next((m.group(1).strip() for m in re.finditer(r"^#\s+(.+)$", metin, re.M)), yol.parent.name)
    kimlik = re.match(r"(PRJ-\d+)", yol.parent.name)
    ledger = bolum(metin, "Durum Ledger")
    if ledger is None or kimlik is None:
        return None
    basliklar, satirlar = tablo(ledger)
    try:
        i = {ad: basliklar.index(ad) for ad in ("#", "Alt madde", "Kabul kriteri / doğrulama", "A", "T", "K", "D")}
    except ValueError as e:
        raise SystemExit(f"HATA: {yol}: Durum Ledger sütunu eksik ({e})")
    sonuc = []
    for s in satirlar:
        if len(s) < len(basliklar):
            continue
        madde = s[i["Alt madde"]]
        durum = satir_durumu(madde, *(kutu(s[i[h]]) for h in "ATKD"))
        sonuc.append({"no": s[i["#"]], "madde": re.sub(r"^\(ertelendi\)\s*", "", madde, flags=re.I),
                      "kanit": s[i["Kabul kriteri / doğrulama"]].replace("`", ""), "durum": durum})
    say = {k: sum(1 for s in sonuc if s["durum"] == v) for k, v in
           (("B", "bitti"), ("D", "dogrulama"), ("G", "gelistirme"), ("E", "ertelendi"))}
    etkin = len(sonuc) - say["E"]
    return {"id": kimlik.group(1), "ad": baslik, **say, "yuzde": round(100 * say["B"] / etkin) if etkin else 0,
            "satirlar": sonuc}


def sorular_oku(kok: Path) -> tuple[list[dict], list[dict]]:
    yol = kok / "ai-tools/strategy/bitsoto-platform/07-open-questions.md"
    if not yol.is_file():
        return [], []
    metin = oku(yol)
    _, acik = tablo(bolum(metin, "Açık sorular") or "")
    sorular = []
    for s in acik:
        durum = s[3] if len(s) > 3 else ""
        kucuk = durum.lower()
        rozet, sinif = (("Ertelendi", "r-ertelendi") if "ertelendi" in kucuk else
                        ("Kısmen", "r-dogrulama") if "kısmen" in kucuk else
                        ("Yeni", "r-ertelendi") if kucuk.startswith("yeni") else ("Açık", "r-gelistirme"))
        sorular.append({"id": s[0], "metin": s[1], "durum": durum, "rozet": rozet, "sinif": sinif})
    _, kararlar = tablo(bolum(metin, "Kararlar") or "")
    son = [{"id": s[0], "tarih": s[1], "metin": s[2]} for s in reversed(kararlar)][:6]
    return sorular, son


def yol_oku(kok: Path) -> list[dict]:
    yol = kok / "ai-tools/strategy/bitsoto-platform/06-roadmap.md"
    if not yol.is_file():
        return []
    basliklar, satirlar = tablo(oku(yol))
    if "Aşama" not in basliklar:
        return []
    sonuc = []
    for s in satirlar:
        if s[0].strip() == "0":
            continue  # ai-tools kurulumu: PRJ-0001 defterinde izlenir
        engel = s[4].strip() if len(s) > 4 else ""
        engel = "" if engel in ("—", "-") or engel.startswith("— (") else engel
        etiket = "Ek iş" if s[0].strip() in ("—", "-") else f"Aşama {s[0].strip()}"
        sonuc.append({"asama": etiket, "icerik": s[1], "olcut": s[3] if len(s) > 3 else "", "engel": engel,
                      "rozet": "Engelli" if engel else "Sırada", "sinif": "r-dogrulama" if engel else "r-ertelendi"})
    return sonuc


def git(kok: Path, *a: str) -> str:
    try:
        p = subprocess.run(["git", "-C", str(kok), *a], capture_output=True, text=True, encoding="utf-8")
        return p.stdout.strip() if p.returncode == 0 else "?"
    except FileNotFoundError:
        return "?"


def veri(kok: Path, simdi: datetime | None = None) -> dict:
    defterler = [d for p in sorted((kok / "ai-tools/projects").glob("PRJ-*/README.md")) if (d := defter_oku(p))]
    hepsi = [s for d in defterler for s in d["satirlar"]]
    ozet = {"toplam": len(hepsi), **{k: sum(1 for s in hepsi if s["durum"] == k) for k in ("bitti", "dogrulama", "gelistirme", "ertelendi")}}
    ozet["kod"] = ozet["bitti"] + ozet["dogrulama"]
    sorular, kararlar = sorular_oku(kok)
    durum = git(kok, "status", "--porcelain")
    simdi = simdi or datetime.now(timezone(timedelta(hours=3)))
    return {
        "dal": git(kok, "branch", "--show-current") or "(ayrık HEAD)",
        "head": f"{git(kok, 'log', '-1', '--format=%h %s')}" + (" (commit edilmemiş değişiklik var)" if durum not in ("", "?") else ""),
        "uretim": simdi.strftime("%Y-%m-%d %H:%M") + " (İstanbul)",
        "ozet": ozet, "defterler": defterler, "sorular": sorular, "kararlar": kararlar, "yol": yol_oku(kok),
        "dipnot": "Kaynak: ai-tools/projects/PRJ-*/README.md (Durum Ledger), strategy/bitsoto-platform/06-roadmap.md ve "
                  "07-open-questions.md. Pano bu dosyalardan üretilir; elle düzenlenmez.",
    }


def main(argv: list[str] | None = None) -> int:
    for akis in (sys.stdout, sys.stderr):
        try:
            akis.reconfigure(errors="replace")  # type: ignore[attr-defined]
        except (AttributeError, ValueError):
            pass
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--base", default=".")
    ap.add_argument("--cikti", default=VARSAYILAN_CIKTI)
    ap.add_argument("--json", action="store_true")
    a = ap.parse_args(argv)
    kok = Path(a.base)
    v = veri(kok)
    if a.json:
        print(json.dumps(v, ensure_ascii=False, indent=1))
        return 0
    sablon = oku(kok / SABLON)
    if YER not in sablon:
        print(f"HATA: şablonda {YER} yer tutucusu yok: {SABLON}")
        return 1
    gomulu = json.dumps(v, ensure_ascii=False).replace("</", "<\\/")
    cikti = kok / a.cikti
    cikti.parent.mkdir(parents=True, exist_ok=True)
    cikti.write_text(sablon.replace(YER, gomulu), encoding="utf-8")
    o = v["ozet"]
    print(f"Pano yazıldı: {a.cikti} · {o['toplam']} görev: {o['bitti']} bitti, {o['dogrulama']} doğrulama bekliyor, "
          f"{o['gelistirme']} geliştirme/karar, {o['ertelendi']} ertelendi")
    return 0


if __name__ == "__main__":
    sys.exit(main())
