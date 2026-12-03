---
title: SVG görsellere alternatif metin verin
criteria: 1.1.1
---

## Ne anlama geliyor

Bir `<svg>` öğesinde `role="img"` (ya da benzer bir görsel rolü) var ama alternatif metni yok. İlk alt öğe olarak bir `<title>` yok, `aria-label` ya da `aria-labelledby` de verilmemiş. Bu rol yardımcı teknolojiye çizimi tek bir görsel olarak ele almasını söyler; bu yüzden ekran okuyucu ne gösterdiğini belirtmeden yalnızca "görsel" der.

Satır içi SVG logolar, simgeler, grafikler ve çizimler için kullanılır. Çizim bir anlam taşıyorsa o anlamın metin olarak da sunulması gerekir.

## Kimleri etkiliyor

- Ekran okuyucu ya da braille ekran kullanan görme engelli ve az gören kişiler.
- SVG bir bağlantının ya da düğmenin tek içeriği olduğunda söyleyecekleri bir ad bulamayan sesle kontrol kullanıcıları.
- Sayfa içeriğini sesli okuyan araçları kullananlar.

## Nasıl düzeltilir

1. `<svg>` öğesinin ilk alt öğesi olarak kısa bir açıklama içeren bir `<title>` ekleyin ya da `<svg>` öğesine `aria-label` ekleyin.
2. Onu zaten görünür bir açıklama yazısı anlatıyorsa `aria-labelledby` ile o yazının `id` değerine başvurun.
3. Bir grafik ya da şemada adı kısa tutun ve ayrıntıların tamamını yakındaki metinde ya da bir tabloda verin.
4. SVG süs amaçlıysa ya da hemen yanındaki görünür metni yineliyorsa `role="img"` değerini kaldırın ve bunun yerine `aria-hidden="true"` ekleyin.
5. Bir bağlantının ya da düğmenin içinde ad, şekli ("Büyüteç") değil, eylemi ("Ara") anlatmalıdır.

Denetim bir adın bulunduğunu anlayabilir. Adın görselle örtüşüp örtüşmediğini anlayamaz; buna bir kişinin karar vermesi gerekir.

## Örnekler

```html incorrect
<svg role="img" viewBox="0 0 24 24" width="24" height="24">
  <path d="M12 2 2 22h20z"></path>
</svg>
```

```html correct
<svg role="img" viewBox="0 0 24 24" width="24" height="24">
  <title>Uyarı</title>
  <path d="M12 2 2 22h20z"></path>
</svg>
<svg aria-hidden="true" viewBox="0 0 24 24" width="24" height="24">
  <path d="M4 12h16"></path>
</svg>
```
