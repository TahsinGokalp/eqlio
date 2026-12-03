---
title: Kaydırılabilir alanlara klavyeyle ulaşılabilmesini sağlayın
criteria: 2.1.1, 2.1.3
---

## Ne anlama geliyor

Sayfadaki bir öğenin kendi kaydırma çubuğu var, çünkü içeriği kutusundan büyük ve `overflow` değeri `auto` ya da `scroll`. Ama ne öğenin kendisi ne de içindeki herhangi bir şey klavye odağı alabiliyor.

Fare ve dokunmatik ekran kullananlar bu alanı kaydırabilir, ama klavye kullananlar odağı içine taşıyamaz; bu yüzden ok tuşları ve Page Down tuşu alanı değil, bütün sayfayı kaydırır. Kesilen içerik hiçbir zaman okunamaz. Bazı tarayıcılar artık bu tür alanları kendiliğinden odaklanabilir yapıyor, ama hepsi yapmıyor; bu yüzden sayfa buna güvenmemelidir.

## Kimleri etkiliyor

- Gizli içeriği görmek için alanı kaydıramayan klavye kullanıcıları.
- Anahtar cihazları ya da klavye benzeri başka giriş yöntemleri kullanan motor engelli kişiler.
- Alanın kaydırılabildiğini ya da ne içerdiğini bilemeyebilecek ekran okuyucu kullanıcıları.

## Nasıl düzeltilir

1. Klavye kullananların odaklanıp ok tuşlarıyla kaydırabilmesi için kaydırılan öğeye `tabindex="0"` ekleyin.
2. Ekran okuyucuların ne olduğunu duyurabilmesi için öğeye bir ad ve bir rol verin; örneğin `role="region"` ile birlikte `aria-label` ya da başlığına başvuran `aria-labelledby`.
3. Öğe üzerindeki odak göstergesinin açıkça görünür olduğundan emin olun.
4. Alan bağlantı ya da form alanı içeriyorsa bunlara odaklanmanın gizli bölümü de görünür hâle getirdiğine bakın; içeriğin tamamına bu yolla ulaşılabiliyorsa fazladan bir Tab durağına gerek yoktur.
5. İç kaydırmaya gerçekten ihtiyaç olup olmadığını düşünün. İçeriğin sayfayla birlikte uzamasına izin vermek çoğu zaman herkes için daha basittir.

Denetim, odaklanabilir öğesi olmayan kaydırılabilir alanları bulur. İçeriğin her bölümüne ulaşılabildiğini anlayamaz; bunu klavyeyle test edin.

## Örnekler

```html incorrect
<div style="height: 200px; overflow: auto">
  <p>Kullanım koşulları …</p>
  <p>Kutuya sığmayan diğer metin …</p>
</div>
```

```html correct
<h2 id="terms-heading">Kullanım koşulları</h2>
<div style="height: 200px; overflow: auto" tabindex="0"
     role="region" aria-labelledby="terms-heading">
  <p>Kullanım koşulları …</p>
  <p>Kutuya sığmayan diğer metin …</p>
</div>
```
