---
title: Kullanımdan kaldırılan ARIA rollerinin yerine güncel rolleri kullanın
criteria: 4.1.2
---

## Ne anlama geliyor

Bir öğe, ARIA belirtimlerinde kullanımdan kaldırılmış bir `role` değeri kullanıyor. Kullanımdan kaldırılan roller eski sayfalar bozulmasın diye belirtimlerde hâlâ yer alır, ama geliştiricilerden bunları kullanmamaları istenir; tarayıcılar ve yardımcı teknolojiler bu rolleri desteklemeyi bırakabilir ya da hiçbir zaman iyi desteklememiş olabilir. `directory` ile dijital yayıncılık rollerinden `doc-biblioentry` ve `doc-endnote` bunlara örnektir.

Kullanımdan kaldırılmış bir rol belirsiz bir şey olarak okunabilir ya da tamamen yok sayılabilir; o zaman öğe hiç rolü yokmuş gibi ele alınır. Her iki durumda da geliştiricinin amaçladığı yapı, örneğin bir kayıt listesi, güvenilir biçimde aktarılmaz.

Denetim, bildiği belirtimlerde kullanımdan kaldırılmış rolleri tanır. Bir rol daha sonraki bir sürümde kullanımdan kaldırılabilir; bu yüzden yeni bileşenler yaparken güncel belirtime bakmakta yarar var.

## Kimleri etkiliyor

- Bir öğe grubunun liste olduğunu ya da kaç öğe içerdiğini duyamayabilen ekran okuyucu kullanıcıları.
- Aynı yapısal ipuçlarını kaybeden braille ekran kullanıcıları.
- Listeden listeye atlamak gibi, öğe türüne göre gezinen kişiler.

## Nasıl düzeltilir

1. `role="directory"` yerine düz bir liste kullanın: `<li>` öğeleri içeren bir `<ul>` ya da `<ol>`; yerleşik öğeleri kullanamıyorsanız `role="list"` ve `role="listitem"`.
2. `doc-endnote` öğelerinde rolü her nottan kaldırın ve notları, `role="doc-endnotes"` ile işaretlenmiş kapsayıcının içindeki bir listede liste öğeleri olarak sıralayın.
3. `doc-biblioentry` öğelerinde aynısını `role="doc-bibliography"` ile işaretlenmiş bir kapsayıcının içinde yapın: bir listenin içinde liste öğeleri.
4. Rol yalnızca biçimlendirme ya da betik için bir tutamak olarak eklendiyse onun yerine bir sınıf ya da veri özniteliği kullanın.
5. Listenin ve öğe sayısının okunduğunu doğrulamak için sonucu bir ekran okuyucuyla deneyin.

## Örnekler

```html incorrect
<ul role="directory">
  <li><a href="#intro">Giriş</a></li>
  <li><a href="#setup">Kurulum</a></li>
</ul>
```

```html correct
<ul>
  <li><a href="#intro">Giriş</a></li>
  <li><a href="#setup">Kurulum</a></li>
</ul>
```

```html incorrect
<section role="doc-endnotes">
  <div role="doc-endnote" id="note1">2024 yılı anket verileri.</div>
</section>
```

```html correct
<section role="doc-endnotes">
  <ol>
    <li id="note1">2024 yılı anket verileri.</li>
  </ol>
</section>
```
