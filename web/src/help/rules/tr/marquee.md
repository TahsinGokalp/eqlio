---
title: Kayan marquee metnini sabit içerikle değiştirin
criteria: 2.2.2
---

## Ne anlama geliyor

Sayfada bir `<marquee>` öğesi kullanılıyor. Bu öğe metni ya da görselleri ekranda kendiliğinden kaydırır ve kullanıcıya hareketi duraklatmak, durdurmak ya da gizlemek için yerleşik bir yol sunmaz. Öğe HTML'de artık kullanılmamaktadır ve tarayıcılar onu tutarsız biçimde işler.

Hareket eden içeriği okumak da görmezden gelmek de zordur. Durmadan kayan metni yavaş okuyanlar tamamen kaçırabilir; hareket de dikkati sayfanın geri kalanından uzaklaştırır. Başka içerikle birlikte beş saniyeden uzun süre hareket eden içerik, kullanıcıya onu duraklatma, durdurma ya da gizleme olanağı vermelidir; `<marquee>` öğesinde bunların hiçbiri yoktur.

Denetim öğenin kendisini bulur. CSS animasyonları ya da betikle yapılan kayan yazılar gibi başka türde hareketli içerikleri algılamaz; bunları bir kişinin aynı gerekliliğe göre gözden geçirmesi gerekir.

## Kimleri etkiliyor

- Bir şey durmadan hareket ederken sayfanın geri kalanına odaklanmakta zorlanan, dikkatle ilgili ya da bilişsel engeli olan kişiler.
- Hareket eden metni yeterince hızlı okuyamayan az gören kişiler ya da disleksi dahil okuma güçlüğü olanlar.
- Ekranın yalnızca bir bölümünü gören ve kayan metni görüş alanından çıktığında kaçıran ekran büyüteci kullanıcıları.
- Hareketin rahatsızlık verebildiği vestibüler bozukluğu olan kişiler.

## Nasıl düzeltilir

1. `<marquee>` öğesini kaldırın ve içeriğini normal, sabit bir metin olarak gösterin.
2. İçerik bir haber ya da duyuru listesiyse onu kısa bir liste olarak gösterin ya da her seferinde bir öğe gösterip kişilerin düğmelerle öğeler arasında geçmesini sağlayın.
3. Hareketi korumanız gerekiyorsa onu CSS ya da betikle yapın ve klavyeyle çalışan, görünür bir duraklatma ya da durdurma kontrolü sunun.
4. Daha az hareket isteyenler için animasyonu kapatarak `prefers-reduced-motion` medya sorgusuna uyun.
5. Mesajın tamamının, kayıp geçmesini beklemeden okunabildiğinden emin olun.

## Örnekler

```html incorrect
<marquee>Ofislerimiz bakım nedeniyle pazartesi günü kapalıdır.</marquee>
```

```html correct
<p class="notice">Ofislerimiz bakım nedeniyle pazartesi günü kapalıdır.</p>
```
