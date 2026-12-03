---
title: Rolün gerektirdiği durumları ve özellikleri ekleyin
criteria: 4.1.2
---

## Ne anlama geliyor

Bir öğenin `role` değeri, çalışmak için belirli ARIA durumlarına ya da özelliklerine ihtiyaç duyuyor ve bunlardan en az biri eksik. Örneğin `role="checkbox"` ve `role="switch"` için `aria-checked`, `role="slider"` için `aria-valuenow`, `role="combobox"` için `aria-expanded` gerekir. `<input type="checkbox">` gibi yerleşik öğeler bu bilgiyi kendiliğinden sağlar; `<div>` ya da `<span>` ile yapılan özel bileşenler ise bunu kodda vermek zorundadır.

Gerekli öznitelik olmadan yardımcı teknoloji bileşenin o anki durumunu bildiremez. Ekran okuyucu işaretli olup olmadığını söylemeden "onay kutusu" ya da değer vermeden "kaydırıcı" diyebilir; kullanıcı da kontrolün hangi durumda olduğunu ya da yaptığı işlemin bir şeyi değiştirip değiştirmediğini anlayamaz.

Denetim eksik öznitelikleri bulur. Verdiğiniz değerlerin kullanıcı etkileşimi sırasında güncel tutulup tutulmadığını anlayamaz; bunun yine test edilmesi gerekir.

## Kimleri etkiliyor

- Bir kontrolün açık mı kapalı mı, genişletilmiş mi daraltılmış mı olduğunu ya da hangi değeri taşıdığını duymayan ekran okuyucu kullanıcıları.
- Aynı durum bilgisini kaybeden braille ekran kullanıcıları.
- Araçları kontrolü yanlış tanımlayabilen sesle kontrol ve anahtar cihazı kullanıcıları.

## Nasıl düzeltilir

1. Mümkünse bunun yerine yerleşik öğeyi kullanın: `<input type="checkbox">`, `<input type="range">` ya da `<select>`. O zaman durumu tarayıcı sizin yerinize yönetir.
2. Özel bileşeni koruyacaksanız gerekli her özniteliği geçerli bir başlangıç değeriyle ekleyin; örneğin `aria-checked="false"`.
3. Durum fareyle, klavyeyle ya da dokunmayla her değiştiğinde özniteliği betikle güncelleyin.
4. `role` değerinin istediğiniz rol olduğundan emin olun. Gerekli bir öznitelik bileşeniniz için anlamsızsa bileşenin başka bir role ihtiyacı olabilir.
5. Durumun okunduğunu ve kontrolü kullandığınızda değiştiğini doğrulamak için bileşeni bir ekran okuyucuyla deneyin.

## Örnekler

```html incorrect
<div role="checkbox" tabindex="0">Yeni sürümleri bana e-postayla bildirin</div>
<div role="combobox" tabindex="0" aria-controls="city-list">Şehir seçin</div>
```

```html correct
<div role="checkbox" tabindex="0" aria-checked="false">Yeni sürümleri bana e-postayla bildirin</div>
<div role="combobox" tabindex="0" aria-controls="city-list" aria-expanded="false">Şehir seçin</div>
```
