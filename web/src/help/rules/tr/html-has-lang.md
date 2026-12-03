---
title: Sayfanın dilini html öğesinde belirtin
criteria: 3.1.1
---

## Ne anlama geliyor

`<html>` öğesinde `lang` özniteliği yok ya da boş. Bu öznitelik olmadan tarayıcılar ve yardımcı teknolojiler sayfanın hangi dilde yazıldığını tahmin etmek zorunda kalır. Ekran okuyucular genellikle kullanıcının varsayılan sesine döner; böylece Almanca bir sayfa İngilizce okuma kurallarıyla seslendirilebilir ve anlaşılması zorlaşır ya da imkânsız hâle gelir.

Dil ayarı başka şeyleri de etkiler: hangi heceleme ve yazım denetimi sözlüklerinin kullanılacağını, çeviri araçlarının sayfayı nasıl ele alacağını ve bazı yazı sistemlerinde hangi yazı tipi karakterlerinin seçileceğini.

Denetim yalnızca bir `lang` değerinin bulunduğunu doğrular. Değerin metnin gerçekte yazıldığı dille eşleşip eşleşmediğini anlayamaz; bunu içeriği bilen bir kişinin doğrulaması gerekir.

## Kimleri etkiliyor

- Metni anlamak için doğru sese ve okunuş kurallarına ihtiyaç duyan ekran okuyucu kullanıcıları.
- Okumaya destek olarak metin seslendirme ya da sesli okuma araçlarını kullananlar; aralarında disleksisi olan pek çok kişi var.
- Kaynak dil bilindiğinde daha iyi çalışan otomatik çeviriye güvenenler.
- Braille çeviri tabloları dile bağlı olduğu için braille ekran kullanıcıları.

## Nasıl düzeltilir

1. `<html>` öğesine sayfanın ana dilini belirten bir `lang` özniteliği ekleyin; örneğin `lang="en"`, `lang="tr"` ya da `lang="de"`.
2. Geçerli bir dil etiketi kullanın. Bölge alt etiketi isteğe bağlıdır (`en-GB`, `pt-BR`); yalnızca bölgeye özgü kullanım önemliyse ekleyin.
3. Birden çok dilde yayın yapan bir sitede değeri her sayfa için içeriğin dilini seçen kaynaktan alın; böylece ikisi hiçbir zaman birbirinden kopmaz.
4. Sayfanın içinde başka dilde yazılmış bölümler varsa onları saran öğeye `lang` ekleyin; örneğin `<blockquote lang="fr">`.
5. Tek sayfalı uygulamaların, kullanıcı sayfayı yeniden yüklemeden dil değiştirdiğinde bu özniteliği güncellediğinden emin olun.

## Örnekler

```html incorrect
<!DOCTYPE html>
<html>
  <head><title>Çalışma saatleri</title></head>
  <body>...</body>
</html>
```

```html correct
<!DOCTYPE html>
<html lang="tr">
  <head><title>Çalışma saatleri</title></head>
  <body>...</body>
</html>
```
