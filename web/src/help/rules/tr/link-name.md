---
title: Her bağlantıya nereye gittiğini söyleyen bir metin verin
criteria: 2.4.4, 4.1.2
---

## Ne anlama geliyor

Bir bağlantının erişilebilir adı yok. İçinde yalnızca `alt` metni olmayan bir görsel, etiketsiz bir simge yazı tipi ya da SVG olabilir ya da hiçbir şey olmayabilir. Ekran okuyucu bu durumda "bağlantı" der, belki adresi de okur, ve kullanıcının bağlantının nereye götürdüğünü bilmesinin yolu kalmaz.

Bağlantılar bir sitede dolaşmanın başlıca yollarından biridir. Ekran okuyucu kullanıcıları çoğu zaman sayfadaki bütün bağlantıların listesini açıp içinden birini seçer; bu yüzden her bağlantının adı, ideal olarak bağlamından ayrı okunduğunda bile anlamlı olmalıdır.

Denetim hiç adı olmayan bağlantıları bulabilir. "Buraya tıklayın" ya da "Devamı" gibi bir adın yeterince açık olup olmadığına karar veremez; bunlar denetimden geçer ama özellikle sayfadaki birkaç bağlantı aynı belirsiz metni paylaşıyorsa bir kişinin gözden geçirmesi gerekir.

## Kimleri etkiliyor

- Bağlantıya geldiklerinde işe yarar hiçbir şey duymayan ekran okuyucu kullanıcıları.
- Bağlantıyı izlemek için söyleyecekleri bir ada ihtiyaç duyan sesle kontrol kullanıcıları.
- Yakınlaştırdıkları için bağlantının çevresindeki bağlamın yalnızca bir kısmını görebilen, az gören klavye kullanıcıları.
- Hedefi açıkça belirten bağlantı metninden yararlanan bilişsel engelli kişiler.

## Nasıl düzeltilir

1. `<a>` öğesinin içine açıklayıcı bir metin koyun: "İndir" yerine "2024 faaliyet raporunu indirin".
2. Görsel bağlantılarda `<img>` öğesine hedefi ya da eylemi anlatan bir `alt` verin.
3. Simge bağlantılarında bağlantının içine görsel olarak gizlenmiş bir metin ya da `<a>` öğesine bir `aria-label` ekleyin ve simgenin kendisini `aria-hidden="true"` ile gizleyin.
4. Aynı metni taşıyıp farklı yerlere giden birkaç bağlantıdan kaçının. Her birini belirli hâle getirin ya da adın parçası olan bir bağlam ekleyin.
5. Şablonlardan ya da çapalardan kalan boş `<a>` öğelerini kaldırın.
6. Bağlantının bir `href` özniteliği olduğundan emin olun; `href` olmayan bir `<a>` aslında bağlantı değildir.

## Örnekler

```html incorrect
<a href="/account"><svg class="icon-user" aria-hidden="true">...</svg></a>
<a href="/home"><img src="/logo.png"></a>
```

```html correct
<a href="/account" aria-label="Hesabınız"><svg class="icon-user" aria-hidden="true">...</svg></a>
<a href="/home"><img src="/logo.png" alt="Göl Kenarı Kütüphanesi ana sayfası"></a>
```
