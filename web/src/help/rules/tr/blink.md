---
title: blink öğesiyle yapılmış yanıp sönen metni kaldırın
criteria: 2.2.2
---

## Ne anlama geliyor

Sayfada bir `<blink>` öğesi kullanılıyor. Bu öğe metni yanıp söndürmenin standart dışı bir yoluydu ve HTML'in parçası değildir. Güncel tarayıcılar artık onu hareketlendirmez, ama hâlâ hareketlendiren bir tarayıcı ya da araç, kullanıcılara yanıp sönmeyi durdurmanın hiçbir yolunu sunmaz.

WCAG, başka içerikle birlikte beş saniyeden uzun süre kendiliğinden yanıp sönen, kayan ya da hareket eden her şeyin duraklatılabilmesini, durdurulabilmesini ya da gizlenebilmesini ister. `<blink>` böyle bir kontrol sunmaz. Yanıp sönmediği yerde bile geçersiz bir koddur; hiçbir anlam katmaz ve sayfayı işleyen araçların kafasını karıştırabilir.

Otomatik denetim yalnızca öğeyi bulur. Başka bir yerdeki bir CSS animasyonunun ya da betiğin metni aynı biçimde yanıp söndürüp söndürmediğini anlayamaz; bunları elle arayın.

## Kimleri etkiliyor

- Hareketli içeriği dikkat dağıtıcı bulan ve sayfanın geri kalanına odaklanamayabilen dikkat ya da bilişsel engeli olan kişiler.
- Sürekli kaybolan bir metni okuyamayan az gören ya da okuma güçlüğü çeken kişiler.
- İçerik değiştiğinde nerede olduklarını kaybedebilen ekran büyüteci kullanıcıları.
- Yanıp sönen içeriğin rahatsız edici olabildiği ışığa duyarlı kişiler.

## Nasıl düzeltilir

1. `<blink>` öğesini silin ve metnini `<strong>` ya da `<span>` gibi uygun bir öğenin içinde tutun.
2. Bir şeye dikkat çekmeniz gerekiyorsa durağan bir vurgu kullanın: kalın yazı, yeterli kontrastı olan bir renk, bir simge ya da bir başlık.
3. Aynı etkiyi bir CSS animasyonu ya da betikle yeniden oluşturmayın. Hareket gerçekten gerekliyse beş saniye içinde durdurun ya da görünür bir duraklatma düğmesi sunun.
4. Koruduğunuz her animasyonda `prefers-reduced-motion` ayarına uyun.
5. Anlamın yalnızca görsel vurguya dayanmadığından emin olun; "Önemli:" gibi sözcükler herkesin işine yarar.

## Örnekler

```html incorrect
<p><blink>İndirim bu gece bitiyor!</blink></p>
```

```html correct
<p><strong>İndirim bu gece bitiyor!</strong></p>
```
