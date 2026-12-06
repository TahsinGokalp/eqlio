---
title: Sayfayı çalışan bir içeriğe atlama bağlantısıyla başlatın
criteria: 2.4.1
---

## Ne anlama geliyor

İçeriğe atlama bağlantısı, klavye kullanıcılarının her sayfada yinelenen üst bilgiyi ve gezinme menüsünü atlayıp doğrudan ana içeriğe gitmesini sağlar. Genellikle sayfadaki ilk bağlantıdır ve odak alana kadar gizli kalır.

Tarama sırasında gerçek bir tarayıcı sayfada Tab ile ilerler. Denetim, ilk üç Tab durağından biri aynı sayfadaki bir yere giden bir bağlantıysa ama hedefi yoksa ya da bağlantı izlendiğinde odak oraya gitmiyorsa bunu hata olarak bildirir. İlk duraklar arasında böyle bir bağlantı yoksa ve ana içerikten önce en az beş durak (`<main>` yer işareti bölgesi olmayan bir sayfada on durak) varsa sayfayı incelemeye bırakır.

İçeriğe atlama bağlantısı olmayan bir sayfa da, ekran okuyucu kullanıcılarının aralarında atlayabildiği yer işareti bölgeleri ve başlıklarla yinelenen blokları atlamayı sağlayabilir. Bunun yeterli olup olmadığına denetim karar veremez; incelemeye bırakılan sayfalar için kararı bir kişi verir.

## Kimleri etkiliyor

- Aksi hâlde her sayfada bütün gezinme menüsünde Tab'a basmak zorunda kalan klavye kullanıcıları.
- Her fazladan adımın kendileri için zahmetli olduğu, anahtar cihazları ya da başka yavaş giriş yöntemleri kullanan kişiler.
- Ana içeriğin nerede başladığını göremeyebilen ekran büyüteci kullanıcıları.

## Nasıl düzeltilir

1. Sayfadaki ilk odaklanabilir öğeyi "Ana içeriğe geç" bağlantısı yapın.
2. Bağlantıyı ana içeriğin `id` değerine yönlendirin; örneğin `href="#main"` ve `<main id="main">`.
3. Bağlantı izlendiğinde odak her tarayıcıda yerini değiştirmiyorsa hedefe `tabindex="-1"` ekleyin.
4. Bağlantı odak alana kadar gizli kalabilir, ama odak aldığında görünür olmalıdır.
5. Bağlantıyı klavyeyle izleyin ve bir sonraki Tab basışının ana içerikteki ilk öğeye gittiğini doğrulayın.

## Örnekler

```html incorrect
<a href="#content" class="skip-link">Ana içeriğe geç</a>
<header>…</header>
<main>…</main>
```

```html correct
<a href="#main" class="skip-link">Ana içeriğe geç</a>
<header>…</header>
<main id="main" tabindex="-1">…</main>
```

```css correct
.skip-link {
  position: absolute;
  left: -9999px;
}

.skip-link:focus {
  left: 1rem;
  top: 1rem;
}
```
