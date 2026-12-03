---
title: Her araç ipucuna okunabilir bir metin verin
criteria: 4.1.2
---

## Ne anlama geliyor

`role="tooltip"` taşıyan bir öğenin erişilebilir adı yok. Araç ipucunun tek işi kısa bir metin taşımaktır; boş olduğunda ya da içeriği yardımcı teknolojiden gizlendiğinde, vermesi gereken ek bilgi ekran okuyucu kullanıcılarına hiç ulaşmaz.

Araç ipuçları çoğu zaman görünmeden hemen önce bir betikle doldurulur ya da yalnızca bir simge içerir. Denetim araç ipucu boşken çalışırsa ya da metin yardımcı teknolojinin erişemeyeceği bir yerdeyse bu sorunu bildirir.

Denetim araç ipucunun adı olmadığını anlayabilir. Araç ipucunu açan kontrolün ona gerçekten bağlı olup olmadığını ya da metnin işe yarayıp yaramadığını anlayamaz; bunları elle gözden geçirin.

## Kimleri etkiliyor

- Gören kullanıcıların fareyle üzerine gelince gördüğü ipuçlarını, klavye kısayollarını ya da alan yönergelerini kaçıran ekran okuyucu kullanıcıları.
- Bir kontrol odak aldığında araç ipucunu okutmak için yardımcı teknolojiye güvenen klavye kullanıcıları.
- Ek açıklama hem görünür hem de okunur olduğunda bundan yararlanan bilişsel engelli kişiler.

## Nasıl düzeltilir

1. Araç ipucu metnini `role="tooltip"` taşıyan öğenin içine koyun. Düz metin içerik, adın en güvenilir kaynağıdır.
2. Araç ipucunun görsel olarak küçük kalması gerekiyorsa bunun yerine `aria-label` ya da `aria-labelledby` kullanabilirsiniz, ama düz metin içerik genellikle daha iyidir.
3. Araç ipucuna ya da metnine `aria-hidden="true"` koymayın.
4. Araç ipucunu, anlattığı kontrole o kontroldeki `aria-describedby` ile bağlayın; öznitelik araç ipucunun `id` değerini göstermelidir. Aksi halde metnin bir adı olur, ama doğru anda hiç okunmaz.
5. Araç ipucunu betiğiniz sonradan dolduruyorsa sayfada hiçbir zaman boş kalmadığından emin olun; ya kaldırın ya da metni yerinde tutun.
6. Araç ipuçlarını kısa ve zorunlu olmayan ipuçlarıyla sınırlayın. Kullanıcıların bir işi tamamlamak için ihtiyaç duyduğu bilgi sayfanın kendisinde yer almalıdır.

## Örnekler

```html incorrect
<button aria-describedby="tip-save">Kaydet</button>
<div role="tooltip" id="tip-save"></div>
```

```html correct
<button aria-describedby="tip-save">Kaydet</button>
<div role="tooltip" id="tip-save">Taslağı kaydeder. İstediğiniz an kaydetmek için Ctrl+S tuşlarına basın.</div>
```
