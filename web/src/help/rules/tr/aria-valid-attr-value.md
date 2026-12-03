---
title: ARIA özniteliklerinde yalnızca izin verilen değerleri kullanın
criteria: 4.1.2
---

## Ne anlama geliyor

Bu öğedeki bir ARIA özniteliğinin değerine ARIA belirtimi izin vermiyor. Her ARIA özniteliği belirli türde bir değer bekler: `true` ya da `false`, sabit bir listeden bir sözcük, bir sayı ya da başka bir öğenin `id` değeri. Değer uymadığında tarayıcılar özniteliği yok sayabilir ya da varsayılan bir değere dönebilir; böylece yardımcı teknoloji yanlış ya da eksik bilgi alır.

Tipik nedenler bir yazım hatası (`aria-expanded="ture"`), yanlış listeden bir sözcük (`aria-live="on"`) ya da sayfada olmayan bir `id` değerine yapılan bir başvurudur (menünün `id` değeri farklıyken `aria-controls="menu-1"`).

Otomatik denetim bir değeri belirtimin izin verdikleriyle karşılaştırabilir ve başvurulan `id` değerlerini arayabilir. Geçerli bir değerin kontrolün gerçekte yaptığıyla örtüşüp örtüşmediğini anlayamaz; örneğin açık bir menüde `aria-expanded="false"`. Bunu yardımcı teknolojiyle test edin.

## Kimleri etkiliyor

- Yanlış bir durum duyabilen (örneğin kapalı bir menünün açık diye bildirilmesi) ya da hiç durum duymayan ekran okuyucu kullanıcıları.
- Aynı özellikleri okuyan braille ekranların ve diğer yardımcı teknolojilerin kullanıcıları.
- Bozuk bir başvuru, söyleyecekleri adı ortadan kaldırdığında sesle kontrol kullanıcıları.

## Nasıl düzeltilir

1. Bildirilen özniteliği, onun için izin verilen değerlerle karşılaştırın. Mantıksal durumlar `true` ya da `false` alır; `aria-live` gibi belirteç alan öznitelikler yalnızca listelenen sözcükleri (`off`, `polite`, `assertive`) kabul eder.
2. Yazım ve büyük-küçük harf hatalarını düzeltin. Değerler küçük harfle yazılır.
3. Başka öğeleri gösteren özniteliklerde (`aria-labelledby`, `aria-describedby`, `aria-controls`, `aria-owns`) listelenen her `id` değerinin sayfada bulunduğundan emin olun. Birden çok `id` değerini virgülle değil, boşlukla ayırın.
4. Değeri bir betik ayarlıyorsa betiğin hiçbir zaman boş bir dize, `undefined` ya da `null` yazmadığından emin olun.
5. Bir ARIA özniteliğini yer tutucu bir değerle bırakmak yerine tamamen kaldırın.

## Örnekler

```html incorrect
<button aria-expanded="yes" aria-controls="nav-menu">Menü</button>
<ul id="main-menu">...</ul>
<div aria-live="on">Sepette 3 ürün var</div>
```

```html correct
<button aria-expanded="true" aria-controls="main-menu">Menü</button>
<ul id="main-menu">...</ul>
<div aria-live="polite">Sepette 3 ürün var</div>
```
