---
title: Bileşen öğelerini ait oldukları kapsayıcının içine yerleştirin
criteria: 1.3.1
---

## Ne anlama geliyor

Bir öğenin `role` değeri yalnızca belirli türde bir kapsayıcının içinde anlamlı, ama öğe böyle bir kapsayıcının içinde değil. Örneğin bir `tab` bir `tablist` içinde, bir `option` bir `listbox` ya da onun içindeki bir `group` içinde, bir `listitem` bir `list` içinde, bir `menuitem` bir `menu` ya da `menubar` içinde, bir `treeitem` bir `tree` içinde, bir `row` da bir `table`, `grid`, `treegrid` ya da `rowgroup` içinde olmalıdır.

Öğe ve kapsayıcısı birlikte çalışır. Yardımcı teknoloji kaç öğe olduğunu, geçerli öğenin kümedeki yerini ve öğeler arasında hangi tuşlarla geçileceğini kapsayıcıdan öğrenir. Kapsayıcısız kalan bir öğe bu bağlam olmadan, yanlış rolle ya da hiç etkileşimli bir öğe olarak tanınmadan okunabilir.

Denetim, gerekli kapsayıcıyı öğenin üst öğeleri arasında arar. Bileşenin bütün olarak rollerinin vaat ettiği gibi davranıp davranmadığını anlayamaz; bu yüzden klavyeyle ve ekran okuyucuyla test etmek yine gereklidir.

## Kimleri etkiliyor

- "Sekme 2 / 4" gibi konum bilgilerini kaçıran ve öğeleri tek bir kontrolün parçası olarak tanımayabilen ekran okuyucu kullanıcıları.
- Aynı nedenle braille ekran kullanıcıları.
- Beklenen ok tuşu davranışı kapsayıcıya bağlı olduğu için bu davranıştan yararlanamayan klavye kullanıcıları.

## Nasıl düzeltilir

1. Öğeleri gerekli kapsayıcı rolüne sahip bir öğeyle sarın; örneğin bir sekme grubunun çevresine `role="tablist"`.
2. Arada kendi rolünü ekleyen `<ul>` ya da `<li>` gibi öğeler olup olmadığına bakın; ilişki bozulmasın diye bunların rolünü kaldırın ya da onlara `role="none"` verin.
3. Öğeler kapsayıcılarından ayrı bir bileşende oluşturuluyorsa son HTML'de yine doğru biçimde iç içe olduklarından emin olun.
4. Öğe gerçekten böyle bir bileşenin parçası değilse rolünü kaldırın ve bunun yerine düz HTML kullanın.
5. Sayfada birbirine benzeyen birden çok bileşen varsa kapsayıcıya bir ad verin; örneğin `aria-label` ile.

## Örnekler

```html incorrect
<div class="tabs">
  <button role="tab" aria-selected="true">Genel bakış</button>
  <button role="tab" aria-selected="false">Değerlendirmeler</button>
</div>
```

```html correct
<div class="tabs" role="tablist" aria-label="Ürün ayrıntıları">
  <button role="tab" aria-selected="true">Genel bakış</button>
  <button role="tab" aria-selected="false">Değerlendirmeler</button>
</div>
```
