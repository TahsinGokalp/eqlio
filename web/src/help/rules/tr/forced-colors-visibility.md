---
title: Zorunlu renklerde kontrol öğelerinin kenarlarını ve simgeleri görünür tutun
criteria: 1.4.11
---

## Ne anlama geliyor

Windows'taki yüksek kontrast temaları gibi zorunlu renklerde tarayıcı sayfanın renklerini kişinin seçtiği küçük bir renk kümesiyle değiştirir. Arka plan renkleri temanın arka plan rengini alır; arka plan geçişleri ve kutu gölgeleri kaldırılır. Biçimi yalnızca bunlardan biriyle gösterilen bir düğme ya da form alanı kenarını kaybeder ve kişiler onun nerede olduğunu artık göremez. Renkli bir şekil olarak çizilmiş bir simge tek renkli düz bir bloğa dönüşebilir ya da kaybolabilir.

Bu denetim yalnızca projede zorunlu renkler kipi açıldığında çalışır. Tarama sırasında gerçek bir tarayıcı `forced-colors: active` tercihini açar. Denetim; kenarlığı olmayan ve biçimi yalnızca arka plan rengi, geçiş ya da kutu gölgesiyle gösterilen düğmeler, form alanları ve `role="button"` olan öğeler gibi kontrol öğelerini bildirir. Metin içermeyen ve tek düz bir renge dönüşen küçük resimleri de bildirir: 96 piksele kadar SVG, CSS maskesi ve arka plan simgeleri gibi. Tipik bir örnek `mask-image` ve `background-color` ile çizilmiş bir simgedir.

Her sonuç incelemeye bırakılır: denetim kenarın ya da resmin değiştiğini görür, kontrol öğesinin hâlâ kullanılabilir olup olmadığını göremez. Tarayıcı aynı kipte odaklanabilir her öğeyi odaklıyken ve odaksızken de karşılaştırır; artık görülemeyen odağı `keyboard-focus-visible` klavye kuralı altında, yine incelemeye bırakarak bildirir.

## Kimleri etkiliyor

- Ekranı okumak için yüksek kontrast teması kullanan az gören kişiler.
- Koyu zorunlu renkler kullanan, ışığa duyarlı ya da migreni olan kişiler.
- Yorulmamak için renkleri kendisi seçen okuma güçlüğü yaşayan kişiler.

## Nasıl düzeltilir

1. Düğmelere ve form alanlarına `border: 1px solid transparent` gibi saydam bir kenarlık verin. Zorunlu renkler onu görünür kılar.
2. SVG simgelerini `currentColor` ile çizin; böylece kişinin seçtiği metin rengini alırlar.
3. CSS maskesiyle çizilen simgeler için `@media (forced-colors: active)` içinde `background-color: CanvasText` ya da `ButtonText` verin veya `forced-color-adjust` özelliğini dikkatli kullanın.
4. Odak ya da kontrol öğesinin kenarı için `box-shadow` özelliğine güvenmeyin; zorunlu renklerin koruduğu `outline` özelliğini kullanın.
5. Yüksek kontrast temasını kendiniz açın ve her kontrol öğesinin ve simgenin hâlâ görülebildiğini doğrulayın.

## Örnekler

```css incorrect
.button {
  border: none;
  background: #1a4fd6;
  box-shadow: 0 0 0 2px #0b2e8a;
}

.button:focus-visible {
  box-shadow: 0 0 0 3px #f5b400;
}
```

```css correct
.button {
  border: 1px solid transparent;
  background: #1a4fd6;
}

.button:focus-visible {
  outline: 3px solid #1a4fd6;
  outline-offset: 2px;
}
```

```css incorrect
.icon-search {
  mask-image: url(/icons/search.svg);
  background-color: #1a4fd6;
}
```

```css correct
.icon-search {
  mask-image: url(/icons/search.svg);
  background-color: #1a4fd6;
}

@media (forced-colors: active) {
  .icon-search {
    background-color: ButtonText;
  }
}
```
