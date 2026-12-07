---
title: Sayfayı hiçbir zaman bir zamanlayıcıyla yenilemeyin ya da yönlendirmeyin
criteria: 2.2.4, 3.2.5
---

## Ne anlama geliyor

Sayfada gecikmeli bir `<meta http-equiv="refresh">` öğesi var. Bu kadar saniye sonra tarayıcı, kullanıcı istemeden sayfayı yeniler ya da kullanıcıyı başka bir adrese gönderir.

A düzeyi bu tür bir zamanlayıcıyı 20 saatten kısaysa zaten bildirir. AAA düzeyi hiçbir istisnaya izin vermez: kesintiler kullanıcının denetiminde olmalıdır (2.2.4 Kesintiler) ve sayfa yalnızca kullanıcı istediğinde değişmelidir (3.2.5 İstek Üzerine Değişiklik). Bu yüzden burada gecikmeli her yenileme, ne kadar uzun olursa olsun bildirilir. Gecikmesi sıfır olan bir yönlendirme bildirilmez, çünkü kullanıcı sayfayı kullanmaya başlamadan gerçekleşir.

Bu bir AAA düzeyi kuralıdır. WCAG, AAA düzeyinin bütün siteler için genel bir hedef olarak şart koşulmasını önermez; bu kuralın bulguları puanı değiştirmez.

## Kimleri etkiliyor

- Sayfanın başına geri gönderilip dinlemeye yeniden başlamak zorunda kalan ekran okuyucu kullanıcıları.
- Bilişsel ya da öğrenme engelli kişiler gibi yavaş okuyan ya da daha fazla zamana ihtiyaç duyan kişiler.
- Bir formu bitirmek ya da bir bağlantıya ulaşmak için daha uzun süreye ihtiyaç duyabilen motor engelli kişiler.
- Bir işin ortasında bölünüp geri döndüğünde sayfanın değiştiğini gören herkes.

## Nasıl düzeltilir

1. `<meta http-equiv="refresh">` öğesini kaldırın.
2. Sayfa taşındıysa zamanlı bir yönlendirme yerine sunucu tarafında bir yönlendirme (HTTP 301 ya da 302 yanıtı) kullanın.
3. İçeriğin güncellenmesi gerekiyorsa kullanıcıya güncellemek için görünür bir kontrol verin ya da yalnızca kullanıcı otomatik güncellemeyi açtığında değişen bölümü güncelleyin.

Denetim yalnızca `<meta>` öğesine bakar. Betiklerin başlattığı zamanlayıcılar bulunmaz; bunları elle inceleyin.

## Örnekler

```html incorrect
<head>
  <meta http-equiv="refresh" content="86400">
  <title>Günün menüsü</title>
</head>
```

```html correct
<head>
  <title>Günün menüsü</title>
</head>
<body>
  <button type="button" id="refresh-menu">Güncel menüyü göster</button>
</body>
```
