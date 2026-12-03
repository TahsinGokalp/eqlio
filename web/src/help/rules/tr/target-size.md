---
title: Tıklama ve dokunma hedeflerini yeterince büyük ya da aralıklı yapın
criteria: 2.5.8
---

## Ne anlama geliyor

Bir bağlantı, düğme ya da başka bir kontrol 24 × 24 CSS pikselden küçük ve başka bir kontrole o kadar yakın ki çevresinde yeterli boşluk kalmıyor. Birbirine sıkışmış küçük hedefler kolayca ıskalanır; parmağın ya da imlecin biraz kayması yanlış hedefin etkinleşmesine yol açar.

Küçük bir hedef, çevresinde yeterli boşluk varsa kabul edilebilir: hedefin ortasına yerleştirilmiş 24 piksel çapında bir daire düşünün; bu daire başka bir hedefe ya da başka bir küçük hedefin dairesine değmemelidir. Bazı istisnalar da vardır; örneğin bir cümlenin içindeki bağlantılar, boyutu sayfa tarafından değil tarayıcı tarafından belirlenen kontroller ve sayfadaki başka bir kontrolün aynı işi yeterli boyutta yaptığı durumlar.

## Kimleri etkiliyor

- Titremesi, sınırlı el becerisi ya da başka motor engelleri olan kişiler.
- Özellikle iri parmaklıysa ya da hareket hâlindeyse dokunmatik ekran kullananlar.
- Yakınlaştırma yapan ve imleci daha az hassas kullanan az gören kişiler.
- Yaşlılar ve daha az hassas bir işaretleme aygıtı kullanan herkes.

## Nasıl düzeltilir

1. `min-width`, `min-height` ya da iç boşluk kullanarak kontrole en az 24 × 24 CSS piksel boyut verin; ana eylemler için daha büyüğünü hedefleyin.
2. Küçük bir görsel simge gerekiyorsa simgeyi küçük tutun ama çevresindeki tıklanabilir alanı iç boşlukla büyütün.
3. Bunlar mümkün değilse komşu hedeflerin arasına, 24 piksellik daireleri üst üste binmeyecek kadar boşluk bırakın.
4. Akan metnin içindeki bir bağlantı gibi bir istisnanın geçerli olup olmadığına bakın; geçerliyse hedef olduğu gibi kalabilir.

Denetim hedeflerin çizildikleri hâliyle boyutunu ve aralığını ölçer. İstisnaları her zaman değerlendiremez; başka içerikle üst üste binen hedeflere de elle bakmak gerekebilir.

## Örnekler

```html incorrect
<button type="button" aria-label="Önceki" style="width: 16px; height: 16px; padding: 0">‹</button>
<button type="button" aria-label="Sonraki" style="width: 16px; height: 16px; padding: 0">›</button>
```

```html correct
<button type="button" aria-label="Önceki" style="min-width: 24px; min-height: 24px">‹</button>
<button type="button" aria-label="Sonraki" style="min-width: 24px; min-height: 24px">›</button>
```
