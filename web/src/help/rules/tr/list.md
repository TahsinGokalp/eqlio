---
title: Listelerin hemen içine yalnızca liste öğeleri koyun
criteria: 1.3.1
---

## Ne anlama geliyor

Bir `<ul>` ya da `<ol>` öğesinin `<li>` olmayan bir doğrudan alt öğesi var. Listeler yalnızca `<li>` öğelerini ve ekranda gösterilmeyen `<script>` ile `<template>` öğelerini içerebilir. Bunların dışındaki her şey, örneğin bir `<div>`, bir `<p>`, düz metin ya da rolü ARIA ile değiştirilmiş bir `<li>`, yapıyı bozar.

Ekran okuyucular bir listeyi öğe sayısıyla birlikte duyurur ("liste, 5 öğe") ve öğeden öğeye geçmeyi sağlar. Yapı bozuk olduğunda sayı yanlış çıkabilir, içeriğin bir kısmı atlanabilir ya da listenin dışındaymış gibi okunabilir ve öğeler arasında geçiş beklendiği gibi çalışmaz.

Denetim yalnızca işaretlemeye bakar. İçeriğin aslında bir liste olması gerekip gerekmediğini anlayamaz; liste yapısının ekranda gösterilenle örtüştüğünü bir kişinin doğrulaması gerekir.

## Kimleri etkiliyor

- Birbiriyle ilişkili içerik gruplarını anlamak için liste duyurularına ve öğe sayılarına güvenen ekran okuyucu kullanıcıları.
- İçeriğin nasıl sunulacağını liste yapısının belirlediği braille ekran kullanıcıları.
- Doğru işaretlemeye bağlı çalışan okuma modlarını ya da özel stil sayfalarını kullananlar.

## Nasıl düzeltilir

1. `<ul>` ve `<ol>` öğelerinin her doğrudan alt öğesinin bir `<li>` olduğundan emin olun.
2. `<div>` gibi sarmalayıcı öğeleri `<li>` öğesinin çevresinden alıp içine taşıyın.
3. Bir başlık ya da not listenin bütününe aitse onu listenin içine değil, öncesine koyun.
4. Liste anlamını bilerek kaldırmıyorsanız bir `<li>` öğesinin ya da listenin kendisinin rolünü `role="presentation"` veya başka bir rolle değiştirmeyin.
5. Bir çatı her öğenin çevresine sarmalayıcı öğeler ekliyorsa onu `<li>` öğesini doğrudan oluşturacak ya da sarmalayıcıyı öğenin içine koyacak biçimde ayarlayın.
6. İçerik aslında bir liste değilse onu listeye zorlamak yerine başka öğeler kullanın.

## Örnekler

```html incorrect
<ul>
  <h3>Çalışma saatleri</h3>
  <div><li>Pazartesi–Cuma: 9.00–18.00</li></div>
  <li>Cumartesi: 10.00–14.00</li>
</ul>
```

```html correct
<h3>Çalışma saatleri</h3>
<ul>
  <li>Pazartesi–Cuma: 9.00–18.00</li>
  <li>Cumartesi: 10.00–14.00</li>
</ul>
```
