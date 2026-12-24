# KOJI KAZE — Game Design Document (GDD)

**Yayıncı / Geliştirici:** PARANAKS
**Belge sürümü:** Foundation v1.1 (taslak)
**Son güncelleme:** 2026-12-22
**Ürün sahibi:** PARANAKS (bütün tasarım kararlarının son onayı ürün sahibindedir)

---

## Bu belgeler nasıl okunur?

Tüm tasarım belgelerinde her madde üç durumdan biriyle işaretlenir:

| Etiket | Anlamı |
|---|---|
| ✅ **KESİN** | Ürün sahibinin onayladığı karar. Onay olmadan değiştirilmez. |
| 💡 **ÖNERİ** | Teknik lider / tasarım önerisi. Uygulanmadan önce onay gerekir. |
| ❓ **AÇIK** | Henüz karar verilmemiş konu. `OPEN_DESIGN_DECISIONS.md` içinde **OD-xx** koduyla takip edilir. |

### Belge haritası

| Belge | İçerik |
|---|---|
| `GDD.md` | Vizyon, oyunun genel yapısı, ana kararlar (bu belge) |
| `GAMEPLAY_SYSTEMS.md` | Hareket, yetenek, kombo, skor sistemleri ve teknik mimari önerisi |
| `LEVEL_DESIGN.md` | Dünya ve bölüm tasarım prensipleri |
| `ANIMATION_AND_FEEL.md` | Animasyon, fizik, efekt, ses ve oyun hissi |
| `ART_PIPELINE.md` | Karakter ve arka plan çizim şartnamesi, sunum katmanının yapısı, gerçek Koji üretim akışı |
| `ArtReferences/` | Görsel referanslar. `ArtReferences/Koji/Design/koji-master-reference.png`: Koji ana karakter referansı (üretim sprite'ı değil) |
| `DEVELOPMENT_ROADMAP.md` | Aşamalı geliştirme planı |
| `OPEN_DESIGN_DECISIONS.md` | Karar bekleyen konular ve karar kaydı |

### Terim notu

Belgelerde iki farklı "takla" vardır; karışmaması için şu adlar kullanılır:

| Ad | Ne? | Nerede? |
|---|---|---|
| **Takla (Flip)** | Havadayken yapılan dönüş hareketi | Havada |
| **Yerde Takla (Ground Roll)** | Yerde öne doğru yuvarlanarak alçak engellerin altından geçme | Yerde |

---

## 1. Vizyon

✅ **KESİN**
- KOJI KAZE, PARANAKS markasının ilk mobil oyunudur.
- Tür: **2D Stylish Action Platformer / Level-Based Runner.**
- Oyun **bölüm bazlı** ilerler. "Endless Arcade" tanımı kullanılmaz.
- Ana oyun hissi: **"Easy to Learn, Hard to Master, Satisfying to Play."**
- Oyuncu, ninja Koji'yi giderek gelişen akrobatik ve saldırı yetenekleriyle kontrol eder ve **estetik hareket kombinasyonları** yapar. Bu, oyunun temel farklılığıdır.
- "One Tap. One More Run." **kesin marka sloganı olarak kullanılmaz** (yeni slogan ❓ OD-12).

### İlham kaynakları (kopyalama değil, his referansı)

✅ **KESİN:** Aşağıdaki oyunlardan yalnızca *oyun hissi* ilhamı alınır; mekanikler, görseller, karakterler, isimler veya bölümler birebir kopyalanmaz.

| İlham | Aldığımız his | KOJI KAZE'deki karşılığı |
|---|---|---|
| Hassas zamanlamalı tek dokunuş oyunları | Basit kontrol, hassas zamanlama, "bir daha deneyeyim" isteği | Tek dokunuşla başlayan kontrol, checkpoint'siz bölümler, anında yeniden deneme |
| Renkli koşu oyunları | Sürekli ileri hareket, yaşayan temalı dünyalar | Otomatik sağa koşu, üç temalı dünya, parkur tasarımı |
| Kesme odaklı arcade oyunları | Akıcı hareket, tatmin edici kesme/parçalanma, kombo hissi | Kılıç yetenekleri, parçalanan nesneler, kombo çarpanı |

✅ **KESİN:** Yerde Takla, koşu oyunlarındaki "aşağı kaydırınca alttan geçme" hareketinin **yalnızca işlevsel karşılığıdır**. Görünüşü ve animasyonu Koji'nin ninja karakterine özgü tasarlanır.

### Tasarım sütunları (Design Pillars)

💡 **ÖNERİ:** Her yeni özellik bu dört sütundan en az birine hizmet etmelidir; hizmet etmiyorsa kapsam dışıdır.

1. **Güvenilir Kontrol:** Oyuncu öldüğünde suçu oyunda değil kendinde görmelidir. Girdi gecikmesi düşük, çarpışma alanları adil.
2. **Hareket Estetiği:** Her hareket görsel ve işitsel olarak tatmin edici olmalı; robotik görünmemeli.
3. **Ustalık Derinliği:** Bölümü bitirmek kolay hedef, yüksek skor zor hedef. Ustalaşan oyuncu farkı hissetmeli.
4. **Hızlı Tekrar:** Ölümden yeniden oynamaya geçiş birkaç saniyeyi geçmemeli.

---

## 2. Karakter: Koji

✅ **KESİN**
- Genç bir ninja.
- **Ana karakter referansı (2026-12-23):** `Docs/ArtReferences/Koji/Design/koji-master-reference.png`. Tasarım referansıdır, üretim sprite'ı değildir (`ART_PIPELINE.md` §3).
- Lacivert ve siyah ninja kıyafeti.
- Sivri, dağınık ve karakteristik koyu saçlar.
- **Turuncu/kırmızı uzun atkı — imza görsel unsuru.** İnce bir ip veya şerit gibi değil; geniş, kumaş hissi veren, hareket sırasında doğal dalgalanan bir form.
- İfadeli, kararlı gözler.
- **Düz turuncu kafa bandı; üzerinde sembol, logo veya işaret yok** (2026-12-23 kararı).
- **Gümüş bilek koruyucular** ve **sırtta kın** (yeni Run tasarımı, 2026-12-23).
- 📦 ~~Turuncu kafa bandı; ortasında ürün sahibinin tasarladığı **özgün beyaz sembol.**~~ Sembol ürün sahibinin orijinal kaynak dosyasından birebir alınır; şekli, oranları ve çizgileri hiçbir şekilde değiştirilmez, yeniden yorumlanmaz, Japonca veya başka bir karakterle değiştirilmez. *(Arşiv; sembol kullanılmıyor, dosyaları saklanıyor.)*
- Kafa bandının arkasında **iki kısa turuncu uç**; atkıdan bağımsız ve daha küçük hareketlerle.
- Turuncu detaylı kemer ve aksesuarlar.
- Sanat tarzı: **Stylized Cartoon Action.** İri kafa oranı (~2,5–3 baş boyu), atletik ve çevik görünüm.
- Dinamik ve estetik silüet; küçük ekranda güçlü okunabilirlik.
- Koşu, zıplama, takla, yerde takla, kesme, düşme, iniş ve özel hareketlerde atkı, vücut ve uzuvlar akıcı hareket etmeli.
- **Üretim (OD-15 revizyon 2, 2026-12-23):** Koji **2D skeletal rig** ile canlandırılır (Unity 2D Animation + PSD Importer). Run, Jump, Flip, GroundRoll, Land, Dead ve Slash aynı rig üzerinden üretilir. Saç kontrollü ikincil hareket; atkı ve bant uçları ayrı kemik zincirleri; Flip ve GroundRoll rig animasyonu; iniş squash & stretch destekleyici efekt. Fizik, hareket ve çarpışma animasyondan bağımsızdır. Görseller ve rig parçaları ürün sahibi tarafından (ChatGPT ile); Unity entegrasyonu, rig ve animasyon teknik liderde. Standart: `ART_PIPELINE.md` §3, §9, §9.10. Geçiş R0–R5 (§7).
- 📦 ~~**Üretim (OD-15 revizyonu, 2026-12-23):** Koji'nin bütün animasyonları **kare kare (frame-by-frame) sprite animasyonudur** (Unity Animator + tek SpriteRenderer; klipler: Run, Jump = Rise/Apex/Fall, Flip, GroundRoll, Slash, Land). Kemikli rig ana yöntem olarak kullanılmaz. Atkı ve kafa bandı uçları her karenin içinde çizilir; takla ve yerde takla dönüşleri karelerde çizilir; iniş squash & stretch kodla, destekleyici efekt olarak kalır. Animasyon fizik konumunu ve çarpışmayı hiçbir koşulda değiştirmez. Görseller ve animasyon kareleri ürün sahibi tarafından (ChatGPT ile) hazırlanır; Unity entegrasyonu, sprite animasyon sistemi ve teknik optimizasyon teknik liderdedir. Standart: `ART_PIPELINE.md` §11. (📦 Önceki karar — kemikli parçalı 2D rig, prosedürel atkı — arşivdir.)~~

💡 **ÖNERİ**
- Silüet testi: Koji siyah dolgu olarak bile her pozda tanınabilmeli (oyun hızında okunabilirlik için). Bu, yerde takladaki "top" pozu için de geçerli.
- Atkı aynı zamanda **hız ve yön göstergesi** olarak kullanılabilir (hızlandıkça daha yatay dalgalanır).

💡 **ÖNERİ — renk paleti ve çizim standartları:** Ana referans esas alınır; yaklaşık HEX değerleri `ART_PIPELINE.md` §3.2'de öneri olarak durur (OD-32, onay bekliyor).

❓ **AÇIK:** Hikâye / karakter arka planı (OD-22); renk paleti ve çizim standartlarının kesinleşmesi (OD-32); ~~üretim yönteminin ilk koşu pozu teknik denemesinden sonra yeniden değerlendirilmesi (OD-15 kalan kısmı)~~ (OD-15 revizyon 2 ile kapandı).

---

## 3. Oyun yapısı

✅ **KESİN**

| Konu | Karar |
|---|---|
| Platform | Android öncelikli, ardından iOS |
| Kamera | Side-scrolling, karakteri takip eden kamera |
| Ekran | Landscape |
| İlerleme | Bölüm bazlı. **Sonsuz koşu değildir.** |
| Hareket | Koji otomatik olarak sağa ilerler |
| Koşu hızı | **Aynı bölüm içinde sabittir.** Dünyalar ilerledikçe temel koşu hızı artabilir. |
| Zorluk | Yalnızca hızla değil, **engel düzeni ve zamanlamayla** da artar. |
| Kontrol | Dokunmatik kontroller (bkz. §3.1) |

❓ **AÇIK:** Koşu hızının dünya içinde bölümden bölüme değişip değişmeyeceği (OD-08 kalan kısmı), bölüm bitiş biçimi (OD-24).

### 3.1 Kontrol şeması

| Girdi | Durum | Sonuç | Statü |
|---|---|---|---|
| Dokunuş | Yerde | **Anında** normal zıplama. İlk dokunuş, çift dokunuş algılamak için **geciktirilmez.** | ✅ KESİN |
| İkinci dokunuş | Havada, Takla açık | Takla (Flip) | ✅ KESİN |
| İkinci dokunuş | Havada, Takla açık değil | Özel hareket üretmez | ✅ KESİN |
| Aşağı kaydırma | Yerde | **Yerde Takla (Ground Roll)** | ✅ KESİN |
| Aşağı kaydırma | Havada | Dalış + inişte yerde takla önerisi | ❓ OD-30 |
| Saldırı (kılıç) girdisi | — | Kaydırma veya ekran bölgesi önerisi | ❓ OD-01 (kalan kısım) |
| Dokunuş ile kaydırmanın ayrımı | — | "Dokunuş anında zıpla" kuralıyla kaydırmanın nasıl birlikte çalışacağı | ❓ OD-26 |

⚠️ **Dikkat (OD-26):** Bir kaydırma da parmağın ekrana dokunmasıyla başlar. "İlk dokunuş anında zıpla" kuralı korunurken aşağı kaydırmanın zıplama üretmemesi teknik olarak çözülmesi gereken bir konudur. Seçenekler `OPEN_DESIGN_DECISIONS.md` OD-26'da.

---

## 4. Temel oyun döngüsü (Core Loop)

💡 **ÖNERİ** (kesin kurallardan türetilmiş döngü):

```
Bölüm seç → Oyna (koş, zıpla, yerde takla at, takla at, kes, kombo yap) →
   ├─ Ölüm → Skor sıfır → Anında baştan dene
   └─ Bitiş → Toplam skor → En iyi skor kaydedilir →
         ├─ Sonraki bölüm açılır
         └─ Önceki bölüme dönüp skoru geliştir
Dünyanın tüm bölümleri + minimum toplam skor → Yeni dünya açılır
```

- **Anlık döngü (saniyeler):** engel gör → "üstünden mi, altından mı, kesip mi?" karar ver → zamanla → hareket et → görsel/işitsel ödül → kombo artar.
- **Bölüm döngüsü (dakikalar):** dene → öl → öğren → tekrar dene → bitir.
- **Meta döngü (günler):** yeni yetenekler, yeni dünyalar, skor geliştirme.

---

## 5. Dünyalar ve bölümler

✅ **KESİN**
- Dünya 1: **Bamboo Forest**
- Dünya 2: **Silent Village**
- Dünya 3: **Shadow Temple**
- Her dünyada **10 bölüm** hedefi; ilk sürüm için **toplam 30 bölüm** hedefi.
- Yeni dünyanın açılma koşulu:
  1. Önceki dünyanın bütün bölümleri tamamlanmış olmalı.
  2. Belirlenen minimum toplam skor elde edilmiş olmalı.
- **Bölüm uzunluğu:**
  - İlk bölümler yaklaşık **45–90 saniye** hedeflenir.
  - Oyuncu yeni mekaniklere alıştıkça bölümler **2–4 dakikaya** kadar uzayabilir.
  - Gerçek süreler oynanış testleriyle ayarlanır.

❓ **AÇIK:** Minimum skor eşikleri ve "toplam skor"un hesaplanma biçimi (OD-05); uzun bölümlerde checkpoint'siz zorluğun nasıl dengeleneceği (OD-03 kalan kısmı).

Ayrıntı: `LEVEL_DESIGN.md`

---

## 6. Yetenek gelişimi

✅ **KESİN**
- Oyuncu tüm yeteneklere başlangıçta sahip değildir; yetenekler ilerleme sistemiyle açılır.
- Başlangıç yetenekleri: otomatik koşu, tek dokunuşla zıplama, temel engel geçişleri.
- İlerleyen bölümler için **örnek yetenek kategorileri** (nihai liste değil): takla (havada ikinci dokunuş), akrobatik hareketler, kılıç saldırısı, havada kesme, zincirleme kesme, duvar sıçraması, özel kombolar.
- Her yetenek **önce öğretilir, sonra bölüm tasarımında kullanılır.**

### 6.1 Yerde Takla (Ground Roll)

✅ **KESİN**
- Koji, **aşağı kaydırma** ile öne doğru yerde takla atar.
- Alçak engellerin ve yatay tuzakların **altından geçebilir.**
- Takla sırasında karakterin çarpışma alanı uygun şekilde **küçülür.**
- Hareketin **başlangıç, aktif ve bitiş** animasyon aşamaları vardır.
- Hareket otomatik koşuyu **kesmez**; Koji ileri doğru ilerlemeye devam eder.
- Doğru zamanlamayla yapılan yerde taklalar skor ve kombo sistemine **katkı sağlayabilir.**
- Animasyon akıcı, hızlı ve görsel olarak tatmin edici olmalıdır; **atkı/bandana hareketi** animasyona dahildir.

❓ **AÇIK:**
- Süre ve çarpışma alanı yüksekliği (OD-28)
- Tekrar kullanım / cooldown (OD-29)
- Diğer hareketlerle etkileşim: zıplamaya geçiş, havada aşağı kaydırma, kesme (OD-30)
- Alçak engelin altındayken taklanın bitmesi (OD-31)
- Başlangıç yeteneği mi, sonradan mı açılacağı (OD-04)
- Puan değeri ve "Perfect" tanımı (OD-06, OD-23)

Ayrıntı: `GAMEPLAY_SYSTEMS.md` §5, `ANIMATION_AND_FEEL.md` §3.6, `LEVEL_DESIGN.md` §4

❓ **AÇIK (genel):** Hangi yeteneğin hangi bölümde açılacağı (OD-04), saldırı girdisi (OD-01 kalan kısmı), açılma yöntemi (OD-11).

---

## 7. Kombo ve skor

✅ **KESİN**
- Puan yalnızca bölümü bitirmekten değil, **hareketlerin ne kadar başarılı yapıldığından** da gelir.
- Puan kaynakları: normal zıplama, engeli son anda sıyırma, takla, kılıçla kesme, havada kesme, zincirleme hareketler, kusursuz zamanlamalı geçişler. Doğru zamanlanmış **yerde takla** da puan ve komboya katkı sağlayabilir.
- Arka arkaya başarılı hareketler kombo oluşturur.
- Kombo çarpanı hareket kalitesine ve zamanlamaya göre artar.
- Puan değerleri oyun testleriyle dengelenecek.

❓ **AÇIK:** Skor formülü, kombonun nasıl bozulduğu (OD-06), "son anda sıyırma" tanımı (OD-23).

---

## 8. Ölüm ve başarısızlık

✅ **KESİN — temel tasarım kararı**
- **Checkpoint sistemi kesinlikle YOKTUR.**
- Tek ölüm **bütün bölümün** yeniden başlamasına neden olur; oyuncu bölüme **en baştan** başlar.
- **Can sistemi yoktur.** Tek hata denemeyi bitirir.
- Başarısız denemenin bölüm skoru sıfırlanır.
- Yeniden deneme **hızlı ve kolay** olmalıdır.
- Oyun zorlayıcıdır; ancak çarpışma alanları **adil**, kontroller **güvenilir** olmalıdır.

❓ **AÇIK:** Ölüm → yeniden deneme akışının ayrıntısı (OD-13).

---

## 9. Bölüm değerlendirmesi

✅ **KESİN**
- Bölüm sonu değerlendirmesi **toplam skor** üzerinden yapılır.
- **Yıldız sistemi belirlenmemiştir.** Ana değerlendirme yıldızlara dönüştürülmeyecektir.
- Oyuncu önceki bölümlere dönüp skorunu geliştirebilir.

❓ **AÇIK:** Skor dışında ek değerlendirme (OD-09).

---

## 10. Oyun hissi ve kalite

✅ **KESİN:** Hareket estetiği projenin en önemli kalite kriterlerinden biridir. Beklentiler: yumuşak hızlanma/yavaşlama, akıcı animasyon geçişleri, doğal zıplama ve iniş, atkı fiziği veya uygun animasyon, kılıç izi, kesilen nesnelerin parçalanması, parçacık efektleri, tatmin edici sesler, kısa ve kontrollü hit-stop, gerektiğinde haptic feedback. Hareketler mekanik ve robotik görünmemelidir.

Ayrıntı: `ANIMATION_AND_FEEL.md`

---

## 11. Teknik temel

✅ **KESİN**

| Konu | Değer |
|---|---|
| Motor | Unity 6000.7.1f1 LTS |
| Render | Universal Render Pipeline, 2D Renderer |
| Girdi | New Input System |
| Dil | C# |
| Android | IL2CPP, ARM64, minimum API 26 |
| Package Name | `com.paranaks.kojikaze` |
| Proje dizini | `D:\Projects\koji-kaze` |
| Git dalı | `main` |
| Performans hedefi | Hedef cihazlarda **60 FPS**; mobil performans önceliklidir |
| Ana test cihazı | **Samsung Galaxy Tab S9 FE** (dokunmatik gecikme, yatay düzen, ekran oranları burada test edilir) |
| Ekran uyumu | Yalnızca tablete göre optimize edilmez; **Android telefonlarda da rahat oynanabilir** responsive ekran ve kontrol tasarımı |
| Hareket motoru | **Hibrit:** Dynamic Rigidbody2D gövde; hız, zıplama ve yerçekimi kodda; çarpışma Unity'de (OD-27) |

✅ **KESİN — geliştirme prensipleri**
- Tek geliştiricinin sürdürebileceği mimari; gereksiz karmaşıklıktan kaçınma.
- Önce oynanış, sonra görsel zenginlik.
- Modüler, genişletilebilir sistemler. Hareket, yetenek ve kombo sistemleri birbirinden ayrıştırılmış.
- Yeni yetenek eklemek mevcut sistemi bozmamalı.
- Mobil performans öncelikli.
- Gereksiz paket veya bağımlılık yok.
- Her aşamada test edilebilir küçük teslimatlar.
- `GAMEPLAY_SYSTEMS.md`'deki katmanlı, modüler mimari **prensip olarak kabul edilmiştir.**

💡 **Not:** Desteklenecek en düşük cihaz özelliği ayrıca kararlaştırılmadı; Faz 14 testlerinde ölçülerek önerilecek (OD-17 notu). Fizik yaklaşımlarının karşılaştırması: `GAMEPLAY_SYSTEMS.md` §3.1.

---

## 12. Kapsam dışı (şimdilik)

Bu konular brief'te geçmiyor. Karar verilene kadar tasarıma eklenmeyecekler:
- Para kazanma modeli (reklam, uygulama içi satın alma), mağaza, kostümler (OD-10)
- Liderlik tabloları, sosyal özellikler (OD-09)
- Bulut kayıt, Google Play Games entegrasyonu (OD-20)
- Hikâye / ara sahneler (OD-22)

---

## Sürüm geçmişi

| Sürüm | Tarih | Değişiklik |
|---|---|---|
| Foundation v1.0 | 2026-12-22 | Master Game Design Brief'ten ilk taslak oluşturuldu |
| Foundation v1.1 | 2026-12-22 | OD-01 (zıplama/takla), OD-02, OD-08, OD-12, bölüm uzunluğu ve 60 FPS kararları işlendi; Yerde Takla (Ground Roll) mekaniği eklendi; terim notu ve kontrol şeması tablosu eklendi; OD-27 (hibrit hareket motoru) ve OD-17 (Galaxy Tab S9 FE, 60 FPS, responsive tasarım) kararları işlendi |
| Foundation v1.1 | 2026-12-23 | Faz 03 kapanış kaydı ve Galaxy Tab S9 FE test gözlemleri eklendi (`DEVELOPMENT_ROADMAP.md`, `GAMEPLAY_SYSTEMS.md` §3.1); iniş squash & stretch yaklaşımının korunması kaydedildi (`ANIMATION_AND_FEEL.md` §3.5); Faz 04 onayı ve yol haritası yeniden sıralaması; OD-15 kısmi kararları (maket, Animator prototipi, atkı, kafa bandı uçları); `ART_PIPELINE.md` eklendi |
| Foundation v1.1 | 2026-12-23 | Koji ana karakter referansı kabul edildi (`ArtReferences/Koji/koji-master-reference.png`); karakter özellikleri, özgün sembol kuralı, iri kafa oranı, iki kısa turuncu bant ucu ve geniş kumaş atkı işlendi; OD-15: kemikli parçalı 2D rig + alternatif sprite, görev dağılımı; OD-32 (palet ve çizim standartları, öneri) açıldı |
| Foundation v1.1 | 2026-12-23 | **OD-15 revizyonu:** animasyon mimarisi kare kare sprite animasyonuna geçti (atkı ve bant uçları karelerde, Flip/GroundRoll dönüşleri karelerde, squash & stretch kodla, 656 × 600 px / 282,5 PPU başlangıç standardı, G1–G5 geçiş planı). Rig bölümleri arşivlendi (`ART_PIPELINE.md` §11, `ANIMATION_AND_FEEL.md` §4 ve §10) |
| Foundation v1.1 | 2026-12-23 | **OD-15 revizyon 2:** animasyon mimarisi 2D skeletal rig'e döndü (2D Animation + PSD Importer; saç ikincil hareket, atkı ve bant uçları kemik zinciri, Flip/GroundRoll rig animasyonu, squash & stretch korunur, state resolver korunur). Esas tasarım yeni Run kareleri (gümüş bilek koruyucu, sırtta kın). Kafa bandı sembolü kaldırıldı. Kare kare çalışmalar arşiv olarak korunur. |
