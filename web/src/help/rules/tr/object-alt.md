---
title: Gömülü nesnelere alternatif metin verin
criteria: 1.1.1
---

## Ne anlama geliyor

Bir `<object>` öğesinin alternatif metni yok. `aria-label`, `aria-labelledby` ya da `title` verilmemiş, etiketlerinin arasında okunabilir bir yedek içerik de yok. Ekran okuyucu yalnızca bir şeyin gömülü olduğunu söyleyebilir, ne olduğunu söyleyemez.

`<object>` öğesi PDF'ler, görseller, SVG dosyaları ya da eski eklenti içerikleri gibi şeyleri gömmek için kullanılır. Ne gösterirse göstersin, onu göremeyenlerin ya da tarayıcısı onu görüntüleyemeyenlerin içinde ne olduğunu ve ona başka nasıl ulaşabileceklerini bilmesi gerekir.

## Kimleri etkiliyor

- Ekran okuyucu ya da braille ekran kullanan görme engelli ve az gören kişiler.
- Tarayıcısı ya da cihazı gömülü içeriği görüntüleyemeyenler.
- İçerikten söz etmek için bir ada ihtiyaç duyan sesle kontrol kullanıcıları.

## Nasıl düzeltilir

1. `<object>` öğesine `aria-label` ile kısa bir ad verin ya da `aria-labelledby` ile görünür bir başlığa veya açıklama yazısına başvurun.
2. Açılış ve kapanış etiketlerinin arasına yedek içerik koyun; örneğin içeriği anlatan bir cümle ve onu indirmek için bir bağlantı. Tarayıcılar nesneyi görüntüleyemediklerinde bunu gösterir.
3. Gömülü bir belgeye ayrıca doğrudan bağlantı da verin; böylece kişiler onu kendilerine uygun bir araçta açabilir.
4. Nesne yalnızca süs amaçlıysa yok sayılması için ona `role="presentation"` ya da `role="none"` verin; bu nadiren gerekir.
5. Mümkünse daha uygun bir öğe kullanın: görseller için `alt` ile birlikte `<img>`, video için `<video>`.

Denetim bir adın ya da yedek metnin bulunduğunu anlayabilir. Bunun içeriği gerçekten anlatıp anlatmadığına bir kişinin karar vermesi gerekir.

## Örnekler

```html incorrect
<object data="/reports/annual-2025.pdf" type="application/pdf" width="600" height="800"></object>
```

```html correct
<object data="/reports/annual-2025.pdf" type="application/pdf" width="600" height="800"
        aria-label="2025 faaliyet raporu">
  <p>Tarayıcınız bu PDF'yi gösteremiyor.
    <a href="/reports/annual-2025.pdf">2025 faaliyet raporunu indirin (PDF, 2 MB)</a>.</p>
</object>
```
