---
title: Her form alanı için tek bir label öğesi kullanın
criteria: 3.3.2
---

## Ne anlama geliyor

Bir form alanı birden çok `<label>` öğesine bağlı; ya aynı hedefi gösteren birkaç `<label for>` öğesiyle ya da alanı saran bir `<label>` ile ayrı bir `<label for>` öğesinin birlikte kullanılmasıyla. Tarayıcılar ve yardımcı teknolojiler bunu tutarsız biçimde ele alır: bazıları bütün etiketleri okur, bazıları yalnızca ilkini, bazıları da yalnızca sonuncusunu. Kullanıcılar alan için eksik ya da kafa karıştırıcı bir ad duyabilir.

Bu çoğu zaman bir ipucu ya da hata iletisi ikinci bir `<label>` olarak yazıldığında ya da bir tasarım etiketi küçük ekranlar için yinelediğinde olur.

Otomatik denetim bir alanı gösteren etiketleri sayar. Asıl adı hangisinin taşıdığını ya da fazladan metnin başka bir yere ait bir ipucu olup olmadığını anlayamaz; buna içeriğe bakarak karar verin.

## Kimleri etkiliyor

- Etiketin yalnızca bir kısmını duyabilen ya da alanın adını beklerken bir ipucu duyan ekran okuyucu kullanıcıları.
- Alana ulaşmak için hangi etiket metnini söyleyeceklerini bilemeyebilen sesle kontrol kullanıcıları.
- Her alan için tek, açık ve tutarlı bir etiketten yararlanan bilişsel engelli kişiler.

## Nasıl düzeltilir

1. Her alan için alanın adını içeren tek bir `<label>` bırakın.
2. İpucu metinlerini, biçim örneklerini ve hata iletilerini `<span>` ya da `<p>` gibi sıradan öğelere dönüştürün ve alandaki `aria-describedby` ile alana bağlayın.
3. Bir etiketin gerçekten birkaç görünür metin parçasını birleştirmesi gerekiyorsa fazladan `<label>` öğeleri yerine `id` değerlerinin listesini içeren bir `aria-labelledby` kullanın.
4. Aynı alan için alanı saran bir `<label>` ile ayrı bir `<label for>` öğesini birlikte kullanmayın.
5. Başka bir ekran boyutu için yinelenmiş bir etiket varsa iki etiket tutmak yerine tek bir öğeyi CSS ile gösterip gizleyin.

## Örnekler

```html incorrect
<label for="dob">Doğum tarihi</label>
<input id="dob" type="text" autocomplete="bday">
<label for="dob">GG/AA/YYYY biçiminde yazın</label>
```

```html correct
<label for="dob">Doğum tarihi</label>
<input id="dob" type="text" autocomplete="bday" aria-describedby="dob-hint">
<p id="dob-hint">GG/AA/YYYY biçiminde yazın</p>
```
