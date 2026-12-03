---
title: Etiketlerin ve ARIA'nın gösterdiği öğelere benzersiz id değerleri verin
criteria: 4.1.2
---

## Ne anlama geliyor

Sayfadaki iki ya da daha çok öğe aynı `id` değerini paylaşıyor ve bu `id` bir `<label for>` ya da `aria-labelledby`, `aria-describedby` veya `aria-controls` gibi bir ARIA özniteliği tarafından kullanılıyor. Bir `id` tam olarak tek bir öğeyi tanımlamalıdır. Böyle olmadığında tarayıcı bunlardan yalnızca birini, genellikle ilkini seçer ve başvuru yanlış öğeye gidebilir.

Sonuç; yanlış etiketi alan bir form alanı, ilgisiz bir iletiyle açıklanan bir düğme ya da yanlış paneli gösteren bir kontroldür. Ekranda hiçbir şey yanlış görünmez, ama yardımcı teknoloji kullanıcılara gördüklerinden farklı bir şey söyler.

Otomatik denetim, başvuru yapılan yinelenmiş `id` değerlerini bulur. Hangi öğenin hedef olması gerektiğini anlayamaz; buna içeriğe bakarak sizin karar vermeniz gerekir.

## Kimleri etkiliyor

- Başka bir alana ait bir etiketi ya da açıklamayı duyabilen ekran okuyucu kullanıcıları.
- Görünür etiketi söyleyip tarayıcının alana verdiği adın farklı olduğunu fark edebilen sesle kontrol kullanıcıları.
- Bir alana odaklanmak ya da onu işaretlemek için etiketine tıklayan ve tıklaması başka bir alana giden kişiler.

## Nasıl düzeltilir

1. Bildirilen her `id` değerini sayfada arayın ve onu kullanan bütün öğeleri bulun.
2. Her öğeye kendi `id` değerini verin ve onu gösteren `for`, `aria-labelledby`, `aria-describedby` ya da `aria-controls` değerlerini güncelleyin.
3. Aynı bileşen birden çok kez görünüyorsa `id` değerlerini koda sabit olarak yazmak yerine kodla üretin (örneğin bir sayaçla ya da çatının sunduğu bir yardımcıyla).
4. Aynı formun mobil ve masaüstü sürümleri gibi gizli kopyaların `id` değerlerini yeniden kullanmadığından emin olun.
5. Her birinin doğru etiketi okuttuğunu doğrulamak için düzelttiğiniz alanları bir ekran okuyucuyla deneyin.

## Örnekler

```html incorrect
<label for="qty">Kupa adedi</label>
<input id="qty" type="number">
<label for="qty">Tabak adedi</label>
<input id="qty" type="number">
```

```html correct
<label for="qty-mugs">Kupa adedi</label>
<input id="qty-mugs" type="number">
<label for="qty-plates">Tabak adedi</label>
<input id="qty-plates" type="number">
```
