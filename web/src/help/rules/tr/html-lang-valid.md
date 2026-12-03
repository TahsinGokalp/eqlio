---
title: html öğesinde geçerli bir dil kodu kullanın
criteria: 3.1.1
---

## Ne anlama geliyor

`<html>` öğesinde bir `lang` özniteliği var, ama değeri tanınabilir bir dil etiketi değil. Bunun sık görülen nedenleri şunlardır: dilin tam adının yazılması (`lang="english"`), bir ülke kodunun dil koduymuş gibi kullanılması (İngilizce için `lang="uk"`; bu aslında Ukraynaca demektir), kısa çizgi yerine alt çizgi kullanılması (`lang="en_US"`) ya da şablondan kalmış bir yer tutucu.

Tarayıcılar ve ekran okuyucular ses, okunuş kuralları ve sözlük seçmek için bu değeri okur. Değeri anlamlandıramazlarsa onu yok sayar ve varsayılana dönerler; sonuç, özniteliğin hiç olmamasıyla aynıdır. `uk` gibi geçerli ama yanlış bir değer daha da kötüdür: metin başka bir dilin kurallarıyla okunur.

Denetim, birincil dil alt etiketinin bilinen bir kod olduğunu doğrular. Bu kodun metnin diliyle eşleşip eşleşmediğini anlayamaz; içerikle değerin uyuştuğunu yine de bir kişinin doğrulaması gerekir.

## Kimleri etkiliyor

- Sayfayı yanlış sesle ya da yanlış aksanla duyan ekran okuyucu kullanıcıları.
- Okumaya destek olarak sesli okuma araçlarını kullananlar.
- Braille çıktısı seçilen dil tablolarına bağlı olan braille kullanıcıları.
- Kaynak dili yanlış tanıyabilen otomatik çeviriyi kullananlar.

## Nasıl düzeltilir

1. Değeri geçerli bir dil etiketiyle değiştirin. İlk bölüm iki ya da üç harfli bir dil kodudur: `en`, `tr`, `de`, `fr`, `ja`.
2. Bölge eklerseniz onu alt çizgiyle değil, kısa çizgiyle ayırın: `en-US`, `de-AT`, `pt-BR`.
3. Dil kodlarının yerine ülke kodu kullanmayın. Örneğin İsveççe için `sv` (`se` değil), Danca için `da` (`dk` değil), İngilizce için `en` (`uk` ya da `gb` değil) kullanın.
4. Değer bir sunucu ya da çatı ayarından geliyorsa sorunu kaynağında düzeltin; böylece her sayfa düzeltilmiş etiketi alır.
5. Aynı kuralları sayfanın içindeki diğer öğelerde bulunan `lang` öznitelikleri için de kontrol edin.

## Örnekler

```html incorrect
<html lang="english">
```

```html correct
<html lang="en">
```

```html incorrect
<html lang="en_GB">
```

```html correct
<html lang="en-GB">
```
