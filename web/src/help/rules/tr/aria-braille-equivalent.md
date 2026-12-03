---
title: Braille'e özel etiketlerin yanında normal metin karşılığını da verin
criteria: 4.1.2
---

## Ne anlama geliyor

Bir öğe `aria-braillelabel` ya da `aria-brailleroledescription` özniteliğini, yanında bulunması gereken normal öznitelik olmadan kullanıyor. Bu braille öznitelikleri, yenilenebilir braille ekranlar için bir adın ya da rol açıklamasının daha kısa veya özel biçimlendirilmiş bir sürümünü vermeye yarar. Bu bilginin tek kaynağı olarak değil, her zaman ek olarak kullanılmaları amaçlanır.

Eşler şunlardır:

- `aria-braillelabel` yalnızca zaten erişilebilir adı olan bir öğede anlamlıdır; bu ad içerikten, bir `<label>` öğesinden, `aria-label` ya da `aria-labelledby` özniteliğinden gelebilir.
- `aria-brailleroledescription` yalnızca bir `aria-roledescription` ile birlikte anlamlıdır.

Normal sürüm eksikse sesli çıktının ve diğer araçların çoğunun okuyacak bir şeyi olmaz; yeni öznitelikleri desteklemeyen braille ekranların da olmaz. Metne yalnızca küçük bir kullanıcı grubu ulaşır, kontrol diğer herkes için adsız kalır.

## Kimleri etkiliyor

- Sesli çıktıyla dinleyen ve hiçbir ad ya da özel rol açıklaması duymayan ekran okuyucu kullanıcıları.
- Braille ekranı ya da ekran okuyucusu braille özniteliklerini henüz desteklemeyen braille kullanıcıları.
- Sesli olarak söyleyebilecekleri bir ada ihtiyaç duyan sesle kontrol kullanıcıları.

## Nasıl düzeltilir

1. Her `aria-braillelabel` için önce öğenin düzgün bir erişilebilir adı olduğundan emin olun. Görünür metin, bir `<label>`, `aria-label` ya da `aria-labelledby` ekleyin.
2. Her `aria-brailleroledescription` için ifadenin tamamını içeren bir `aria-roledescription` ekleyin.
3. Braille özniteliğine gerçekten ihtiyacınız olup olmadığını düşünün. Çoğu durumda normal ad braille'de de sorunsuz çalışır; braille'e özel sürümü, braille kullanıcılarının bildiği, kabul görmüş kısaltmalar ya da simgeler için kullanın.
4. Braille sürümü anlamca normal sürümle tutarlı olsun; farklı bir bilgi değil, daha kısa bir biçim olmalıdır.
5. Denetim normal bir karşılığın var olduğunu doğrular. Braille metninin anlamlı bir kısaltma olup olmadığını değerlendiremez; mümkünse braille okuyan birine gözden geçirtin. Örneklerdeki kısaltmalar yalnızca yer tutucudur; gerçek kısaltmaları dilin braille kurallarına göre seçin.

## Örnekler

```html incorrect
<button type="button" aria-braillelabel="snd">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</button>
<article aria-brailleroledescription="sld">Üç aylık sonuçlar</article>
```

```html correct
<button type="button" aria-label="Gönder" aria-braillelabel="snd">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</button>
<article aria-roledescription="slayt" aria-brailleroledescription="sld">Üç aylık sonuçlar</article>
```
