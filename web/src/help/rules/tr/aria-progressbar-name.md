---
title: Her ilerleme çubuğuna ad verin
criteria: 1.1.1
---

## Ne anlama geliyor

`role="progressbar"` taşıyan bir öğenin erişilebilir adı yok. İlerleme çubuğu, bir dosya yüklemesi, bir kurulum ya da birkaç adımlı bir form gibi bir işin ne kadarının tamamlandığını gösterir. Gören kullanıcılar bunu çubuğun konumundan ve yakınındaki metinden anlar. Yardımcı teknoloji değeri bildirebilir, ama ad olmadığında ekran okuyucu yalnızca "ilerleme çubuğu, yüzde 45" der ve kullanıcı bunun hangi işe ait olduğunu bilemez.

Bu en çok aynı anda birkaç şey yüklenirken ya da ilerleme çubuğu bir eylemden sonra belirdiğinde ve kullanıcının onun az önce yaptığı şeyle ilgili olduğunu bilmesi gerektiğinde önem kazanır.

Denetim, adı olmayan ilerleme çubuklarını bulur. Adın işi açıkça anlatıp anlatmadığını ya da değerin iş ilerledikçe güncellenip güncellenmediğini anlayamaz.

## Kimleri etkiliyor

- Bağlamı olmayan bir yüzde duyan ekran okuyucu kullanıcıları.
- Aynı etiketsiz değeri gören braille ekran kullanıcıları.
- Sayfada neler olduğunu anlamak için açık etiketlere ihtiyaç duyan bilişsel engelli kişiler.

## Nasıl düzeltilir

1. İşi anlatan görünür bir metin varsa ona bir `id` verin ve ilerleme çubuğunda `aria-labelledby` ile ona bağlayın.
2. Görünür bir metin yoksa "rapor.pdf yükleniyor" gibi bir `aria-label` ekleyin.
3. `<label for>` ile etiketlenmiş yerleşik `<progress>` öğesini kullanmayı düşünün.
4. İş ilerledikçe `aria-valuenow` değerini güncel tutun. İlerleme ölçülemiyorsa `aria-valuenow` özniteliğini hiç eklemeyin; böylece çubuk belirsiz olarak bildirilir.
5. Düz bir sayı yeterince açık değilse `aria-valuetext` kullanın; örneğin "Adım 2 / 4".
6. İş bittiğinde çubuğun sessizce kaybolmasına bırakmak yerine bunu kullanıcıya bildirin; örneğin bir durum iletisiyle.

## Örnekler

```html incorrect
<div role="progressbar" aria-valuenow="45" aria-valuemin="0" aria-valuemax="100">
  <div class="bar" style="width: 45%"></div>
</div>
```

```html correct
<div role="progressbar" aria-valuenow="45" aria-valuemin="0" aria-valuemax="100"
     aria-label="rapor.pdf yükleniyor">
  <div class="bar" style="width: 45%"></div>
</div>
```
