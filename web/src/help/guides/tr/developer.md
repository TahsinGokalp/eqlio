---
title: Geliştiriciler için erişilebilirlik
summary: Anlamsal HTML, klavye kullanımı, ARIA'nın ne zaman kullanılmaması gerektiği, formlar ve odak yönetimi.
---

Engellerin çoğu kodda eklenir ve çoğu kodda önlenebilir. Tarayıcı yerel öğelere zaten bir rol, bir ad, klavye davranışı ve odak verir; yapılacak iş çoğunlukla bunları elinden almamaktır. Bu rehber, Eqlio'nun en sık bulduğu sorunları önleyen alışkanlıkları anlatır. Her bölüm, onu denetleyen kurallara ve arkasındaki başarı ölçütlerine bağlantı verir.

## İşi zaten yapan öğeyle başlayın

Bir `<button>` öğesine Tab ile ulaşılır, Enter ve Space ile etkinleştirilir ve düğme olarak okunur. Tıklama işleyicisi olan bir `<div>` ise siz bunları elle yeniden kurana kadar hiçbirini yapmaz ve yeniden kurulan sürüm genellikle eksik kalır. Bir yere gitmek için `<a href>`, bir şey yapmak için `<button>` kullanın. Listeleri liste, başlıkları başlık olarak işaretleyin; sayfa bölgeleri için `<header>`, `<nav>`, `<main>` ve `<footer>` kullanın.

- Her düğmeye ve bağlantıya metniyle bir ad verin; yalnızca simge gösteriyorsa `aria-label` ile.
- Etkileşimli bir öğeyi başka birinin içine koymayın; örneğin bir bağlantının içine düğme.
- `<li>` öğesini `<ul>` ya da `<ol>` içinde, `<dt>` ve `<dd>` öğelerini `<dl>` içinde tutun.

```html incorrect
<div class="btn" onclick="save()">Kaydet</div>
<a href="/cart"><button>Sepet</button></a>
```

```html correct
<button type="button" onclick="save()">Kaydet</button>
<a href="/cart">Sepet</a>
```

```related
rules: button-name, link-name, nested-interactive, list
criteria: 1.3.1, 4.1.2
```

## Her şeyin klavyeyle çalışmasını sağlayın

Farenin yapabildiği her şeyi klavye de yapabilmelidir; mantıklı bir sırayla ve hiçbir yerde takılmadan. Yerel kontroller bunu kendiliğinden yapar. Özel bileşenlerin ulaşılabilmesi için `tabindex="0"`, kalıbın beklediği yerlerde Enter, Space ve ok tuşları için tuş işleyicileri, Escape ya da Tab ile de bir çıkış yolu gerekir.

- Pozitif bir `tabindex` kullanmayın; sayfanın sırasını bozar.
- İçinde odaklanabilir içerik olmayan kaydırılabilir bir alanın, klavyeyle kaydırılabilmesi için `tabindex="0"` alması gerekir.
- Kendiniz deneyin: fareyi bir kenara bırakın ve sayfada Tab, Shift+Tab, Enter, Space ve Escape ile ilerleyin.

```html incorrect
<span class="menu-toggle" onclick="openMenu()">Menü</span>
<div class="log" style="overflow: auto; height: 10rem">…</div>
```

```html correct
<button type="button" aria-expanded="false" aria-controls="menu">Menü</button>
<div class="log" style="overflow: auto; height: 10rem" tabindex="0" role="region" aria-label="Etkinlik günlüğü">…</div>
```

```related
rules: keyboard-unreachable, keyboard-trap, scrollable-region-focusable
criteria: 2.1.1, 2.1.2, 2.4.3
```

## ARIA'yı yalnızca HTML'in yetmediği yerde kullanın

ARIA yardımcı teknolojinin ne okuduğunu değiştirir; davranış eklemez. Yanlış bir rol ya da durum hiç olmamasından kötüdür, çünkü öğenin yapmadığı bir şeyi vaat eder. ARIA'nın ilk kuralı, yerel bir öğe ya da öznitelik varken onu kullanmamaktır.

