---
title: Her açılır listeye bir etiket verin
criteria: 4.1.2
---

## Ne anlama geliyor

Bir `<select>` öğesinin erişilebilir adı yok. Ona bağlı bir `<label>` yok, `aria-label` ya da `aria-labelledby` de verilmemiş. Ekran okuyucu bir birleşik giriş kutusu ve seçili seçeneği duyurur, ama seçimin ne için yapıldığını söylemez.

Gören bir kullanıcı amacı yakındaki metinden ya da "Seçin…" gibi ilk seçenekten tahmin edebilir. Yardımcı teknoloji bu bağlantıyı kurmaz; ilk seçenek de başka bir şey seçildiği anda görünmez olur.

## Kimleri etkiliyor

- Ne için olduğuna dair hiçbir açıklama olmadan bir liste duyan ekran okuyucu kullanıcıları.
- Alanı seçmek için söyleyecekleri görünür bir etikete ihtiyaç duyan sesle kontrol kullanıcıları.
- Açık ve sürekli görünen bir etiketten yararlanan bilişsel engelli kişiler.
- Alana odaklanmak için düzgün bağlanmış bir `<label>` öğesine tıklayabilen fare ve dokunmatik ekran kullanıcıları.

## Nasıl düzeltilir

1. `for` özniteliği `<select>` öğesinin `id` değeriyle eşleşen görünür bir `<label>` ekleyin ya da `<select>` öğesini `<label>` öğesinin içine yerleştirin.
2. Tasarımda etiket işlevi gören görünür bir metin varsa, örneğin bir tablo sütun başlığı, `aria-labelledby` ile ona başvurun.
3. `aria-label` özniteliğini yalnızca görünür metne gerçekten yer yoksa kullanın ve amacın bağlamdan anlaşıldığından emin olun.
4. Tek etiket olarak "Seçin…" gibi bir yer tutucu seçeneğe ya da `title` özniteliğine güvenmeyin.
5. Etiket metnini kısa tutun ve kişilerin gördüğüyle aynı olsun; böylece sesle kontrol kullanıcıları onu söyleyebilir.

Denetim bir adın olup olmadığını anlayabilir. Adın açık olup olmadığını anlayamaz; buna bir kişinin karar vermesi gerekir.

## Örnekler

```html incorrect
<p>Ülke</p>
<select id="country">
  <option value="">Seçin…</option>
  <option value="de">Almanya</option>
</select>
```

```html correct
<label for="country">Ülke</label>
<select id="country">
  <option value="">Seçin…</option>
  <option value="de">Almanya</option>
</select>
```
