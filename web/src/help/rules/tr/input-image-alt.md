---
title: Görsel düğmelere ne yaptıklarını söyleyen bir alternatif metin verin
criteria: 1.1.1, 4.1.2
---

## Ne anlama geliyor

Bir `<input type="image">` öğesinin alternatif metni yok. Bu tür bir giriş, bir resimle çizilmiş gönderme düğmesidir; dolayısıyla tek etiketi o resimdir. `alt` özniteliği (ya da `aria-label` veya `aria-labelledby`) olmadan yardımcı teknolojinin söyleyebileceği tek şey "düğme"dir ya da resmin dosya adını okur.

Görsel bir düğme gibi çalıştığı için alternatif metin resmi değil, eylemi anlatmalıdır. Büyüteç simgesi "Büyüteç" olarak değil, "Ara" olarak okunmalıdır.

Denetim eksik ya da boş bir alternatif metni bulabilir. Metnin düğmenin gerçekte yaptığı işle örtüşüp örtüşmediğine karar veremez; bunu bir kişinin gözden geçirmesi gerekir.

## Kimleri etkiliyor

- Ekran okuyucu ya da braille ekran kullanan görme engelli ve az gören kişiler.
- Düğmeyi etkinleştirmek için söyleyecekleri bir ada ihtiyaç duyan sesle kontrol kullanıcıları.
- Görselleri kapalı olarak gezinen ya da görselleri yüklenmeyen ve aksi hâlde boş bir kontrol görecek olanlar.
- Açık bir eylem sözcüğünden yararlanan bilişsel engelli kişiler.

## Nasıl düzeltilir

1. Her `<input type="image">` öğesine bir `alt` özniteliği ekleyin.
2. Düğmenin yaptığı eylemi yazın: "Ara", "Oturum aç", "Ödemeye geç".
3. Resimde metin varsa o metni `alt` içine de yazın.
4. `alt=""` kullanmayın. Süs amaçlı bir görselin aksine, görsel düğme bir kontrol olduğu için her zaman bir ada ihtiyaç duyar.
5. İçinde bir `<img>` ya da satır içi SVG bulunan bir `<button type="submit">` kullanmayı düşünün; biçimlendirmesi ve etiketlemesi daha kolaydır.

## Örnekler

```html incorrect
<form action="/search">
  <input type="search" name="q" aria-label="Arama terimleri">
  <input type="image" src="/icons/magnifier.svg">
</form>
```

```html correct
<form action="/search">
  <input type="search" name="q" aria-label="Arama terimleri">
  <input type="image" src="/icons/magnifier.svg" alt="Ara">
</form>
```
