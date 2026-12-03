---
title: Her çerçeveye içeriğini anlatan bir ad verin
criteria: 4.1.2
---

## Ne anlama geliyor

Bir `<iframe>` ya da `<frame>` öğesinin erişilebilir adı yok. `title` özniteliği yok ya da boş; `aria-label` veya `aria-labelledby` da verilmemiş. Ekran okuyucu bu çerçeveye geldiğinde yalnızca "çerçeve" diyebilir ya da gömülü sayfanın adresini okur; bu da nadiren işe yarar.

Çerçeveler çoğu zaman önemli içerik barındırır: videolar, haritalar, ödeme formları, sohbet pencereleri, reklamlar. Bir ad, kişilerin çerçeveye girip girmemeye karar vermesini ve sayfadaki çerçeve listesinde onu yeniden bulmasını sağlar.

Denetim bir adın olup olmadığını anlayabilir. Adın anlamlı olup olmadığını anlayamaz; "iframe" ya da "frame1" gibi bir `title` denetimden geçer ama kimseye yardımcı olmaz. Bu yüzden adları bir kişinin okuması gerekir.

## Kimleri etkiliyor

- Çerçeveye geldiklerinde ya da sayfadaki çerçeveleri listelediklerinde çerçevenin adını duyan ekran okuyucu kullanıcıları.
- Çerçeveye geçmek istediklerinde söyleyecekleri bir ada ihtiyaç duyan sesle kontrol kullanıcıları.
- Adı olmayan bir çerçeveyi yalnızca rolüyle gören braille ekran kullanıcıları.

## Nasıl düzeltilir

1. Her `<iframe>` ve `<frame>` öğesine bir `title` özniteliği ekleyin.
2. Çerçevenin ne içerdiğini ya da ne işe yaradığını birkaç sözcükle anlatın: "Mağaza konum haritası", "Kartla ödeme formu", "Ürün tanıtım videosu".
3. "iframe", "gömülü" ya da "içerik" gibi genel sözcükleri tek başına kullanmayın.
4. Çerçeve süs amaçlıysa ya da yalnızca teknik bir işlev görüyorsa (örneğin gizli bir izleme çerçevesi), onu adsız bırakmak yerine `hidden` ya da `display: none` ile herkesten gizleyin ve içinde odaklanabilir içerik bırakmayın.
5. Gömülü içeriği zaten görünür bir başlık anlatıyorsa metni `title` içinde yinelemek yerine `aria-labelledby` ile o başlığa başvurabilirsiniz.
6. Sayfada birden fazla çerçeve varsa adları birbirinden farklı olsun.

## Örnekler

```html incorrect
<iframe src="https://maps.example/embed?q=harbor+street+12"></iframe>
```

```html correct
<iframe src="https://maps.example/embed?q=harbor+street+12"
        title="Liman Caddesi'ndeki mağazamızı gösteren harita"></iframe>
```
