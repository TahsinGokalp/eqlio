---
title: Her çerçeveye onu diğerlerinden ayıran bir başlık verin
criteria: 4.1.2
---

## Ne anlama geliyor

Sayfadaki iki ya da daha fazla `<iframe>` veya `<frame>` öğesi aynı erişilebilir adı taşıyor; bu genellikle aynı `title` özniteliği demektir. Ekran okuyucular sayfadaki bütün çerçeveleri listeleyip doğrudan birine geçmeyi sağlar. Bu listede birkaç satır aynı okunduğunda, örneğin üç kez "Gömülü içerik" geçtiğinde, kişi ne içerdiklerini öğrenmek için her birine tek tek girmek zorunda kalır.

Çerçevenin adı bir kapının üzerindeki tabela gibidir. Ancak farklı kapılardaki tabelalar birbirinden farklıysa işe yarar. Denetim adları karşılaştırır ve birebir aynı olanları işaretler. "Video" ile "Video oynatıcı" gibi farklı ama ayırt edilemeyecek kadar belirsiz adları anlayamaz; buna bir kişinin karar vermesi gerekir.

İki çerçeve gerçekten aynı içeriği yüklüyorsa aynı adı taşımaları doğru olabilir. Bu durumda iki çerçevenin de sayfada bulunmasının gerekip gerekmediğini düşünün.

## Kimleri etkiliyor

- Çerçeve listesine göz atan ya da çerçeveden çerçeveye geçen ekran okuyucu kullanıcıları.
- Odağı bir çerçeveye taşımak için çerçevenin adını söyleyebilecek sesle kontrol kullanıcıları.
- Sayfanın her bölümü için açık ve birbirinden ayrı etiketlerden yararlanan bilişsel engelli kişiler.

## Nasıl düzeltilir

1. Aynı adı taşıyan çerçeveleri bulun ve her birinin gerçekte ne içerdiğini belirleyin.
2. Her `title` değerini o çerçeveyi anlatacak biçimde yeniden yazın: iki kez "Harita" yerine "Berlin ofisimizin haritası" ve "Münih ofisimizin haritası".
3. Başlıkları kısa tutun ve ayırt edici sözcüğü başa koyun; böylece kişiler farkı hemen duyar.
4. Çerçeveler bir şablondan üretiliyorsa şablona sabit bir metin yerine o çerçevenin konusunu aktarın.
5. `aria-label` ya da `aria-labelledby` da varsa bunların `title` değerinin önüne geçtiğini unutmayın; o adı da benzersiz yapın.

## Örnekler

```html incorrect
<iframe src="https://video.example/v/123" title="Video"></iframe>
<iframe src="https://video.example/v/456" title="Video"></iframe>
```

```html correct
<iframe src="https://video.example/v/123" title="Video: hesabınızı kurma"></iframe>
<iframe src="https://video.example/v/456" title="Video: ekibinizi davet etme"></iframe>
```
