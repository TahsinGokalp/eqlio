---
title: Bir kontrolü başka bir kontrolün içine koymayın
criteria: 4.1.2
---

## Ne anlama geliyor

Düğme gibi etkileşimli bir öğe, klavye odağı alabilen başka bir öğe içeriyor; örneğin bir bağlantı, bir form alanı ya da `tabindex` taşıyan bir şey. `button`, `checkbox`, `tab`, `switch` ve `img` gibi bazı roller içeriklerini düz metin olarak ele alır. Yardımcı teknoloji bunları tek bir şey olarak okur ve içerideki kontrol ondan gizlenir.

Sonuç, ekran okuyucunun adsız ya da kafa karıştırıcı bir adla duyurduğu bir odak durağı ya da hiç ulaşılamayan veya kullanılamayan bir kontroldür. Tıklamak iki kontrolü birden tetikleyebilir; bu yüzden ne olacağını kestirmek zordur.

## Kimleri etkiliyor

- Adı olmayan bir kontrol duyabilecek ya da içerideki kontrolü hiç duymayabilecek ekran okuyucu kullanıcıları.
- Fazladan ya da beklenmedik Tab duraklarıyla karşılaşan klavye kullanıcıları.
- İçerideki kontrole adıyla ulaşamayan sesle kontrol kullanıcıları.
- Her odak durağından tek tek geçmek zorunda olan anahtar cihazı kullanıcıları.

## Nasıl düzeltilir

1. Dıştaki kontrolü ve içindeki odaklanabilir öğeyi bulun.
2. İçerideki kontrolü dışarı taşıyın; ikisi her biri kendi adıyla yan yana dursun.
3. Alanın tamamı tek bir kontrol gibi çalışmalıysa tek bir kontrol bırakın ve içerideki öğeyi düz içeriğe dönüştürün (örneğin iç içe bir bağlantıyı metinle değiştirin).
4. İçerideki öğenin yalnızca fareyle tıklanabilmesi gerekiyorsa `tabindex` özniteliğini kaldırın ve tıklamayı dıştaki kontrolde ele alın.
5. Kendisi bir bağlantı olan ama düğmeler de içeren bir kartta yalnızca başlığı bağlantı yapın ve diğer kontrolleri onun yanına koyun.

Denetim işaretlemedeki iç içe geçmeyi bulur. Tasarımın iki kontrolden hangisine gerçekten ihtiyaç duyduğuna yine de bir kişinin karar vermesi gerekir.

## Örnekler

```html incorrect
<button type="button">
  Raporu indir
  <a href="/help/reports">Bu nedir?</a>
</button>
```

```html correct
<button type="button">Raporu indir</button>
<a href="/help/reports">Bu nedir?</a>
```

```html incorrect
<div role="checkbox" aria-checked="false" tabindex="0">
  <a href="/terms">Koşulları</a> kabul ediyorum
</div>
```

```html correct
<input type="checkbox" id="terms">
<label for="terms">Koşulları kabul ediyorum</label>
<a href="/terms">Koşulları okuyun</a>
```
