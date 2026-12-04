---
title: Aralıklar artırıldığında da metni okunur tutun
criteria: 1.4.12
---

## Ne anlama geliyor

Bazı kişiler satırlar, paragraflar, harfler ve sözcükler arasında daha fazla boşluk olduğunda daha kolay okur ve bunu bir tarayıcı eklentisiyle ya da kendi stil sayfalarıyla ayarlar. Bunu yaptıklarında sayfa içerik kaybetmemelidir: hiçbir metin kesilmemeli, hiçbir metin başka metnin üstüne binmemelidir.

Tarama sırasında gerçek bir tarayıcı, başarı ölçütünün belirttiği aralıkları her öğeye uygular: yazı boyutunun 1,5 katı satır yüksekliği, paragraflardan sonra yazı boyutunun 2 katı boşluk, 0,12 kat harf aralığı ve 0,16 kat sözcük aralığı. Denetim metni önce ve sonra karşılaştırır. Daha önce tamamını gösterdiği metni artık kesen, gizli taşması olan her kutuyu hata olarak bildirir; bu çoğu zaman sabit yüksekliği ya da genişliği olan bir kutudur.

Üç noktayla ya da satır sınırıyla kısaltılan metin ve artık başka metnin üstüne binen metin incelemeye bırakılır: metnin tamamı başka bir yerde olabilir ya da üst üste binme bilerek yapılmış olabilir. Denetim sayfaya yüklendiği hâliyle bakar; menüleri, iletişim kutularını ve araç ipuçlarını elle denetleyin.

## Kimleri etkiliyor

- Okumak için daha fazla boşluğa ihtiyaç duyan disleksili ya da az gören kişiler.
- Kendi stil sayfalarını ya da okuma araçlarını kullanan kişiler.

## Nasıl düzeltilir

1. Metin içeren kutulara sabit bir `height` vermeyin; `min-height` kullanın ya da büyümelerine izin verin.
2. Metin başka bir yolla tam gösterilmiyorsa metin içeren kutularda `overflow: hidden` kullanmayın.
3. Düğmeleri, sekmeleri ve etiketleri sabit genişlik ve yükseklik yerine iç boşlukla boyutlandırın.
4. Gezinmede ve kartlarda daha uzun satırlara yer bırakın; örneğin öğelerin alt satıra geçmesine izin verin.
5. Bir metin aralığı yer imi betiği ya da eklentisiyle deneyin ve bütün metnin görünür kaldığını doğrulayın.

## Örnekler

```css incorrect
.card-title {
  height: 2.4em;
  overflow: hidden;
}
```

```css correct
.card-title {
  min-height: 2.4em;
}
```
