---
title: Her düğmeye erişilebilir bir ad verin
criteria: 4.1.2
---

## Ne anlama geliyor

Bir `<button>` öğesinin ya da `role="button"` taşıyan bir öğenin erişilebilir adı yok. Yardımcı teknoloji onu yalnızca "düğme" olarak okur; kullanıcılar da basmadan önce ne yaptığını anlayamaz.

Bu durum simge düğmelerinde sık görülür: SVG ile çizilmiş bir "X" kapatma düğmesi, üç çizgili bir menü simgesi ya da tek içeriği `alt` metni olmayan bir görsel olan bir düğme. Etiket var olduğu halde `aria-hidden="true"` ya da `display: none` ile gizlendiğinde de olur.

Otomatik denetim hiç adı olmayan düğmeleri bulur. Bir adın anlamlı olup olmadığını değerlendiremez; "Tıkla", "Düğme" ya da "Simge" denetimi geçer ama kullanıcılara hiçbir şey anlatmaz. Adları kendiniz okuyun.

## Kimleri etkiliyor

- Eyleme dair hiçbir ipucu olmadan yalnızca "düğme" duyan ekran okuyucu kullanıcıları.
- Düğmeye basmak için söyleyebilecekleri bir ada ihtiyaç duyan sesle kontrol kullanıcıları.
- Sayfada dolaşmak için tarayıcının kontrol listesini kullanan ve adsız düğmeleri birbirinden ayıramayan kişiler.

## Nasıl düzeltilir

1. Mümkün olduğunda düğmenin içine görünür bir metin koyun. Bu yalnızca yardımcı teknoloji kullanıcılarına değil, herkese yardımcı olur.
2. Yalnızca simgeden oluşan bir düğmeye eylemi söyleyen bir `aria-label` ekleyin ("Kapat", "Menüyü aç") ya da görsel olarak gizlenmiş bir metin koyun; süs amaçlı simgeye de `aria-hidden="true"` verin.
3. Düğme bir `<img>` içeriyorsa görsele eylemi anlatan bir `alt` verin.
4. `<input type="button">` ya da `<input type="submit">` için `value` özniteliğini doldurun.
5. Simgeyi değil, eylemi adlandırın: "Büyüteç" değil, "Ara".
6. Birkaç düğme benzer işler yapıyorsa her birinin adını farklı yazın; örneğin beş tane "Kaldır" düğmesi yerine "Mavi kupayı kaldır".

## Örnekler

```html incorrect
<button class="close"><svg aria-hidden="true" viewBox="0 0 16 16"><path d="M2 2l12 12M14 2L2 14"/></svg></button>
<button><img src="/icons/search.svg"></button>
```

```html correct
<button class="close" aria-label="Kapat"><svg aria-hidden="true" viewBox="0 0 16 16"><path d="M2 2l12 12M14 2L2 14"/></svg></button>
<button><img src="/icons/search.svg" alt="Ara"></button>
```
