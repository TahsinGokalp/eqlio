---
title: Gizli içeriği klavye odak sırasının dışında tutun
criteria: 4.1.2
---

## Ne anlama geliyor

`aria-hidden="true"` ile işaretlenmiş bir öğe hâlâ klavye odağı alabiliyor; ya kendisi odaklanabilir olduğu için ya da içinde bağlantılar, düğmeler, form alanları veya `tabindex` değeri sıfır ya da daha büyük öğeler bulunduğu için. `aria-hidden` içeriği yardımcı teknolojinin bildirdiklerinden çıkarır, ama tarayıcının odağı oraya taşımasını engellemez.

Sonuç, odak sırasında bir "hayalet" duraktır. Ekran okuyucu kullanıcısı Tab'a basar ve adı ya da rolü olmadan okunan, hatta hiç okunmayan bir şeye gelir. Odağın neyde olduğunu ya da Enter'a basarsa ne olacağını anlayamaz.

Bu genellikle ekran dışındaki menülerden, etkin olmayan slaytları gizleyen slayt gösterilerinden ya da ekran okuyuculardan gizlenen ama odaklanamaz hale getirilmeyen yinelenmiş içerikten kaynaklanır.

## Kimleri etkiliyor

- Sessiz ya da anlamsız odak duraklarına gelen ekran okuyucu kullanıcıları.
- Odak gizli ya da ekran dışındaki içeriğe gittiğinde onu gözden kaçırabilen, az gören klavye kullanıcıları.
- Odaktaki öğeyi hedefleyemeyebilen sesle kontrol kullanıcıları.

## Nasıl düzeltilir

1. İçeriğin herkesten gizlenmesi gerekip gerekmediğine karar verin. Şu anda görünmesi amaçlanmıyorsa `hidden` özniteliği ya da `display: none` ile tamamen gizleyin; o zaman `aria-hidden` özniteliğine hiç gerek kalmaz.
2. İçerik görünür kalıyor ama atlanması gerekiyorsa içindeki her şeyi odaklanamaz yapın: bağlantılara ve özel kontrollere `tabindex="-1"`, form alanlarına `disabled` ekleyin ya da kapsayıcıda `inert` özniteliğini kullanın.
3. İçeriğin kullanılması amaçlanıyorsa bunun yerine `aria-hidden` özniteliğini kaldırın.
4. İçerik yeniden etkin olduğunda, örneğin bir menü açıldığında ya da bir slayt öne geldiğinde, bu değişiklikleri geri almayı unutmayın.
5. Denetim gizli alanlardaki odaklanabilir içeriği bulur; odağın hiçbir zaman kaybolmadığını doğrulamak için sayfada Tab ile dolaşın.

## Örnekler

```html incorrect
<nav id="mobile-menu" class="offscreen" aria-hidden="true">
  <a href="/">Ana sayfa</a>
  <a href="/contact">İletişim</a>
</nav>
```

```html correct
<nav id="mobile-menu" class="offscreen" hidden>
  <a href="/">Ana sayfa</a>
  <a href="/contact">İletişim</a>
</nav>
```

```html incorrect
<div aria-hidden="true">
  <button type="button">Önceki slayt</button>
</div>
```

```html correct
<div aria-hidden="true">
  <button type="button" tabindex="-1">Önceki slayt</button>
</div>
```
