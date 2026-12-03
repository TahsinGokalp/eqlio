---
title: Yalnızca geçerli ARIA rol değerleri kullanın
criteria: 4.1.2
---

## Ne anlama geliyor

Bir öğenin `role` özniteliğindeki değer gerçek ve kullanılabilir bir ARIA rolü değil. Bu bir yazım hatası (`navgation`), uydurulmuş bir değer (`nav`, `card`, `tooltip-trigger`) ya da soyut bir rol olabilir. `widget`, `input`, `command`, `landmark`, `section`, `structure`, `range`, `select` ve `composite` gibi soyut roller yalnızca belirtimi düzenlemek için vardır; geliştiriciler bunları öğelere koymamalıdır.

Tarayıcılar tanımadıkları rol değerlerini yok sayar. Öznitelikteki değerlerin hiçbiri geçerli değilse öğe kendi yerleşik rolüne döner; bir `<div>` ya da `<span>` için bu, anlamlı hiçbir rolün olmaması demektir. Geliştirici büyük olasılıkla bir yer işareti bölgesi, bir bileşen ya da farklı bir yapı istemiştir, ama yardımcı teknoloji kullanıcılarına bu hiç ulaşmaz.

Denetim her rol değerinin geçerli ve soyut olmayan bir rol olduğunu doğrular. Seçtiğiniz rolün öğe için doğru rol olup olmadığını anlayamaz; buna yine sizin karar vermeniz gerekir.

## Kimleri etkiliyor

- Gezinmek için kullandıkları yer işareti bölgelerini kaybeden ya da kontrolleri amaçlanan rol olmadan duyan ekran okuyucu kullanıcıları.
- Aynı eksik bilgiyi alan braille ekran kullanıcıları.
- Komutları bir öğenin ne tür bir kontrol olduğunu bilmeye dayanan sesle kontrol kullanıcıları.

## Nasıl düzeltilir

1. Yazımı ARIA belirtimindeki roller listesiyle karşılaştırın. Rol değerleri küçük harfle yazılır.
2. Uydurulmuş ya da soyut değerleri ihtiyacınız olan somut rolle değiştirin; örneğin `navigation`, `button` ya da `tabpanel`.
3. Daha da iyisi, rolü zaten taşıyan yerleşik öğeyi kullanın: `<nav>`, `<button>`, `<main>`, `<header>` gibi.
4. Değer yalnızca biçimlendirme ya da betik için bir tutamaksa onu bir sınıfa ya da veri özniteliğine taşıyın.
5. Yedek olarak birden çok rol yazıyorsanız en azından ilkinin geçerli ve yaygın biçimde desteklenen bir rol olduğundan emin olun.

## Örnekler

```html incorrect
<div role="nav">
  <a href="/">Ana sayfa</a>
  <a href="/blog">Blog</a>
</div>
<div role="input" contenteditable="true" aria-label="Yorum"></div>
```

```html correct
<nav>
  <a href="/">Ana sayfa</a>
  <a href="/blog">Blog</a>
</nav>
<div role="textbox" contenteditable="true" aria-label="Yorum"></div>
```
