---
title: Videolara altyazı ekleyin
criteria: 1.2.2
---

## Ne anlama geliyor

Bir `<video>` öğesinde `kind="captions"` değerine sahip bir `<track>` öğesi yok. Videoda konuşma ya da önemli sesler varsa sesi duyamayanların videoyu izlemesinin hiçbir yolu yoktur.

Altyazı, konuşulan sözleri videoyla eş zamanlı olarak metin hâlinde gösterir ve müzik, kahkaha ya da kapı zili gibi önemli sesleri de belirtir. Yalnızca diyaloğu çeviren çeviri altyazıları aynı şey değildir, çünkü izleyicinin diğer sesleri duyabildiğini varsayar.

## Kimleri etkiliyor

- İşitme engelli ve az işiten kişiler.
- Videoyu sessiz izleyenler; örneğin bir kütüphanede, toplu taşımada ya da hoparlörü bozukken.
- Konuşulan dili akıcı bilmeyenler ya da okuyarak daha iyi anlayanlar.
- Sözcükleri hem görüp hem duymaktan yararlanan, bazı bilişsel ya da dikkatle ilgili engelleri olan kişiler.

## Nasıl düzeltilir

1. Bütün konuşmaları, konuşmacı değişikliklerini ve önemli sesleri kapsayan, genellikle WebVTT biçiminde bir altyazı dosyası hazırlayın.
2. Dosyayı videoya `<track kind="captions" src="…" srclang="…" label="…">` ile ekleyin. Altyazının baştan açık olması gerekiyorsa `default` ekleyin.
3. Altyazıyı sesle karşılaştırarak denetleyin: otomatik altyazılar çoğu zaman hata içerir ve düzeltilmesi gerekir.
4. Videoda hiç ses ya da anlamlı bir ses yoksa altyazı gerekmez; videoyu sessiz olarak işaretleyin ya da ses içermediğini belirtin.
5. Video, sayfada zaten bulunan bir metnin medya alternatifiyse ve bu açıkça belirtilmişse altyazı zorunlu değildir.

Denetim yalnızca bir altyazı izi arar. Altyazının doğru, eksiksiz ya da eş zamanlı olup olmadığını anlayamaz; görüntüye gömülü altyazıları da göremez. Bunları bir kişinin gözden geçirmesi gerekir.

## Örnekler

```html incorrect
<video controls src="/media/product-tour.mp4"></video>
```

```html correct
<video controls src="/media/product-tour.mp4">
  <track kind="captions" src="/media/product-tour.tr.vtt" srclang="tr" label="Türkçe" default>
</video>
```
