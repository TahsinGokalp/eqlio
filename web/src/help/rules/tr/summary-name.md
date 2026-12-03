---
title: Açılır bölümlerin her özetine görünür bir metin verin
criteria: 4.1.2
---

## Ne anlama geliyor

Bir `<details>` bölümünün tıklanabilir başlığı olan `<summary>` öğesinde yardımcı teknolojinin okuyabileceği bir metin yok. Yalnızca bir simge, alternatif metni olmayan bir görsel içeriyor olabilir ya da hiçbir şey içermeyebilir.

`<summary>` öğesi bölümü açıp kapatan bir düğme gibi çalışır. Adı yoksa ekran okuyucu açılabilir bir kontrol olduğunu duyurur ama neyi açtığını söyleyemez; kullanıcı da içinde ne olduğunu öğrenmek için her bölümü tek tek açmak zorunda kalır.

## Kimleri etkiliyor

- Adı olmayan bir kontrol duyan ekran okuyucu kullanıcıları.
- Kontrolü etkinleştirmek için söyleyecek bir şeyi olmayan sesle kontrol kullanıcıları.
- Görebildikleri tek şey açıklamasız bir simge olduğunda ne işe yaradığını anlayamayan gören kullanıcılar.

## Nasıl düzeltilir

1. `<summary>` öğesinin içine, bölümün ne içerdiğini söyleyen kısa ve görünür bir metin koyun; örneğin "Kargo ücretleri".
2. `<summary>` bir görsel içeriyorsa görsele bir alternatif metin verin; örneğin `<img>` öğesine bir `alt`.
3. Bir simge metnin yanında yalnızca süs işlevi görüyorsa onu `aria-hidden="true"` ile gizleyin.
4. `<summary>` öğesine `aria-label` özniteliğini yalnızca görünür metin mümkün değilse ekleyin; görünür metin herkes için daha açıktır.
5. Kişilerin bölümleri birbirinden ayırabilmesi için sayfadaki her özetin farklı olduğundan emin olun.

Denetim `<summary>` öğesinin bir adı olup olmadığını anlayabilir. Bu adın gizli içeriği anlatıp anlatmadığına bir kişinin karar vermesi gerekir.

## Örnekler

```html incorrect
<details>
  <summary><svg aria-hidden="true" width="16" height="16"><use href="#icon-info"></use></svg></summary>
  <p>50 avronun üzerindeki siparişlerde kargo ücretsizdir.</p>
</details>
```

```html correct
<details>
  <summary><svg aria-hidden="true" width="16" height="16"><use href="#icon-info"></use></svg> Kargo ücretleri</summary>
  <p>50 avronun üzerindeki siparişlerde kargo ücretsizdir.</p>
</details>
```
