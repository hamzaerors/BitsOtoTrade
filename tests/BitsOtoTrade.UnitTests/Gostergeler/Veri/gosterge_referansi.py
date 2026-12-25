#!/usr/bin/env python3
"""Gösterge testleri için bağımsız referans değerler üretir (TA-Lib 0.8.x).

Kullanım (repo kökünde): py -3 tests/BitsOtoTrade.UnitTests/Gostergeler/Veri/gosterge_referansi.py
Gereken: pip install TA-Lib numpy (yalnız referansı yeniden üretmek için; testler CSV'yi okur).
Çıktı: tests/BitsOtoTrade.UnitTests/Gostergeler/Veri/referans.csv

Seri sabit tohumla üretilir: ~100 TL civarında, 0,05 TL adımlı fiyatlar ve lot hacimleri.
MACD, TA-Lib'in EMA'sından standart tanımla kurulur (EMA12 − EMA26, sinyal = MACD'nin EMA9'u), çünkü
talib.MACD hızlı EMA'yı yavaşla hizalamak için farklı başlatır; değerler ısınmadan sonra yakınsar.
"""
import csv
import random
from pathlib import Path

import numpy as np
import talib

KOK = Path(__file__).resolve().parents[4]
CIKTI = KOK / "tests/BitsOtoTrade.UnitTests/Gostergeler/Veri/referans.csv"
ADET = 300


def seri():
    r = random.Random(20261129)
    kapanis = 100.0
    satirlar = []
    for _ in range(ADET):
        acilis = kapanis
        kapanis = max(1.0, round((acilis + r.gauss(0.02, 0.9)) / 0.05) * 0.05)
        yuksek = round((max(acilis, kapanis) + abs(r.gauss(0, 0.4))) / 0.05) * 0.05
        dusuk = round((min(acilis, kapanis) - abs(r.gauss(0, 0.4))) / 0.05) * 0.05
        hacim = int(r.lognormvariate(10, 0.5))
        satirlar.append((round(acilis, 2), round(yuksek, 2), round(dusuk, 2), round(kapanis, 2), hacim))
    return satirlar


def main():
    s = seri()
    a, y, d, k = (np.array([x[i] for x in s], dtype=float) for i in range(4))
    h = np.array([x[4] for x in s], dtype=float)
    ema12, ema26 = talib.EMA(k, 12), talib.EMA(k, 26)
    macd = ema12 - ema26
    ilk = int(np.argmax(~np.isnan(macd)))
    sinyal = np.full(ADET, np.nan)
    sinyal[ilk:] = talib.EMA(macd[ilk:], 9)
    hacim_ort = np.full(ADET, np.nan)
    for i in range(20, ADET):
        hacim_ort[i] = h[i - 20:i].mean()
    kolonlar = {
        "ema50": talib.EMA(k, 50), "ema100": talib.EMA(k, 100), "ema200": talib.EMA(k, 200),
        "rsi14": talib.RSI(k, 14), "atr14": talib.ATR(y, d, k, 14),
        "macd": macd, "sinyal": sinyal, "histogram": macd - sinyal, "hacim_ort20": hacim_ort,
        "adx14": talib.ADX(y, d, k, 14), "arti_di14": talib.PLUS_DI(y, d, k, 14), "eksi_di14": talib.MINUS_DI(y, d, k, 14),
    }
    CIKTI.parent.mkdir(parents=True, exist_ok=True)
    with CIKTI.open("w", newline="", encoding="utf-8") as f:
        w = csv.writer(f)
        w.writerow(["acilis", "yuksek", "dusuk", "kapanis", "hacim", *kolonlar])
        for i, (ac, yu, du, ka, ha) in enumerate(s):
            w.writerow([f"{ac:.2f}", f"{yu:.2f}", f"{du:.2f}", f"{ka:.2f}", ha,
                        *("" if np.isnan(v[i]) else f"{v[i]:.10f}" for v in kolonlar.values())])
    print(f"{CIKTI.relative_to(KOK)}: {ADET} satır, TA-Lib {talib.__version__}")


if __name__ == "__main__":
    main()
