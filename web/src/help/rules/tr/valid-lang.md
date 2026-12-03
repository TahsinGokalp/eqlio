---
title: Sayfanın bölümleri için geçerli dil kodları kullanın
criteria: 3.1.2
---

## Ne anlama geliyor

Sayfanın içindeki bir öğede, değeri tanınan bir dil kodu olmayan bir `lang` özniteliği var; örneğin `lang="english"`, `lang="fr_FR"` ya da uydurulmuş bir kod. `lang` özniteliği yazılımlara bir bölümün hangi dilde olduğunu söyler.

Ekran okuyucular doğru sese ve okunuşa geçmek için bu özniteliği kullanır. Geçersiz bir kodla sayfanın ana dilinde okumayı sürdürürler; böylece Türkçe kurallarla okunan Fransızca bir alıntının anlaşılması zorlaşır ya da imkânsız hâle gelir. Tarayıcılar da dili heceleme, yazım denetimi ve çeviri için kullanır.

## Kimleri etkiliyor

- Yabancı dildeki bölümleri yanlış okunuşla duyan ekran okuyucu kullanıcıları.
- Braille ekranı yanlış kısaltma kurallarını kullanabilecek braille kullanıcıları.
- Çeviri araçlarını ya da metin seslendirme özelliklerini kullananlar.
- Okunabilirlik için doğru hecelemeye ve yazı tipi seçimine ihtiyaç duyanlar.

## Nasıl düzeltilir

1. Değeri geçerli bir dil etiketiyle değiştirin: `fr`, `de` ya da `tr` gibi iki ya da üç harfli bir dil kodu.
2. Bölge gerekiyorsa onu bir kısa çizgiden sonra ekleyin; örneğin `en-GB` ya da `pt-BR`. Alt çizgi değil, kısa çizgi kullanın.
3. Boş ya da anlamsız `lang` özniteliklerini tahmin yürütmek yerine kaldırın.
4. Yalnızca gerçekten başka bir dilde olan bölümleri işaretleyin. Ana dile yerleşmiş adların ve sözcüklerin genellikle kendi `lang` değerine ihtiyacı yoktur.
5. `<html>` öğesinin de geçerli bir `lang` değeri olduğundan emin olun; bunu ayrı bir kural denetler.

Denetim kodun geçerli olduğunu doğrular. Kodun metnin gerçek diliyle eşleşip eşleşmediğini anlayamaz; bunu bir kişinin doğrulaması gerekir.

## Örnekler

```html incorrect
<p>Parislilerin dediği gibi, <span lang="french">c'est la vie</span>.</p>
<blockquote lang="de_DE">Übung macht den Meister.</blockquote>
```

```html correct
<p>Parislilerin dediği gibi, <span lang="fr">c'est la vie</span>.</p>
<blockquote lang="de-DE">Übung macht den Meister.</blockquote>
```
