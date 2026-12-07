---
title: Aynı adı taşıyan bağlantıların aynı yere gitmesini sağlayın
criteria: 2.4.9
---

## Ne anlama geliyor

Sayfada aynı erişilebilir adı taşıyan ama farklı yerlere giden ya da amacı farklı olan birden çok bağlantı var. AAA düzeyi, her bağlantının amacının çevresindeki cümle, paragraf ya da liste öğesi olmadan yalnızca bağlantı metninden anlaşılabilmesini ister.

Pek çok ekran okuyucu kullanıcısı sayfada bütün bağlantıları listeleyerek dolaşır. Bu listede "Devamını oku", "Ayrıntılar" ya da "Buraya tıklayın" bağlamsız olarak birkaç kez geçer ve kişi hangisine ihtiyacı olduğunu anlayamaz.

Otomatik denetim aynı adı taşıyan bağlantıları karşılaştırır ve farklı adreslere gidenleri bir kişinin incelemesine bırakır. İki adresin gerçekten aynı kaynak olup olmadığına ve bir adın bağlantısını yeterince iyi anlatıp anlatmadığına bir kişinin karar vermesi gerekir.

Bu bir AAA düzeyi başarı ölçütüdür. WCAG, AAA düzeyinin bütün siteler için genel bir hedef olarak şart koşulmasını önermez; bu kuralın bulguları puanı değiştirmez.

## Kimleri etkiliyor

- Bağlantı listesiyle ya da bağlantıdan bağlantıya atlayarak gezinen ekran okuyucu kullanıcıları.
- Bir bağlantıyı izlemek için bağlantı metnini söyleyen, sesle kontrol kullanan kişiler.
- Tek başına anlaşılır bağlantı metninden yararlanan bilişsel engelli kişiler.

## Nasıl düzeltilir

1. Bağlantının nereye gittiğini ya da ne yaptığını söyleyen bir metin yazın, örneğin "İade koşulları hakkında devamını okuyun".
2. Görünen metnin kısa kalması gerekiyorsa eksik sözcükleri bağlantının içine, örneğin görsel olarak gizlenmiş bir metinle ekleyin.
3. Aynı yere giden bağlantılara aynı adı, farklı yerlere gidenlere farklı adlar verin.
4. "Buraya tıklayın", "Daha fazla" ve "Ayrıntılar" gibi genel adları tek başına kullanmayın.

## Örnekler

```html incorrect
<h2>İadeler</h2>
<p>Ürünleri 30 gün içinde iade edebilirsiniz. <a href="/returns">Devamını oku</a></p>
<h2>Teslimat</h2>
<p>İki iş gününde teslim ediyoruz. <a href="/delivery">Devamını oku</a></p>
```

```html correct
<h2>İadeler</h2>
<p>Ürünleri 30 gün içinde iade edebilirsiniz. <a href="/returns">İadeler hakkında devamını oku</a></p>
<h2>Teslimat</h2>
<p>İki iş gününde teslim ediyoruz. <a href="/delivery">Teslimat hakkında devamını oku</a></p>
```
