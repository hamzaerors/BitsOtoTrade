// Geriye dönük test işlem grafiği (T26): 5 dakikalık mumlar, hacim, alış/satış işaretleri; bir işleme yakınlaşma.
// Lightweight Charts standalone betiği index.html'de yüklenir (window.LightweightCharts).
// Zaman ekseni İstanbul saatini göstersin diye zamanlar +3 saat kaydırılır (İstanbul sabit UTC+3, yaz saati yok).
const grafikler = new Map();
const KAYMA = 3 * 3600;

function zaman(t) { return Math.floor(new Date(t).getTime() / 1000) + KAYMA; }

export function ciz(kimlik, veri) {
  const kap = document.getElementById(kimlik);
  if (!kap) return;
  yokEt(kimlik);
  const LC = window.LightweightCharts;
  const koyu = !!veri.koyu;
  const tr = new Intl.NumberFormat('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  const grafik = LC.createChart(kap, {
    autoSize: true,
    layout: { background: { color: 'transparent' }, textColor: koyu ? '#ddd' : '#333', attributionLogo: true },
    grid: { vertLines: { color: '#8882' }, horzLines: { color: '#8882' } },
    timeScale: { timeVisible: true, secondsVisible: false },
    localization: { locale: 'tr-TR', priceFormatter: p => tr.format(p) },
  });
  const mum = grafik.addSeries(LC.CandlestickSeries, { upColor: '#26a69a', downColor: '#ef5350', wickUpColor: '#26a69a', wickDownColor: '#ef5350', borderVisible: false, priceLineVisible: false });
  mum.setData(veri.mumlar.map(m => ({ time: zaman(m.baslangic), open: m.acilis, high: m.enYuksek, low: m.enDusuk, close: m.kapanis })));
  const hacim = grafik.addSeries(LC.HistogramSeries, { priceFormat: { type: 'volume' }, priceScaleId: 'hacim', priceLineVisible: false, lastValueVisible: false });
  hacim.priceScale().applyOptions({ scaleMargins: { top: 0.82, bottom: 0 } });
  hacim.setData(veri.mumlar.map(m => ({ time: zaman(m.baslangic), value: m.hacim, color: m.kapanis >= m.acilis ? '#26a69a55' : '#ef535055' })));
  LC.createSeriesMarkers(mum, veri.isaretler.map(i => ({ time: zaman(i.zaman), position: i.konum, color: i.renk, shape: i.sekil, text: i.metin })));
  grafik.timeScale().fitContent();
  grafikler.set(kimlik, { grafik, mum, cizgiler: [] });
}

/// Bir işleme yakınlaşır: alıştan 3 saat önce – satıştan 2 saat sonra; alış ve satış fiyatları kesikli çizgi.
export function odakla(kimlik, alis, satis, alisFiyati, satisFiyati) {
  const g = grafikler.get(kimlik);
  if (!g) return;
  cizgileriSil(g);
  g.cizgiler = [
    g.mum.createPriceLine({ price: alisFiyati, color: '#089981', lineStyle: 2, lineWidth: 1, title: 'alış' }),
    g.mum.createPriceLine({ price: satisFiyati, color: '#e1353f', lineStyle: 2, lineWidth: 1, title: 'satış' }),
  ];
  g.grafik.timeScale().setVisibleRange({ from: zaman(alis) - 3 * 3600, to: zaman(satis) + 2 * 3600 });
}

export function tumu(kimlik) {
  const g = grafikler.get(kimlik);
  if (!g) return;
  cizgileriSil(g);
  g.grafik.timeScale().fitContent();
}

function cizgileriSil(g) {
  g.cizgiler.forEach(c => g.mum.removePriceLine(c));
  g.cizgiler = [];
}

export function yokEt(kimlik) {
  const g = grafikler.get(kimlik);
  if (g) { g.grafik.remove(); grafikler.delete(kimlik); }
}
