---
title: Öğede kullanılması yasak olan ARIA özniteliklerini kullanmayın
criteria: 4.1.2
---

## Ne anlama geliyor

Bir öğe, rolü için açıkça yasaklanmış bir ARIA özniteliği kullanıyor. En sık görülen durum, ad almasına izin verilmeyen bir öğede ad bulunmasıdır: `aria-label` ya da `aria-labelledby`. Bu öğeler arasında rolü olmayan düz `<div>` ve `<span>` öğeleri (rolleri `generic`'tir), `role="presentation"` ya da `role="none"` taşıyan öğeler ve `paragraph`, `code`, `strong`, `emphasis`, `deletion`, `insertion`, `subscript`, `superscript` ve `caption` gibi metin düzeyindeki roller vardır.

Tarayıcılar ve ekran okuyucular bu öznitelikleri tutarsız biçimde ele alır. Bazıları etiketi yok sayar ve metin kullanıcıya hiç ulaşmaz; bazıları da etiketi içeriğin yerine okur ve görünür metin kaybolur. Her iki durumda da geliştirici kullanıcının ne duyacağından emin olamaz.

Denetim yasak özniteliği bulur. Geliştiricinin bununla ne anlatmak istediğini bilemez; bu bilgiyi doğru biçimde nasıl aktaracağınıza sizin karar vermeniz gerekir.

## Kimleri etkiliyor

- Kullandıkları yazılıma göre etiketi ya da etiketin yerini aldığı içeriği kaçırabilen ekran okuyucu kullanıcıları.
- Aynı tutarsızlıkla karşılaşan braille ekran kullanıcıları.
- Öğeyi hedeflemek için etikete güvenemeyen sesle kontrol kullanıcıları.

## Nasıl düzeltilir

1. Etiketin ne işe yaraması gerektiğini düşünün. Gören kullanıcıların bir simgeden ya da işaretten edindiği bilgiyi ekliyorsa bu bilgiyi öğenin içinde görünür metin ya da görsel olarak gizlenmiş metin olarak verin.
2. Öğe aslında yıldızlı bir puanlama gibi metin ya da simgelerden oluşan bir görselse ona `role="img"` verin ve `aria-label` özniteliğini koruyun.
3. Öğe aslında etkileşimliyse ad alabilen `<button>` gibi uygun bir kontrol kullanın.
4. Etiket görünür metnin aynısıysa kaldırmanız yeterlidir.
5. `role="none"` ya da `role="presentation"` için rolü ya da özniteliği kaldırın; bir öğe hem anlamsal yapıdan gizlenip hem de ad alamaz.

## Örnekler

```html incorrect
<span aria-label="Puan: 5 üzerinden 4">★★★★☆</span>
<p aria-label="Önemli">Ödeme her ayın ilk günü yapılmalıdır.</p>
```

```html correct
<span role="img" aria-label="Puan: 5 üzerinden 4">★★★★☆</span>
<p><strong>Önemli:</strong> Ödeme her ayın ilk günü yapılmalıdır.</p>
```
