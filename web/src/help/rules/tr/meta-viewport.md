---
title: Kişilerin sayfayı yakınlaştırmasına izin verin
criteria: 1.4.4
---

## Ne anlama geliyor

Sayfanın `<meta name="viewport">` öğesi kişilerin yakınlaştırma yapmasını engelliyor. Ya `user-scalable=no` (ya da `0`) ayarlanmış ya da `maximum-scale` o kadar düşük verilmiş ki sayfa iki katına büyütülemiyor.

Telefonlarda ve tabletlerde küçük metni okunur hâle getirmenin çoğu zaman tek yolu iki parmakla yakınlaştırmadır. Sayfa bunu kapattığında daha büyük metne ihtiyacı olanların buna ulaşmasının yolu kalmaz. Bazı mobil tarayıcılar artık bu ayarları yok sayıyor, ama pek çok uygulama ve gömülü tarayıcı hâlâ uyguluyor; bu yüzden sayfa buna güvenmemelidir.

## Kimleri etkiliyor

- Okumak için metni büyüten az gören kişiler.
- Yaşlılar ve küçük bir ekranda kötü ışıkta okuyan herkes.
- Daha büyük metni daha kolay izleyen, okuma güçlüğü ya da bilişsel engeli olan kişiler.
- Görsellerde, haritalarda ya da grafiklerde küçük ayrıntıları görmek için yakınlaştıranlar.

## Nasıl düzeltilir

1. `content` özniteliğinden `user-scalable=no` ya da `user-scalable=0` değerini kaldırın.
2. `maximum-scale` değerini kaldırın ya da en az `2` yapın (kişilerin iki katın çok ötesine yakınlaştırabilmesi için `5` ya da daha yüksek bir değer daha iyidir).
3. Duyarlı sayfaların çoğunun ihtiyaç duyduğu `width=device-width, initial-scale=1` ayarını koruyun.
4. Yakınlaştırıldığında düzenin hâlâ çalıştığını denetleyin: metin yeniden akmalı, kesilmemeli ve üst üste binmemelidir.
5. Yakınlaştırma, örneğin bir form alanı odak aldığında düzenin kaymasını önlemek için kapatıldıysa bunun yerine nedeni düzeltin; örneğin form alanlarına en az 16 piksel yazı boyutu verin.

Denetim yalnızca görüntü alanı ayarlarını okur. Sayfanın %200 yakınlaştırmada hâlâ iyi çalışıp çalışmadığını anlayamaz; bunu kendiniz test edin.

## Örnekler

```html incorrect
<meta name="viewport" content="width=device-width, initial-scale=1, maximum-scale=1, user-scalable=no">
```

```html correct
<meta name="viewport" content="width=device-width, initial-scale=1">
```