- Bir öğeye zaten sahip olduğu rolü eklemeyin; örneğin bir `<button>` üzerinde `role="button"`.
- Yalnızca var olan rolleri, öznitelikleri ve değerleri, yalnızca bunlara izin veren öğelerde kullanın.
- Odaklanabilir bir öğeyi asla `aria-hidden="true"` ile gizlemeyin; klavye kullanıcıları ona yine ulaşır, ama ekran okuyucular hiçbir şey söylemez.
- Bir rol kullandığınızda gerektirdiği her şeyi ekleyin, örneğin `role="checkbox"` için `aria-checked`, ve durumları betikle güncel tutun.

```html incorrect
<div role="checkbox" onclick="toggle(this)">Bana güncellemeleri gönder</div>
<a href="/help" aria-hidden="true">Yardım</a>
```

```html correct
<label><input type="checkbox" name="updates"> Bana güncellemeleri gönder</label>
<a href="/help">Yardım</a>
```

```related
rules: aria-roles, aria-allowed-attr, aria-required-attr, aria-hidden-focus
criteria: 1.3.1, 4.1.2
```

## Her form alanına etiket verin

Bir alanın, kodda ona bağlanmış görünür bir etiketi olmalıdır; böylece ekran okuyucular etiketi okur ve etikete tıklamak odağı alana taşır. Yer tutucu etiket değildir: biri yazmaya başlar başlamaz kaybolur. Birbiriyle ilgili seçenek düğmelerini ve onay kutularını `<legend>` içeren bir `<fieldset>` ile gruplayın.

- Etiketi `<label for>` ile ya da alanı etiketin içine alarak bağlayın.
- İpuçlarını ve hata iletilerini alanın yanına koyun ve `aria-describedby` ile bağlayın; hatalı bir alana `aria-invalid="true"` verin.
- Kullanıcıyla ilgili alanlara geçerli bir değerle `autocomplete` ekleyin; örneğin `email` ya da `postal-code`.
- Neyin yanlış gittiğini ve nasıl düzeltileceğini metinle söyleyin; tek başına kırmızı bir kenarlık yetmez.

```html incorrect
<input type="email" placeholder="E-posta">
<span class="error">Geçersiz</span>
```

```html correct
<label for="email">E-posta</label>
<input id="email" type="email" autocomplete="email" aria-describedby="email-error" aria-invalid="true">
<p id="email-error">ad@example.com gibi bir e-posta adresi girin.</p>
```

```related
rules: label, select-name, autocomplete-valid
criteria: 1.3.1, 1.3.5, 3.3.2, 4.1.2
```

## Sayfa değiştiğinde odağı yönetin

Betik ekrandakini değiştirdiğinde klavye odağının mantıklı bir yere gitmesi gerekir. Yoksa klavye ve ekran okuyucu kullanıcıları artık var olmayan bir içerikte kalır ya da sayfanın en başından yeniden başlar.

- Bir iletişim kutusu açıldığında odağı içine taşıyın, açık kaldığı sürece orada tutun ve kapandığında onu açan kontrole geri verin. `showModal()` ile açılan yerel `<dialog>` öğesi bunun çoğunu yapar.
- İstemci tarafında sayfa değiştikten sonra odağı yeni sayfanın ana başlığına ya da `<main>` öğesine taşıyın ve belgenin başlığını güncelleyin.
- Sayfanın ilk odaklanabilir öğesi olarak ana içeriğe atlayan bir bağlantı ekleyin.
- Yapışkan üst bilgilerin, afişlerin ya da sohbet düğmelerinin odaktaki öğeyi örtmesine izin vermeyin.

```html incorrect
<div class="modal" style="display: block">
  <div class="close" onclick="closeModal()">×</div>
  …
</div>
```

```html correct
<dialog id="confirm" aria-labelledby="confirm-title">
  <h2 id="confirm-title">Proje silinsin mi?</h2>
  <button type="button" onclick="this.closest('dialog').close()">Vazgeç</button>
</dialog>
<script>document.getElementById('confirm').showModal()</script>
```

```related
rules: keyboard-focus-order, keyboard-focus-obscured, keyboard-skip-link, bypass
criteria: 2.4.1, 2.4.3, 2.4.11
```
