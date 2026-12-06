---
title: Tasarımcılar için erişilebilirlik
summary: Kontrast, hedef boyutu, odak göstergesi, yalnızca renge güvenmemek ve hareket.
---

Pek çok engel daha tek satır kod yazılmadan belirlenir: paletin renklerinde, bir düğmenin boyutunda, odak durumunun görünüşünde ya da durdurulamayan bir animasyonda. Bunları tasarımda düzeltmek, sonradan her bileşende düzeltmekten çok daha ucuzdur. Bu rehber, tasarımda neyin kararlaştırılması ve geliştiricilere verilen tasarım belgesinde neyin yazması gerektiğini anlatır. Her bölüm, onu denetleyen kurallara ve arkasındaki başarı ölçütlerine bağlantı verir.

## Metne ve kontrollere yeterli kontrast verin

Metnin arka planıyla kontrast oranı en az 4,5:1 olmalıdır; büyük metin (24 px ya da kalın yazıda yaklaşık 18,7 px) için 3:1 yeter. Alanların ve düğmelerin kenarlıkları, anlam taşıyan simgeler ve odak göstergesi, yanlarındakiyle 3:1 kontrast gerektirir. En sık görülen hatalar açık gri yer tutucu metin ve parlak bir marka rengi üzerindeki beyaz metindir.

- Palet kesinleşmeden önce her temada, paletteki her metin ve arka plan rengi çiftini denetleyin. Eqlio'nun renk kontrastı aracı bütün bir paleti tek seferde denetler.
- Görsellerin ve renk geçişlerinin üzerindeki metni, arkasındaki en açık noktada denetleyin ya da metni düz bir zemine koyun.
- Devre dışı kontroller bu gereksinimin dışındadır, ama yine de kontrol oldukları anlaşılabilmelidir.

```css incorrect
.hint { color: #a3a3a3; background: #ffffff; } /* 2.5:1 */
.badge { color: #ffffff; background: #f59e0b; } /* 2.1:1 */
```

```css correct
.hint { color: #595959; background: #ffffff; } /* 7:1 */
.badge { color: #1f2937; background: #f59e0b; } /* 6.8:1 */
```

```related
rules: color-contrast
criteria: 1.4.3, 1.4.11
```

## Hedefleri kolay tıklanacak kadar büyük yapın

Küçük ve sık yerleştirilmiş kontrollere el titremesi olan, ince motor becerileri sınırlı olan ya da telefon kullanan kişiler zor dokunur. Her hedef en az 24 × 24 CSS pikseli olmalı ya da çevresinde, ortasına yerleştirilen 24 piksellik bir dairenin başka bir hedefe değmeyeceği kadar boşluk bulunmalıdır. Dokunmatik ekranlarda mümkün olduğunda 44 × 44'ü hedefleyin.

- Yalnızca küçük simgeyi ya da içindeki metni değil, bütün satırı, kartı ya da etiketi tıklanabilir yapın.
- Araç çubuklarındaki simge düğmelerinin ve sık listelerdeki bağlantıların arasında boşluk bırakın.
- Akan metnin içindeki bağlantılar bu gereksinimin dışındadır, ama bir satıra birkaç kısa bağlantıyı üst üste yığmaktan kaçının.

```css incorrect
.icon-button { width: 16px; height: 16px; margin: 0; }
```

```css correct
.icon-button { min-width: 24px; min-height: 24px; padding: 4px; margin: 4px; }
```

```related
rules: target-size, layout-target-size
criteria: 2.5.8
```

## Görülebilen bir odak göstergesi tasarlayın

Klavye kullanıcıları odağı, fare kullanıcılarının imleci izlediği gibi izler. Odak durumu kaldırılırsa ya da neredeyse hiç değişmezse yollarını kaybederler. Her etkileşimli bileşenin odak durumunu üzerine gelme durumuyla birlikte tasarlayın ve sabit üst bilgilerin ve afişlerin onu hiçbir zaman örtmediğinden emin olun.

- Arka planla 3:1 kontrastı olan, en az 2 px kalınlığında düz bir çerçeve çizgisi kullanın ve öğeye değmemesi için araya biraz boşluk bırakın.
- Yalnızca bir renk değişikliğine ya da soluk bir gölgeye güvenmeyin.
- Göstergeyi en azından klavye odağında gösterin; `:focus-visible` ile fare tıklamalarında göstermeyebilirsiniz.

