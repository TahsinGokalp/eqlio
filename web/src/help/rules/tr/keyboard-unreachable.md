---
title: Tıklanabilir öğelere klavyeyle ulaşılabilmesini sağlayın
criteria: 2.1.1
---

## Ne anlama geliyor

Fareyle yapılabilen her şey klavyeyle de yapılabilmelidir. Tıklamaya tepki veren bir `<div>` ya da `<span>` düğme gibi görünür, ama tarayıcı klavye odağının ona ulaşmasına izin vermez; bu yüzden klavye kullanıcıları onu kullanamaz.

Denetim, işaretçi imleci ya da `onclick` özniteliği olduğu için tıklanabilir görünen, ama klavye odağı alamayan ve içinde odak alabilecek hiçbir şey bulunmayan öğeleri incelemeye bırakır. Hiçbir zaman hata bildirmez: işaretçi imleci tek başına öğenin bir şey yaptığını kanıtlamaz ve aynı işlem başka bir yolla da yapılabiliyor olabilir.

Betiklerle eklenen tıklama işleyicileri sayfadan görülemez; bu yüzden denetim bazı öğeleri kaçırabilir. Bunları bulmak için sayfayı klavyeyle deneyin.

## Kimleri etkiliyor

- Kontrole ulaşamayan ya da onu etkinleştiremeyen klavye kullanıcıları.
- Anahtar cihazları ya da klavye benzeri başka giriş yöntemleri kullanan kişiler.
- Öğenin bir kontrol olduğu kendilerine bildirilmeyen ekran okuyucu kullanıcıları.
- Öğeye bir adla seslenemeyebilecek sesle kontrol kullanıcıları.

## Nasıl düzeltilir

1. İşlemler için `<button>`, bağlantılar için `<a href>` kullanın. Bunlar odak alabilir ve fazladan kod gerekmeden Enter ve Space tuşlarıyla çalışır.
2. Özel bir kontrol yapmanız gerekiyorsa ona `tabindex="0"`, uygun bir `role` (örneğin `role="button"`) ve Enter ile Space tuşları için tuş işleme ekleyin.
3. Kontrole görünür bir odak göstergesi ve bir erişilebilir ad verin.
4. Tıklandığında hiçbir şey yapmayan öğelerden işaretçi imlecini kaldırın.

## Örnekler

```html incorrect
<div class="add-to-cart" onclick="addToCart()">Sepete ekle</div>
```

```html correct
<button type="button" class="add-to-cart" onclick="addToCart()">Sepete ekle</button>
```
