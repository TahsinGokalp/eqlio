---
title: Yalnızca gerçek ARIA öznitelik adları kullanın
criteria: 4.1.2
---

## Ne anlama geliyor

Bir öğede `aria-` ile başlayan ama ARIA belirtiminde tanımlı olmayan bir öznitelik var. Tarayıcılar yalnızca tanıdıkları öznitelikleri iletir; bu yüzden yanlış yazılmış ya da uydurulmuş bir öznitelik sessizce yok sayılır. Anlatması gereken durum ya da ilişki yardımcı teknolojiye hiç ulaşmaz.

Çoğu durum yazım hatasıdır (`aria-lable`, tek "l" ile `aria-labeledby`), projeden projeye kopyalanan uydurma adlardır ya da belirtimin eski bir taslağından kalan özniteliklerdir. Bazen bir bileşen kitaplığı kendi ayarları için `aria-` önekini kullanır; bunun etkisi de aynıdır.

Otomatik denetim her `aria-` öznitelik adını belirtimdeki listeyle karşılaştırır. Ne yazmak istediğinizi bilemez; yerine hangi gerçek özniteliğin gelmesi gerektiğine ya da hiç gerek olup olmadığına sizin karar vermeniz gerekir.

## Kimleri etkiliyor

- Özniteliğin sağlaması gereken adı, durumu ya da açıklamayı kaçıran ekran okuyucu kullanıcıları.
- Bozuk öznitelik bir kontrole ad vermek için konduysa o kontrolü adıyla seçemeyen sesle kontrol kullanıcıları.
- Bir ARIA özniteliği var diye öğenin erişilebilir olduğunu düşünebilecek, sayfanın bakımını yapan geliştiriciler.

## Nasıl düzeltilir

1. Bildirilen her özniteliğe bakın ve doğru adı bulun. Sık yapılan düzeltmeler `aria-label`, `aria-labelledby` (iki "l" ile), `aria-describedby` ve `aria-expanded`'dir.
2. Öznitelik yardımcı teknoloji için hiç düşünülmediyse onu bir `data-` özniteliği olarak yeniden adlandırın; örneğin `data-tooltip-position`.
3. İhtiyacınıza uyan gerçek bir öznitelik yoksa yeni bir tane uydurmak yerine yerleşik bir HTML öğesi ya da farklı bir ARIA rolü arayın.
4. Yeniden adlandırdıktan sonra değerin düzeltilmiş öznitelik için geçerli olduğuna ve özniteliğin öğenin rolünde kullanılabildiğine bakın.
5. Bir yazım hatasının birçok sayfada yinelenebileceği şablonlarda ve ortak bileşenlerde bu soruna dikkat edin.

## Örnekler

```html incorrect
<input type="search" aria-lable="Ürünlerde ara">
<button aria-labeledby="close-label">X</button>
<span id="close-label" hidden>İletişim kutusunu kapat</span>
```

```html correct
<input type="search" aria-label="Ürünlerde ara">
<button aria-labelledby="close-label">X</button>
<span id="close-label" hidden>İletişim kutusunu kapat</span>
```
