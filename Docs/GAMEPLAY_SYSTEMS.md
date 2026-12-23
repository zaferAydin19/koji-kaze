# KOJI KAZE — Gameplay Systems

**Belge sürümü:** Foundation v1.1 (taslak) · **Son güncelleme:** 2026-12-23
Etiketler: ✅ KESİN · 💡 ÖNERİ · ❓ AÇIK (bkz. `OPEN_DESIGN_DECISIONS.md`)

Bu belge hareket, yetenek, kombo ve skor sistemlerini **tasarım** ve **teknik mimari** açısından tanımlar. Sayısal değerler başlangıç önerileridir; oyun testleriyle dengelenecektir.

---

## 1. Sistemlerin genel görünümü

✅ **KESİN (prensip):** Hareket, yetenek ve kombo sistemleri birbirinden ayrıştırılmış olmalı; yeni yetenek eklemek mevcut sistemi bozmamalı.

✅ **KESİN (prensip):** Aşağıdaki katmanlı, modüler mimari yaklaşımı **prensip olarak kabul edilmiştir.** Katmanların ayrıntıları (özellikle hareket motorunun fizik motoruyla ilişkisi, §3.1) prototipte netleşecektir.

```
 Dokunmatik girdi
      │
 [1] Input Layer        Dokunuşları "niyet"e çevirir (Tap, SwipeDown, Swipe…), tamponlar
      │
 [2] Ability Layer      Açık yetenekler niyeti yorumlar: "Şu an hangi hareket yapılabilir?"
      │
 [3] Character Motor    Hareket: koşu, yerçekimi, çarpışma, çarpışma alanı boyutu
      │
 [4] Gameplay Events    "Zıpladı", "Yerde takla attı", "Engeli sıyırdı", "Nesne kesti", "Öldü"…
      │
      ├──► [5] Combo System   Olay zincirlerini izler, çarpanı yönetir
      ├──► [6] Score System   Puanı hesaplar
      └──► [7] Feel System    Animasyon, efekt, ses, hit-stop, titreşim
```

**Neden bu yapı?**
- Skor, kombo ve efekt sistemleri hareketin *nasıl* yapıldığını bilmez, sadece olayları dinler. Yeni bir yetenek yeni bir olay yayınlar; diğer sistemler kod değişmeden ona tepki verebilir.
- Her katman tek başına test edilebilir. Örneğin skor sistemi sahte olaylarla birim testine sokulabilir.
- Tek geliştirici için takip edilebilir sayıda parça vardır; gereksiz soyutlama yok.

---

## 2. Girdi (Input) sistemi

✅ **KESİN**
- Dokunmatik kontrol, **New Input System**.
- **Yerde dokunuş → anında normal zıplama.** İlk dokunuş, çift dokunuş algılamak için **geciktirilmez** (OD-01).
- **Havada ikinci dokunuş + Takla açık → Takla (Flip).**
- **Havada ikinci dokunuş + Takla açık değil → özel hareket yok.**
- **Yerde aşağı kaydırma → Yerde Takla (Ground Roll).**

❓ **AÇIK**
- **OD-01 (kalan kısım):** Kılıç saldırısı ve diğer ileri yeteneklerin girdisi.
- **OD-26 (önemli):** "Dokunuş anında zıpla" ile kaydırma girdilerinin birlikte nasıl çalışacağı (aşağıda).
- **OD-30:** Havada aşağı kaydırmanın ne yapacağı.

### 2.1 Dokunuş–kaydırma çakışması (OD-26)

⚠️ **Tasarım riski:** Her kaydırma, parmağın ekrana değmesiyle başlar. Zıplama dokunuş **anında** başladığına göre (✅ KESİN), aşağı kaydırma yapmak isteyen oyuncu da önce zıplamayı tetikler. Sistemin "bu bir kaydırmaydı" diye anlaması için parmağın birkaç milimetre hareket etmesi gerekir; bu da ~30–80 ms sürer. Bu süre içinde Koji yerden kalkmış olur.

Aynı sorun, kılıç saldırısı kaydırma ile yapılırsa (OD-01) saldırı için de geçerlidir.

