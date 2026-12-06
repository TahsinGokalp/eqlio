---
title: Hareketin azaltılması istendiğinde animasyonları durdurun
criteria: 2.2.2, 2.3.3
---

## Ne anlama geliyor

Hareket eden içerik dikkatlerini dağıttığı ya da midelerini bulandırdığı için pek çok kişi işletim sisteminde ya da tarayıcısında hareketi azaltma ayarını açar. Sayfalar bu ayarı `prefers-reduced-motion` medya özelliğiyle okuyabilir. Beş saniyeden uzun kendiliğinden hareket eden içerik duraklatılabilmeli, durdurulabilmeli ya da gizlenebilmelidir; bir etkileşimin başlattığı hareket de kapatılabilmelidir.

Bu denetim yalnızca projede azaltılmış hareket kipi açıldığında çalışır. Tarama sırasında gerçek bir tarayıcı sayfayı yükler, ardından sayfayı yeniden yüklemeden `prefers-reduced-motion: reduce` tercihini açar. Sonsuza dek ya da beş saniyeden uzun süre daha çalışmayı sürdüren CSS animasyonlarını ve Web Animations animasyonlarını bildirir. Sayfayı yaklaşık 1,5 saniye izler; yerinde duran bir üst öğenin içinde hâlâ hareket eden ya da solup belirmeyi sürdüren öğeleri de bildirir, örneğin bir betiğin kaydırdığı bir kayan yazıyı ya da karuseli.

Her sonuç incelemeye bırakılır, hiçbiri hata olarak bildirilmez. Sayfa ayarı yok saysa da bir duraklatma ya da durdurma düğmesi 2.2.2 başarı ölçütünü karşılar; 2.3.3 ise AAA düzeyinde bir başarı ölçütüdür. Tercih sayfa yüklendikten sonra açıldığı için ayarı yalnızca sayfa yüklenirken okuyan bir betik, ayarı yok sayıyor gibi görünür. Videolar bu kuralla değil, medya denetimleriyle denetlenir.

## Kimleri etkiliyor

- İçerik hareket ettiğinde, büyüdüğünde ya da kaydığında başı dönen ya da midesi bulanan, iç kulak ve denge bozukluğu olan kişiler.
- Yanında bir şey hareket ederken metne odaklanamayan dikkat ya da okuma güçlüğü yaşayan kişiler.
- Hareketin atak tetikleyebildiği migren hastaları.

## Nasıl düzeltilir

1. Gerekli olmayan animasyonları `@media (prefers-reduced-motion: no-preference)` içine alın ya da `@media (prefers-reduced-motion: reduce)` içinde kapatın.
2. Betiklerde hareketi başlatmadan önce `matchMedia('(prefers-reduced-motion: reduce)')` sonucuna bakın ve `change` olayını dinleyin; böylece ayar sonradan değiştiğinde de hareket durur.
3. Karusellere, kayan yazılara ve beş saniyeden uzun hareket eden diğer içeriklere onları duraklatan ya da durduran görünür bir düğme ekleyin.
4. Hareketi azaltma ayarını kendiniz açın ve sayfada hiçbir şeyin hareket etmeyi sürdürmediğini doğrulayın.

## Örnekler

```css incorrect
.ticker {
  animation: scroll 20s linear infinite;
}
```

```css correct
@media (prefers-reduced-motion: no-preference) {
  .ticker {
    animation: scroll 20s linear infinite;
  }
}
```

```js incorrect
setInterval(showNextSlide, 4000);
```

```js correct
const reduce = matchMedia('(prefers-reduced-motion: reduce)');
let timer;

function update() {
  clearInterval(timer);
  if (!reduce.matches) {
    timer = setInterval(showNextSlide, 4000);
  }
}

reduce.addEventListener('change', update);
update();
```
