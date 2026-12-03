---
title: Düğme işlevli input öğelerine bir metin etiketi verin
criteria: 4.1.2
---

## Ne anlama geliyor

`button`, `submit` ya da `reset` türündeki bir `<input>` öğesinin erişilebilir adı yok. Bu düğmelerde görünür etiket `value` özniteliğinden gelir. `value` değeri olmayan ya da boş olan bir `type="button"` girişi boş bir düğme olarak görünür ve yardımcı teknoloji, ne yaptığını belirtmeden yalnızca "düğme" der.

Gönderme ve sıfırlama girişleri `value` olmadığında tarayıcıdan varsayılan bir etiket alır ("Gönder", "Sıfırla"), bu yüzden genellikle denetimden geçer. Ama bu varsayılanı kaldıran `value=""` açıkça yazılmışsa kural onları da işaretler.

Denetim bir adın olup olmadığını anlayabilir. "Git" ya da "Tamam" gibi bir adın bağlamında yeterince açık olup olmadığını anlayamaz; bir kişinin etiketi ait olduğu formla birlikte okuması gerekir.

## Kimleri etkiliyor

- Düğmenin ne yapacağına dair hiçbir ipucu olmadan yalnızca "düğme" duyan ekran okuyucu kullanıcıları.
- Düğmeye basmak için söyleyecekleri bir ada ihtiyaç duyan sesle kontrol kullanıcıları.
- `value` eksik olduğunda boş ya da belirsiz bir kontrol gören, görme engeli olmayan kullanıcılar.
- Açık ve belirli etiketlere güvenen bilişsel engelli kişiler.

## Nasıl düzeltilir

1. Düğmenin ne yaptığını söyleyen bir `value` özniteliği ekleyin: `value="Ara"`, `value="Sepete ekle"`.
2. Genel bir fiil yerine belirli bir fiil seçin; "Mesajı gönder", "Gönder"den daha açıktır.
3. Simge ya da daha karmaşık bir içerik gerekiyorsa bunun yerine metin ve görsel içerebilen bir `<button>` öğesi kullanın.
4. `aria-label` özniteliğini yalnızca düğmeye görünür metin vermenin hiçbir yolu yoksa kullanın ve gösterilen simgeyle tutarlı tutun.
5. Gönderme ve sıfırlama girişlerinden `value=""` değerini, yerine gerçek bir metin koymayacaksanız kaldırın.
6. Mümkünse `type="reset"` kullanmayın; yanlışlıkla basılması kolaydır ve kullanıcının girdiklerini siler.

## Örnekler

```html incorrect
<input type="button" onclick="applyFilters()">
<input type="submit" value="">
```

```html correct
<input type="button" value="Filtreleri uygula" onclick="applyFilters()">
<input type="submit" value="Mesajı gönder">
```
