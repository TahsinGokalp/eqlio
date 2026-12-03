---
title: Her form alanına bir etiket verin
criteria: 4.1.2
---

## Ne anlama geliyor

`<input>`, `<select>` ya da `<textarea>` gibi bir form alanının erişilebilir adı yok. Yardımcı teknolojiye alanın ne için olduğunu söyleyen hiçbir şey yok: bir `<label>` öğesine bağlı değil, `aria-label` ya da `aria-labelledby` verilmemiş, `title` de yok. Ekran okuyucu bu durumda yalnızca "metin düzenle" ya da "birleşik giriş kutusu" der ve kullanıcı ne yazacağını tahmin etmek zorunda kalır.

Yer tutucu metin güvenilir bir alternatif değildir. Kullanıcı yazmaya başlar başlamaz kaybolur, çoğu zaman kontrastı düşüktür ve tarayıcılar ile yardımcı teknolojiler onu her zaman etiket olarak ele almaz.

Denetim bir alanın adı olup olmadığını anlayabilir. Adın açık olup olmadığını ya da alanın gerçekte istediğiyle örtüşüp örtüşmediğini anlayamaz; etiketleri bağlamı içinde bir kişinin okuması gerekir.

## Kimleri etkiliyor

- Yakındaki metni göremeyen ve alanın adına bağımlı olan ekran okuyucu kullanıcıları.
- Bir alana geçmek için alanın etiketini söyleyen sesle kontrol kullanıcıları.
- Yazarken etiketin görünür kalmasına ihtiyaç duyan bilişsel engeli ya da bellek sorunu olan kişiler.
- Hedefi büyüten tıklanabilir bir `<label>` öğesinden yararlanan motor engelli kişiler.

## Nasıl düzeltilir

1. Her alan için görünür bir `<label>` ekleyin ve onu `for` özniteliği ile eşleşen bir `id` üzerinden bağlayın ya da alanı `<label>` öğesinin içine yerleştirin.
2. Etiket metni neyin girileceğini anlatsın: "E-posta adresi", "Doğum tarihi".
3. Görünür bir etiket tasarıma gerçekten sığmıyorsa, örneğin bir "Ara" düğmesinin yanındaki tek bir arama alanında, `aria-label` kullanın ya da `aria-labelledby` ile sayfadaki mevcut bir metne başvurun.
4. Yalnızca `placeholder` özniteliğine güvenmeyin. Örnek bir değer göstermek için tutabilirsiniz, ama gerçek bir etiket de ekleyin.
5. Bir grup seçenek düğmesi ya da onay kutusu için her seçeneği etiketleyin ve grubu `<legend>` içeren bir `<fieldset>` ile sarın.
6. Gizli girişlerin (`type="hidden"`) etikete ihtiyacı yoktur.

## Örnekler

```html incorrect
<p>E-posta</p>
<input type="email" name="email" placeholder="siz@example.com">
```

```html correct
<label for="email">E-posta</label>
<input type="email" id="email" name="email" placeholder="siz@example.com">
```
