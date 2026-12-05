---
title: Odaklanan öğeyi sabit içeriğin arkasında bırakmayın
criteria: 2.4.11
---

## Ne anlama geliyor

Bir öğe klavye odağı aldığında en azından bir bölümü görünür kalmalıdır. Yapışkan üst bilgiler, çerez duyuruları, sohbet düğmeleri ve başka sabit ya da yapışkan öğeler sayfa kaydırılırken çoğu zaman ekranda kalır ve odağı yeni almış öğeyi örtebilir.

Tarama sırasında gerçek bir tarayıcı sayfada Tab ile ilerler. Denetim, odaklanan öğe kendi arka planı olan sabit ya da yapışkan bir öğe tarafından tamamen örtüldüğünde bunu hata olarak bildirir. Örten öğenin kendi arka planı yoksa, odaklanan öğe arkasından yine de görünebileceği için öğeyi incelemeye bırakır. Yalnızca bir bölümü örtülen öğeler bildirilmez.

Denetim sayfaya yüklendiği hâliyle bakar. Sonradan beliren duyurular ya da içeriğin üzerine açılan menüler başka durumlarda odağı örtebilir; bu yüzden sayfada kendiniz de Tab ile ilerleyin.

## Kimleri etkiliyor

- Odaklanan öğe bir duyurunun arkasında kaybolduğunda nerede olduklarını şaşıran klavye kullanıcıları.
- Sabit öğelerin ekranın daha büyük bir bölümünü kapladığı, yakınlaştırma kullanan az gören kişiler.
- Neyi etkinleştirmek üzere olduklarını görmeye ihtiyaç duyan dikkat ya da bellek güçlüğü yaşayan kişiler.

## Nasıl düzeltilir

1. Odaklanan öğelerin yapışkan üst bilginin altına kaydırılması için kaydırılan kapsayıcıya (çoğu zaman `html`) üst bilginin yüksekliği kadar `scroll-padding-top` ekleyin.
2. Fazladan boşluğa ihtiyaç duyan öğelerde, örneğin yapışkan bir alt bilginin önünde, `scroll-margin` kullanın.
3. Çerez ve diğer duyuruları içeriği örtmeyecek biçimde yerleştirin; örneğin sayfanın en üstünde, normal akış içinde.
4. Kişilerin duyuruları ve sohbet pencerelerini kapatabilmesini sağlayın ve bunları her sayfada yeniden açmayın.
5. Yüksek yakınlaştırmada da sayfada Tab ile ilerleyin ve odaklanan öğenin her zaman görülebildiğini doğrulayın.

## Örnekler

```css incorrect
.site-header {
  position: sticky;
  top: 0;
  height: 80px;
  background: #fff;
}
```

```css correct
html {
  scroll-padding-top: 96px;
}

.site-header {
  position: sticky;
  top: 0;
  height: 80px;
  background: #fff;
}
```
