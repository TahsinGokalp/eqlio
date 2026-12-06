---
title: Metne arka planıyla daha güçlü bir kontrast verin
criteria: 1.4.6
---

## Ne anlama geliyor

Bu metnin rengi ile arkasındaki renk, AAA düzeyi için birbirinden yeterince ayrı değil. AA düzeyi normal metin için en az 4,5:1, büyük metin için en az 3:1 kontrast oranı ister; AAA düzeyi ise normal metin için en az 7:1, büyük metin için en az 4,5:1 ister. Büyük metin 24 CSS pikseli ya da daha büyük, kalın yazıda ise yaklaşık 18,7 piksel ya da daha büyük metindir.

AA düzeyini karşılayan ama AAA düzeyini karşılamayan metni pek çok kişi okuyabilir; ancak kontrast duyarlılığı daha düşük olanlar, örneğin pek çok az gören kişi, onu daha zor okur.

Otomatik denetim oranı hesaplanmış renklerden bulur. Arka planı her zaman belirleyemez: görsellerin, renk geçişlerinin, yarı saydam katmanların ya da sözde öğelerin üzerindeki metin, kesin olarak geçti ya da kaldı yerine "İnsan bakmalı" olarak bildirilebilir. Bunları bir renk seçiciyle gözle denetleyin. Devre dışı kontroller, logolar ve yalnızca süs amaçlı metinler bu gereksinimin dışındadır.

Bu bir AAA düzeyi başarı ölçütüdür. WCAG, AAA düzeyinin bütün siteler için genel bir hedef olarak şart koşulmasını önermez; bu kuralın bulguları puanı değiştirmez.

## Kimleri etkiliyor

- Harfleri birbirinden ayırmak için güçlü kontrasta ihtiyaç duyan az gören kişiler.
- Bazı renk çiftlerini başkalarının gördüğünden daha birbirine yakın gören, renk görme eksikliği olan kişiler.
- Kontrast duyarlılığı çoğu zaman yaşla birlikte azalan yaşlı kişiler.
- Parlak ışıkta ya da loş veya düşük kaliteli bir ekranda okuyan herkes.

## Nasıl düzeltilir

1. Metnin rengini ve arkasındaki gerçek arka plan rengini, varsa üstteki katmanla birlikte bulun.
2. Oran 7:1'e, büyük metinde 4,5:1'e ulaşana kadar metni koyulaştırın ya da arka planı açın (koyu temalarda tersini yapın).
3. Her durumu denetleyin: fareyle üzerine gelme, odak, ziyaret edilmiş bağlantılar, yer tutucular ve hata iletileri de metin içerdiklerinde hesaba katılır.
4. Görsellerin üzerindeki metinde metnin arkasına düz ya da yarı saydam bir zemin ekleyin.
5. Düzeltmenin her yere birden uygulanması için tasarım sisteminizdeki renk değişkenlerini güncelleyin.

## Örnekler

```html incorrect
<p style="color: #767676; background: #ffffff;">30 gün içinde ücretsiz iade.</p>
```

```html correct
<p style="color: #4d4d4d; background: #ffffff;">30 gün içinde ücretsiz iade.</p>
```
