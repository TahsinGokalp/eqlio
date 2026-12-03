---
title: Her başlık hücresinin bazı verileri etiketlediğinden emin olun
criteria: 1.3.1
---

## Ne anlama geliyor

Bir veri tablosunda `<th>` ya da bir başlık rolüyle işaretlenmiş, ama hiçbir veri hücresini açıklamayan bir başlık hücresi var. Çoğu zaman bir sütun başlığının altında hücre yoktur, bir satır başlığının yanında hücre yoktur ya da `<th>` yalnızca metni kalın göstermek için kullanılmıştır.

Ekran okuyucular kullanıcılara hangi satırda ve sütunda olduklarını söylemek için başlık hücrelerini kullanır. Etiketleyecek bir şeyi olmayan bir başlık, tablonun yapısını kafa karıştırıcı hâle getirir ve başlıklarla veriler arasındaki gerçek ilişkinin doğru işaretlenmediği anlamına gelebilir.

## Kimleri etkiliyor

- Tablolarda hücre hücre gezinen ve başlıklara güvenen ekran okuyucu kullanıcıları.
- Hücreleri tek tek okuyan braille ekran kullanıcıları.
- Okuma modlarını ya da tabloları başka biçimlere dönüştüren araçları kullananlar.

## Nasıl düzeltilir

1. İşaretlenen başlık hücresini bulun ve ait olduğu satıra ve sütuna bakın.
2. Veri eksikse başlığın altına ya da yanına ait hücreleri ekleyin. Değerin olmadığı yerlerde boş `<td>` hücreleri sorun değildir.
3. Başlık tabloya ait değilse kaldırın.
4. Hücre bir başlık değil de yalnızca vurgulanmış bir metinse onu `<td>` yapın ve CSS ile biçimlendirin.
5. Tablo yalnızca sayfa düzeni için kullanılıyorsa bütün `<th>` öğelerini kaldırın ve tabloya `role="presentation"` verin ya da daha iyisi, düzen için CSS kullanın.
6. Birkaç sütuna ya da satıra yayılan başlıklarda, tarayıcının hangi hücreleri kapsadıklarını çıkarabilmesi için `colspan`, `rowspan` ve `scope` değerlerini ayarlayın.

Denetim eşleşen veri hücresi olmayan başlıkları bulabilir. Tablonun yapısının verilerin anlamıyla örtüşüp örtüşmediğine yine de bir kişinin karar vermesi gerekir.

## Örnekler

```html incorrect
<table>
  <tr><th>Ad</th><th>Görev</th><th>Telefon</th></tr>
  <tr><td>Ana Silva</td><td>Editör</td></tr>
  <tr><td>Ben Okafor</td><td>Tasarımcı</td></tr>
</table>
```

```html correct
<table>
  <tr><th>Ad</th><th>Görev</th></tr>
  <tr><td>Ana Silva</td><td>Editör</td></tr>
  <tr><td>Ben Okafor</td><td>Tasarımcı</td></tr>
</table>
```
