---
title: Sunucu taraflı görsel haritaların yerine gerçek bağlantılar kullanın
criteria: 2.1.1
---

## Ne anlama geliyor

Bir bağlantının içindeki görselde `ismap` özniteliği var. Bu, sunucu taraflı bir görsel haritadır: biri görsele tıkladığında tarayıcı tıklamanın koordinatlarını sunucuya gönderir, sunucu da nereye gidileceğine karar verir.

Hedef fare imlecinin nereye denk geldiğine bağlı olduğu için görselin bölgelerine klavyeyle ulaşılamaz ve bölgeler klavyeyle seçilemez. Yardımcı teknoloji de bölgeleri listeleyemez, çünkü sayfa bunların ne olduğunu ya da nereye gittiğini söylemez.

## Kimleri etkiliyor

- Bağlantıyı yalnızca bir bütün olarak izleyebilen, bölge seçemeyen klavye kullanıcıları.
- Bölgelerin var olduğundan haberi olmayan ekran okuyucu kullanıcıları.
- Belirli bir noktayı tam olarak gösteremeyen sesle kontrol ve anahtar cihazı kullanıcıları.
- Küçük tıklama alanlarını tutturmakta zorlanan, titremesi ya da sınırlı ince motor becerisi olan kişiler.

## Nasıl düzeltilir

1. `ismap` özniteliğini ve ona dayanan bağlantıyı kaldırın.
2. Yerine istemci taraflı bir görsel harita koyun: her bölge için bir `<area>` içeren, her `<area>` öğesinde bir `href` ve hedefi adlandıran bir `alt` bulunan bir `<map>` öğesi. Haritayı görsele `usemap` ile bağlayın.
3. Daha da iyisi, seçenekleri görselin yanında sıradan bir bağlantı listesi olarak sunun ya da görseli ayrı ayrı bağlantı verilmiş öğelerden oluşturun. Bu her cihazda çalışır.
4. Görselin kendisine ne gösterdiğini anlatan bir alternatif metin verin.

Denetim `ismap` özniteliğini bulur. Yeni bağlantıların eski haritanın sunduğu her hedefi kapsayıp kapsamadığını test etmez; bunları elle karşılaştırın.

## Örnekler

```html incorrect
<a href="/cgi-bin/regions">
  <img src="/images/region-map.png" alt="Satış bölgeleri" ismap>
</a>
```

```html correct
<img src="/images/region-map.png" alt="Satış bölgeleri" usemap="#regions">
<map name="regions">
  <area shape="rect" coords="0,0,150,120" href="/regions/north" alt="Kuzey bölgesi">
  <area shape="rect" coords="0,120,150,240" href="/regions/south" alt="Güney bölgesi">
</map>
```
