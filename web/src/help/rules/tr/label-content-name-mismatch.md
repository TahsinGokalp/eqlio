---
title: Görünür etiketi kontrolün erişilebilir adına dâhil edin
criteria: 2.5.3
---

## Ne anlama geliyor

Bir bağlantı, düğme ya da başka bir kontrol ekranda bir metin gösteriyor, ama erişilebilir adı bu metni içermiyor. Bu genellikle bir `aria-label` ya da `aria-labelledby` görünür sözcüklerin yerine farklı bir şey koyduğunda olur. Örneğin bir düğmenin üzerinde "Gönder" yazar, ama düğme `aria-label="Formu ilet"` değerini taşır.

Sesle kontrol kullanıcıları kontrolleri gördüklerini söyleyerek etkinleştirir: "Gönder'e tıkla". "Gönder" adın bir parçası değilse komut başarısız olur ya da yazılım numaralı katmanlar gibi daha yavaş yöntemlere başvurmak zorunda kalır. Ekranı görebilen ekran okuyucu kullanıcıları da gösterilenden farklı bir şey duyduklarında kafaları karışır.

Denetim görünür metni erişilebilir adla karşılaştırır ve görünür metnin adda bulunmadığı durumları işaretler. Farklı okunan simgeleri, kısaltmaları ya da sembolleri her zaman doğru ele alamaz; sınırdaki durumlara bir kişinin karar vermesi gerekir.

## Kimleri etkiliyor

- Bilgisayarı sesle kontrol edenler; çoğu zaman motor engelleri ya da tekrarlayan zorlanma yaralanmaları nedeniyle.
- Bir etiketi duyup başka bir etiketi gören, bir miktar görme yetisi olan ekran okuyucu kullanıcıları.
- Uyuşmayan etiketlerin kafa karışıklığını artırdığı bilişsel engelli kişiler.

## Nasıl düzeltilir

1. Erişilebilir ad, görünür metni sözcüğü sözcüğüne içersin; en iyisi adın bu metinle başlamasıdır. "Gönder" yazan bir düğmenin adı "Gönder (iletişim formu)" olabilir, ama "İlet" olamaz.
2. Ek bağlam gerekiyorsa onu görünür sözcüklerden sonra ekleyin ya da adın tamamını değiştirmek yerine hemen yanlarına görsel olarak gizlenmiş bir metin olarak koyun.
3. Görünür metin tek başına zaten iyi bir adsa `aria-label` özniteliğini kaldırın; öğe adını o zaman kendi içeriğinden alır.
4. Sözcük sırasını ve yazımı aynı tutun. Noktalama ve büyük-küçük harf pek önemli değildir, ama sözcükleri değiştirmek önemlidir.
5. Yalnızca simge ya da sembolden oluşan metni ayrı ele alın; kural esas olarak ekranda gösterilen gerçek sözcükler için geçerlidir.

## Örnekler

```html incorrect
<button aria-label="Formu ilet">Gönder</button>
<a href="/news" aria-label="Son güncellemeler">Diğer haberleri okuyun</a>
```

```html correct
<button>Gönder</button>
<a href="/news" aria-label="Diğer haberleri okuyun: ürün sürümleri">Diğer haberleri okuyun</a>
```
