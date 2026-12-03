---
title: Özel giriş alanlarına ad verin
criteria: 4.1.2
---

## Ne anlama geliyor

Giriş rolü taşıyan bir öğenin erişilebilir adı yok. Kapsanan roller `combobox`, `listbox`, `searchbox`, `slider`, `spinbutton` ve `textbox`'tır. Bunlar genellikle `<div>` öğelerinden betikle yapılmış özel alanlardır; bu yüzden yerleşik form öğeleri gibi `<label for>` kullanamazlar. Adlarını `aria-label`, `aria-labelledby` ya da `title` özniteliğinden almaları gerekir.

Adı olmayan bir alan yalnızca rolüyle okunur; örneğin "metin düzenle" ya da "kaydırıcı". Kullanıcı ne yazacağını ya da neyi seçeceğini anlayamaz. Yer tutucu metin ya da yakındaki bir başlık, kodda alana bağlanmadıkça ad sayılmaz.

Denetim, hiç adı olmayan alanları bulur. Adın doğru olup olmadığını ya da görünür etiketle örtüşüp örtüşmediğini anlayamaz; buna bir insanın bakması gerekir.

## Kimleri etkiliyor

- Ne işe yaradığını bilmeden bir alana gelen ekran okuyucu kullanıcıları.
- Bir alanı genellikle görünür etiketini söyleyerek etkinleştiren sesle kontrol kullanıcıları; bu ancak etiket aynı zamanda alanın adıysa çalışır.
- Etiketleri sesli okuyan ya da formları sadeleştiren araçlar kullanan bilişsel engelli kişiler.

## Nasıl düzeltilir

1. Bunun yerine yerleşik bir öğe kullanmayı düşünün: `<label>` ile birlikte `<input>`, `<select>` ya da `<textarea>` çoğu ihtiyacı karşılar ve klavye desteğini de beraberinde getirir.
2. Özel alanı koruyacaksanız ona görünür bir etiket verin ve etiketin `id` değerini gösteren `aria-labelledby` ile bağlayın.
3. Görünür bir etikete yer yoksa `aria-label` kullanın, ama alanın amacının gören kullanıcılar için de açık olduğundan emin olun; örneğin bir simge ve onun araç ipucuyla.
4. Sesli komutların çalışması için adı görünür etiket metniyle aynı yapın ya da en azından onunla başlatın.
5. Yalnızca `aria-placeholder` özniteliğine ya da yer tutucu metne güvenmeyin; bunlar ad değil, ipucudur.

## Örnekler

```html incorrect
<p>Teslimat notları</p>
<div role="textbox" contenteditable="true" aria-multiline="true"></div>
```

```html correct
<p id="notes-label">Teslimat notları</p>
<div role="textbox" contenteditable="true" aria-multiline="true"
     aria-labelledby="notes-label"></div>
```

```html incorrect
<div role="slider" tabindex="0" aria-valuenow="40"
     aria-valuemin="0" aria-valuemax="100"></div>
```

```html correct
<div role="slider" tabindex="0" aria-valuenow="40"
     aria-valuemin="0" aria-valuemax="100" aria-label="Ses düzeyi"></div>
```
