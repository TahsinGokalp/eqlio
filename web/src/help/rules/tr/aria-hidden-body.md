---
title: Sayfanın tamamını yardımcı teknolojiden gizlemeyin
criteria: 1.3.1, 4.1.2
---

## Ne anlama geliyor

`<body>` öğesinde `aria-hidden="true"` var. Bu öznitelik bir öğeyi ve içindeki her şeyi erişilebilirlik ağacından çıkarır; `<body>` üzerinde ise bütün sayfayı gizler. Gören kullanıcılar her şeyi görmeye ve kullanmaya devam eder, ama ekran okuyucu okuyacak hiçbir şey bulamaz ya da kullanıcı Tab ile var olmadığı söylenen kontrollere geldikçe öngörülemez biçimde davranır.

Bu çoğu zaman yanlışlıkla olur. İletişim kutusu ve menü betikleri, ekran okuyucu kullanıcılarını açık bir iletişim kutusunun içinde tutmak için bazen arka plandaki içeriğe `aria-hidden` ekler; bir hata ya da `<body>` öğesinin doğrudan alt öğeleri arasına yerleştirilmiş bir iletişim kutusu, sonunda `<body>` öğesinin kendisini gizleyebilir. Bazen de öznitelik, iletişim kutusu kapandıktan sonra yerinde kalır.

Denetim, özniteliği sayfanın test edildiği anda `<body>` öğesinde bulur. Yalnızca belirli durumlarda ortaya çıkıyorsa o durumları da test edin.

## Kimleri etkiliyor

- Boş bir sayfayla karşılaşabilen ya da hiç içerik bulamayan ekran okuyucu kullanıcıları.
- Aynı nedenle braille ekran kullanıcıları.
- Araçları etkinleştirilecek hiçbir bağlantı ya da düğme bulamayabilen sesle kontrol kullanıcıları.

## Nasıl düzeltilir

1. `aria-hidden` özniteliğini `<body>` öğesinden kaldırın. Orada doğru bir kullanımı yoktur.
2. Özniteliği bir betik ekliyorsa ilgili kodu bulun (çoğu zaman bir modal pencere, çekmece ya da menü kitaplığıdır) ve `<body>` yerine iletişim kutusunun arkasındaki içeriği hedefleyecek biçimde değiştirin.
3. Odağı ve okumayı açık bir modal iletişim kutusunun içinde tutmak için iletişim kutusunun dışındaki sayfa içeriğinde `inert` özniteliğini ya da bunu sizin yerinize halleden, `showModal()` ile açılan yerleşik bir `<dialog>` öğesini kullanmayı düşünün.
4. İletişim kutularını ana içeriği saran öğenin dışına yerleştirin; böylece bu öğe, iletişim kutusunu etkilemeden gizlenebilir ya da `inert` yapılabilir.
5. Bir iletişim kutusu açılırken eklediğiniz her şeyin, kutu kapanınca yeniden kaldırıldığından emin olun.

## Örnekler

```html incorrect
<body aria-hidden="true">
  <main>…</main>
  <div role="dialog" aria-modal="true" aria-label="Giriş yap">…</div>
</body>
```

```html correct
<body>
  <main inert>…</main>
  <div role="dialog" aria-modal="true" aria-label="Giriş yap">…</div>
</body>
```
