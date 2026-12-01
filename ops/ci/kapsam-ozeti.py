"""Cobertura kapsam dosyalarını birleştirip proje başına satır kapsamını Markdown tablo olarak yazar (CI iş özeti).

Birden çok test projesi aynı derlemeyi ölçer; satırlar (dosya, satır no) anahtarıyla birleştirilir: bir satır herhangi bir
raporda çalıştıysa kapsanmış sayılır (çift sayım yok).
"""
import sys
import xml.etree.ElementTree as ET
from collections import defaultdict
from pathlib import Path


def main() -> int:
    satirlar: dict[str, dict[tuple[str, str], bool]] = defaultdict(dict)  # paket -> (dosya, satır) -> kapsandı mı
    for dosya in sorted(Path(sys.argv[1]).rglob("coverage.cobertura.xml")):
        for paket in ET.parse(dosya).getroot().iter("package"):
            ad = paket.get("name", "?")
            for sinif in paket.iter("class"):
                kaynak = sinif.get("filename", "?")
                for s in sinif.iter("line"):
                    anahtar = (kaynak, s.get("number", "0"))
                    satirlar[ad][anahtar] = satirlar[ad].get(anahtar, False) or int(s.get("hits", "0")) > 0
    if not satirlar:
        print("Kapsam verisi bulunamadı.")
        return 0
    print("| Proje | Satır kapsamı |\n|---|---|")
    kapsanan = toplam = 0
    for ad, s in sorted(satirlar.items()):
        k, t = sum(s.values()), len(s)
        print(f"| {ad} | %{100 * k / t:.1f} ({k}/{t}) |")
        kapsanan += k
        toplam += t
    print(f"| **Toplam** | **%{100 * kapsanan / toplam:.1f}** ({kapsanan}/{toplam}) |")
    return 0


if __name__ == "__main__":
    sys.exit(main())
