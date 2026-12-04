---
title: Klavye odağının sayfanın her bölümünden çıkabilmesini sağlayın
criteria: 2.1.2
---

## Ne anlama geliyor

Klavye kullanıcıları odağı yalnızca klavyeyle sayfanın bir bölümüne taşıyabilmeli ve oradan yeniden çıkarabilmelidir. Klavye tuzağı, odağın sıkışıp kaldığı yerdir: Tab odağı hep aynı öğeye döndürür ya da aynı öğe grubu içinde döndürür ve hiçbir tuş onu dışarı çıkarmaz. Gömülü oynatıcılar, metin düzenleyiciler ve kötü yapılmış iletişim kutuları sık görülen nedenlerdir.

Tarama sırasında gerçek bir tarayıcı sayfada Tab ile ilerler ve odak ilerlemeyi bıraktığında Escape tuşunu dener. Denetim, Tab odağı tek bir öğede tuttuğunda ya da hiç düğme veya bağlantı olmayan bir bölüm içinde döndürdüğünde ve Escape onu serbest bırakmadığında bunu hata olarak bildirir. Odak düğme ya da bağlantı olan bir bölüm içinde dönüyor ve Escape onu serbest bırakmıyorsa bölümü incelemeye bırakır; çünkü bunlardan biri, örneğin bir iletişim kutusunun kapatma düğmesi, bölümü kapatıyor olabilir.

Denetim yalnızca Tab ve Escape tuşlarını kullanır. Bir bileşenden başka, belgelenmiş bir yolla çıkılabiliyor olabilir; bu yolun kullanıcılar için açık olup olmadığına bir kişi karar vermelidir. Bildirilen bölümleri klavyeyle deneyin.

## Kimleri etkiliyor

- Sayfanın geri kalanına ulaşamayan, sayfayı yeniden yüklemek ya da vazgeçmek zorunda kalabilen klavye kullanıcıları.
- Sayfada klavyeyle dolaşan ekran okuyucu kullanıcıları.
- Anahtar cihazları ya da klavye benzeri başka giriş yöntemleri kullanan kişiler.

## Nasıl düzeltilir

1. Gömülü oynatıcılar ve metin düzenleyiciler de dâhil olmak üzere her bileşenden Tab ve Shift+Tab ile odağın çıkabilmesini sağlayın.
2. Bir bileşenin Tab tuşuna kendisi ihtiyaç duyuyorsa kullanıcılara içine girmeden önce nasıl çıkacaklarını söyleyin ve bu yolun çalıştığından emin olun.
3. Açıkken odağı içinde tutan iletişim kutuları Escape ile ve görünür bir kapatma düğmesiyle kapanmalıdır.
4. Bir iletişim kutusu kapandığında odağı onu açan öğeye geri verin.
5. Bütün sayfada Tab ve Shift+Tab ile ilerleyin ve her zaman devam edebildiğinizi doğrulayın.

## Örnekler

```html incorrect
<div class="editor" tabindex="0"
     onkeydown="if (event.key === 'Tab') event.preventDefault()">
  …
</div>
```

```html correct
<div role="dialog" aria-modal="true" aria-labelledby="dialog-title">
  <h2 id="dialog-title">Adresi düzenle</h2>
  …
  <button type="button" onclick="closeDialog()">Kapat</button>
</div>
<script>
  document.addEventListener('keydown', (event) => {
    if (event.key === 'Escape') closeDialog()
  })
</script>
```
