---
title: Her özel anahtara, onay kutusuna ve seçenek düğmesine ad verin
criteria: 4.1.2
---

## Ne anlama geliyor

Özel bir açma kapama kontrolü olarak yapılmış bir öğenin erişilebilir adı yok. Denetim `checkbox`, `switch`, `radio`, `menuitemcheckbox` ve `menuitemradio` rollerini taşıyan öğeleri kapsar. Yardımcı teknoloji kontrolün türünü ve açık mı kapalı mı olduğunu bildirebilir, ama neyi açıp kapattığını bildiremez.

Yerleşik `<input type="checkbox">` ve `<input type="radio">` öğeleri adlarını bir `<label>` öğesinden alır. ARIA rolü verilmiş bir `<div>` ya da `<span>` ise `<label for>` kullanamaz; bu yüzden adın kendi metninden, `aria-label` ya da `aria-labelledby` özniteliğinden gelmesi gerekir. Bunların hiçbiri yoksa kullanıcı "anahtar, kapalı" gibi bir şey duyar, başka hiçbir şey duymaz.

Otomatik denetim hiç adı olmayan kontrolleri bulur. Var olan bir adın ayarı iyi anlatıp anlatmadığını değerlendiremez; onu bir kişinin okuması gerekir.

## Kimleri etkiliyor

- Hangi seçeneği değiştirdiklerini anlayamayan ekran okuyucu kullanıcıları.
- Kontrolü kullanmak için söyleyebilecekleri bir ad bulamayan sesle kontrol kullanıcıları.
- Ayarların yanındaki açık etiketlere güvenen ve görünür etiket kontrole bağlı olduğunda bundan yararlanan bilişsel engelli kişiler.

## Nasıl düzeltilir

1. Mümkün olduğunda `<label>` ile birlikte yerleşik bir `<input type="checkbox">` ya da `<input type="radio">` kullanın. Ad, klavye desteği ve durum kendiliğinden gelir.
2. Özel bir kontrolde etiket metnini öğenin içine koyun ya da `aria-labelledby` ile yanındaki görünür etiketin `id` değerini gösterin.
3. `aria-label` özniteliğini yalnızca gösterilecek görünür bir metin olmadığında kullanın ve ifadesini gören kullanıcıların gördüğüyle aynı tutun.
4. Bir seçenek düğmesi grubunda her seçeneğe ad verin, gruba da bir ad verin; örneğin `role="radiogroup"` ve soruyu gösteren `aria-labelledby` ile.
5. Adın durumu ("Açık") değil, ayarı ("E-posta bildirimleri") anlattığından emin olun; durum `aria-checked` özniteliğinden gelir.

## Örnekler

```html incorrect
<span>Koyu tema</span>
<div role="switch" aria-checked="false" tabindex="0"></div>
```

```html correct
<span id="dark-label">Koyu tema</span>
<div role="switch" aria-checked="false" tabindex="0" aria-labelledby="dark-label"></div>
```

```html incorrect
<li role="menuitemcheckbox" aria-checked="true"><svg aria-hidden="true"></svg></li>
```

```html correct
<li role="menuitemcheckbox" aria-checked="true"><svg aria-hidden="true"></svg> Izgarayı göster</li>
```
