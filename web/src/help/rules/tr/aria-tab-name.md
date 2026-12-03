---
title: Her sekmeye erişilebilir bir ad verin
criteria: 4.1.2
---

## Ne anlama geliyor

`role="tab"` taşıyan bir öğenin erişilebilir adı yok. Sekme, bir sekme grubundaki paneller arasında geçiş yapmak için kullanılan kontroldür; adı olmadığında ekran okuyucu yalnızca "sekme, 2 / 4" der ve kullanıcı her sekmenin neyi açtığını tahmin etmek zorunda kalır.

Bu genellikle sekme yalnızca bir simge gösterdiğinde, metni yardımcı teknolojiden gizlendiğinde ya da `aria-labelledby` sayfada bulunmayan bir `id` değerini gösterdiğinde olur.

Otomatik denetim adın eksik olduğunu anlayabilir. Bulduğu bir adın açık olup olmadığını anlayamaz; bu yüzden her sekmenin adının, kontrol ettiği panelin başlığıyla ya da içeriğiyle örtüştüğüne bakın.

## Kimleri etkiliyor

- Her sekmeyi hiçbir etiket olmadan duyan ve panelleri birbirinden ayıramayan ekran okuyucu kullanıcıları.
- Sekme değiştirmek için söyleyebilecekleri görünür bir ada ihtiyaç duyan sesle kontrol kullanıcıları.
- Aynı boş bilgiyi metin olarak alan braille ekran kullanıcıları.

## Nasıl düzeltilir

1. `role="tab"` taşıyan her öğenin içine görünür bir metin koyun. Bu en basit ve en sağlam çözümdür, gören kullanıcılara da yardımcı olur.
2. Sekme yalnızca bir simge gösteriyorsa kısa bir adla `aria-label` ekleyin ya da sekmenin içine görsel olarak gizlenmiş bir metin koyun. İki kez okunmaması için simgenin kendisini `aria-hidden="true"` ile işaretleyin.
3. `aria-labelledby` kullanıyorsanız listelediği her `id` değerinin sayfada bulunduğundan ve metin içerdiğinden emin olun.
4. Sekme adlarını kısa ve birbirinden farklı tutun. Aynı gruptaki "Ayrıntılar" adlı iki sekme, hiç ad olmaması kadar kafa karıştırır.
5. Sesle kontrol kullanıcılarının gördüklerini söyleyebilmesi için görünür metinle erişilebilir adın aynı olduğundan ya da en azından adın görünür sözcüklerle başladığından emin olun.
6. Bu arada sekme yapısının geri kalanına da bakın: sekmeler `role="tablist"` taşıyan bir öğenin içinde olmalı ve her sekme `aria-controls` ile kendi panelini göstermelidir.

## Örnekler

```html incorrect
<div role="tablist">
  <button role="tab" aria-selected="true" aria-controls="p1"><svg aria-hidden="true"></svg></button>
  <button role="tab" aria-selected="false" aria-controls="p2" aria-labelledby="missing-id"></button>
</div>
```

```html correct
<div role="tablist">
  <button role="tab" aria-selected="true" aria-controls="p1" aria-label="Genel bakış"><svg aria-hidden="true"></svg></button>
  <button role="tab" aria-selected="false" aria-controls="p2">Ayarlar</button>
</div>
```
