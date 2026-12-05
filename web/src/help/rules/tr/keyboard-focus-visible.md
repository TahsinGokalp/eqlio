---
title: Klavye odağının nerede olduğunu gösterin
criteria: 2.4.7
---

## Ne anlama geliyor

Biri Tab tuşuna bastığında odak alan öğe gözle görülür biçimde değişmelidir; böylece kişi sayfanın neresinde olduğunu görebilir. Tarama sırasında gerçek bir tarayıcı sayfada Tab ile ilerler. Her durakta öğeyi ve çevresindeki alanı (her yanda 8 piksel) odaklıyken ve odaksızken karşılaştırır.

Denetim, ekranda hiçbir şey değişmediğinde bunu hata olarak bildirir; bunun nedeni genellikle sayfanın tarayıcının odak çizgisini `outline: none` ile kaldırıp yerine bir şey koymamasıdır. Değişiklik çok küçükse ya da odak ekranın dışında kalan veya boyutu olmayan bir öğeye, örneğin yalnızca görünümün dışına kaydırılmış kapalı bir menünün bağlantılarına geldiyse öğeyi incelemeye bırakır.

Denetim bir şeyin değiştiğini anlayabilir, ama bu değişikliğin kolay fark edilip edilmediğini anlayamaz. İnce ve soluk bir çizgi denetimden geçebilir, yine de zor görülebilir. Bildirilen öğelere kendiniz bakın ve odağın nereye gittiğini görmek için sayfada Tab ile ilerleyin.

## Kimleri etkiliyor

- Hangi bağlantıyı ya da düğmeyi etkinleştirmek üzere olduklarını anlayamayan klavye kullanıcıları.
- Yerlerini kaybetmemek için açık ve belirgin bir odak göstergesine ihtiyaç duyan az gören ya da dikkat güçlüğü yaşayan kişiler.
- Klavyeyle birlikte anahtar cihazları ya da sesle kontrol kullanan kişiler.

## Nasıl düzeltilir

1. Odaklanabilir her öğeye görünür bir odak stili verin; örneğin `:focus-visible` ile.
2. Öğeden biraz uzakta duran ve hem öğeyle hem arka planla yeterli kontrastı olan bir renkte bir odak çizgisi (`outline`) kullanın.
3. `outline: none` ya da `outline: 0` değerini, en az onun kadar kolay görülen bir yerine koyma olmadan asla kullanmayın.
4. Kapalı menülerin ve panellerin bağlantılarını `display: none`, `visibility: hidden` ya da `inert` özniteliğiyle gizleyin; böylece odak görülemeyen bir şeye gitmez.
5. Sayfada Tab ile ilerleyin ve odağın nerede olduğunu her zaman görebildiğinizi doğrulayın.

## Örnekler

```css incorrect
a:focus,
button:focus {
  outline: none;
}
```

```css correct
a:focus-visible,
button:focus-visible {
  outline: 3px solid #1a4fd6;
  outline-offset: 2px;
}
```

```html incorrect
<nav class="menu" style="position: absolute; left: -9999px">
  <a href="/products">Ürünler</a>
  <a href="/contact">İletişim</a>
</nav>
```

```html correct
<nav class="menu" hidden>
  <a href="/products">Ürünler</a>
  <a href="/contact">İletişim</a>
</nav>
```
