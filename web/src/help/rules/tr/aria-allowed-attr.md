---
title: Yalnızca öğenin rolüne uyan ARIA özniteliklerini kullanın
criteria: 4.1.2
---

## Ne anlama geliyor

Bir öğe, rolünün desteklemediği bir `aria-*` özniteliği taşıyor. İster HTML öğesinin kendisinden ister bir `role` özniteliğinden gelsin, her rolün kendisi için anlamlı olan bir durum ve özellik kümesi vardır. Bir düğmeye basılabilir, bir onay kutusu işaretlenebilir, bir sekme seçilebilir; ama bir düğme "işaretli", bir başlık da "genişletilmiş" olamaz.

Öznitelik role ait değilse tarayıcılar ve yardımcı teknolojiler onu genellikle yok sayar. Geliştirici açık ya da kapalı olma gibi bir bilgi vermek istemiştir, ama kullanıcı bunu hiç duymaz. Bazı birleşimlerde sonuç daha da kötüdür: ekran okuyucu, ekrandakiyle uyuşmayan, kafa karıştırıcı bir durum karışımı okuyabilir.

Denetim her özniteliği rolün izin verilen öznitelikleriyle karşılaştırır. Neyi amaçladığınızı bilemez; yanlış olanın öznitelik mi yoksa rol mü olduğuna sizin karar vermeniz gerekir.

## Kimleri etkiliyor

- Durum bilgisini kaçıran ya da kontrol için anlamsız durumlar duyan ekran okuyucu kullanıcıları.
- Aynı eksik ya da çelişkili bilgiyi alan braille ekran kullanıcıları.
- Araçları kontrolleri tanımlamak ve kullanmak için rollere ve durumlara dayanan sesle kontrol ve anahtar cihazı kullanıcıları.

## Nasıl düzeltilir

1. Öğenin hangi role sahip olduğuna bakın. `role` özniteliği yoksa bu, öğenin yerleşik rolüdür; örneğin `<button>` için `button`.
2. Neyi anlatmak istediğinize karar verin. Bir açma kapama düğmesi "açık" ya da "kapalı" bilgisini vermeliyse desteklenen öznitelik `aria-checked` değil, `aria-pressed`'dir.
3. Özniteliği rolün desteklediği öznitelikle değiştirin; aktarılacak bir bilgi yoksa kaldırın.
4. Bileşen gerçekten başka bir kontrol gibi davranıyorsa rolü (daha iyisi öğeyi) buna göre değiştirin; örneğin işaretli durumu olan bir düğme yerine gerçek bir onay kutusu kullanın.
5. `aria-label`, `aria-describedby` ve `aria-hidden` gibi genel öznitelikler çoğu rolde kullanılabilir; bu kural genellikle durum öznitelikleriyle ilgilidir.
6. Sonucu bir ekran okuyucuyla deneyin; durumun okunduğundan ve değiştiğinde güncellendiğinden emin olun.

## Örnekler

```html incorrect
<button type="button" aria-checked="true">Kalın</button>
<h2 aria-expanded="false">Kargo bilgileri</h2>
```

```html correct
<button type="button" aria-pressed="true">Kalın</button>
<h2><button type="button" aria-expanded="false">Kargo bilgileri</button></h2>
```
