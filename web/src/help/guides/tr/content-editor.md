---
title: İçerik editörleri için erişilebilirlik
summary: Başlıklar, alternatif metinler, bağlantı metni, tablolar, sade dil ve belge ile video yayımlama.
---

Erişilebilir bir şablon bile insanları dışarıda bırakan içerikle doldurulabilir: alternatif metni olmayan bir görsel, "buraya tıklayın" diyen bir bağlantı, boşluklarla kurulmuş bir tablo, altyazısız bir video. İçerik editörleri bunlara her gün karar verir; çoğunlukla kodda değil, bir içerik yönetim sisteminin düzenleyicisinde. Bu rehber, yayımlamadan önce neyi denetlemeniz gerektiğini anlatır. Örnekler düzenleyicinizin ürettiği HTML'i gösterir; aynı seçimler çoğu düzenleyicide birer düğme ya da alandır. Her bölüm, onu denetleyen kurallara ve arkasındaki başarı ölçütlerine bağlantı verir.

## Sayfayı bir başlık ve ara başlıklarla yapılandırın

Ekran okuyucu kullanıcıları, gören okurların sayfaya göz gezdirmesi gibi, yollarını bulmak için başlıktan başlığa atlar. Başlıklar ancak kalın metin değil gerçek başlık olduklarında ve düzeyleri yapıyı gösterdiğinde işe yarar. Tarayıcı sekmesinde görünen sayfa başlığı ilk okunan şeydir.

- Her sayfaya, sayfaya özgü olanla başlayan benzersiz bir başlık verin: "Çalışma saatleri – Kent Kütüphanesi".
- Sayfanın konusu için tek bir birinci düzey başlık, bölümleri için ikinci düzey başlıklar kullanın ve düzey atlamayın.
- Başlık düzeyini ne kadar büyük göründüğüne göre değil, yapıdaki yerine göre seçin.

```html incorrect
<title>Sayfa</title>
<p><b>Çalışma saatleri</b></p>
<h4>Tatiller</h4>
```

```html correct
<title>Çalışma saatleri – Kent Kütüphanesi</title>
<h1>Çalışma saatleri</h1>
<h2>Tatiller</h2>
```

```related
rules: document-title
criteria: 1.3.1, 2.4.2, 2.4.6
```

## Görsellere alternatif metin yazın

Alternatif metin, görseli göremeyen kişiler için görselin yerini alır. Görselin bu yerde okura ne anlattığını bir cümle ya da daha kısa bir ifadeyle yazın; aynı fotoğraf farklı sayfalarda farklı bir metin gerektirebilir. Yalnızca süs amaçlı bir görsele boş bir alternatif metin verin; böylece ekran okuyucular onu atlar.

- Metne "Görsel" ya da "Resim" gibi sözcüklerle başlamayın; ekran okuyucular bunun bir görsel olduğunu zaten söyler.
- Bağlantı olan bir görselde bağlantının nereye gittiğini yazın.
- Bir grafik ya da bilgi grafiği için kısa bir alternatif metin verin ve bilginin tamamını hemen yanındaki metinde ya da bir tabloda verin.
- Görsellere metin koymayın; koymanız gerekiyorsa metnin tamamını alternatif metinde tekrarlayın.

```html incorrect
<img src="team-2026.jpg" alt="IMG_4031.jpg">
<img src="sales-chart.png">
```

```html correct
<img src="team-2026.jpg" alt="Destek ekibinin on iki üyesi yeni ofisin önünde">
<img src="sales-chart.png" alt="Satışlar 2026'da her çeyrekte arttı; rakamlar aşağıdaki tabloda.">
```

```related
rules: image-alt, role-img-alt, svg-img-alt
criteria: 1.1.1
```

## Bağlantı metni nereye gittiğini söylesin

Pek çok kişi bir sayfanın bağlantılarını, çevrelerindeki metin olmadan bir liste olarak dolaşır. "Buraya tıklayın", "Devamını okuyun" ve çıplak adresler bu listede hep aynı duyulur. Bağlantı metni tek başına ya da içinde bulunduğu cümleyle birlikte, bağlantının nereye götürdüğünü söylemelidir.

- Hedefin ne olduğunu söyleyen sözcükleri bağlantının içine koyun.
- İndirilecek dosyanın biçimini ve boyutunu belirtin: "Faaliyet raporu (PDF, 2 MB)".
- Aynı hedefe giden bağlantılara aynı metni, farklı hedeflere gidenlere farklı metinleri verin.

