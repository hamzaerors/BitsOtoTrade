// Sunucudan alınan dosyayı tarayıcıda indirir (dışa aktarma). Veri base64 olarak gelir.
export function indir(ad, base64, tur) {
  const ikili = atob(base64);
  const baytlar = Uint8Array.from(ikili, c => c.charCodeAt(0));
  const url = URL.createObjectURL(new Blob([baytlar], { type: tur }));
  const a = document.createElement('a');
  a.href = url; a.download = ad; document.body.appendChild(a); a.click(); a.remove();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}
