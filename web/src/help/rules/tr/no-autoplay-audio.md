---
title: Durdurma yolu sunmadan sesi kendiliğinden çalmayın
criteria: 1.4.2
---

## Ne anlama geliyor

Bir `<video>` ya da `<audio>` öğesinde `autoplay` özniteliği var ve sayfa açıldığında üç saniyeden uzun süre ses çalıyor; öğede bu sesi duraklatmak ya da kısmak için bir kontrol yok.

Kendiliğinden başlayan ses, kullanıcının dinlediği diğer her şeyle yarışır. Ekran okuyucu kullanıcılarında bu ses, tam da onu durduracak kontrolü bulmak için dinledikleri konuşmayı bastırabilir.

## Kimleri etkiliyor

- Konuşma çıktısı sayfanın sesiyle bastırılan ekran okuyucu kullanıcıları.
- Beklenmedik seslerle kolayca dikkati dağılan, dikkatle ilgili ya da bilişsel engeli olan kişiler.
- İşitme cihazı kullananlar ya da gürültüye duyarlı olanlar.
- Sessiz bir yerde, işte ya da kamuya açık bir alanda bulunan herkes.

## Nasıl düzeltilir

1. `autoplay` özniteliğini kaldırın ve oynatmayı kullanıcının başlatmasına izin verin.
2. Medya kendiliğinden başlamak zorundaysa `muted` özniteliğini ekleyin; böylece kullanıcı sesi açana kadar sessiz oynar.
3. `controls` özniteliğini ya da medyadan önce yer alan, açıkça etiketlenmiş kendi duraklatma ve ses düğmelerinizi ekleyin; böylece kolayca bulunurlar.
4. Ses kısaysa üç saniyenin altında tutun ve döngüye almayın.
5. Kontrolün cihazın tamamının sesini değil, yalnızca sayfanın sesini durdurduğundan emin olun.

Denetim öğenin özniteliklerine ve mümkünse medyanın uzunluğuna bakar. Uzunluğu ya da sayfanın başka bir yerindeki özel bir kontrolün sesi durdurup durdurmadığını her zaman önceden bilemez; bu yüzden sizden elle doğrulamanızı isteyebilir.

## Örnekler

```html incorrect
<video src="/media/intro.mp4" autoplay></video>
```

```html correct
<video src="/media/intro.mp4" autoplay muted controls></video>
```

```html incorrect
<audio src="/media/ambient.mp3" autoplay loop></audio>
```

```html correct
<audio src="/media/ambient.mp3" controls></audio>
```
