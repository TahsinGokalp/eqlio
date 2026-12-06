---
title: Kontrol öğelerini yeterince büyük yapın ya da çevrelerinde boşluk bırakın
criteria: 2.5.8
---

## Ne anlama geliyor

Küçük ve birbirine yakın kontrol öğeleri kolayca ıskalanır ve yanlışlıkla tıklanır. Bir kontrol öğesi en az 24×24 CSS piksel olmalı ya da çevresinde yeterli boşluk bulunmalıdır: merkezine yerleştirilen 24 CSS piksellik bir daire başka bir kontrol öğesine ya da başka bir küçük kontrol öğesinin dairesine değmemelidir.

Kural motorunun kendi `target-size` kuralı bağlantılar ve düğmeler gibi odaklanabilen kontrol öğelerini ölçer. Bu denetim, motorun değerlendirmediği tıklanabilir öğeleri ölçer; örneğin odaklanamayan, tıklama işleyicisi ya da işaretçi imleci olan öğeler. Motorun değerlendirdiği her öğeyi ona bırakır; böylece hiçbir kontrol öğesi iki kez sayılmaz. Boyutunu metin satırının belirlediği cümle içindeki bağlantıları ve çevresinde yeterli boşluk olan kontrol öğelerini bildirmez.

Rolü, tıklama işleyicisi ya da sekme dizini olan küçük bir kontrol öğesini hata olarak bildirir. Tarayıcının kendisinin çizdiği form alanlarını (başarı ölçütündeki kullanıcı aracısı istisnası), yerine etiketine tıklanabilen alanları ve yalnızca işaretçi imlecinden tıklanabilir olduğu anlaşılan öğeleri incelemeye bırakır. Diğer istisnalara, yani aynı işi yapan aynı sayfadaki yeterli boyutta ikinci bir kontrol öğesine ve boyutun zorunlu olmasına bir kişinin karar vermesi gerekir.

## Kimleri etkiliyor

- Titremesi ya da el becerisi sınırlı olan kişiler.
- Dokunmatik ekran, baş işaretçisi ya da başka işaretleme aygıtları kullanan kişiler.
- Hareket hâlindeyken bir aygıt kullanan herkes.

## Nasıl düzeltilir

1. Simge düğmelerini ve diğer küçük kontrol öğelerini en az 24×24 CSS piksel yapın; örneğin `min-width`, `min-height` ya da iç boşlukla.
2. Küçük kontrol öğelerinin arasında, 24 piksellik daireleri birbirine değmeyecek kadar boşluk bırakın.
3. Tıklanabilir `div` ya da `span` öğeleri yerine gerçek `button` ve `a` öğeleri kullanın; bunlar klavyeyle de çalışır.
4. Onay kutusu ve seçenek düğmelerinin etiketini bir `label` öğesiyle tıklanabilir alana katın.

## Örnekler

```html incorrect
<div class="toolbar">
  <div class="icon" onclick="bold()">B</div><div class="icon" onclick="italic()">I</div>
</div>
<style>.icon { width: 16px; height: 16px; }</style>
```

```html correct
<div class="toolbar">
  <button type="button" class="icon" onclick="bold()">B</button>
  <button type="button" class="icon" onclick="italic()">I</button>
</div>
<style>.icon { min-width: 24px; min-height: 24px; }</style>
```
