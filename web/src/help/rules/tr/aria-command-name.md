---
title: Özel düğmelere, bağlantılara ve menü öğelerine ad verin
criteria: 4.1.2
---

## Ne anlama geliyor

`role="button"`, `role="link"` ya da `role="menuitem"` taşıyan bir öğenin erişilebilir adı yok. Bunlar `<div>` ya da `<span>` gibi öğelerle yapılmış özel kontrollerdir. Yerleşik düğme ya da bağlantı olmadıkları için adlarını yalnızca metin içeriklerinden, `aria-label`, `aria-labelledby` ya da `title` özniteliğinden alabilirler; burada bunların hiçbiri kullanılabilir bir ad vermiyor.

Sık görülen bir neden, yalnızca simgeden oluşan kontrollerdir: görünen içerik bir SVG ya da simge yazı tipindeki bir karakterdir, bu yüzden yardımcı teknolojinin okuyabileceği bir metin yoktur. Ekran okuyucu yalnızca "düğme" ya da "bağlantı" der ve kullanıcı kontrolün ne yaptığını tahmin etmek zorunda kalır.

Denetim, adı olmayan bir kontrolü bulabilir. Bulduğu bir adın açık ve doğru olup olmadığını anlayamaz; buna yine bir kişinin bakması gerekir.

## Kimleri etkiliyor

- Rolü duyan ama kontrolün ne yaptığına dair hiçbir ipucu almayan ekran okuyucu kullanıcıları.
- Adını söyleyemedikleri bir kontrolü etkinleştiremeyen sesle kontrol kullanıcıları.
- Sayfada dolaşmak için tarayıcının ya da yardımcı teknolojinin bağlantı ve düğme listesini kullanan kişiler.

## Nasıl düzeltilir

1. Mümkünse özel kontrolün yerine yerleşik bir `<button>` ya da `<a href>` kullanın. Bunlar klavye desteğini ve doğru rolü kendiliğinden getirir, ama yine de bir ada ihtiyaç duyar.
2. Kontrolün görünür bir metni varsa bunun öğenin içinde gerçek bir metin olduğundan ve yardımcı teknolojiden gizlenmediğinden emin olun.
3. Yalnızca simgeden oluşan bir kontrole ne yaptığını söyleyen bir `aria-label` ekleyin ("Kapat", "Sonraki sayfa") ya da içine görsel olarak gizlenmiş bir metin koyun.
4. Görünür bir etiket başka bir yerde zaten varsa `aria-labelledby` ile ona bağlayın.
5. Süs amaçlı simgenin kendisini `aria-hidden="true"` ile işaretleyin ki gereksiz bilgi eklemesin.
6. Ad olarak simgenin tarifini değil, eylemi ya da hedefi kullanın: "Büyüteç" değil, "Ara".

## Örnekler

```html incorrect
<div role="button" tabindex="0" class="close">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</div>
<span role="link" tabindex="0" data-href="/help"></span>
```

```html correct
<div role="button" tabindex="0" class="close" aria-label="Kapat">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</div>
<span role="link" tabindex="0" data-href="/help">Yardım</span>
```
