---
title: Kişisel bilgi alanlarında geçerli autocomplete değerleri kullanın
criteria: 1.3.5
---

## Ne anlama geliyor

Bir form alanının `autocomplete` özniteliğindeki değeri tarayıcı tanımıyor ya da değer alanın türüne uymuyor. HTML; `name`, `email`, `tel`, `street-address` ve `postal-code` gibi sabit bir belirteç kümesi tanımlar. Bir alan bunlardan birini doğru kullandığında tarayıcılar alanı kaydedilmiş bilgilerle doldurabilir, yardımcı araçlar da alana tanıdık simgeler ya da etiketler ekleyebilir.

Uydurulmuş bir değer (`autocomplete="mail"`), bir yazım hatası, yanlış sırada yazılmış belirteçler ya da giriş türüyle çelişen bir belirteç (örneğin bir onay kutusunda `autocomplete="email"`) bunların hiçbirinin çalışmaması demektir.

Otomatik denetim bir değerin geçerli olduğunu ve alan türüne uyduğunu doğrulayabilir. Kişisel bilgi toplayan bir alanda `autocomplete` özniteliğinin hiç olmamasını ya da belirtecin alanın gerçekte istediği bilgiyi anlatıp anlatmadığını anlayamaz. Bu ikisini elle gözden geçirin.

## Kimleri etkiliyor

- Yazmanın yavaş ya da yorucu olduğu ve otomatik doldurmanın gerçek bir çaba tasarrufu sağladığı motor engelli kişiler.
- Posta kodu gibi bilgileri hatırlamakta ya da doğru yazmakta zorlanabilen bilişsel ya da bellekle ilgili engeli olan kişiler.
- Bilinen alan türlerine simge ya da sadeleştirilmiş etiketler ekleyen araçlar kullanan kişiler.
- Daha az tuşa basmaktan yararlanan mobil kullanıcılar.

## Nasıl düzeltilir

1. Kullanıcı hakkında bilgi isteyen her alan için amacına uyan belirteci seçin: `given-name`, `family-name`, `email`, `tel`, `bday`, `country-name`, `postal-code` gibi.
2. Yazımı ve sırayı düzeltin. İsteğe bağlı parçalar önce gelir: bir bölüm adı (`section-…`), sonra `shipping` ya da `billing`, iletişim alanlarında sonra `home`, `work` ya da `mobile`, en son da alan belirteci.
3. Belirtecin giriş türüne uyduğundan emin olun; `tel` bir sayı alanında değil, metin ya da telefon alanında kullanılır.
4. `autocomplete="off"` değerini yalnızca tek kullanımlık bir kod gibi gerçek bir neden olduğunda kullanın; geçerli bir değerdir, ama sağlanan kolaylığı ortadan kaldırır.
5. Kendi etiketlerinizi saklamak için `autocomplete` kullanmayın; bunun yerine bir `data-` özniteliği kullanın.

## Örnekler

```html incorrect
<label for="em">E-posta</label>
<input id="em" type="email" autocomplete="e-mail">
<label for="zip">Posta kodu</label>
<input id="zip" type="text" autocomplete="postal-code shipping">
```

```html correct
<label for="em">E-posta</label>
<input id="em" type="email" autocomplete="email">
<label for="zip">Posta kodu</label>
<input id="zip" type="text" autocomplete="shipping postal-code">
```
