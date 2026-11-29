# Delivery Flow

## Yama teslimi (bulut oturumu)

Bulut oturumu kullanıcının `C:\Özel Projeler\BitsOtoTrade` klasörüne yazamaz. İş, yama dosyasıyla teslim edilir.

1. Teslim edilecek commit'ler iş dalında hazır; `bitsoto-verify` makbuzu var.
2. Taban: kullanıcının bilgisayarındaki son commit (önceki teslimin son SHA'sı). Emin değilsen kullanıcıdan `git log --oneline -3` iste.
3. `git format-patch <taban>..HEAD --stdout > <PROJE>-<task-id>.patch`
4. Yamayı tabanın üstünde temiz bir kopyada `git am` ile dene; sonuç ağacı birebir aynı olmalı.
5. Teslim mesajı: dosya adı, taban SHA, uygulama komutu (`git am "$env:USERPROFILE\Downloads\<dosya>"`), beklenen `git log` ilk satırı, beklenen test sayısı (toplam/atlanan).
6. Kullanıcının çıktısı beklenenle eşleşmeden sonraki işe geçme. Eşleşmiyorsa tahmin yürütme; `git log`, `git status`, dal ve test çıktısını iste.

## Birleştirme

Yalnız kullanıcı "birleştir" dediğinde.

1. Makbuz geçerli; iş dalı temiz.
2. `git switch main` ve `git merge --ff-only <dal>`. Fast-forward değilse dur, kullanıcıya sor.
3. `dotnet build` + `dotnet test` `main` üzerinde.
4. Push yalnız kullanıcı ayrıca "push" derse.
5. Defter: `closure=closed`; dal silme kullanıcıya sorulur.
