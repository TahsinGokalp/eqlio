---
title: Görsel olarak işaretlenen öğelere ad verin
criteria: 1.1.1
---

## Ne anlama geliyor

Bir öğede `role="img"` var ama alternatif metni yok: `aria-label`, `aria-labelledby` ve `title` verilmemiş. Bu rol yardımcı teknolojiye öğeyi ve içindeki her şeyi tek bir resim olarak ele almasını söyler; bu yüzden içindeki metin ya da alt öğeler gizlenir. Ad olmadığında ekran okuyucu yalnızca "görsel" der, başka bir şey söylemez.

Bu durum çoğu zaman CSS ile çizilmiş simgelerde, arka plan görsellerinde, yıldızlı puanlamalarda, emojilerde ve birlikte tek bir resim oluşturan şekil gruplarında görülür.

## Kimleri etkiliyor

- Ekran okuyucu ya da braille ekran kullanan görme engelli ve az gören kişiler.
- Görselden söz etmek için bir ada ihtiyaç duyan sesle kontrol kullanıcıları.
- Sayfa içeriğini sesli okuyan araçları kullananlar.

## Nasıl düzeltilir

1. Görselin kullanıcıya ne anlattığını kısaca açıklayan bir `aria-label` ekleyin; örneğin "5 üzerinden 4 puan".
2. Sayfadaki görünür bir metin onu zaten anlatıyorsa o metnin `id` değeriyle `aria-labelledby` kullanın.
3. Öğe süs amaçlıysa ona boş bir ad vermek yerine `role="img"` değerini kaldırın ve öğeyi `aria-hidden="true"` ile gizleyin.
4. Öğe gerçek bir resimse rol yerine `alt` ile birlikte bir `<img>` öğesi kullanmayı düşünün.
5. Yalnızca `title` özniteliğine güvenmeyin: klavye ya da dokunmatik ekran kullananlara gösterilmez ve bazı ekran okuyucular onu yok sayar.

Denetim bir adın olup olmadığını anlayabilir. Adın, gören bir kullanıcının resimden edindiği bilgiyi verip vermediğini anlayamaz; bunu bir kişinin kontrol etmesi gerekir.

## Örnekler

```html incorrect
<div class="stars stars-4" role="img"></div>
<span role="img">🎉</span>
```

```html correct
<div class="stars stars-4" role="img" aria-label="5 üzerinden 4 puan"></div>
<span role="img" aria-label="Kutlama">🎉</span>
<span class="flourish" aria-hidden="true"></span>
```
