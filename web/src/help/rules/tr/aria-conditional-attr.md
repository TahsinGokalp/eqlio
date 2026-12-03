---
title: ARIA özniteliklerini yalnızca öğenin rolünün izin verdiği yerde kullanın
criteria: 4.1.2
---

## Ne anlama geliyor

Bazı ARIA özniteliklerine bir öğede yalnızca belirli koşullarda izin verilir. Bu kural sık görülen iki duruma bakar:

- Yerleşik bir onay kutusunun (`<input type="checkbox">`) `aria-checked` değeri, kutunun gerçek işaret durumuyla çelişiyor. Tarayıcı kutunun işaretli olup olmadığını zaten bildirir; bu yüzden `aria-checked` bir şey katmaz, güncel olmadığında da yardımcı teknolojiye çelişkili bilgi verir.
- Sıradan bir tablodaki bir satır (`<tr>`), yalnızca ağaç tablo (tree grid) satırlarına ait olan `aria-expanded`, `aria-level`, `aria-posinset` ya da `aria-setsize` gibi öznitelikler kullanıyor. Düz bir tablonun satırları genişletilemez ya da iç içe yerleştirilemez; bu yüzden bu öznitelikler orada desteklenmez.

Her iki durumda da ekran okuyucu yanlış durumu okuyabilir ya da özniteliği yok sayabilir; böylece geliştiricinin vermek istediği bilgi kullanıcıya hiç ulaşmaz.

## Kimleri etkiliyor

- İşaretli bir kutu için "işaretli değil" duyabilen ya da bir satırın genişletilebildiğini fark etmeyebilen ekran okuyucu kullanıcıları.
- Aynı yanlış ya da eksik durumu alan braille ekran kullanıcıları.
- Araçları kontrolleri aynı bilgiden yola çıkarak tanımlayan sesle kontrol kullanıcıları.

## Nasıl düzeltilir

1. Yerleşik onay kutularından `aria-checked` özniteliğini kaldırın; durumu `checked` özniteliği ve özelliği taşısın. "Kısmen işaretli" durum için bunun yerine öğenin `indeterminate` özelliğini betikle ayarlayın.
2. `aria-checked` özniteliğini bir nedenle tutmanız gerekiyorsa kutu her değiştiğinde betiğin onu da güncellediğinden emin olun ki ikisi hiçbir zaman çelişmesin. Kaldırmak daha basit ve daha güvenlidir.
3. Açılıp kapanan ya da iç içe geçen tablo satırlarında tablonun gerçekten bir ağaç tablo olup olmadığına karar verin. Öyleyse `<table>` öğesine `role="treegrid"` verin ve ağaç tablonun gerektirdiği klavye davranışını sağlayın.
4. Tablo düz bir veri tablosuysa ağaca özgü öznitelikleri satırlarından kaldırın; göster/gizle kontrolünü bir hücrenin içinde düğme olarak sunun ve `aria-expanded` özniteliğini o düğmeye koyun.
5. Denetim uyuşmazlığı bildirir; kalan durumun ekranda gösterilenle örtüştüğünü yine de bir kişinin doğrulaması gerekir.

## Örnekler

```html incorrect
<input type="checkbox" id="news" checked aria-checked="false">
<label for="news">Bülteni bana gönderin</label>
```

```html correct
<input type="checkbox" id="news" checked>
<label for="news">Bülteni bana gönderin</label>
```

```html incorrect
<table>
  <tr aria-expanded="false"><td>2025 faturaları</td><td>12 dosya</td></tr>
</table>
```

```html correct
<table>
  <tr>
    <td><button type="button" aria-expanded="false">2025 faturaları</button></td>
    <td>12 dosya</td>
  </tr>
</table>
```
