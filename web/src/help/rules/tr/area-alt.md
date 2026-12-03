---
title: Görsel haritadaki her tıklanabilir alana alternatif metin verin
criteria: 2.4.4, 4.1.2
---

## Ne anlama geliyor

Görsel harita, tek bir görseli birden çok tıklanabilir bölgeye ayırır; her bölge `href` içeren bir `<area>` öğesiyle tanımlanır. Bu bölgelerden en az birinde yardımcı teknolojinin ad olarak kullanabileceği bir metin yok: `alt` özniteliği hiç yok ya da boş, bu boşluğu dolduracak bir `aria-label` veya `aria-labelledby` da bulunmuyor.

Her `<area>` bir bağlantı gibi davranır. Adı yoksa ekran okuyucu dosya adını ya da adresi okuyabilir veya yalnızca "bağlantı" diyebilir; kullanıcı da bağlantının nereye gittiğini anlayamaz. Haritanın bağlı olduğu `<img>` öğesindeki `alt` metni bölgelere ad vermez; her bölgenin kendi adı olmalıdır.

Denetim, hiç adı olmayan alanları bulabilir. Yazdığınız metnin anlattığı bölgeyle gerçekten örtüşüp örtüşmediğini anlayamaz; bu yüzden alternatif metinleri görselle karşılaştırarak gözden geçirin.

## Kimleri etkiliyor

- Her alanı bir bağlantı olarak duyan ve seçim yapmak için adına güvenen ekran okuyucu ve braille ekran kullanıcıları.
- Doğru bölgeyi etkinleştirmek için görünen ya da söylenebilen bir ada ihtiyaç duyan sesle kontrol kullanıcıları.
- Görselleri kapatarak gezinen ve görselin yerinde yalnızca bağlantı metnini görebilen kişiler.

## Nasıl düzeltilir

1. `<map>` içinde `href` taşıyan bütün `<area>` öğelerini bulun.
2. Her birine bağlantının nereye gittiğini ya da ne yaptığını söyleyen bir `alt` verin; örneğin bölgenin adını ya da açtığı sayfayı yazın.
3. Adları, bağlamından ayrı bir liste halinde okunduğunda da alanları birbirinden ayırt ettirecek kadar farklı yazın.
4. `<img>` üzerindeki `alt` metnini de koruyun; bu metin görselin bütününü anlatmalıdır, örneğin "Mağaza reyonlarının haritası".
5. Bölgeler basit şekillerse görsel haritanın yerine görselin üzerine yerleştirilmiş sıradan bağlantıları ya da görselin yanında düz bir bağlantı listesini kullanmayı düşünün. Bunları biçimlendirmek ve küçük ekranlarda çalıştırmak çoğu zaman daha kolaydır.
6. `href` içermeyen bir `<area>` bağlantı değildir ve bu kural onu denetlemez.

## Örnekler

```html incorrect
<img src="/images/floor-plan.png" alt="Mağaza kat planı" usemap="#plan">
<map name="plan">
  <area shape="rect" coords="0,0,200,150" href="/departments/garden">
  <area shape="rect" coords="200,0,400,150" href="/departments/kitchen" alt="">
</map>
```

```html correct
<img src="/images/floor-plan.png" alt="Mağaza kat planı" usemap="#plan">
<map name="plan">
  <area shape="rect" coords="0,0,200,150" href="/departments/garden" alt="Bahçe reyonu">
  <area shape="rect" coords="200,0,400,150" href="/departments/kitchen" alt="Mutfak reyonu">
</map>
```
