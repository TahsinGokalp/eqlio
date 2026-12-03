---
title: Sayfayı bir zamanlayıcıyla yenilemeyin ya da yönlendirmeyin
criteria: 2.2.1
---

## Ne anlama geliyor

Sayfada gecikme süresi verilmiş bir `<meta http-equiv="refresh">` öğesi var. O kadar saniye geçince tarayıcı sayfayı yeniden yükler ya da kullanıcıyı başka bir adrese gönderir; kullanıcının bunu durdurmasının, yavaşlatmasının ya da daha fazla süre istemesinin yolu yoktur.

Bu tür zamanlı bir değişiklik, biri hâlâ okurken ya da bir form doldururken sayfayı elinden alabilir. Sayfada kaldığı yer kaybolur, yazdıkları da silinmiş olabilir. Sıfır gecikmeli bir yönlendirme bildirilmez, çünkü kullanıcı sayfayı kullanmaya başlamadan gerçekleşir. 20 saat ya da daha uzun gecikmeler de bildirilmez, çünkü bu süre kimseye engel olmayacak kadar uzundur.

## Kimleri etkiliyor

- Sayfanın başına geri gönderilen ve dinlemeye yeniden başlamak zorunda kalan ekran okuyucu kullanıcıları.
- Yavaş okuyan ya da daha fazla zamana ihtiyaç duyanlar; örneğin bilişsel engeli ya da öğrenme güçlüğü olan kişiler.
- Bir formu bitirmek ya da bir bağlantıya ulaşmak için daha uzun süreye ihtiyaç duyabilecek motor engelli kişiler.
- İşinin ortasında bölünen ve geri döndüğünde sayfanın değişmiş olduğunu gören herkes.

## Nasıl düzeltilir

1. `<meta http-equiv="refresh">` öğesini kaldırın.
2. Sayfa taşındıysa zamanlı bir yönlendirme yerine sunucu tarafında bir yönlendirme (HTTP 301 ya da 302 yanıtı) kullanın.
3. İçeriğin güncellenmesi gerekiyorsa bütün sayfayı yeniden yüklemek yerine yalnızca değişen bölümü bir betikle güncelleyin ve değişikliği kullanıcıyı bölmeden duyurun.
4. Yeniden yükleme gerçekten gerekiyorsa kullanıcıya yeniden yüklemek için görünür bir kontrol verin ya da otomatik yenilemeyi kapatmasına, uzatmasına veya başlamadan önce daha uzun bir aralık seçmesine izin verin.
5. "Yönlendirileceksiniz" gibi bir bildirim gösteriyorsanız kullanıcının hazır olduğunda izleyebileceği bir bağlantı da verin.

Denetim yalnızca `<meta>` öğesine bakar. Betiklerle başlatılan zamanlayıcıları bulamaz; bunları elle gözden geçirin.

## Örnekler

```html incorrect
<head>
  <meta http-equiv="refresh" content="30">
  <title>Canlı skorlar</title>
</head>
```

```html correct
<head>
  <title>Canlı skorlar</title>
</head>
<body>
  <button type="button" id="refresh-scores">Skorları yenile</button>
</body>
```

```html incorrect
<meta http-equiv="refresh" content="5; url=/new-location">
```

```html correct
<p>Bu sayfa taşındı. <a href="/new-location">Yeni sayfaya gidin</a>.</p>
```
