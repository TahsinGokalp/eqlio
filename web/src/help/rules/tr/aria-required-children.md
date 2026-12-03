---
title: Bileşik bileşenlerin ve listelerin içine doğru türde öğeler koyun
criteria: 1.3.1
---

## Ne anlama geliyor

Bir öğenin `role` değeri belirli alt rolleri bekliyor, ama içeriği bunlarla uyuşmuyor. Bazı roller yalnızca belirli öğelerin kapsayıcısı olarak anlamlıdır: `list` içinde `listitem`, `listbox` içinde `option`, `tablist` içinde `tab`, `menu` içinde menü öğeleri, `tree` içinde `treeitem` öğeleri, `table` ya da `grid` içinde satırlar bulunur. Burada kapsayıcıda beklenen öğeler hiç yok ya da doğrudan içinde başka rollere sahip öğeler var.

Yardımcı teknoloji bu yapıyı kaç öğe olduğunu, hangisinin seçili olduğunu ve öğeler arasında nasıl gezinileceğini bildirmek için kullanır. Yapı bozuk olduğunda ekran okuyucu "liste, 0 öğe" diyebilir, seçenekleri hiç bulamayabilir ya da kullanıcıların beklediği klavye davranışı çalışmayabilir.

Denetim koddaki rolleri inceler. Betikle sonradan eklenen öğelerin kapsayıcıyı doğru biçimde doldurup doldurmayacağını anlayamaz; bu yüzden bileşeni her durumunda test edin.

## Kimleri etkiliyor

- Öğe sayısını, konumunu ve seçim bilgisini kaybeden ekran okuyucu kullanıcıları.
- Aynı nedenle braille ekran kullanıcıları.
- Öğeler arasında gezinmek için bu yapıya dayanan yardımcı teknolojileri klavyeyle kullanan kişiler.

## Nasıl düzeltilir

1. Kapsayıcının rolünün hangi alt rolleri gerektirdiğine bakın ve her öğeye o rolü verin; örneğin bir `listbox` içinde `role="option"`.
2. Kapsayıcı ile öğeleri arasında kendi rolünü ekleyen öğeleri kaldırın. Sık görülen bir örnek, `role="tablist"` içindeki `<li>` öğesidir: `<li>` liste öğesi rolünü korur; bu yüzden onu `role="none"` ile işaretleyin ya da kodu yeniden düzenleyin.
3. Başlıkları, düğmeleri ve ilgisiz diğer içerikleri kapsayıcının dışına taşıyın.
4. Kapsayıcı içerik yüklenirken bilerek boş bırakılıyorsa `aria-busy="true"` eklemeyi ve kapsayıcıyı göstermeden önce doldurmayı düşünün.
5. Öğe gerçekten o bileşen gibi davranmıyorsa rolü kaldırın ve bunun yerine düz HTML kullanın.

## Örnekler

```html incorrect
<div role="listbox" tabindex="0" aria-label="Beden">
  <div>Küçük</div>
  <div>Orta</div>
</div>
```

```html correct
<div role="listbox" tabindex="0" aria-label="Beden">
  <div role="option" aria-selected="true">Küçük</div>
  <div role="option" aria-selected="false">Orta</div>
</div>
```

```html incorrect
<ul role="tablist">
  <li><button role="tab" aria-selected="true">Genel bakış</button></li>
</ul>
```

```html correct
<ul role="tablist">
  <li role="none"><button role="tab" aria-selected="true">Genel bakış</button></li>
</ul>
```
