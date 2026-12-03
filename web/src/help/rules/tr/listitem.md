---
title: Liste öğelerini bir listenin içine yerleştirin
criteria: 1.3.1
---

## Ne anlama geliyor

Bir `<li>` öğesi bir `<ul>`, `<ol>` ya da `<menu>` öğesinin (veya `role="list"` taşıyan bir öğenin) içinde değil. Liste öğesi ancak bir listenin parçası olarak anlam taşır. Tek başına durduğunda tarayıcılar yine de bir madde imi çizebilir, ama yardımcı teknoloji hangi listeye ait olduğunu, kaç öğe bulunduğunu ya da listenin nerede başlayıp nerede bittiğini bilemez.

Bu genellikle liste öğeleri farklı bileşenlere bölündüğünde, liste öğesinin yerini sarmalayıcı bir `<div>` aldığında ya da üstteki listenin rolü ARIA ile değiştirildiğinde olur; örneğin `<ul role="navigation">`.

Denetim üst öğeyi doğrular. Öğelerin görsel tasarımın gösterdiği gibi gruplanıp gruplanmadığını anlayamaz; öğelerin nasıl sunulduğuna bir kişinin bakması gerekir.

## Kimleri etkiliyor

- Normalde "liste, 4 öğe" duyacak ve öğeden öğeye geçebilecek olan ekran okuyucu kullanıcıları.
- Çıktısı liste yapısına dayanan braille ekran kullanıcıları.
- İçeriği düzenlemek için doğru işaretlemeye dayanan okuma modlarını ya da kendi stil sayfalarını kullananlar.

## Nasıl düzeltilir

1. `<li>` öğelerini bir `<ul>` (sırasız öğeler için) ya da bir `<ol>` (sıra önemliyse) ile sarın.
2. Bir bileşen tek tek `<li>` öğeleri oluşturuyorsa üst bileşenin bunların çevresine liste öğesini oluşturduğundan emin olun.
3. Üstteki listenin rolünü değiştirmeyin. Gezinme için bir yer işareti bölgesi gerekiyorsa listeye `role="navigation"` vermek yerine listeyi bir `<nav>` öğesiyle sarın.
4. Öğe hiçbir listenin parçası değilse `<li>` öğesini `<p>` ya da `<div>` gibi daha uygun bir öğeyle değiştirin.
5. Madde imlerini CSS ile kaldırırken liste işaretlemesini koruyun; bazı tarayıcılar `list-style: none` ayarlandığında liste anlamını düşürür, bu yüzden `<ul>` öğesine `role="list"` eklemek yardımcı olabilir.

## Örnekler

```html incorrect
<div class="menu">
  <li><a href="/">Ana sayfa</a></li>
  <li><a href="/contact">İletişim</a></li>
</div>
```

```html correct
<nav aria-label="Ana menü">
  <ul class="menu">
    <li><a href="/">Ana sayfa</a></li>
    <li><a href="/contact">İletişim</a></li>
  </ul>
</nav>
```
