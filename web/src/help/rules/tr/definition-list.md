---
title: Tanım listelerine yalnızca terim ve açıklama koyun
criteria: 1.3.1
---

## Ne anlama geliyor

Bir `<dl>` öğesi, tanım listesinin içerebileceği şeylerin dışında bir şey içeriyor. `<dl>`, ad ve değer gruplarından oluşan bir listedir: her grupta bir ya da daha çok `<dt>` terimi ve onların ardından bir ya da daha çok `<dd>` açıklaması bulunur. Bir `<dl>` öğesinin doğrudan içinde yalnızca `<dt>` ve `<dd>` öğeleri, her biri tek bir grubun tamamını saran `<div>` öğeleri ve `<script>` ya da `<template>` bulunabilir.

Listenin doğrudan içinde bir `<p>`, `<span>`, başlık ya da başıboş bir metin bulunduğunda ya da bir `<dd>` herhangi bir `<dt>` öğesinden önce geldiğinde yapı bozulur. Yardımcı teknoloji öğe sayısını yanlış bildirebilir, içeriği atlayabilir ya da terimleri açıklamalarıyla eşleştiremeyebilir.

Otomatik denetim kodun yapısına bakar. Tanım listesinin en baştan doğru seçim olup olmadığını anlayamaz; içeriğin gerçekten bir terim ve değer kümesi olup olmadığına bir insanın karar vermesi gerekir.

## Kimleri etkiliyor

- Kaç öğe olduğunu ve hangi açıklamanın hangi terime ait olduğunu duymak için listenin yapısına güvenen ekran okuyucu kullanıcıları.
- Aynı yapıyı başka bir biçimde alan braille ekran kullanıcıları.
- Doğru koda dayanan okuma ya da yeniden biçimlendirme araçları kullanan kişiler.

## Nasıl düzeltilir

1. `<dl>` öğesinin her alt öğesinin bir `<dt>`, `<dd>`, `<div>`, `<script>` ya da `<template>` olduğundan emin olun.
2. Her grubu sırasıyla yazın: önce `<dt>` terimi ya da terimleri, sonra `<dd>` açıklaması ya da açıklamaları.
3. Başlıkları, paragrafları ve diğer içeriği `<dl>` öğesinin dışına ya da bir `<dd>` öğesinin içine taşıyın.
4. Biçimlendirme için bir sarmalayıcıya ihtiyacınız varsa tam olarak bir grubun çevresinde bir `<div>` kullanın ve içine yalnızca `<dt>` ve `<dd>` öğeleri koyun.
5. İçerik bir terim ve değer kümesi değilse bunun yerine düz bir liste ya da paragraflar kullanın.

## Örnekler

```html incorrect
<dl>
  <h3>Kargo</h3>
  <dd>2 ile 4 iş günü</dd>
  <dt>Teslimat süresi</dt>
  <span>İade: 30 gün</span>
</dl>
```

```html correct
<h3>Kargo</h3>
<dl>
  <dt>Teslimat süresi</dt>
  <dd>2 ile 4 iş günü</dd>
  <div><dt>İade</dt><dd>30 gün</dd></div>
</dl>
```
