---
title: Her ölçere ad verin
criteria: 1.1.1
---

## Ne anlama geliyor

`role="meter"` taşıyan bir öğenin erişilebilir adı yok. Ölçer, disk kullanımı, pil düzeyi ya da parola gücü gibi, sınırları belli bir aralıktaki bir ölçümü gösterir. Görsel olarak çubuk ve rengi her şeyi anlatır, ama yardımcı teknoloji yalnızca sayıyı bildirebilir. Ad olmadığında ekran okuyucu "ölçer, yüzde 70" gibi bir şey söyler ve neyin ölçüldüğüne dair hiçbir ipucu vermez.

Sayfada birden çok ölçer olduğunda sorun büyür: kullanıcı birkaç sayı duyar ve bunları birbirinden ayıramaz.

Denetim, hiç adı olmayan ölçerleri bulur. Eklediğiniz adın ölçümü iyi anlatıp anlatmadığını ya da değerin kendisinin işe yarar biçimde bildirilip bildirilmediğini değerlendiremez.

## Kimleri etkiliyor

- Bir değeri neye ait olduğunu bilmeden duyan ekran okuyucu kullanıcıları.
- Aynı yalın sayıyı alan braille ekran kullanıcıları.
- Ekrandaki grafikleri anlamlandırmak için okuma araçları kullanan bilişsel engelli kişiler.

## Nasıl düzeltilir

1. Ölçerin görünür bir etiketi varsa etikete bir `id` verin ve ölçerde `aria-labelledby` ile ona bağlayın.
2. Görünür bir etiket yoksa ölçümü adlandıran bir `aria-label` ekleyin; örneğin "Kullanılan depolama alanı".
3. Bunun yerine `<label for>` ile etiketlenmiş yerleşik `<meter>` öğesini kullanmayı düşünün.
4. Ham sayı tek başına anlamlı değilse okunabilir bir karşılığını `aria-valuetext` ile ekleyin; örneğin "7 GB / 10 GB".
5. Bir işin ilerleyişini göstermek için ölçer kullanmayın; bunun için `progressbar` vardır.

## Örnekler

```html incorrect
<div role="meter" aria-valuenow="70" aria-valuemin="0" aria-valuemax="100">
  <div class="fill" style="width: 70%"></div>
</div>
```

```html correct
<span id="storage-label">Kullanılan depolama alanı</span>
<div role="meter" aria-valuenow="70" aria-valuemin="0" aria-valuemax="100"
     aria-labelledby="storage-label" aria-valuetext="7 GB / 10 GB">
  <div class="fill" style="width: 70%"></div>
</div>
```