```html incorrect
<p>Faaliyet raporumuz hazır. <a href="/report.pdf">Buraya tıklayın</a>.</p>
<a href="https://example.com/a/b?id=4031">https://example.com/a/b?id=4031</a>
```

```html correct
<p><a href="/report.pdf">2026 faaliyet raporunu (PDF, 2 MB)</a> indirin.</p>
<a href="https://example.com/a/b?id=4031">Kütüphane kartı başvuru formu</a>
```

```related
rules: link-name
criteria: 2.4.4
```

## Tabloları veri için ve başlık hücreleriyle kullanın

Ekran okuyucu bir veri tablosunu hücre hücre okur ve tabloda gerçek başlık hücreleri olduğu sürece her sütunun ve satırın başlığını söyler. Tabloları yalnızca veri için kullanın, metinleri yan yana yerleştirmek için asla kullanmayın ve sade tutun.

- İlk satırı, satırları adlandırıyorsa ilk sütunu da başlık hücresi olarak işaretleyin.
- Tabloya, ne gösterdiğini söyleyen bir tablo başlığı ya da hemen önünde bir başlık verin.
- Birleştirilmiş hücrelerden ve boşluk için kullanılan boş satırlardan kaçının; karmaşık bir tabloyu birkaç sade tabloya bölün.

```html incorrect
<table>
  <tr><td><b>Gün</b></td><td><b>Saatler</b></td></tr>
  <tr><td>Pazartesi</td><td>9:00–17:00</td></tr>
</table>
```

```html correct
<table>
  <caption>Çalışma saatleri</caption>
  <tr><th scope="col">Gün</th><th scope="col">Saatler</th></tr>
  <tr><th scope="row">Pazartesi</th><td>9:00–17:00</td></tr>
</table>
```

```related
rules: th-has-data-cells, td-headers-attr
criteria: 1.3.1
```

## Sade yazın ve dili belirtin

Açık bir metin herkese yardımcı olur, bazılarına ise çok daha fazla: bilişsel güçlüğü ya da öğrenme güçlüğü olan kişilere, ikinci bir dilde okuyanlara, acelesi olanlara. Ekran okuyucuların metni doğru seslendirebilmesi için onun dilini de bilmesi gerekir.

- En önemli bilgiyi başa koyun; kısa cümleler ve gündelik sözcükler kullanın.
- Kısaltmaları ve teknik terimleri ilk kullandığınızda açıklayın.
- Uzun metinleri başlıklar ve listelerle bölün.
- Bir bölüm sayfadan farklı bir dildeyse dilini belirtin; çoğu düzenleyicide bunun için bir ayar vardır.

```html incorrect
<p>Başvuruların, gerekli belgelerin MHB tarafından teslim alınmasını müteakiben ibraz edilmesi icap etmektedir.</p>
<p>Il nostro motto: la biblioteca è di tutti.</p>
```

```html correct
<p>Başvurunuzu, Müşteri Hizmetleri Bürosu size formları gönderdikten sonra yapın.</p>
<p>Sloganımız: <span lang="it">la biblioteca è di tutti</span>.</p>
```

```related
rules: valid-lang, html-has-lang
criteria: 3.1.1, 3.1.2
```

## Belgeleri ve videoları özenle yayımlayın

Bir PDF ya da video sayfanın bir parçasıdır ve aynı özeni gerektirir. Taranmış bir PDF metnin yalnızca bir resmidir; altyazısız bir video ise duyamayan herkesi dışarıda bırakır.

- Belge yerine bir web sayfasını tercih edin. PDF yayımlıyorsanız onu başlıkları, sayfa başlığı, dili ve alternatif metinleri olan bir kaynaktan etiketli PDF olarak dışa aktarın.
- Konuşma içeren her videoya yalnızca otomatik oluşturulmuş değil, düzenlenmiş altyazı, ses kayıtlarına da metin dökümü ekleyin.
- Gösterilen ama söylenmeyeni videonun içinde ya da sesli betimlemeyle anlatın.
- Sesin ya da videonun kendiliğinden sesli oynamaya başlamasına izin vermeyin.

```html incorrect
<video src="welcome.mp4" autoplay></video>
```

```html correct
<video src="welcome.mp4" controls>
  <track kind="captions" src="welcome.tr.vtt" srclang="tr" label="Türkçe">
</video>
<p><a href="welcome-transcript.html">Karşılama videosunun metin dökümü</a></p>
```

```related
rules: video-caption, no-autoplay-audio
criteria: 1.2.2, 1.2.3, 1.2.5, 1.4.2
```
