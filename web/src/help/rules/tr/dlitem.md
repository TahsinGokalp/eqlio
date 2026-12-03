---
title: Terimleri ve açıklamaları bir tanım listesinin içine yerleştirin
criteria: 1.3.1
---

## Ne anlama geliyor

Bir `<dt>` ya da `<dd>` öğesi bir `<dl>` öğesinin içinde değil. Bu öğeler yalnızca bir tanım listesinin parçası olarak anlam taşır: `<dt>` bir terimi adlandırır, `<dd>` de onun açıklamasını ya da değerini verir. Bir `<dl>` dışında geçersizdirler ve tarayıcılar onları liste öğesi olarak sunmaz; böylece her terimle açıklaması arasındaki bağ kaybolur.

Bir terimi ve açıklamasını saran bir `<div>` kullanılabilir, ama yalnızca o `<div>` bir `<dl>` öğesinin doğrudan alt öğesiyse. Bu sorun çoğu zaman bir bileşen `<dt>` ve `<dd>` çiftleri ürettiğinde ve çevrelerindeki `<dl>` eksik olduğunda ya da başka bir öğeyle değiştirildiğinde ortaya çıkar.

Otomatik denetim yanlış yerdeki öğeleri bulur. Bir tanım listesi mi yoksa başka bir şey mi istediğinize karar veremez; bu, içerikle ilgili bir değerlendirmedir.

## Kimleri etkiliyor

- İçeriğin bir liste olduğunu, kaç öğe içerdiğini ya da hangi değerin hangi terime ait olduğunu artık duymayan ekran okuyucu kullanıcıları.
- Aynı yapıyı kaybeden braille ekran kullanıcıları.
- Geçerli koda dayanan, sayfaları yeniden biçimlendiren ya da sadeleştiren araçlar kullanan kişiler.

## Nasıl düzeltilir

1. `<dt>` ve `<dd>` öğelerini bir `<dl>` ile sarın.
2. Bir çifti biçimlendirme amacıyla gruplamak için `<div>` kullanıyorsanız o `<div>` öğesinin doğrudan `<dl>` içinde olduğundan ve yalnızca `<dt>` ve `<dd>` öğeleri içerdiğinden emin olun.
3. Çiftleri ayrı ayrı üreten şablonlara ve bileşenlere bakın; `<dl>` öğesini onları oluşturan üst bileşene ekleyin.
4. İçerik gerçekten bir terim ve açıklama kümesi değilse `<dt>` ve `<dd>` yerine başlıklar ve paragraflar ya da düz bir liste kullanın.

## Örnekler

```html incorrect
<div class="specs">
  <dt>Ağırlık</dt>
  <dd>1,2 kg</dd>
</div>
```

```html correct
<dl class="specs">
  <dt>Ağırlık</dt>
  <dd>1,2 kg</dd>
</dl>
```

```html incorrect
<ul>
  <li><dt>Renk</dt><dd>Orman yeşili</dd></li>
</ul>
```

```html correct
<dl>
  <div><dt>Renk</dt><dd>Orman yeşili</dd></div>
</dl>
```
