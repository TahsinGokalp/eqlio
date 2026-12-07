---
title: Kontrol öğelerini en az 44×44 CSS piksel yapın
criteria: 2.5.5
---

## Ne anlama geliyor

AAA düzeyi, tıklama ve dokunma hedeflerinin en az 44×44 CSS piksel olmasını ister. AA düzeyindeki ölçütten (24×24 piksel) farklı olarak boşluk istisnası yoktur: çevresinde boşluk olsa da küçük bir kontrol öğesi bildirilir.

Denetim, sayfadaki her tıklanabilir öğeyi sayfa yüklendiği haliyle ölçer: bağlantılar, düğmeler, form alanları, kontrol rolü, tıklama işleyicisi ya da sekme dizini olan öğeler ve işaretçi imleci veren öğeler. Boyutunu metin satırının belirlediği cümle içindeki bağlantıları bildirmez. Tarayıcının kendisinin çizdiği form alanlarını, yerine etiketine tıklanabilen alanları ve yalnızca işaretçi imlecinden tıklanabilir olduğu anlaşılan öğeleri incelemeye bırakır. Sayfadaki başka bir kontrol öğesinin aynı işi yeterli boyutta yapıp yapmadığına ya da boyutun zorunlu olup olmadığına bir kişinin karar vermesi gerekir.

Bu bir AAA düzeyi başarı ölçütüdür. WCAG, AAA düzeyinin bütün siteler için genel bir hedef olarak şart koşulmasını önermez; bu kuralın bulguları puanı değiştirmez.

## Kimleri etkiliyor

- Titremesi olan, el becerisi sınırlı ya da başka motor engeli olan kişiler.
- Dokunmatik ekran, baş işaretçisi ya da başka işaretleme aygıtları kullanan kişiler.
- Ekranı büyüten ve işaretçiyi daha az hassas kullanan az gören kişiler.
- Hareket halindeyken bir aygıt kullanan herkes.

## Nasıl düzeltilir

1. Kontrol öğesine `min-width`, `min-height` ya da iç boşlukla en az 44×44 CSS piksel boyut verin.
2. Küçük bir simge gerekiyorsa simgeyi küçük tutun, ama çevresindeki tıklanabilir alanı iç boşlukla büyütün.
3. Küçük bir kontrol öğesi büyüyemiyorsa aynı sayfada aynı işi yapan ve yeterince büyük başka bir kontrol öğesi sunun.

## Örnekler

```html incorrect
<button type="button" aria-label="Kapat" style="width: 24px; height: 24px; padding: 0">×</button>
```

```html correct
<button type="button" aria-label="Kapat" style="min-width: 44px; min-height: 44px">×</button>
```
