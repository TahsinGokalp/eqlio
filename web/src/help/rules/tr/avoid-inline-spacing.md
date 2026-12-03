---
title: Satır içi stillerle verilen metin aralıklarını kullanıcının değiştirebilmesine izin verin
criteria: 1.4.12
---

## Ne anlama geliyor

Bir öğe `style` özniteliğinde `line-height`, `letter-spacing` ya da `word-spacing` değeri veriyor ve bunu `!important` ile işaretliyor. `!important` ile işaretlenmiş satır içi stiller neredeyse bütün kullanıcı stil sayfalarından, tarayıcı eklentilerinden ve okuma araçlarından üstün gelir; bu yüzden rahat okumak için daha geniş aralığa ihtiyaç duyan kişiler bu metindeki aralığı değiştiremez.

WCAG, kullanıcıların içerik ya da işlev kaybı olmadan satır yüksekliğini yazı boyutunun 1,5 katına, paragraf aralığını 2 katına, harf aralığını 0,12 katına ve sözcük aralığını 0,16 katına çıkarabilmesini bekler. Bu ancak sayfa bu değerleri sabitlemezse mümkündür.

Otomatik denetim yalnızca satır içi `style` özniteliklerine bakar. Stil sayfalarınızdaki `!important` kurallarını göremez ve aralık arttığında metnin üst üste binip binmediğini ya da kesilip kesilmediğini test etmez. Sayfanın tamamını denetlemek için bir metin aralığı yer imi uygulaması ya da kullanıcı stil sayfası deneyin.

## Kimleri etkiliyor

- Harfler, sözcükler ve satırlar arasında daha fazla boşluk olduğunda çoğu zaman daha kolay okuyan disleksili kişiler.
- Geniş aralığı yakınlaştırmayla birlikte kullanabilen az gören kişiler.
- Daha az sıkışık metinden yararlanan bilişsel engelli kişiler.

## Nasıl düzeltilir

1. Satır içi `line-height`, `letter-spacing` ve `word-spacing` bildirimlerinden `!important` ifadesini kaldırın.
2. Daha da iyisi, aralık değerlerini yönetilmesi ve geçersiz kılınması daha kolay olan stil sayfanıza taşıyın.
3. Metin içeren kapsayıcılara sabit yükseklik vermeyin; böylece aralık arttığında satırlar kayabilir ve kutu büyüyebilir.
4. İçeriğin daha geniş aralıkla da sığacağından emin değilseniz metin kutularında `overflow: hidden` kullanmayın.
5. Yukarıdaki aralık değerlerini uygulayarak test edin ve hiçbir metnin kesilmediğini, üst üste binmediğini ya da gizlenmediğini doğrulayın.

## Örnekler

```html incorrect
<p style="line-height: 1.2 !important; letter-spacing: 0 !important;">
  Teslimat üç ile beş iş günü sürer.
</p>
```

```html correct
<p style="line-height: 1.5; letter-spacing: 0.01em;">
  Teslimat üç ile beş iş günü sürer.
</p>
```
