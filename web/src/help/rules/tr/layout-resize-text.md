---
title: Sayfa %200 yakınlaştırıldığında metni eksiksiz tutun
criteria: 1.4.4
---

## Ne anlama geliyor

Az gören kişiler metni büyütmek için sayfaları yakınlaştırır. %200 yakınlaştırmada bütün metin yerinde olmalıdır: hiçbiri kesilmemeli, başka içeriğin arkasında kalmamalı ya da başka metnin üstüne binmemelidir.

Tarama sırasında gerçek bir tarayıcı sayfayı, bir tarayıcının yaptığı gibi, görüntü alanı CSS piksel cinsinden yarı genişlikte ve yarı yükseklikte olacak biçimde %200 yakınlaştırılmış gibi dizer. Denetim metni önce ve sonra karşılaştırır. Daha önce tamamını gösterdiği metni artık kesen, gizli taşması olan her kutuyu hata olarak bildirir; bu çoğu zaman metnini artık sığdıramayan, sabit yüksekliği ya da genişliği olan bir kutudur.

Üç noktayla ya da satır sınırıyla kısaltılan metin ve artık başka metnin üstüne binen metin incelemeye bırakılır. Taramanın ilk ekran boyutu 640 pikselden darsa denetim çalışmaz: yarısı, yeniden akış denetiminin zaten kapsadığı 320 pikselden dar olur. Denetim, bazı tarayıcıların sunduğu yalnızca metni büyütmeyi denemez; bunu elle deneyin.

## Kimleri etkiliyor

- Okumak için sayfayı yakınlaştıran az gören kişiler.
- Daha büyük metni tercih eden yaşlı kişiler.
- Küçük ya da uzaktaki ekranlarda okuyan kişiler.

## Nasıl düzeltilir

1. Yazı boyutları ve metin içeren kutular için göreli birimler (`rem`, `em`, `%`) kullanın.
2. Metin içeren kutulara `overflow: hidden` ile birlikte sabit bir `height` ya da `width` vermeyin.
3. Dar genişliklerde gezinmenin ve araç çubuklarının alt satıra geçmesine ya da bir menüde toplanmasına izin verin.
4. Görüntü alanı meta öğesinde `maximum-scale` ya da `user-scalable=no` ile yakınlaştırmayı engellemeyin.
5. Sayfayı bir tarayıcıda %200 yakınlaştırın ve bütün metnin eksiksiz göründüğünü doğrulayın.

## Örnekler

```css incorrect
.teaser {
  width: 50%;
  height: 24px;
  overflow: hidden;
}
```

```css correct
.teaser {
  width: 50%;
  min-height: 1.5rem;
}
```
