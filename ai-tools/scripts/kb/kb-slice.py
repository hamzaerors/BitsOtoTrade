#!/usr/bin/env python3
"""INDEX tablosundan tek satır ya da tek bölüm seçer; INDEX'in tamamını bağlama yüklemeyi önler.

Kullanım (repo kökünde):
  py -3 ai-tools/scripts/kb/kb-slice.py --base . --path ai-tools/knowledge/INDEX.md --heading Routing --list-rows --summary-json
  py -3 ai-tools/scripts/kb/kb-slice.py --base . --path ai-tools/knowledge/INDEX.md --heading Routing --row architecture-overview
  py -3 ai-tools/scripts/kb/kb-slice.py --base . --path ai-tools/rules/INDEX.md --heading Roller --row backend-specialist
  py -3 ai-tools/scripts/kb/kb-slice.py --base . --path ai-tools/rules/INDEX.md --heading "Severity Sözlüğü" --section

Çıkış kodları: 0 bulundu · 2 dosya/başlık/satır yok · 3 birden çok eşleşme · 4 hatalı kullanım.
Eşleşme yoksa ya da birden çoksa tam INDEX'e düşülmez; ajan durur ve eksiği raporlar.
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

from kb_common import bolum, kimlik, konsolu_hazirla, oku, tablo


def main(argv: list[str] | None = None) -> int:
    konsolu_hazirla()
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--base", default=".", help="Repo kökü")
    ap.add_argument("--path", required=True, help="INDEX dosyası (repo köküne göre)")
    ap.add_argument("--heading", required=True, help="Tablonun bulunduğu başlık metni, örn. Routing")
    secim = ap.add_mutually_exclusive_group(required=True)
    secim.add_argument("--list-rows", action="store_true", help="Satır kimliklerini listeler")
    secim.add_argument("--row", help="Tek satırı döndürür (ilk sütun değeri)")
    secim.add_argument("--section", action="store_true", help="Başlığın altındaki bölümü olduğu gibi döndürür")
    ap.add_argument("--summary-json", action="store_true", help="--list-rows çıktısını JSON verir")
    a = ap.parse_args(argv)

    if a.summary_json and not a.list_rows:
        print("HATA: --summary-json yalnız --list-rows ile kullanılır.", file=sys.stderr)
        return 4

    dosya = Path(a.base) / a.path
    if not dosya.is_file():
        print(f"YOK: {a.path} bulunamadı.", file=sys.stderr)
        return 2
    metin = bolum(oku(dosya), a.heading)
    if metin is None:
        print(f"YOK: {a.path} içinde '## {a.heading}' başlığı yok.", file=sys.stderr)
        return 2

    if a.section:
        print(metin)
        return 0

    basliklar, satirlar = tablo(metin)
    if not basliklar:
        print(f"YOK: '{a.heading}' altında tablo yok.", file=sys.stderr)
        return 2

    if a.list_rows:
        ozet = [{"id": kimlik(s[0]), "niyet": s[1] if len(s) > 1 else ""} for s in satirlar]
        if a.summary_json:
            print(json.dumps({"path": a.path, "heading": a.heading, "columns": basliklar, "rows": ozet}, ensure_ascii=False, indent=1))
        else:
            for o in ozet:
                print(f"{o['id']}\t{o['niyet']}")
        return 0

    eslesen = [s for s in satirlar if kimlik(s[0]) == a.row.strip()]
    if not eslesen:
        print(f"YOK: '{a.row}' satırı yok. Tam INDEX'e düşme; eksiği raporla. Mevcut: "
              + ", ".join(kimlik(s[0]) for s in satirlar), file=sys.stderr)
        return 2
    if len(eslesen) > 1:
        print(f"BİRDEN ÇOK: '{a.row}' {len(eslesen)} satırda geçiyor; INDEX düzeltilmeli.", file=sys.stderr)
        return 3
    for b, h in zip(basliklar, eslesen[0]):
        print(f"{b}: {h}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
