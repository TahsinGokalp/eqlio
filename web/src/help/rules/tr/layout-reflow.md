---
title: İçeriğin dar bir ekrana yana kaydırmadan sığmasını sağlayın
criteria: 1.4.10
---

## Ne anlama geliyor

Masaüstü tarayıcısını %400 yakınlaştıran kişiler sayfayı yalnızca 320 CSS piksel genişliğinde, küçük bir telefon kadar dar bir görüntü alanında görür. İçerik bu durumda yalnızca aşağı ve yukarı kayan tek bir sütuna yeniden akmalıdır. Her satırı okumak için yana kaydırmak gerekiyorsa ya da içeriğin bir bölümü kenarda kesiliyorsa sayfa zor kullanılır ya da hiç kullanılamaz.

Tarama sırasında gerçek bir tarayıcı sayfayı 320 CSS piksele daraltır. Denetim, ekranın kenarından taşan her öğeyi (en dıştakini) hata olarak bildirir. Veri tabloları, kod, haritalar, videolar, çerçeveler ve iki boyut gerektiren diğer içerikler başarı ölçütünün izin verdiği gibi yana kayabilir ve bildirilmez. Gizli taşması olan bir kutunun bu genişlikte yeni kestiği metin de bildirilir.

Bazı sonuçlar incelemeye bırakılır: ekrandan geniş bir görsel ya da çizim, kendi kutusunda yana kayan bir bölüm, karusel gibi yandaki içeriği kesen bir kutu, üç noktayla kısaltılan metin ve başka metnin üstüne yeni binen metin. Bunlar bilerek yapılmış olabilir ya da iki boyut gerektirebilir; karar bir kişiye kalır. Denetim sayfaya yüklendiği hâliyle bakar; menüleri, iletişim kutularını ve diğer durumları elle denetleyin.

## Kimleri etkiliyor

- Okumak için sayfayı yakınlaştıran az gören kişiler.
- Telefon ya da dar bir tarayıcı penceresi kullanan kişiler.
- Her satır için ileri geri kaydırırken nerede olduklarını kaybeden okuma ya da dikkat güçlüğü yaşayan kişiler.

## Nasıl düzeltilir

1. Piksel cinsinden sabit genişlikler yerine esnek düzenler (flexbox, grid) ve göreli genişlikler kullanın.
2. Görsellerin ve medyanın `max-width: 100%` ve `height: auto` ile küçülmesine izin verin.
3. Dar genişliklerde sütunları, araç çubuklarını ve gezinmeyi medya sorgularıyla alt alta dizin.
4. Uzun sözcüklerin ve adreslerin `overflow-wrap: anywhere` ile bölünmesine izin verin.
5. Geniş veri tablolarını ve kodu kendi başına yana kayan bir kapsayıcıya koyun; sayfanın geri kalanı kaymasın.
6. Sayfayı 1280 piksel genişliğindeki bir masaüstü tarayıcısında %400 yakınlaştırın ve hiçbir şeyin yana kaydırma gerektirmediğini doğrulayın.

## Örnekler

```css incorrect
.content {
  width: 960px;
}
```

```css correct
.content {
  max-width: 960px;
}

img {
  max-width: 100%;
  height: auto;
}
```