```css incorrect
button:focus { outline: none; }
```

```css correct
button:focus-visible { outline: 3px solid #1d4ed8; outline-offset: 2px; }
```

```related
rules: keyboard-focus-visible, keyboard-focus-obscured
criteria: 2.4.7, 2.4.11
```

## Yalnızca renge güvenmeyin

Yaklaşık on iki erkekten biri bazı renkleri çoğu insanın gördüğü gibi görmez; zorunlu renk modlarında ve bazı ekranlarda renk tamamen kaybolur. Renk ne söylüyorsa başka bir şey de söylemelidir: metin, simge, desen ya da şekil.

- Akan metindeki bağlantıların altını çizin ya da onları çevrelerindeki metinden renkten fazlasıyla ayırın.
- Hataları, zorunlu alanları ve durumları rengin yanında metinle ya da simgeyle de belirtin.
- Grafiklerde yalnızca bir renk açıklamasına dayanmayın; çizgileri ve dilimleri doğrudan etiketleyin ya da desen kullanın.

```html incorrect
<p>Önce <a href="/terms" style="color: #2563eb; text-decoration: none">koşullarımızı</a> okuyun.</p>
<span style="color: #dc2626">Başarısız</span>
```

```html correct
<p>Önce <a href="/terms" style="color: #2563eb; text-decoration: underline">koşullarımızı</a> okuyun.</p>
<span style="color: #dc2626"><svg aria-hidden="true">…</svg> Başarısız</span>
```

```related
rules: link-in-text-block
criteria: 1.4.1
```

## Düzenin yeniden akmasına ve metnin büyümesine izin verin

İnsanlar okuyabilmek için sayfayı %200 ve daha fazla yakınlaştırır, metni büyütür ya da aralıklarını genişletir. Yalnızca tek bir boyutta çalışan bir tasarım içeriği gizler ya da üst üste bindirir. 320 px genişliğinde bir görünüm için tasarlayın ve kapsayıcıların yüksekliğini sabitlemek yerine metinleriyle birlikte büyümelerine izin verin.

- 320 px'te içerik yalnızca tek yönde kayar; veri tabloları, haritalar ve şemalar kendi kutuları içinde yatay kayabilir.
- Çevrilmiş metne yer bırakın; çeviri İngilizceden üçte bir daha uzun olabilir.
- Mobilde yakınlaştırmayı kapatmayın.

```css incorrect
.card { height: 120px; overflow: hidden; }
.page { width: 1200px; }
```

```css correct
.card { min-height: 120px; }
.page { max-width: 1200px; width: 100%; }
```

```related
rules: layout-reflow, layout-resize-text, layout-text-spacing, meta-viewport
criteria: 1.4.4, 1.4.10, 1.4.12
```

## Hareketi sakin ve kullanıcının denetiminde tutun

Hareket eden, yanıp sönen ya da kayan içerik gözü işten uzaklaştırır, dikkat ya da okuma güçlüğü yaşayan kişilerin okumasını zorlaştırır; büyük hareketler de vestibüler bozukluğu olan kişilerde mide bulantısına yol açabilir. Kendiliğinden beş saniyeden uzun hareket eden her şeyin duraklatılabilmesi, durdurulabilmesi ya da gizlenebilmesi gerekir ve hiçbir şey saniyede üç kereden fazla yanıp sönmemelidir.

- Kendiliğinden dönen slaytlara ve kendiliğinden oynayan videolara görünür bir duraklatma düğmesi koyun ve bunları sesli başlatmayın.
- Azaltılmış hareket ayarına yalnızca daha kısa bir animasyonla değil, daha sakin bir seçenekle uyun.
- Hareketi süs için değil, bir değişikliği açıklamak için kullanın.

```css incorrect
.banner { animation: slide 4s linear infinite; }
```

```css correct
.banner { animation: slide 4s linear 1; }
@media (prefers-reduced-motion: reduce) {
  .banner { animation: none; }
}
```

```related
rules: blink, marquee, no-autoplay-audio
criteria: 1.4.2, 2.2.2, 2.3.1
```
