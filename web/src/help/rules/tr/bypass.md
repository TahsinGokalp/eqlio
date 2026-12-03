---
title: Yinelenen içeriği atlamanın bir yolunu sunun
criteria: 2.4.1
---

## Ne anlama geliyor

Sayfa, site üst bilgisi ve ana gezinme menüsü gibi her sayfada yinelenen blokları atlamanın hiçbir yolunu sunmuyor. Denetim şunlardan en az birini arar: bir `<main>` yer işareti bölgesi (ya da `role="main"`), ana içeriğe giden bir içeriğe atlama bağlantısı ya da bölümlerin nerede başladığını gösteren başlıklar. Bunların hiçbirini bulamadı.

Bunlar olmadan klavye kullanıcısı içeriğe ulaşmadan önce her sayfada menünün her öğesinde Tab'a basmak zorunda kalır; ekran okuyucu kullanıcısının da sayfanın asıl başladığı yere hızlıca atlamasının bir yolu olmaz.

Otomatik denetim yalnızca bu yöntemlerden birinin var olduğunu doğrulayabilir. İçeriğe atlama bağlantısının gerçekten çalışıp çalışmadığını, `<main>` öğesinin doğru içeriği sarıp sarmadığını ya da başlıkların mantıklı yerlerde olup olmadığını anlayamaz. Bunları elle test edin.

## Kimleri etkiliyor

- Her sayfada gezinme menüsünü geçmek için onlarca kez tuşa basmak zorunda kalabilen klavye kullanıcıları.
- Sayfada dolaşmak için yer işareti bölgelerine ve başlıklara güvenen ekran okuyucu kullanıcıları.
- Anahtar cihazları ya da başka yavaş giriş yöntemleri kullanan ve her fazladan adımın kendileri için zahmetli olduğu motor engelli kişiler.

## Nasıl düzeltilir

1. Her sayfanın ana içeriğini tek bir `<main>` öğesiyle sarın.
2. Diğer bölgeler için `<header>`, `<nav>` ve `<footer>` kullanın; böylece yardımcı teknoloji bunları yer işareti bölgeleri olarak listeleyebilir.
3. İlk odaklanabilir öğe olarak "Ana içeriğe geç" bağlantısı ekleyin. Bu bağlantı odak alana kadar gizli kalabilir, ama odak aldığında görünür olmalıdır.
4. İçeriğe atlama bağlantısını ana içeriğin `id` değerine yönlendirin ve kullanıldığında odağın gerçekten oraya gittiğini doğrulayın.
5. Başlıklarla gezinme de çalışsın diye ana içeriğe genellikle bir `<h1>` olan bir başlık verin.

## Örnekler

```html incorrect
<body>
  <div class="header"><div class="nav">...</div></div>
  <div class="content"><div class="title">Sipariş geçmişi</div>...</div>
</body>
```

```html correct
<body>
  <a href="#main" class="skip-link">Ana içeriğe geç</a>
  <header><nav aria-label="Ana menü">...</nav></header>
  <main id="main"><h1>Sipariş geçmişi</h1>...</main>
</body>
```
