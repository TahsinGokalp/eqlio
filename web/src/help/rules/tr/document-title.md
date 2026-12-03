---
title: Her sayfaya bir sayfa başlığı verin
criteria: 2.4.2
---

## Ne anlama geliyor

Sayfanın `<head>` bölümünde `<title>` öğesi yok ya da başlık boş. Sayfa başlığı, sayfa yüklendiğinde ekran okuyucunun okuduğu ilk şeydir; tarayıcı sekmelerinde, geçmişte, yer imlerinde ve arama sonuçlarında da bu metin gösterilir.

Başlık olmadığında kullanıcılar hangi sayfaya geldiklerini anlayamaz ve açık sekmeleri birbirinden ayıramaz. Tarayıcılar bunun yerine adresi gösterir; bu da nadiren işe yarar.

Otomatik denetim boş olmayan bir başlığın var olduğunu doğrular. Başlığın sayfayı anlatıp anlatmadığını anlayamaz. "Adsız" gibi bir başlık, her sayfada "Ana sayfa" ya da her yerde aynı site adı denetimi geçer, ama kullanıcıları yine tahmin yürütmek zorunda bırakır. Tek sayfalı uygulamalarda görünüm değiştiğinde başlığın da değiştiğine bakın.

## Kimleri etkiliyor

- Başlığı ilk duyan ve nerede olduklarını doğrulamak için kullanan ekran okuyucu kullanıcıları.
- Sekmeleri ve sayfaları takip etmek için açık başlıklara güvenen bilişsel ya da bellekle ilgili engeli olan kişiler.
- Klavye ve ekran büyüteci kullanıcıları da dâhil olmak üzere, çok sayıda sekme açıp aralarında başlıklarına bakarak geçiş yapan kişiler.

## Nasıl düzeltilir

1. Her sayfada `<head>` içine tek bir `<title>` öğesi ekleyin.
2. Önce sayfanın kendi içeriğini, sonra site adını yazın: "Sipariş geçmişi – Northwind Fırını".
3. Sayfaların geçmişte ve yer imlerinde birbirinden ayırt edilebilmesi için her başlığı site içinde benzersiz yapın.
4. İşe yarayacağı yerlerde önemli durumları başlığa ekleyin; örneğin başarısız bir gönderimden sonra "Hata: Ödeme" ya da birkaç adımlı bir formda adım numarası.
5. Tek sayfalı bir uygulamada görünüm her değiştiğinde `document.title` değerini güncelleyin.
6. Başlıkları kısa tutun; sekmeler ve arama sonuçları uzun başlıkları kısaltır.

## Örnekler

```html incorrect
<head>
  <meta charset="utf-8">
  <title></title>
</head>
```

```html correct
<head>
  <meta charset="utf-8">
  <title>Sipariş geçmişi – Northwind Fırını</title>
</head>
```