💡 **ÖNERİ — seçenekler** (karar OD-26'da):

| Seçenek | Nasıl çalışır? | Artı | Eksi |
|---|---|---|---|
| **A. Tüm ekran + dönüştürme** | Dokunuşta zıplama hemen başlar. Parmak kısa süre içinde (~0,1 sn) aşağı kayarsa zıplama iptal edilir; Koji hızla yere iner ve yerde taklaya geçer ("sıçra-yuvarlan"). | Tek elle oynanabilir. KESİN kuralı birebir korur. | Kısa bir "mini sıçrama" görünür. Bölüm tasarımında bu mini sıçrama için pay bırakılmalı. Kesme kaydırmaları için ayrı bir kural gerekir. |
| **B. Bölünmüş ekran** | Sol bölge: dokunuşlar (zıplama, takla). Sağ bölge: kaydırmalar (aşağı = yerde takla, diğer yönler = kesme). Sağ bölgede dokunmak zıplatmaz. | **Hiç çakışma ve gecikme yok.** Landscape ekranda iki başparmakla doğal. Kesme girdisi sorununu da çözer. | İki el gerekir. "Dokunuş = zıplama" kuralını **sol bölgeyle sınırlar**; bu, OD-01 kararının bir yorumu olduğu için ürün sahibinin onayını ister. |
| C. Zıplamayı parmak kalkınca başlatmak | Sistem parmağın kayıp kaymadığını bekler. | Çakışma yok. | **KESİN kuralla çelişir** (ilk dokunuş geciktirilmez). Önerilmez. |

💡 Kişisel önerim: **B ile başlamak ve A'yı prototipte karşılaştırmak.** Landscape bir oyunda iki başparmak kullanımı doğal. B, ileride eklenecek kesme girdisi için de temiz bir yer açıyor. Son karar cihazda denenerek verilmeli.

💡 **ÖNERİ — kaydırma algılama başlangıç değerleri** (cihazda ayarlanacak):
- Aşağı kaydırma: parmak ≥ ~6–8 mm aşağı hareket ettiğinde (ekran yoğunluğuna göre hesaplanır, piksele göre değil). Yön, dik aşağı yönden en fazla ~±35°.
- Kaydırma, parmak kalkmadan, **eşik aşıldığı anda** tanınır.
- Bir kaydırma bir kez tetiklenir. Parmak ekranda kalıp yeniden aşağı çekilirse ikinci bir kaydırma sayılmaz; parmak kaldırılıp yeniden dokunulmalıdır.

### 2.2 Adil kontrol yardımcıları

💡 **ÖNERİ** (oyuncuya görünmez):
- **Input buffer (girdi tamponu):** Yere inmeden ~0,10 sn önce yapılan dokunuş veya aşağı kaydırma, iner inmez uygulanır.
- **Coyote time:** Platformun kenarından düştükten sonra ~0,08 sn boyunca hâlâ zıplanabilir.
- Bu teknikler "bastım ama olmadı" hissini ortadan kaldırır ve checkpoint'siz yapıda adalet için önemlidir.

### 2.3 Farklı ekranlara uyum (responsive kontrol)

✅ **KESİN (OD-17):**
- Dokunmatik kontrol gecikmesi, yatay ekran düzeni ve farklı ekran oranlarına uyum ana test cihazı **Samsung Galaxy Tab S9 FE** üzerinde test edilir.
- Oyun yalnızca tablet için optimize edilmez; **Android telefonlarda da rahat oynanabilir** responsive ekran ve kontrol tasarımı hedeflenir.

💡 **ÖNERİ — kontrol tasarımı kuralları:**
- **Fiziksel ölçü kullanmak:** Kaydırma eşikleri ve dokunma bölgeleri piksel veya ekran yüzdesiyle değil, **milimetre** ile tanımlanır (ekran yoğunluğundan hesaplanır). Böylece 6 mm'lik bir kaydırma telefonda da tablette de aynı hissettirir.
- **Bölünmüş ekran seçilirse (OD-26):** Sınır ekranın ortasındadır ve her bölgenin tamamı geçerli dokunma alanıdır. Geniş tablette başparmağın ekran ortasına uzanması gerekmez; oyuncu bölgenin kendine yakın kenarına dokunabilir. Tablet ve telefonda ayrı ayrı test edilir.
- **Görünmez kontroller:** Ekranda düğme yoktur, tüm ekran (veya bölge) dokunma alanıdır. Bu, farklı ekran boyutlarına uyumu kolaylaştırır.
- **Kenar ve çentik payı:** Telefonlarda kamera çentiği ve sistem hareket alanları (ekranın kenarından kaydırma) için kenarlarda dar bir pay bırakılır; bu paydaki dokunuşlar da normal sayılır ama arayüz öğeleri buraya konmaz (Unity'nin `Screen.safeArea` bilgisiyle).
- **Gecikme ölçümü:** Faz 03'te dokunuştan zıplamanın ekranda başlamasına kadar geçen süre cihazda ölçülür (ör. yüksek kare hızlı telefon kamerasıyla çekim).

💡 **ÖNERİ — teknik:** Şablonun genel amaçlı `InputSystem_Actions` dosyası yerine Koji'ye özel, sadece dokunmatik eylemlerden oluşan bir Action Map. Editörde test için klavye/fare eşlemeleri de eklenir (ör. Space = dokunuş, S / Aşağı ok = aşağı kaydırma).

---

## 3. Hareket (Character Motor)

✅ **KESİN**
- Koji **otomatik olarak sağa** koşar.
- Yumuşak hızlanma/yavaşlama, doğal zıplama ve iniş.
- **Koşu hızı aynı bölüm içinde sabittir.** Dünyalar ilerledikçe temel koşu hızı artabilir (OD-08).
- Bölüm zorluğu yalnızca hızla değil, **engel düzeni ve zamanlamayla** da artırılır.
- **Zıplama yüksekliği sabittir.** İlk prototipte basılı tutarak zıplama yüksekliğini değiştirme özelliği **yoktur** (OD-02).
- Yerde Takla otomatik koşuyu kesmez.

💡 **ÖNERİ — sonuç:** Koşu hızı bölüm içinde sabit olduğu için yerde takla ve takla **yatay hızı değiştirmez.** Bu, bölüm ölçülerini (`LEVEL_DESIGN.md` §7) güvenilir kılar.

❓ **AÇIK — OD-08 (kalan kısım):** Aynı dünyadaki bölümler arasında temel hız değişebilir mi, yoksa hız dünya başına mı sabittir?

### 3.1 Hareket sisteminin fizik motoruyla ilişkisi

✅ **KESİN — OD-27 (2026-12-22):** Hareket motoru **hibrit yaklaşımla** kurulur. Gövde Dynamic Rigidbody2D'dir; yatay hız, zıplama hızı ve yerçekimini kod belirler; çarpışmayı Unity çözer.

Aşağıdaki karşılaştırma, kararın gerekçesi ve olası bir geçiş ihtiyacı için referans olarak tutulmaktadır.

| | 1. Tam fizik (Dynamic, kuvvetlerle) | 2. Hibrit (Dynamic gövde, hızı kod belirler) | 3. Kinematik (Kinematic gövde, çarpışmayı kod çözer) | 4. Fiziksiz (yalnızca Transform) |
|---|---|---|---|---|
| Nasıl? | Zıplama kuvvetle; yerçekimi, sürtünme ve çarpışmaları Unity hesaplar | Her fizik adımında yatay hız ve zıplama hızı kodla atanır; yerçekimi bizim değerimiz. **Çarpışmayı Unity çözer** | Unity sadece "çarparsam nereye çarparım?" sorusunu yanıtlar (cast). Konumu ve çarpışma çözümünü kod yapar | Fizik motoru kullanılmaz; çarpışma elle hesaplanır |
| Zıplama yayının tutarlılığı | Düşük–orta (sürtünme, sekme etkiler) | **Yüksek** | **Çok yüksek** | Çok yüksek |
| Yazılacak kod miktarı | En az | **Az** | Orta–fazla (yere oturma, eğim, kenar durumları) | Fazla |
| Yeni başlayan için uygunluk | Yüksek ama ayarlaması zor | **Yüksek** | Orta | Düşük |
| Bilinen sorunlar | Kayma, sekme, beklenmeyen itilme; "adil kontrol" ilkesine ters | Zemin parçalarının eklem yerlerine takılma, çarpışma alanı büyürken itilme. Bilinen çözümleri var (birleşik zemin çarpıştırıcısı, sürtünmesiz malzeme, büyümeden önce tavan kontrolü) | Her durumu kendimiz yazdığımız için hata riski bizde; ama sürpriz az | Tetik alanlar, parçalanma gibi fizik özelliklerinden mahrum kalır |
| Yerde taklada çarpışma alanı küçültme | Kolay ama itilme riski | Kolay; büyütmeden önce tavan kontrolü gerekir | Kolay ve tam kontrollü | Kolay |
| Bölüm tasarımı için öngörülebilirlik | Düşük | **Yüksek** | Çok yüksek | Çok yüksek |

**Hibrit yaklaşımın gerekçesi** (✅ seçildi):
- Hareketin *hissini* (hız, zıplama yayı, yerçekimi) tamamen bizim değerlerimiz belirler. Bu nedenle tutarlılık kinematik yönteme çok yakındır.
- Çarpışma çözümünü Unity yaptığı için yazılacak kod az ve Unity'ye yeni başlayan biri için takip edilebilirdir. Hareket hissini en kısa sürede cihazda test etmemizi sağlar.
- Motor, oyunun geri kalanına küçük ve sabit bir arayüzle bağlanır (ör. "zıpla", "yerde taklaya geç", "yerde miyim?", "çarpışma alanını küçült"). Yetenekler, skor ve efektler motorun içini bilmez. Böylece testte sorun çıkarsa motor **kinematik yaklaşıma geçirilebilir ve diğer sistemler etkilenmez.**

💡 **ÖNERİ — Faz 03'te ölçülecek doğrulama kriterleri** (ana test cihazı Galaxy Tab S9 FE üzerinde):
1. Aynı zıplama 50 kez tekrarlandığında tepe yüksekliğindeki fark ≤ %1.
2. Zemin parçalarının birleşim yerlerinde takılma: 0.
3. Yerde taklada çarpışma alanı küçülüp büyürken beklenmeyen itilme veya sıçrama: 0 (Faz 07'da ölçülür).
4. Cihazda kararlı 60 FPS.

Bu kriterlerden biri sağlanamazsa kinematik yaklaşıma (3) geçiş **önerilir**; geçiş ürün sahibinin onayıyla yapılır.

📝 **Test gözlemi — Faz 03 sonuçları (2026-12-23):**

| Kriter | Sonuç | Kaynak |
|---|---|---|
| 1. 50 zıplamada tepe farkı ≤ %1 | ✅ %0,00 (tepe 2,50 birim; ayardaki hedef 2,6 — fark, sabit zaman adımlı hesaptan gelir ve her zıplamada aynıdır) | Otomatik PlayMode testi |
| 2. Zemin birleşimlerinde takılma: 0 | 🟡 Test parkurunda takılma görülmedi; ancak parkurdaki iki zemin parçası arasında çukur olduğu için bitişik zemin birleşimi henüz ayrıca test edilmedi | Otomatik parkur testi |
| 3. Yerde taklada itilme/sıçrama: 0 | 🟡 Otomatik testlerde (alçak engel, uzun tünel, zincirleme yerde takla) ölüm veya beklenmeyen davranış yok; itilme ayrıca ölçülmedi | Otomatik PlayMode testleri |
| 4. Cihazda kararlı 60 FPS | 🟡 Ürün sahibi cihazda hareketi akıcı ve başarılı buldu; FPS ve en kötü kare süresi sayısal olarak raporlanmadı | Galaxy Tab S9 FE, ürün sahibi testi |

Ürün sahibinin cihaz testinde otomatik koşu, zıplama hissi ve Yerde Takla **başarılı** bulundu. Hibrit yaklaşımdan kinematik yaklaşıma geçmeyi gerektiren bir sorun görülmedi.

💡 **ÖNERİ — Unity 6.7 notu:** Projede Unity'nin yeni 2D fizik paketi (`com.unity.2d.physics`, PhysicsCore2D) ve klasik `Physics2D` birlikte mevcut. Varsayılan olarak, olgunluğu ve doküman bolluğu nedeniyle klasik `Physics2D` kullanılması önerilir. Yeni paket Faz 03'te küçük bir denemeyle değerlendirilebilir.

💡 **ÖNERİ — zaman adımı:** Fizik sabit zaman adımında çalışır, görüntü interpolasyonla akıcı tutulur. 60 FPS hedefi için fizik adımının 60 Hz'e ayarlanması prototipte değerlendirilir.

### 3.2 Ayarlanabilir değerler (tuning)

💡 **ÖNERİ:** Tüm hareket sayıları (hız, yerçekimi, zıplama yüksekliği, yerde takla süresi, çarpışma alanı boyutları, tampon süreleri, kaydırma eşikleri) kod içinde değil, **ScriptableObject** veri dosyalarında tutulur. Böylece kod derlemeden, Editor'da canlı ayar yapılabilir.

### 3.3 Zıplama tasarımı

💡 **ÖNERİ:** Zıplama "yükseklik" ve "tepeye varış süresi" ile tanımlanır, yerçekimi bunlardan hesaplanır. Yükseklik sabittir (✅ OD-02). Düşüşte yerçekimi biraz artırılır (daha keskin, tatmin edici iniş). Ayrıntı: `ANIMATION_AND_FEEL.md`.

### 3.4 Karakter durumları (State Machine)

💡 **ÖNERİ:** Koji her an tek bir ana durumdadır:

```
Running ──tap──► Jumping ──► Falling ──► Landing ──► Running
   │                │  ▲          │
   │      tap(havada,  │          └── duvar teması ──► WallSlide ──tap──► WallJump
   │      Takla açık)  │
   │                ▼  │
   │              Flip ┘
   │
   ├──swipe↓──► Rolling [Başlangıç → Aktif → Bitiş] ──► Running
   │                 │
   │                 └──tap──► Jumping           (❓ OD-30)
   │
   │  Jumping / Falling / Flip ──swipe↓──► Diving ──iniş──► Rolling   (❓ OD-30)
   │
   └── her durumdan ──(ölümcül çarpışma)──► Dead

Saldırı (Slash / AirSlash) mevcut duruma "katman" olarak eklenir: koşarken veya havadayken yapılabilir.
Yerde takla sırasında saldırı: ❓ OD-30.
```

- Durumların sayısı küçük tutulur. Yeni bir yetenek gerekiyorsa yeni bir durum veya saldırı katmanı eklenir; mevcutlar değişmez.

---

## 4. Yetenek (Ability) sistemi

✅ **KESİN**
- Yetenekler başlangıçta kapalıdır, ilerlemeyle açılır.
- Başlangıç: otomatik koşu, tek dokunuşla zıplama, temel engel geçişleri.
- Örnek kategoriler: takla, akrobatik hareketler, kılıç saldırısı, havada kesme, zincirleme kesme, duvar sıçraması, özel kombolar.
- Her yetenek önce öğretilir, sonra bölüm tasarımında kullanılır.
- Yerde Takla (Ground Roll) yetenek listesine eklenmiştir (§5).

❓ **AÇIK:** Açılma takvimi, Yerde Takla'nın başlangıç yeteneği olup olmadığı dahil (OD-04); açılma yöntemi (OD-11).

💡 **ÖNERİ — yapı:**
- Her yetenek kendi küçük modülüdür ve üç şeyi bilir:
  1. **Ne zaman yapılabilir?** (ör. takla: sadece havada; yerde takla: sadece yerde)
  2. **Ne yapar?** (motora ne söyler)
  3. **Hangi olayı yayınlar?** (ör. `Flipped`, `RollStarted`)
- Hangi yeteneklerin açık olduğu tek bir **ilerleme verisinden** okunur. Test ve bölüm tasarımı için Editor'da "tüm yetenekleri aç" düğmesi olur.
- Yeteneklerin önceliği tanımlıdır. Örneğin havadayken dokunuş, duvar temasında "duvar sıçraması", değilse "takla" anlamına gelir.

💡 **ÖNERİ — başlangıç yetenek kataloğu** (tasarım taslağı):

| Yetenek | Girdi | Koşul | Olay |
|---|---|---|---|
| Zıplama | Dokunuş ✅ | Yerde (+coyote time) | `Jumped` |
| Takla (Flip) | Havada ikinci dokunuş ✅ | Havada, Takla açık; zıplama başına kaç kez yapılabileceği 💡 1 | `Flipped` |
| **Yerde Takla (Ground Roll)** | Aşağı kaydırma ✅ | Yerde | `RollStarted`, `RolledUnder`, `RollEnded` |
| Dalış (öneri) | Havada aşağı kaydırma ❓ OD-30 | Havada | `Dived` |
| Kılıç kesmesi | ❓ OD-01 | Yerde | `Slashed`, `ObjectSliced` |
| Havada kesme | ❓ OD-01 | Havada | `AirSlashed`, `ObjectSliced` |
| Zincirleme kesme | Kesmeden hemen sonra kesme | Kısa zaman penceresi | `ChainSlash` |
| Duvar sıçraması | Duvarda dokunuş | Duvar teması | `WallJumped` |

---

## 5. Yerde Takla (Ground Roll)

✅ **KESİN — gereksinimler**
- Aşağı kaydırma ile tetiklenir; Koji öne doğru yerde takla atar.
- Alçak engellerin ve yatay tuzakların altından geçebilir.
- Takla sırasında çarpışma alanı küçülür.
- Başlangıç, aktif ve bitiş aşamaları vardır.
- Otomatik koşu kesilmez; Koji ileri doğru ilerlemeye devam eder.
- Doğru zamanlanmış yerde taklalar skor ve komboya katkı sağlayabilir.
- Akıcı, hızlı, tatmin edici animasyon; atkı/bandana hareketi dahil.

### 5.1 Aşamalar ve süre

❓ **AÇIK — OD-28:** Kesin süreler.

💡 **ÖNERİ — başlangıç değerleri** (toplam ~0,50 sn):

| Aşama | Süre (öneri) | Çarpışma alanı | Ne olur? |
|---|---|---|---|
| Başlangıç | ~0,06 sn (≈4 kare) | **İlk karede küçülür** | Koji öne eğilip topa dönüşür |
| Aktif | ~0,34 sn | Küçük | Yerde yuvarlanma; alçak engellerin altından geçiş burada olur |
| Bitiş | ~0,10 sn (≈6 kare) | Önce tavan kontrolü, sonra normal boya döner | Koji açılıp koşu pozuna geçer |

- **Önemli kural:** Çarpışma alanı başlangıç animasyonunun bitmesini **beklemeden**, girdinin geldiği karede küçülür. "His, kontrolü asla bozmaz" ilkesinin (`ANIMATION_AND_FEEL.md` §2) gereğidir.
- Yerde takla süresince kat edilen mesafe = koşu hızı × süre. Hız bölüm içinde sabit olduğu için bu mesafe her seferinde aynıdır ve bölüm tasarımında ölçü birimi olarak kullanılabilir.

### 5.2 Çarpışma (collision) davranışı

💡 **ÖNERİ**
- Koji'nin iki ayrı alanı vardır: **fizik gövdesi** (zemine basma, platformlar) ve **ölüm alanı (hurtbox)** (ölümcül engellere temas).
- Yerde taklada:
  - Fizik gövdesinin yüksekliği ~%50'ye iner. Alt kenar (ayaklar) sabit kalır, üstten küçülür. Böylece Koji zemine gömülmez ve sıçramaz.
  - Ölüm alanı da aynı oranda küçülür ve görselden biraz küçük kalır (adalet kuralı, §6).
  - Genişlik değişmez veya çok az artar.
- **Büyümeden önce tavan kontrolü:** Bitiş aşamasında, çarpışma alanı büyümeden önce Koji'nin üstünün boş olup olmadığı kontrol edilir. Doluysa ne olacağı ❓ **OD-31**:
  - A. Yerde takla, üst boşalana kadar **otomatik uzar** (önerilen; uzun alçak tünellere izin verir ve haksız ölümü önler).
  - B. Koji normal boya döner ve tavan ölümcülse ölür.
- **Alçak engel kuralı:** Bir alçak engelin alt kenarı ile zemin arasındaki boşluk, "yerde takla yüksekliği + güvenlik payı" değerinden az olamaz. Değerler LEVEL_DESIGN ölçü birimlerinde tanımlanır.

### 5.3 Tekrar kullanım

❓ **AÇIK — OD-29:** Cooldown olacak mı, arka arkaya yerde takla atılabilecek mi?

💡 **ÖNERİ**
- **Ayrı bir bekleme süresi (cooldown) yok.** Kısıtlama hareketin kendi süresidir.
- Aktif aşamada yapılan yeni aşağı kaydırma tamponlanır. Bitiş aşamasına gelindiğinde Koji ayağa kalkmadan **ikinci yerde taklaya kesintisiz geçer** (zincirleme yerde takla).
- Gerekçe: Cooldown oyuncuya görünmez ve "bastım ama olmadı" hissi yaratır. Bu, adil kontrol ilkesine ters düşer.

### 5.4 Diğer hareketlerle etkileşim

❓ **AÇIK — OD-30.** Öneriler:

| Durum | Öneri | Gerekçe |
|---|---|---|
| Yerde takla sırasında dokunuş | **Hemen zıplama** (yerde takla iptal edilir) | KESİN kural: yerdeyken dokunuş anında zıplatır. Alçak bir ölümcül engelin altındayken zıplamak ölüme yol açar; oyuncu bunu görebilir ve sebebini anlar. Zıplamayı gizlice engellemek önerilmez. |
| Havada aşağı kaydırma | **Dalış:** Koji hızla aşağı iner, yere değince otomatik olarak yerde taklaya geçer | Akrobatik zincir fırsatı (zıpla → takla → dalış → yerde takla). Ayrı yetenek olarak açılabilir. |
| Takla (Flip) sırasında aşağı kaydırma | Dalışa geçiş (dalış açıksa) | Aynı kural |
| Yerde takla sırasında kılıç saldırısı | İlk sürümde **yok** | Girdi şeması (OD-01) netleşmeden karmaşıklık eklememek. İleride "yuvarlanırken kesme" özel kombo olabilir. |
| Platform kenarından yerde takla ile düşme | Normal düşüşe geçer; coyote time içinde dokunuş zıplatır | Mevcut kurallarla tutarlı |
| Hit-stop sırasında | Yerde takla süresi de durur; girdiler tamponlanır | Mevcut hit-stop kuralıyla tutarlı |

### 5.5 Olaylar (Gameplay Events)

💡 **ÖNERİ**
- `RollStarted` — efekt ve ses için
- `RolledUnder(engel, perfect mi?)` — bir alçak engelin altından geçildiğinde; skor ve kombo bu olayı dinler
- `RollEnded`
- `Dived` — OD-30'da dalış kabul edilirse

---

## 6. Ölüm ve çarpışma kuralları

✅ **KESİN:** Ölümcül çarpışma denemeyi bitirir. Checkpoint yok, can yok; tek ölüm bütün bölümü yeniden başlatır ve skor sıfırlanır. Çarpışma alanları adil olmalı.

💡 **ÖNERİ — adalet kuralları:**
- Koji'nin **ölüm alanı (hurtbox), görselinden belirgin şekilde küçük** olur (gövdenin merkezi). Sıyırma hissini mümkün kılar ve "ama değmedi" şikâyetini engeller. Bu kural yerde takladaki küçük alan için de geçerlidir.
- Engellerin ölüm alanı da görselinden biraz küçük olur.
- Kılıçla kesilebilir nesneler, ölümcül engeller ve **altından geçilecek alçak engeller** görsel olarak net biçimde ayrışır (OD-07).
- Her ölümden sonra oyuncu ölüm sebebini görebilmeli: kısa bir donma ve ölüme sebep olan nesnenin vurgulanması (OD-13).

---

## 7. Kombo sistemi

✅ **KESİN:** Arka arkaya başarılı hareketler kombo oluşturur; çarpan hareket kalitesine ve zamanlamaya göre artar.

❓ **AÇIK — OD-06:** Kombo nasıl bozulur, çarpanın tavanı, kalite nasıl ölçülür.

💡 **ÖNERİ — çalışma şekli:**
- Kombo sistemi gameplay olaylarını dinler. Her **puan kazandıran olay** komboyu bir artırır ve **kombo zamanlayıcısını** yeniler.
- Zamanlayıcı dolarsa (ör. ~2 sn hiçbir puanlı hareket yapılmazsa) kombo sona erer ve birikmiş kombo puanı "bankaya" yatırılır.
- **Çeşitlilik bonusu:** Aynı hareketi tekrar etmek yerine farklı hareketleri zincirlemek çarpanı daha çok artırır (ör. zıpla → takla → havada kes, ya da yerde takla → zıpla → takla). Yerde takla ayrı bir hareket türü sayılır. Bu, "estetik hareket kombinasyonu" vizyonunu sayısal olarak ödüllendirir.
- **Kalite bonusu:** "Perfect" (kusursuz zamanlama / son anda sıyırma) hareketler çarpanı normal hareketlerden fazla artırır.

💡 **ÖNERİ — örnek çarpan basamakları:**

| Kombo sayısı | Çarpan |
|---|---|
| 0–4 | ×1 |
| 5–9 | ×1,5 |
| 10–19 | ×2 |
| 20–34 | ×3 |
| 35+ | ×4 (tavan) |

---

## 8. Skor sistemi

✅ **KESİN:** Değerlendirme toplam skor üzerinden. Yıldız yok. Başarısız denemede skor sıfır. Oyuncu önceki bölümlerde skorunu geliştirebilir.

❓ **AÇIK:** Formül (OD-06), "son anda sıyırma" ve "Perfect yerde takla" tanımı (OD-23), bölüm tamamlama bonusu olup olmayacağı.

💡 **ÖNERİ — örnek puan tablosu** (yalnızca başlangıç değerleri; testle dengelenecek):

| Hareket | Taban puan | Not |
|---|---|---|
| Normal zıplama (engel üzerinden) | 10 | Boş yere zıplama puan vermez |
| Takla | 25 | |
| **Yerde takla (alçak engelin altından)** | 15 | Boş yere yerde takla puan vermez |
| **Perfect yerde takla** | 50 | Engele çok yakınken, son anda başlatılan yerde takla ("Perfect") |
| Son anda sıyırma (near-miss) | 50 | "Perfect" |
| Kılıçla kesme | 30 | Nesne başına |
| Havada kesme | 50 | |
| Zincirleme kesme | +20 / halka | Zincir uzadıkça artar |
| Kusursuz zamanlamalı geçiş | 75 | "Perfect" |
| Bölüm tamamlama | 1000 | Öneri |

**Formül önerisi:** `Hareket puanı = Taban puan × Kombo çarpanı`. Bölüm skoru tüm hareket puanlarının toplamıdır (+ tamamlama bonusu).

💡 **ÖNERİ — "boş puan" engeli:** Puan, yalnızca bir engel veya hedefle ilişkili hareketlerden gelir. Rastgele zıplayıp takla veya yerde takla atarak skor şişirilmesini önler.

💡 **ÖNERİ — "son anda sıyırma" algılama:** Koji'nin ölüm alanının çevresinde ince bir **"sıyırma alanı"** bulunur. Bir engel bu alana girip ölüm alanına dokunmadan çıkarsa near-miss sayılır. Yerde taklada sıyırma alanı da küçülen ölüm alanını izler; alçak engelin altından "kıl payı" geçiş bu yolla ölçülür.

💡 **ÖNERİ — "Perfect yerde takla" algılama:** Yerde takla, alçak engelin önündeki dar bir "geç başlatma" bölgesindeyken başlatılırsa Perfect sayılır. Bölgenin genişliği, engel başına veya genel bir değer olarak ayarlanır (OD-23).

---

## 9. İlerleme ve kayıt

✅ **KESİN:** Bölüm bazlı ilerleme; dünya kilidi = tüm bölümler + minimum toplam skor.

💡 **ÖNERİ**
- Kaydedilecek veri: açılan dünyalar/bölümler, bölüm başına **en iyi skor**, açılan yetenekler, ayarlar.
- Kayıt cihazda yerel JSON dosyası olarak tutulur. Bulut kayıt sonraya bırakılır (OD-20).
- "Dünya toplam skoru" = o dünyadaki bölümlerin en iyi skorlarının toplamı (OD-05).

---

## 10. Teknik mimari önerisi (özet)

✅ **KESİN:** Modüler mimari yaklaşımı prensip olarak kabul edildi. Hareket motoru hibrit yaklaşımla kurulur (OD-27). Ana test cihazı Samsung Galaxy Tab S9 FE; hedef 60 FPS (OD-17).

💡 **ÖNERİ — kod organizasyonu** (mevcut `Assets/Scripts` klasörleriyle uyumlu):

| Klasör | İçerik |
|---|---|
| `Scripts/Player` | Motor, durum makinesi, yetenek modülleri (zıplama, takla, yerde takla…), girdi okuyucu |
| `Scripts/Gameplay` | Olay sistemi, kombo, skor, bölüm akışı, ilerleme/kayıt |
| `Scripts/Obstacles` | Engeller, alçak engeller, kesilebilir nesneler, tehlikeler |
| `Scripts/UI` | HUD, menüler, bölüm seçimi, sonuç ekranı |

- **Veri odaklı tasarım:** Hareket ayarları, puan tablosu ve yetenek tanımları ScriptableObject dosyalarında tutulur.
- **Olay sistemi:** Basit, tip güvenli C# olayları. Harici bir paket gerekmez.
- **Motor arayüzü:** Yetenekler motora yalnızca küçük, sabit bir arayüz üzerinden komut verir (§3.1). Motorun iç yöntemi değişse de yetenekler değişmez.
- **Test:** Projede zaten bulunan Unity Test Framework ile skor/kombo kuralları ve kaydırma algılama eşikleri için birim testleri.
- **Yeni paket gerekmez.** Mevcut paketler (2D Animation, Sprite, Tilemap, SpriteShape, Input System, URP) yeterlidir.
- Assembly Definition dosyaları ile `Runtime` / `Editor` / `Tests` ayrımı (derleme süresini kısaltır, bağımlılıkları netleştirir).
