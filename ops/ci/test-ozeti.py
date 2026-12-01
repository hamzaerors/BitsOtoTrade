"""TRX test sonuçlarını özetler. --atlanan-yasak: atlanan test varsa hata (kırmızı çizgi 8: atlama geçti sayılmaz)."""
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

NS = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}


def main() -> int:
    klasor = Path(sys.argv[1])
    yasak = "--atlanan-yasak" in sys.argv
    toplam = {"total": 0, "passed": 0, "failed": 0, "notExecuted": 0}
    for trx in sorted(klasor.rglob("*.trx")):
        sayac = ET.parse(trx).getroot().find("t:ResultSummary/t:Counters", NS)
        if sayac is None:
            continue
        for k in toplam:
            toplam[k] += int(sayac.get(k, "0"))
    print(f"Toplam {toplam['total']}, geçti {toplam['passed']}, kaldı {toplam['failed']}, atlandı {toplam['notExecuted']}")
    if toplam["total"] == 0:
        print("Hiç test sonucu bulunamadı.", file=sys.stderr)
        return 1
    if toplam["failed"] or (yasak and toplam["notExecuted"]):
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
