// Hisse grafiği: mumlar + EMA 50/100/200, hacim, RSI ve MACD bölmeleri, formasyon ve uyarı işaretleri.
// Lightweight Charts standalone betiği index.html'de yüklenir (window.LightweightCharts).
const grafikler = new Map();

function zaman(t) { return Math.floor(new Date(t).getTime() / 1000); }

export function ciz(kimlik, veri) {
  const kap = document.getElementById(kimlik);
  if (!kap) return;
  yokEt(kimlik);
  const LC = window.LightweightCharts;
  const koyu = window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches;
  const grafik = LC.createChart(kap, {
    autoSize: true,
    layout: { background: { color: 'transparent' }, textColor: koyu ? '#ddd' : '#333', attributionLogo: true, panes: { separatorColor: '#8884' } },
    grid: { vertLines: { color: '#8882' }, horzLines: { color: '#8882' } },
    timeScale: { timeVisible: veri.dilim !== '1g', secondsVisible: false },
    localization: { locale: 'tr-TR', timeFormatter: t => new Date(t * 1000).toLocaleString('tr-TR', { timeZone: 'Europe/Istanbul', dateStyle: 'short', timeStyle: veri.dilim === '1g' ? undefined : 'short' }) },
  });

  const mum = grafik.addSeries(LC.CandlestickSeries, { upColor: '#26a69a', downColor: '#ef5350', wickUpColor: '#26a69a', wickDownColor: '#ef5350', borderVisible: false });
  mum.setData(veri.mumlar.map(m => ({ time: zaman(m.baslangic), open: m.acilis, high: m.enYuksek, low: m.enDusuk, close: m.kapanis })));

  const hacim = grafik.addSeries(LC.HistogramSeries, { priceFormat: { type: 'volume' }, priceScaleId: 'hacim' });
  hacim.priceScale().applyOptions({ scaleMargins: { top: 0.8, bottom: 0 } });
  hacim.setData(veri.mumlar.map(m => ({ time: zaman(m.baslangic), value: m.hacim, color: m.kapanis >= m.acilis ? '#26a69a66' : '#ef535066' })));

  const g = veri.gostergeler;
  const cizgi = (dizi, renk, ad, bolme) => {
    const s = grafik.addSeries(LC.LineSeries, { color: renk, lineWidth: 1, title: ad, priceLineVisible: false, lastValueVisible: false }, bolme ?? 0);
    s.setData(g.zamanlar.map((t, i) => dizi[i] == null ? null : ({ time: zaman(t), value: dizi[i] })).filter(x => x));
    return s;
  };
  if (g) {
    cizgi(g.ema50, '#f9a825', 'EMA 50');
    cizgi(g.ema100, '#8e24aa', 'EMA 100');
    cizgi(g.ema200, '#1e88e5', 'EMA 200');
    const rsi = cizgi(g.rsi, '#7e57c2', 'RSI 14', 1);
    rsi.createPriceLine({ price: 70, color: '#ef5350', lineStyle: 2, lineWidth: 1, axisLabelVisible: false });
    rsi.createPriceLine({ price: 30, color: '#26a69a', lineStyle: 2, lineWidth: 1, axisLabelVisible: false });
    const hist = grafik.addSeries(LC.HistogramSeries, { title: 'MACD hist.', priceLineVisible: false, lastValueVisible: false }, 2);
    hist.setData(g.zamanlar.map((t, i) => g.histogram[i] == null ? null : ({ time: zaman(t), value: g.histogram[i], color: g.histogram[i] >= 0 ? '#26a69a' : '#ef5350' })).filter(x => x));
    cizgi(g.macd, '#1e88e5', 'MACD', 2);
    cizgi(g.sinyal, '#fb8c00', 'Sinyal', 2);
    const bolmeler = grafik.panes();
    if (bolmeler.length >= 3) { bolmeler[0].setHeight(320); bolmeler[1].setHeight(90); bolmeler[2].setHeight(90); }
  }

  // Formasyon noktaları ve uyarılar mumların üstüne işaretlenir (G-08).
  const isaretler = [];
  for (const f of veri.formasyonlar) {
    // Formasyon noktaları yazısız küçük daire; ad yalnız tamamlanma okunda (etiketler üst üste binmesin).
    for (const n of f.noktalar) isaretler.push({ time: zaman(n.zaman), position: f.yon === 'al' ? 'belowBar' : 'aboveBar', color: '#9e9e9e', shape: 'circle', size: 0.5 });
    isaretler.push({ time: zaman(f.tamamlanma), position: f.yon === 'al' ? 'belowBar' : 'aboveBar', color: f.yon === 'al' ? '#2e7d32' : '#c62828', shape: f.yon === 'al' ? 'arrowUp' : 'arrowDown', text: f.tur });
  }
  for (const u of veri.uyarilar) {
    isaretler.push({ time: zaman(u.mumBaslangici), position: u.yon === 'al' ? 'belowBar' : 'aboveBar', color: u.yon === 'al' ? '#1b5e20' : '#b71c1c', shape: 'square', text: `${u.yon.toUpperCase()} ${Math.round(u.puan)}` });
  }
  const sinir = new Set(veri.mumlar.map(m => zaman(m.baslangic)));
  isaretler.sort((a, b) => a.time - b.time);
  LC.createSeriesMarkers(mum, isaretler.filter(i => sinir.has(i.time)));

  grafik.timeScale().fitContent();
  grafikler.set(kimlik, grafik);
}

export function yokEt(kimlik) {
  const g = grafikler.get(kimlik);
  if (g) { g.remove(); grafikler.delete(kimlik); }
}
