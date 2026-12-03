---
title: Metin içindeki bağlantıları yalnızca renkle değil, başka bir işaretle de ayırın
criteria: 1.4.1
---

## Ne anlama geliyor

Bir bağlantı bir paragrafın ya da başka bir metin bloğunun içinde duruyor ve onu çevresindeki sözcüklerden ayıran tek şey rengi. Altı çizili değil, kalın değil, kenarlığı ya da başka bir görsel işareti yok. İki rengi birbirinden ayıramayan kişiler sıradan bir cümle görür ve bir bölümünün tıklanabilir olduğunu anlamalarının hiçbir yolu yoktur.

Yalnızca renk ancak bağlantı rengiyle gövde metninin rengi arasındaki kontrast en az 3:1 olduğunda ve bağlantı, üzerine gelindiğinde ya da odaklandığında altı çizili olmak gibi renk dışı bir işaret aldığında yeterli olabilir. Göze batmasın diye seçilen bağlantı renklerinin çoğu bu kontrasta ulaşmaz.

Denetim renkleri karşılaştırır ve yaygın görsel işaretleri arar. Arka plan görselleri ya da sözde öğeler gibi her biçimlendirme yöntemini her zaman göremeyebilir; işaretlenen bir bağlantının gerçekten zor fark edilip edilmediğini bir kişinin doğrulaması gerekebilir.

## Kimleri etkiliyor

- Renk tonlarındaki farkı göremeyebilen renk görme eksikliği olan kişiler.
- Az gören kişiler ya da loş veya yansıma yapan bir ekranda okuyan herkes.
- Kontrast algısı çoğu zaman azalmış olan yaşlı kullanıcılar.
- Açık ve alışılmış bağlantı biçimlerinden yararlanan bilişsel engelli kişiler.

## Nasıl düzeltilir

1. Akan metnin içindeki bağlantıların altını çizin. En basit ve en yaygın anlaşılan işaret budur.
2. Tasarımda alt çizgiden kaçınılması gerekiyorsa renge bağlı olmayan başka bir görünür fark kullanın; örneğin gövde metnine karşı 3:1 kontrastla birlikte kalın yazı ve üzerine gelindiğinde ya da odaklandığında alt çizgi veya dış çizgi.
3. Yerine başka bir işaret koymadan `text-decoration: none` ile alt çizgiyi kaldırmayın.
4. Ziyaret edilmiş bağlantıların renklerini de denetleyin; onların da aynı işleme ihtiyacı vardır.
5. Gezinme menüleri ya da düğmeler gibi kendi başına duran bağlantılar bu kuralın kapsamında değildir; konumları zaten etkileşimli olduklarını gösterir.

## Örnekler

```css incorrect
p a {
  color: #1a5fb4;
  text-decoration: none;
}
```

```css correct
p a {
  color: #1a5fb4;
  text-decoration: underline;
}
```
