---
title: Metnin arka planından açıkça ayrılmasını sağlayın
criteria: 1.4.3
---

## Ne anlama geliyor

Bu metnin rengi ile arkasındaki renk birbirine çok yakın. WCAG bu farkı, 1:1 (hiç fark yok) ile 21:1 (beyaz üzerine siyah) arasında bir kontrast oranıyla ölçer. Normal metin için en az 4,5:1 gerekir. Büyük metin için en az 3:1 yeterlidir; büyük metin 24 CSS pikseli ya da daha büyük, kalın yazıda ise yaklaşık 18,7 piksel ya da daha büyük metindir.

Bu oranların altındaki metni pek çok kişi zor okur ya da hiç okuyamaz; özellikle güneş altında bir telefonda ya da kalitesiz bir ekranda.

Otomatik denetim oranı hesaplanmış renklerden bulur. Arka planı her zaman belirleyemez: görsellerin, renk geçişlerinin, yarı saydam katmanların ya da sözde öğelerin üzerindeki metin, kesin olarak geçti ya da kaldı yerine "İnsan bakmalı" olarak bildirilebilir. Bunları bir renk seçiciyle gözle denetleyin. Devre dışı kontroller, logolar ve yalnızca süs amaçlı metinler bu gereksinimin dışındadır.

## Kimleri etkiliyor

- Harfleri birbirinden ayırmak için güçlü kontrasta ihtiyaç duyan az gören kişiler.
- Bazı renk çiftlerini başkalarının gördüğünden çok daha birbirine yakın gören, renk görme eksikliği olan kişiler.
- Kontrast duyarlılığı çoğu zaman yaşla birlikte azalan yaşlı kişiler.
- Parlak ışıkta ya da loş veya düşük kaliteli bir ekranda okuyan herkes.

## Nasıl düzeltilir

1. Metnin rengini ve arkasındaki gerçek arka plan rengini, varsa üstteki katmanla birlikte bulun.
2. Oran 4,5:1'e, büyük metinde 3:1'e ulaşana kadar metni koyulaştırın ya da arka planı açın (koyu temalarda tersini yapın).
3. Her durumu denetleyin: fareyle üzerine gelme, odak, ziyaret edilmiş bağlantılar, yer tutucular ve hata iletileri de metin içerdiklerinde hesaba katılır.
4. Görsellerin üzerindeki metinde, fotoğrafın rastlantısal olarak koyu olan bir bölümüne güvenmek yerine metnin arkasına düz ya da yarı saydam bir zemin ekleyin.
5. Düzeltmenin her yere birden uygulanması için tasarım sisteminizdeki renk değişkenlerini güncelleyin.
6. En düşük değerin biraz üzerini hedefleyin; yuvarlama ve kenar yumuşatma, ince yazı tiplerinin sayıların gösterdiğinden daha açık görünmesine yol açabilir.

## Örnekler

```html incorrect
<p style="color: #999999; background: #ffffff;">30 gün içinde ücretsiz iade.</p>
<button style="color: #ffffff; background: #7fb2f0;">Devam et</button>
```

```html correct
<p style="color: #595959; background: #ffffff;">30 gün içinde ücretsiz iade.</p>
<button style="color: #ffffff; background: #1f5fae;">Devam et</button>
```
