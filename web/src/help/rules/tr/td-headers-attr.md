---
title: Tablolardaki headers özniteliklerini aynı tablodaki başlık hücrelerine yönlendirin
criteria: 1.3.1
---

## Ne anlama geliyor

Bir tablo hücresinde `headers` özniteliği var, ama içindeki `id` değerlerinden biri ya da birkaçı aynı tablodaki bir hücreyle eşleşmiyor. `id` yanlış yazılmış, başka bir tablodaki hücreye ait, hiç var olmayan ya da hücrenin kendisini gösteren bir değer olabilir.

`headers` özniteliği bir veri hücresini açıklayan başlık hücrelerini listeler; böylece kullanıcı tabloda dolaşırken ekran okuyucu bunları duyurabilir. Bu bağ koptuğunda kullanıcı yanlış başlıkları duyar ya da hiç başlık duymaz ve bir değerin ne anlama geldiğini kaçırır.

## Kimleri etkiliyor

- Her değeri anlamak için duyurulan başlıklara güvenen ekran okuyucu kullanıcıları.
- Hücreleri tek tek okuyan braille ekran kullanıcıları.
- Okuma modları gibi tabloları başka biçimlere dönüştüren araçları kullananlar.

## Nasıl düzeltilir

1. `headers` özniteliğindeki her `id` için aynı tabloda tam olarak o `id` değerine sahip bir başlık hücresi bulunduğunu denetleyin. Değerler büyük-küçük harfe duyarlıdır ve boşlukla ayrılır.
2. Yanlış yazılmış değerleri düzeltin, artık var olmayanları kaldırın.
3. Bir hücrenin kendi `id` değerini listelemediğinden emin olun.
4. Her başlık hücresine benzersiz bir `id` verin ve bu hücreler için `<th>` kullanın.
5. Tek satırlık sütun başlıkları ve belki tek sütunluk satır başlıkları olan basit bir tabloda genellikle `headers` özniteliğini kaldırıp bunun yerine `scope` ile birlikte `<th>` kullanabilirsiniz.

Denetim başvuruların bir hücreye karşılık geldiğini doğrular. Seçilen başlıkların her hücre için doğru başlıklar olup olmadığını anlayamaz; tabloyu bir ekran okuyucuyla okuyun ya da eşleşmeleri elle denetleyin.

## Örnekler

```html incorrect
<table>
  <tr><th id="item">Ürün</th><th id="price">Fiyat</th></tr>
  <tr><td headers="itme">Çay</td><td headers="cost">3,50</td></tr>
</table>
```

```html correct
<table>
  <tr><th id="item">Ürün</th><th id="price">Fiyat</th></tr>
  <tr><td headers="item">Çay</td><td headers="price">3,50</td></tr>
</table>
```
