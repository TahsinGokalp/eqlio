---
title: Her görsele alternatif metin verin
criteria: 1.1.1
---

## Ne anlama geliyor

Bir `<img>` öğesinin yardımcı teknolojinin okuyabileceği bir alternatif metni yok: `alt` özniteliği yok, `aria-label`, `aria-labelledby` ya da `title` de verilmemiş. Bu durumda ekran okuyucu dosya adını okur ya da görseli atlar ve kullanıcının fark edemeyeceği bir boşluk kalır.

Her görsel için bir karar vermek gerekir. Görsel bilgi taşıyorsa alternatif metin o bilginin ne olduğunu söyler. Yalnızca süs amaçlıysa boş bir `alt=""` yardımcı teknolojiye onu atlamasını söyler.

## Kimleri etkiliyor

- Ekran okuyucu ya da braille ekran kullanan görme engelli ve az gören kişiler.
- Görselleri kapalı olarak gezinenler ya da görsellerin yüklenemediği yavaş bir bağlantı kullananlar.
- Görsel bir bağlantı ya da düğme olduğunda söyleyecekleri bir ada ihtiyaç duyan sesle kontrol kullanıcıları.

## Nasıl düzeltilir

1. Her `<img>` öğesine bir `alt` özniteliği ekleyin.
2. Bilgi taşıyan bir görselde görünüşünü değil, amacını kısa bir ifadeyle anlatın: "Şirket logosu" yerine şirketin adını yazmak daha yararlıdır.
3. Başka metin içermeyen bir bağlantının ya da düğmenin içindeki görselde bağlantının nereye gittiğini ya da düğmenin ne yaptığını anlatın.
4. Yalnızca süs amaçlı bir görselde `alt=""` kullanın (tırnakların arasında boşluk olmadan) ya da görseli CSS'e taşıyın.
5. Metne "Görseli" ya da "Resmi" gibi sözcüklerle başlamayın; ekran okuyucular bunun bir görsel olduğunu zaten söyler.
6. Bir grafik ya da şema tek cümleden fazlasını gerektiriyorsa `alt` metnini kısa tutun ve ayrıntılı açıklamayı hemen yanındaki metinde verin.

## Örnekler

```html incorrect
<img src="/images/logo.svg">
<a href="/cart"><img src="/icons/cart.svg"></a>
```

```html correct
<img src="/images/logo.svg" alt="Kuzeyrüzgârı Fırını">
<a href="/cart"><img src="/icons/cart.svg" alt="Alışveriş sepeti"></a>
<img src="/images/divider.png" alt="">
```
