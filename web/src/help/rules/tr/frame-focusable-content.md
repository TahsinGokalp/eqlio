---
title: Çerçevelerin içindeki içeriğe klavyeyle ulaşılabilmesini sağlayın
criteria: 2.1.1
---

## Ne anlama geliyor

Bir `<iframe>` ya da `<frame>` öğesinde `tabindex="-1"` var, ama içindeki belgede bağlantı, düğme, form alanı ya da odak alabilen başka öğeler bulunuyor. Çerçeveye verilen negatif bir `tabindex` değeri çerçeveyi Tab sırasından çıkarır; birçok tarayıcıda bu, Tab tuşunun gömülü belgeye hiç girmemesi demektir. Böylece içerideki etkileşimli her şey yalnızca fareyle ya da dokunarak kullanılabilir.

Geliştiriciler `tabindex="-1"` değerini çoğu zaman gömülü içeriğin odağı "kapmasını" önlemek için ya da çerçevenin yalnızca görsel amaçlı olduğunu düşündükleri için ekler. Çerçevede video oynatıcı, harita, ödeme formu ya da sohbet penceresi gibi kullanılabilecek bir şey varsa bu varsayım klavye kullanıcılarını dışarıda bırakır.

Denetim yalnızca içeriğini okumasına izin verilen çerçevelerin içine bakabilir. Başka bir kaynaktan yüklenen çerçeve atlanabilir; bu yüzden üçüncü taraf gömülü içerikleri bir kişinin Tab tuşuyla gezerek denetlemesi gerekir.

## Kimleri etkiliyor

- Yalnızca klavye kullananlar; aralarında motor engeli ya da titremesi olan pek çok kişi var.
- Sayfada klavyeyle gezinen ve çerçevedeki kontrolleri hiç duymayabilecek ekran okuyucu kullanıcıları.
- Klavye gibi çalışan anahtar cihazları ya da başka giriş yöntemleri kullananlar.
- Klavyeyi tercih ettiği için sayfanın bir bölümüne erişemeyen deneyimli kullanıcılar.

## Nasıl düzeltilir

1. Çerçevenin içeriğinde odaklanabilir bir şey varsa çerçeveden `tabindex="-1"` değerini kaldırın. Çerçeveler kendiliğinden Tab sırasına girer; `tabindex` özniteliğine nadiren gerek duyarlar.
2. Çerçeve gerçekten herkesten gizlenmeliyse onu yalnızca Tab sırasından çıkarmak yerine `hidden` özniteliğiyle ya da `display: none` ile tamamen gizleyin.
3. Gömülü içerik yalnızca süs amaçlıysa ve hiç kontrol içermiyorsa çerçevedeki belgede de odaklanabilir öğe olmadığından emin olun; böylece çerçeveyi atlamaya gerek kalmaz.
4. Değişiklikten sonra sayfada Tab tuşuyla gezinin; odağın çerçeveye girdiğini, içerideki kontrollerde mantıklı bir sırayla ilerlediğini ve yeniden dışarı çıktığını doğrulayın.
5. Üçüncü taraf gömülü içerikler için sağlayıcının ayarlarına bakın; bazıları kontrollerin klavyeyle erişilebilir kalmasını sağlayan bir seçenek sunar.

## Örnekler

```html incorrect
<iframe src="/embeds/booking-form.html"
        title="Masa ayırtın"
        tabindex="-1"></iframe>
```

```html correct
<iframe src="/embeds/booking-form.html"
        title="Masa ayırtın"></iframe>
```
