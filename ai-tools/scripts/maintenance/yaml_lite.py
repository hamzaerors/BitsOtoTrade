"""registry.yaml için küçük YAML okuyucu (yalnız standart kütüphane).

Desteklenen alt küme (bu projede kullanılan):
  - girintiyle iç içe eşlemeler:      anahtar:\n  alt: değer
  - blok liste:                        anahtar:\n  - öğe
  - satır içi liste:                   anahtar: [a, b, c]   (birden çok satıra yayılabilir)
  - düz, tek ya da çift tırnaklı skalerler; # yorumları
Desteklenmeyen bir yapı görülürse YamlHatasi fırlatılır; sessizce yanlış okumaz.
"""
from __future__ import annotations

import re


class YamlHatasi(ValueError):
    pass


def _skaler(metin: str) -> object:
    metin = metin.strip()
    if len(metin) >= 2 and metin[0] == metin[-1] and metin[0] in "'\"":
        return metin[1:-1]
    if metin in ("true", "false"):
        return metin == "true"
    if re.fullmatch(r"-?\d+", metin):
        return int(metin)
    return metin


def _yorumsuz(satir: str) -> str:
    tirnak = None
    for i, c in enumerate(satir):
        if c in "'\"":
            tirnak = None if tirnak == c else (c if tirnak is None else tirnak)
        elif c == "#" and tirnak is None and (i == 0 or satir[i - 1] in " \t"):
            return satir[:i].rstrip()
    return satir.rstrip()


def _satir_ici_liste(metin: str) -> list[object]:
    ic = metin.strip()[1:-1].strip()
    return [] if not ic else [_skaler(p) for p in ic.split(",") if p.strip()]


def yukle(metin: str) -> dict[str, object]:
    # Satır içi listeleri tek satıra katla.
    satirlar: list[tuple[int, str, int]] = []
    ham = metin.splitlines()
    i = 0
    while i < len(ham):
        s = _yorumsuz(ham[i])
        no = i + 1
        if s.strip():
            if "[" in s and s.count("[") > s.count("]"):
                while s.count("[") > s.count("]"):
                    i += 1
                    if i >= len(ham):
                        raise YamlHatasi(f"satır {no}: kapanmayan '['")
                    s += " " + _yorumsuz(ham[i]).strip()
            if "\t" in s[: len(s) - len(s.lstrip())]:
                raise YamlHatasi(f"satır {no}: girintide sekme kullanılamaz")
            satirlar.append((len(s) - len(s.lstrip(" ")), s.strip(), no))
        i += 1

    konum = 0

    def blok(girinti: int) -> object:
        nonlocal konum
        if konum >= len(satirlar):
            return None
        if satirlar[konum][1].startswith("- "):
            liste: list[object] = []
            while konum < len(satirlar) and satirlar[konum][0] == girinti and satirlar[konum][1].startswith("- "):
                deger = satirlar[konum][1][2:].strip()
                konum += 1
                if ":" in deger and not deger.startswith(("'", '"', "[")):
                    raise YamlHatasi(f"satır {satirlar[konum - 1][2]}: liste içinde eşleme desteklenmiyor")
                liste.append(_satir_ici_liste(deger) if deger.startswith("[") else _skaler(deger))
            return liste
        harita: dict[str, object] = {}
        while konum < len(satirlar) and satirlar[konum][0] == girinti:
            _, s, no = satirlar[konum]
            m = re.match(r"^([^:]+?):(?:\s+(.*))?$", s)
            if not m:
                raise YamlHatasi(f"satır {no}: 'anahtar: değer' bekleniyordu: {s}")
            anahtar, deger = _skaler(m.group(1)), (m.group(2) or "").strip()
            konum += 1
            if anahtar in harita:
                raise YamlHatasi(f"satır {no}: tekrar eden anahtar: {anahtar}")
            if deger:
                harita[str(anahtar)] = _satir_ici_liste(deger) if deger.startswith("[") else _skaler(deger)
            elif konum < len(satirlar) and satirlar[konum][0] > girinti:
                harita[str(anahtar)] = blok(satirlar[konum][0])
            elif konum < len(satirlar) and satirlar[konum][0] == girinti and satirlar[konum][1].startswith("- "):
                harita[str(anahtar)] = blok(girinti)
            else:
                harita[str(anahtar)] = None
        return harita

    sonuc = blok(0) if satirlar else {}
    if konum != len(satirlar):
        raise YamlHatasi(f"satır {satirlar[konum][2]}: beklenmeyen girinti")
    if not isinstance(sonuc, dict):
        raise YamlHatasi("kök bir eşleme olmalı")
    return sonuc
