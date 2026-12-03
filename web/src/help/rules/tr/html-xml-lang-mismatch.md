---
title: lang ve xml:lang özniteliklerinde aynı dili belirtin
criteria: 3.1.1
---

## Ne anlama geliyor

`<html>` öğesinde hem `lang` hem de `xml:lang` özniteliği var ve bunlar farklı temel diller belirtiyor; örneğin `lang="en"` ve `xml:lang="fr"`. `xml:lang` özniteliği XHTML'den kalmadır. Bazı araçlar birini, bazıları diğerini okur; bu yüzden uyuşmazlık, farklı yazılımların sayfayı farklı dillerde sanabileceği anlamına gelir.

Ekran okuyucu için bu, sayfanın yanlış sesle ve yanlış okunuşla seslendirilmesi demek olabilir. Çeviri aracı ya da arama motoru için yanlış kaynak dilin varsayılması demek olabilir. Sorunun kendisi bu çelişkidir: hangi değerin geçerli sayılacağını güvenilir biçimde bilmenin yolu yoktur.

Denetim yalnızca birincil dil alt etiketlerini karşılaştırır. `lang="en-US"` ile `xml:lang="en-GB"` işaretlenmez, çünkü ikisi de İngilizcedir. Üzerinde uzlaşılan dilin sayfanın yazıldığı dil olduğunu yine de bir kişinin doğrulaması gerekir.

## Kimleri etkiliyor

- Metni yanlış dil kurallarıyla duyabilecek ekran okuyucu kullanıcıları.
- Metin seslendirme ya da sesli okuma araçlarını kullananlar.
- Braille çıktısı dile bağlı olduğu için braille ekran kullanıcıları.
- Otomatik çeviriye güvenenler.

## Nasıl düzeltilir

1. Sayfanın gerçekte hangi dilde yazıldığını belirleyin.
2. İki özniteliği de o dile ayarlayın ya da `xml:lang` özniteliğini kaldırın. Normal HTML olarak sunulan sayfaların buna ihtiyacı yoktur.
3. Sayfa XHTML olarak sunuluyorsa (`application/xhtml+xml`) iki özniteliği de tutun ve ikisine aynı değeri verin.
4. İki değerin nereden geldiğini bulun. Çoğu zaman biri şablona sabit yazılmıştır, diğeri sitenin dil ayarını izler; ikisinin de aynı ayarı izlemesini sağlayın.
5. Aynı uyuşmazlık orada da görülebileceği için sayfada iki özniteliği birlikte taşıyan diğer öğeleri de denetleyin.

## Örnekler

```html incorrect
<html lang="en" xml:lang="fr">
```

```html correct
<html lang="en" xml:lang="en">
```
