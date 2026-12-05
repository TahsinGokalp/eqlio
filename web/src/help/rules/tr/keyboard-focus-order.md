---
title: Tab sırasının görsel sırayı izlemesini sağlayın
criteria: 2.4.3
---

## Ne anlama geliyor

Biri Tab tuşuna bastığında odak sayfada anlama uyan bir sırayla, genellikle içeriğin okunduğu sırayla ilerlemelidir. Odak oradan oraya sıçrarsa kişiler yerlerini kaybeder ve sayfanın bazı bölümlerini kaçırabilir.

Tarama sırasında gerçek bir tarayıcı sayfada Tab ile ilerler. Denetim hiçbir zaman hata bildirmez, yalnızca öğeleri incelemeye bırakır: odak sayfada ekran yüksekliğinin yarısından fazla yukarı sıçradığında ve bir öğenin pozitif bir `tabindex` değeri olduğunda. Sıçramalar değerlendirilirken yapışkan bir üst bilgi gibi sabit ya da yapışkan öğelerdeki duraklar dikkate alınmaz.

Her sıçrama sorun değildir: odak haklı olarak bir kenar çubuğuna ya da bir düzenin bir sonraki sütununa geri çıkabilir. Sıranın hâlâ anlamlı olup olmadığına bir kişi karar vermelidir; bu yüzden bildirilen yerlerde kendiniz Tab ile ilerleyin.

## Kimleri etkiliyor

- Odağın okuma sırasıyla ilerlemesini bekleyen klavye kullanıcıları.
- Ekranın yalnızca bir bölümünü gören ve odak sıçradığında yerini kaybeden ekran büyüteci kullanıcıları.
- Sayfanın okunma sırasını kod sırasının belirlediği ekran okuyucu kullanıcıları.
- Dikkat ya da bellek güçlüğü yaşayan kişiler.

## Nasıl düzeltilir

1. Öğeleri kodda ekranda göründükleri sırayla yerleştirin.
2. Pozitif bir `tabindex` (örneğin `tabindex="1"`) kullanmayın. `tabindex="0"` kullanın ya da hiç `tabindex` vermeyin; sırayı kodda değiştirin.
3. Görsel sırayı anlamı değiştirecek biçimde değiştiren CSS'ten, örneğin `order`, `flex-direction: row-reverse` ya da mutlak konumlandırmadan kaçının.
4. Sayfada Tab ile ilerleyin ve sıranın anlamlı olduğunu doğrulayın.

## Örnekler

```html incorrect
<form>
  <label for="name">Ad</label>
  <input id="name" tabindex="2">
  <label for="email">E-posta</label>
  <input id="email" tabindex="1">
  <button tabindex="3">Gönder</button>
</form>
```

```html correct
<form>
  <label for="name">Ad</label>
  <input id="name">
  <label for="email">E-posta</label>
  <input id="email">
  <button>Gönder</button>
</form>
```
