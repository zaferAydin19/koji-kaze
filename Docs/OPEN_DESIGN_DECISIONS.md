# KOJI KAZE — Open Design Decisions

**Belge sürümü:** Foundation v1.1 (taslak) · **Son güncelleme:** 2026-12-23

Bu belge, **henüz karar verilmemiş** konuları listeler. Her madde için seçenekler ve teknik liderin önerisi verilmiştir; **karar ürün sahibine aittir.** Karar verildiğinde "Karar kaydı" bölümüne yazılır ve ilgili belgeler ✅ KESİN olarak güncellenir. Kısmen karar verilen maddelerde kesinleşen kısım ve açık kalan kısım ayrı yazılır.

**Öncelik:**
- 🔴 **Faz 03 öncesi:** Hareket prototipinden önce gerekli
- 🟠 **Erken:** İlgili sistem yazılmadan önce gerekli
- 🟢 **Sonra:** İlerleyen fazlarda karar verilebilir

**Durum:** ✅ Karar verildi · 🟡 Kısmen karar verildi · ⏳ Bekliyor

---

## Özet tablo

| Kod | Konu | Öncelik | Durum | İlgili belge |
|---|---|---|---|---|
| OD-01 | Kontrol şeması | 🟠 (kalan kısım) | 🟡 | GAMEPLAY_SYSTEMS |
| OD-02 | Zıplama modeli | 🔴 | ✅ | GAMEPLAY_SYSTEMS |
| OD-03 | Bölüm uzunluğu ve checkpoint'siz zorluk dengesi | 🟠 | 🟡 | LEVEL_DESIGN |
| OD-04 | Yetenek açılma takvimi (Yerde Takla dahil) | 🟠 | ⏳ | GAMEPLAY_SYSTEMS, LEVEL_DESIGN |
| OD-05 | Dünya kilidi skor eşiği ve hesaplama | 🟢 | ⏳ | GDD, LEVEL_DESIGN |
| OD-06 | Skor formülü ve kombo kuralları | 🟠 | ⏳ | GAMEPLAY_SYSTEMS |
| OD-07 | Kesilebilir / ölümcül / alçak engel görsel dili | 🟠 | ⏳ | LEVEL_DESIGN, ANIMATION_AND_FEEL |
| OD-08 | Koşu hızı davranışı | 🟢 (kalan kısım) | 🟡 | GAMEPLAY_SYSTEMS |
| OD-09 | Skor dışı değerlendirme ve liderlik tablosu | 🟢 | ⏳ | GDD |
| OD-10 | Para kazanma modeli | 🟢 | ⏳ | GDD |
| OD-11 | Yeteneklerin açılma yöntemi | 🟠 | ⏳ | GAMEPLAY_SYSTEMS |
| OD-12 | Slogan ve tür tanımı | 🟢 (slogan) | 🟡 | GDD |
| OD-13 | Ölüm → yeniden deneme akışı | 🟠 | ⏳ | GDD, GAMEPLAY_SYSTEMS |
| OD-14 | Erişilebilirlik ve kontrol seçenekleri | 🟢 | ⏳ | GAMEPLAY_SYSTEMS |
| OD-15 | Sanat ve animasyon üretim yöntemi (atkı, kafa bandı dahil) | 🟠 | ✅ 2D skeletal rig (revizyon 2, 2026-12-23); kare kare arşiv | ANIMATION_AND_FEEL, ART_PIPELINE |
| OD-16 | Müzik yaklaşımı ve kaynağı | 🟢 | ⏳ | ANIMATION_AND_FEEL |
| OD-17 | Test cihazı, FPS hedefi ve ekran uyumu | 🔴 | ✅ | GAMEPLAY_SYSTEMS, ANIMATION_AND_FEEL, ROADMAP |
| OD-18 | Bölüm üretim yöntemi | 🟠 | ⏳ | LEVEL_DESIGN |
| OD-19 | Düşman karakterler | 🟠 | ⏳ | LEVEL_DESIGN |
| OD-20 | Bulut kayıt / Google Play Games | 🟢 | ⏳ | GAMEPLAY_SYSTEMS |
| OD-21 | Yetenek öğretme (tutorial) yöntemi | 🟠 | ⏳ | LEVEL_DESIGN |
| OD-22 | Hikâye ve karakter arka planı | 🟢 | ⏳ | GDD |
| OD-23 | "Son anda sıyırma", "Perfect" ve "Perfect yerde takla" tanımı | 🟠 | ⏳ | GAMEPLAY_SYSTEMS |
| OD-24 | Bölüm bitiş biçimi | 🟠 | ⏳ | LEVEL_DESIGN |
| OD-25 | iOS derleme ortamı | 🟢 | ⏳ | ROADMAP |
| **OD-26** | **Dokunuş ile kaydırmanın ayrımı** | 🟠 | ⏳ | GAMEPLAY_SYSTEMS, GDD |
| **OD-27** | **Hareket motorunun fizik yaklaşımı** | 🔴 | ✅ | GAMEPLAY_SYSTEMS |
| **OD-28** | **Yerde Takla: süre, aşamalar, çarpışma yüksekliği** | 🟠 | ⏳ | GAMEPLAY_SYSTEMS, ANIMATION_AND_FEEL |
| **OD-29** | **Yerde Takla: tekrar kullanım / cooldown** | 🟠 | ⏳ | GAMEPLAY_SYSTEMS |
| **OD-30** | **Yerde Takla: diğer hareketlerle etkileşim** | 🟠 | ⏳ | GAMEPLAY_SYSTEMS |
| **OD-31** | **Yerde Takla: alçak engelin altındayken bitme** | 🟠 | ⏳ | GAMEPLAY_SYSTEMS, LEVEL_DESIGN |
| **OD-32** | **Koji renk paleti ve teknik çizim standartları** | 🟠 | ⏳ | ART_PIPELINE |

---

## 🔴 Faz 03 öncesi

### OD-27 — Hareket motorunun fizik yaklaşımı
**✅ Kesinleşen (2026-12-22):** Hareket motoru **hibrit yaklaşımla** kurulur: Dynamic Rigidbody2D gövde; yatay hız, zıplama hızı ve yerçekimini kod belirler; çarpışmayı Unity çözer.
**Değerlendirilen diğer seçenekler** (karşılaştırma `GAMEPLAY_SYSTEMS.md` §3.1): tam fizik, kinematik, fiziksiz.
**💡 Öneri (uygulama):** Motor küçük bir arayüzün arkasında tutulur. Faz 03 ölçüm kriterlerinden biri sağlanamazsa kinematik yaklaşıma geçiş **önerilir**; bu geçiş ayrıca ürün sahibinin onayıyla yapılır.
**Karar:** ✅

### OD-02 — Zıplama modeli
**✅ Kesinleşen (2026-12-22):**
- Zıplama yüksekliği **sabit.**
- İlk prototipte basılı tutarak zıplama yüksekliğini değiştirme özelliği **yok.**
**Not:** Değişken yüksekliğin ileride yeniden değerlendirilip değerlendirilmeyeceğine dair bir karar yok; gündeme gelirse yeni bir karar olarak ele alınır.
**Karar:** ✅

### OD-17 — Hedef cihaz ve FPS
**✅ Kesinleşen (2026-12-22):**
- Ana Android test cihazı: **Samsung Galaxy Tab S9 FE.**
- Hedef **60 FPS**; mobil performans öncelikli.
- Dokunmatik kontrol gecikmesi, yatay ekran düzeni ve farklı ekran oranlarına uyumluluk bu cihazda test edilir.
- Oyun **yalnızca tablet için optimize edilmez.** Android telefonlarda da rahat oynanabilecek **responsive ekran ve kontrol tasarımı** hedeflenir.
**💡 Öneri (uygulama):**
- Tab S9 FE'nin ekranı 16:10 oranında; telefonların çoğu ~19,5:9–20:9 oranında. Ekran oranı farkı Editor'daki Game görünümünde bu oranlarla da kontrol edilir (ayrıntı `GAMEPLAY_SYSTEMS.md` §2.3, `ANIMATION_AND_FEEL.md` §6).
- Cihazın ekranı 60 Hz'in üzerinde yenilenebildiği için oyun 60 FPS'e sabitlenir; daha yüksek kare hızı ayrıca değerlendirilmez.
- Tablet orta-üst segment bir cihaz. Yayından önce (Faz 14) en az bir orta segment telefonda da performans ve kontrol testi yapılması önerilir.
**Not:** Desteklenecek en düşük cihaz özelliği (alt sınır) için ayrı bir karar verilmedi; Faz 14 testlerinde ölçülerek önerilecek.
**Karar:** ✅

---

## 🟠 Erken

### OD-01 — Kontrol şeması
**✅ Kesinleşen (2026-12-22):**
- İlk dokunuş **anında** normal zıplamayı başlatır.
- Çift dokunuş algılamak için ilk dokunuş **geciktirilmez.**
- Koji havadayken ikinci dokunuş yapılırsa ve takla yeteneği açıksa **takla** gerçekleşir.
- Takla açık değilse ikinci dokunuş özel hareket üretmez.
- Yerde aşağı kaydırma = **Yerde Takla** (Ground Roll mekaniğiyle birlikte eklendi).
**⏳ Açık kalan:** Kılıç saldırısı ve diğer ileri yeteneklerin girdisi.
**Seçenekler (saldırı için):**
- A. Ekran ikiye bölünür: sol = zıplama/takla, sağ = saldırı
- B. Kaydırma = kesme (yön = kesme yönü)
- C. Basılı tut/bırak = saldırı (gecikme yarattığı için önerilmez)
**Öneri:** OD-26 ile birlikte karar vermek. OD-26'da bölünmüş ekran seçilirse: sağ bölgede aşağı kaydırma = yerde takla, diğer yönlerde kaydırma = kesme.
**Karar:** 🟡

### OD-26 — Dokunuş ile kaydırmanın ayrımı *(yeni)*
**Soru:** "İlk dokunuş anında zıplar" kuralı korunurken, aşağı kaydırma (ve ileride kesme kaydırmaları) nasıl ayırt edilecek?
**Sorun:** Her kaydırma bir dokunuşla başlar. Sistemin kaydırmayı tanıması ~30–80 ms sürer. Bu sürede zıplama çoktan başlamış olur.
**Seçenekler:**
- A. **Tüm ekran + dönüştürme:** Zıplama hemen başlar; kısa süre içinde aşağı kaydırma algılanırsa zıplama iptal edilir ve Koji yerde taklaya geçer ("sıçra-yuvarlan"). Tek elle oynanır, ancak kısa bir mini sıçrama görünür.
- B. **Bölünmüş ekran:** Sol bölgede dokunuşlar (zıplama, takla), sağ bölgede kaydırmalar (yerde takla, kesme). Çakışma ve gecikme yok. İki başparmak gerekir. "Dokunuş = zıplama" kuralını sol bölgeyle sınırladığı için OD-01 kararının bir yorumudur ve onayınızı gerektirir.
- C. Zıplamayı parmak kalkınca başlatmak: OD-01 kararıyla çeliştiği için **önerilmez.**
**Öneri:** **B ile başlamak, A'yı prototipte karşılaştırmak.** Son karar Android cihazda denenerek verilir.
**Ne zaman gerekli:** Yerde Takla veya kesme kodlanmadan önce. Girdi katmanı Faz 03'te her iki seçeneğe izin verecek şekilde tasarlanabilir.
**Karar:** ⏳

### OD-28 — Yerde Takla: süre, aşamalar, çarpışma yüksekliği *(yeni)*
**Kesin olan:** Başlangıç, aktif ve bitiş aşamaları var; çarpışma alanı küçülür; koşu kesilmez.
**Öneri (başlangıç değerleri):**
- Toplam ~0,50 sn: başlangıç ~0,06 sn · aktif ~0,34 sn · bitiş ~0,10 sn
- Çarpışma yüksekliği ayakta boyun ~%50'si; alt kenar sabit, üstten küçülür
- Çarpışma alanı girdinin geldiği karede küçülür
- Yatay hız değişmez (koşu hızı bölüm içinde sabit, ✅ OD-08)
Değerler Faz 07 prototipinde cihazda ayarlanır.
**Karar:** ⏳

### OD-29 — Yerde Takla: tekrar kullanım / cooldown *(yeni)*
**Soru:** Yerde takla arka arkaya atılabilir mi? Bekleme süresi olacak mı?
**Seçenekler:**
- A. Cooldown yok; aktif aşamada gelen yeni kaydırma tamponlanır ve **kesintisiz ikinci yerde taklaya** geçilir
- B. Kısa bir cooldown (ör. 0,2–0,3 sn)
- C. Yerde takla bitene ve Koji tamamen ayağa kalkana kadar yeni yerde takla yok
**Öneri:** **A.** Cooldown oyuncuya görünmez ve "bastım ama olmadı" hissi yaratır.
**Karar:** ⏳

### OD-30 — Yerde Takla: diğer hareketlerle etkileşim *(yeni)*
**Sorular ve öneriler:**
1. **Yerde takla sırasında dokunuş →** Öneri: hemen zıplama (yerde takla iptal). Bu, ✅ OD-01'deki "yerdeyken dokunuş anında zıplatır" kuralıyla tutarlıdır. Alçak ölümcül engelin altında zıplamak ölüme yol açar; zıplama gizlice engellenmez.
2. **Havada aşağı kaydırma →** Seçenekler: A. Dalış (hızlı iniş) + inişte otomatik yerde takla · B. Hiçbir şey · C. İnişte yerde takla, hızlı iniş yok. Öneri: **A**, ayrı açılan bir yetenek olarak.
3. **Takla (Flip) sırasında aşağı kaydırma →** Öneri: dalış açıksa dalışa geçer.
4. **Yerde takla sırasında kılıç saldırısı →** Öneri: ilk sürümde **yok**. İleride özel kombo olabilir.
5. **Yerde takla ile platform kenarından düşme →** Öneri: normal düşüşe geçer; coyote time geçerli.
**Karar:** ⏳

### OD-31 — Yerde Takla: alçak engelin altındayken bitme *(yeni)*
**Soru:** Yerde takla süresi bittiğinde Koji hâlâ alçak bir engelin altındaysa ne olur?
**Seçenekler:**
- A. Yerde takla, üst boşalana kadar **otomatik uzar**
- B. Koji normal boya döner; tavan ölümcülse ölür
- C. Bölüm tasarımı bu durumun hiç oluşmamasını garanti eder; motor A'yı yalnızca güvenlik ağı olarak uygular
**Öneri:** **A (C ile birlikte).** Haksız ölümü önler ve uzun alçak tünellere izin verir. Tünelleri oyuncunun zincirleme yerde taklayla geçmesi istenirse (daha fazla ustalık), A yalnızca güvenlik ağı olarak kalır.
**Karar:** ⏳

### OD-03 — Bölüm uzunluğu ve checkpoint'siz zorluk
**✅ Kesinleşen (2026-12-22):**
- İlk bölümler yaklaşık **45–90 sn**; oyuncu mekaniklere alıştıkça bölümler **2–4 dk**'ya kadar uzayabilir.
- Checkpoint **kesinlikle** yok; tek ölüm bütün bölümü yeniden başlatır.
**⏳ Açık kalan:** Uzun bölümlerde zorluğun dengelenmesi.
**Öneri:** Zorluk zirvesini bölümün sonuna değil ~%60–75'ine koymak; ilerleme yüzdesi göstergesi; ezberlenebilir (rastgele olmayan) tasarım. Skor kaydı olmayan bir "Alıştırma modu" ise Faz 11 test sonuçlarına göre ayrıca konuşulabilir; bu checkpoint değildir ama ayrı bir tasarım kararı gerektirir.
**Karar:** 🟡

### OD-04 — Yetenek açılma takvimi
**Soru:** Hangi yetenek hangi dünya/bölümde açılacak? Yerde Takla başlangıç yeteneği mi?
**Not:** Brief'teki başlangıç yetenekleri "otomatik koşu, tek dokunuşla zıplama, temel engel geçişleri"dir. Yerde Takla bunlardan biri sayılabilir ya da ilk açılan yetenek olabilir.
**Öneri (taslak):**
- Dünya 1: Zıplama (başlangıç) → **Yerde Takla (B2)** → Takla (B4) → Kılıç kesmesi (B6)
- Dünya 2: Havada kesme (B2) → Duvar sıçraması (B6) → Zincirleme kesme (B8) → (dalış, OD-30'da kabul edilirse)
- Dünya 3: Özel kombolar (B2, B6)
- Gerekçe: Yerde Takla, zıplamanın "tersi" olduğu için en kolay öğretilen ikinci hareket. Dünya 1'de üç yeni yetenek olduğu için 10 bölümlük şablon bu dünyada 2–4–6 sırasıyla uygulanır.
**Karar:** ⏳

### OD-06 — Skor formülü ve kombo kuralları
**Sorular:** Kombo nasıl bozulur (zaman aşımı mı, belirli bir hata mı)? Çarpan tavanı ne? Çeşitlilik bonusu olacak mı? Bölüm tamamlama bonusu olacak mı? Yerde taklanın puan değeri?
**Öneri:** `GAMEPLAY_SYSTEMS.md` §7–8: ~2 sn zaman aşımı, ×4 tavan, çeşitlilik ve "Perfect" bonusu, 1000 puan tamamlama bonusu. Yerde takla 15, Perfect yerde takla 50 taban puan. Değerler testle dengelenir.
**Karar:** ⏳

### OD-07 — Kesilebilir / ölümcül / alçak engel görsel dili
**Soru:** Oyuncu bir nesnenin kesilebilir mi, ölümcül mü, altından mı geçileceğini nasıl anında anlayacak?
**Öneri:** Kesilebilir nesnelerde tutarlı bir işaret (ör. hafif parlak kenar, ortak bir renk vurgusu). Ölümcül nesneler keskin, koyu ve kırmızı/mor tonlarda. Alçak engellerin altındaki boşluk net görünür; engelin altı gölgeyle değil açık arka planla okunur. Kural tüm dünyalarda aynı.
**Karar:** ⏳

### OD-11 — Yeteneklerin açılma yöntemi
**Soru:** Yetenekler bölüm ilerlemesiyle otomatik mi açılır, yoksa skor/para gibi bir kaynakla mı?
**Öneri:** **Bölüm ilerlemesiyle otomatik.** Yetenekler bölüm tasarımının parçası olduğu için satın alınabilir olmaları tasarım dengesini bozar.
**Karar:** ⏳

### OD-13 — Ölüm → yeniden deneme akışı
**Soru:** Ölümden sonra ne olur?
**Öneri:** ~0,3 sn donma + ölüm sebebinin vurgulanması → otomatik/tek dokunuşla yeniden başlama. Toplam ≤ 1,5 sn. Araya ekran veya reklam girmez (para kazanma kararı OD-10'dan bağımsız olarak hızlı deneme korunmalı).
**Karar:** ⏳

### OD-15 — Sanat ve animasyon üretim yöntemi
**Sorular:** Karakter kemik animasyonuyla mı, kare kare mi üretilecek? Atkı fizikli mi, elle mi anime edilecek? Kafa bandının sarkan uçları olacak mı? Görselleri kim üretecek?
**Öneri (eski):** Karakter için kemik animasyonu (2D Animation + PSD Importer, projede mevcut); hızlı hareketlerde (takla, yerde takla) birkaç smear çizimi. Atkı (ve varsa kafa bandı uçları) için prosedürel zincir. Ayrıntılar `ANIMATION_AND_FEEL.md` §3.6, §4 ve §10.

**Karar — revizyon 2: 2D skeletal rig (2026-12-23, geçerli):** ✅
- ✅ **Neden:** Yüksek kaliteli ve tutarlı kare kare animasyon üretimi, solo geliştirmede gereğinden fazla zaman alıyor (G3 Run taslaklarında kareler arası ölçek, zemin ve tasarım kaymaları ölçüldü). Koji bir kez kaliteli, katmanlı ve riglenebilir hazırlanır; Run, Jump, Flip, GroundRoll ve Slash aynı rig üzerinden üretilir.
- ✅ Ana karakter gövdesi **2D skeletal rig**tir: Unity **2D Animation** (17.0.4; kemik, Sprite Skin, IK, Sprite Library) + **PSD Importer** (16.0.3). İki paket projede kuruludur; yeni paket gerekmez.
- ✅ **Saç:** kontrollü ikincil hareket. Ana pozlar (bounce, squash, taklada basık saç) kliplerde anahtar kareyle verilir; üstüne küçük, açısı sınırlı bir yay sönümleyici eklenir. Saç serbest fiziğe bırakılmaz.
- ✅ **Atkı ve kafa bandı uçları:** ayrı kemik zincirleri (atkı ≈ 6 kemik, iki bant ucu ≈ 3'er kemik). Kemik açıları sunum katmanındaki zincir simülasyonuyla (mevcut `ClothChain` mantığı) sürülür; fiziğe hiçbir şey yazmaz.
- ✅ **Fizik, hareket ve çarpışma** animasyon sisteminden bağımsız kalır. Animasyon oyun durumunu yalnızca okur; root motion kapalıdır; Phase 03 sistemleri değişmez.
- ✅ **Flip ve GroundRoll** rig animasyonlarıyla yapılır: kliplerde gövde merkezindeki `Spin` kemiği döner. Flip, RollStart ve RollEnd ilerlemeyle (Progress) sürülür; RollActive döngüsünün hızı kat edilen mesafeyle eşleşir (RollRate). Sunum katmanı kodla döndürme yapmaz.
- ✅ **Squash & stretch** destekleyici efekt olarak korunur (rig'in üstündeki ayak pivotlu katman).
- ✅ Mevcut **state resolver** (`KojiAnimStateResolver`) ve animasyon yürütücüsü korunur; rig için yalnızca ek mod eklenir.
- ✅ **Esas tasarım (2026-12-23):** Rig, yeni Run karelerindeki tasarıma göre hazırlanır (`Docs/ArtReferences/Koji/Poses/Run/koji-pose-run-01…07_v001.png`): **gümüş bilek koruyucular**, **sırtta kın**, sembolsüz düz turuncu kafa bandı. A-pose PSD'nin (`koji-apose_v001.psd`) katman yapısı, kemik konumları ve duruşu temel alınır; farklı parçalar bu tasarıma göre yeniden çizilir (`ART_PIPELINE.md` §9.10).
- ✅ **Rig bakış açısı: sağa bakan profil (2026-12-24):** R1 karşılaştırması A-pose PSD'nin kameraya dönük 3/4 açıyla, Run v2 karelerinin sağa bakan profille çizildiğini gösterdi; kemik döndürmek bakış açısını değiştiremez. Ürün sahibi kararı: rig'in katmanlı karakteri **sağa bakan profil** görünümde yeniden çizilir. A-pose PSD model sayfası ve R1 araç testi olarak korunur, silinmez. Kemik konumları yeni profil dosyasından yeniden ölçülür (`ART_PIPELINE.md` §9.12).
- ✅ **Kafa bandı sembolü kaldırıldı (2026-12-23):** Kafa bandı tamamen düz turuncudur; üzerinde siyah veya beyaz sembol, logo ya da işaret yoktur (`ART_PIPELINE.md` §3.3). Sembol dosyaları arşiv olarak saklanır, silinmez.
- ✅ **Kare kare çalışmalar silinmez:** G2 test sahnesi, araçlar, testler ve G3 Run taslakları korunur. Run v2 kareleri rig ile koşu kaydedilirken **anahtar poz referansı** olarak kullanılır.
- ✅ Geçiş R0–R5 aşamalarıyla, her aşama ayrı onayla yapılır (`ART_PIPELINE.md` §7).
- ✅ Görev dağılımı aynen geçerlidir: görsel tasarım ve çizimler ürün sahibi (ChatGPT ile); Unity entegrasyonu, rig, animasyon ve teknik optimizasyon teknik lider.
- 📦 Aşağıdaki "revizyon (kare kare)" kararı **arşivdir**; ondan geçerli kalanlar: Animator durum adları, ilerlemeyle sürülen durumlar, VFX/hit-stop'un animasyondan bağımsızlığı, testlerin korunması.

**Karar — revizyon 1: kare kare (2026-12-23):** 📦 Arşiv (yerine revizyon 2 geçti)
- ✅ Koji'nin bütün animasyonları **kare kare (frame-by-frame) sprite animasyonudur**: Unity Animator + tek `SpriteRenderer`; her animasyon ayrı Sprite Animation Clip (Run; Jump = Rise, Apex, Fall alt durumları; Flip; GroundRoll; Slash; Land; ayrıca Dead). Kemikli rig, kemik tabanlı karakter animasyonu ve prosedürel iskelet deformasyonu ana yöntem olarak kullanılmaz.
- ✅ Animasyon geçişleri mevcut oyun durumu ve yetenek sistemlerinden beslenir. Gameplay hareketi ve fizik animasyondan bağımsız kalır; sprite animasyonu fizik konumunu veya çarpışma sistemini hiçbir koşulda değiştirmez.
- ✅ Flip ve GroundRoll dönüşleri tamamen karelerde çizilir; sprite'ı kodla döndüren dönüş katmanı bu animasyonlarda kullanılmaz. Flip ve GroundRoll için ayrı görsel dönüş merkezleri tanımlıdır (`ART_PIPELINE.md` §11.2).
- ✅ Squash & stretch korunur; tek `SpriteRenderer` üzerinde kodla uygulanır, yalnızca destekleyici görsel efekttir.
- ✅ Atkı ve kafa bandı uçları her karenin içinde çizilir; `ClothChain` karakterde kullanılmaz, kod şimdilik silinmez.
- ✅ Başlangıç dışa aktarma standardı: 656 × 600 px, 282,5 PPU (ana tuval 1312 × 1199, 565 px = 1 birim); bütün karelerde ortak tuval, pivot ve ölçek. Görsel kalite ve performans gerçek cihaz testinde yeniden değerlendirilir.
- ✅ Sprite Atlas kapasitesi gerçek kare boyutlarıyla hesaplanır; gerekirse birden fazla atlas (hesap: `ART_PIPELINE.md` §11.6 — en kötü durumda 2048 atlas başına 9 kare, başlangıçta 5 atlas).
- ✅ VFX ve hit-stop sprite animasyonundan bağımsızdır; Animation Event yalnızca görsel efektler için kullanılır, oyun mantığına bağlanmaz.
- ✅ Mevcut 55 test korunur ve sprite sistemine yönelik testlerle genişletilir.
- ✅ Geçiş G1–G5 aşamalarıyla, her aşama ayrı onayla yapılır (`ART_PIPELINE.md` §7).
- ✅ Görev dağılımı ve sembol kuralları aynen geçerlidir (animasyon kareleri de ürün sahibi tarafından hazırlanır).
- 📦 Aşağıdaki kısmi kararlardan **kemikli parçalı 2D rig, prosedürel atkı/bant uçları, A-pose rig denemesi ve 4 karelik teknik koşu** maddeleri arşivdir; maket (Faz 04) maddeleri G5'e kadar geçerlidir.

**Karar (önceki, kısmen arşiv):** 🟡 Kısmen (2026-12-23)
- ✅ Maket karakterde (Faz 04) parçalı yapı kullanılır.
- ✅ Prototip için Unity Animator tabanlı animasyon altyapısı kullanılır.
- ✅ Atkı: prototipte prosedürel zincir, 6–10 bağlantı noktası, **tek uzun kuyruk**. Koşu, zıplama, iniş, takla ve Yerde Takla'da harekete doğal tepki verir. Gerçekçi kumaş simülasyonu yapılmaz; performans ve görsel kalite dengeli, basit bir sistem.
- ✅ Kafa bandı: arkada **kısa sarkan uçlar** vardır; atkıdan bağımsız, daha küçük hareketlerle canlandırılır; maket karakterde görsel olarak temsil edilir.
- ✅ **Ana karakter referansı (2026-12-23):** `Docs/ArtReferences/Koji/Design/koji-master-reference.png` (tasarım referansı; üretim sprite'ı değil). Korunacak özellikler `ART_PIPELINE.md` §3.1.
- ✅ **Oranlar (2026-12-23):** Referanstaki iri kafa oranı korunur, hedef ~2,5–3 baş boyu; atletik ve çevik görünüm; küçük ekranda güçlü silüet.
- ✅ **Atkı ve kafa bandı (2026-12-23):** Arkaya savrulan büyük turuncu parça uzun atkıdır; geniş, kumaş hissi veren form korunur. Kafa bandının arkasında **iki kısa turuncu uç** vardır. Atkı ve bant uçları birbirinden bağımsız hareket eder.
- ✅ **Animasyon tekniği (2026-12-23):** Kemikli parçalı 2D rig; gerekli yerlerde alternatif sprite; atkı prosedürel hareket sistemini korur.
- ✅ **Görev dağılımı (2026-12-23):** Koji'nin görsel tasarımı, ana çizimleri, pozları ve görsel varlıkları ürün sahibi tarafından (ChatGPT ile birlikte) hazırlanır. Teknik lider Unity entegrasyonu, rig sistemi, animasyon ve teknik optimizasyondan sorumludur.
- 📦 ~~**Sembol (2026-12-23):**~~ (revizyon 2: kafa bandı sembolsüz) Kafa bandındaki özgün sembol değiştirilmez, yeniden yorumlanmaz, başka bir karakterle değiştirilmez; ayrı kaynak dosyasından kilitli katman olarak kullanılır (`ART_PIPELINE.md` §3.3).
- ✅ **Rig çizim pozu ve ilk deneme kapsamı (2026-12-23):** Rig, nötr hafif A-pose çizimi üzerine kurulur (yalnızca rig içindir); nihai koşu Character Concept v1 ile görsel olarak uyumlu olur. İlk denemede yalnızca koşunun rig altyapısı ve 4 karelik teknik animasyonu hazırlanır; başarılı olursa diğer hareketlere geçilir. Unity'de yalnızca ayrı test sahnesi kullanılır.
- 📦 ~~**Sembol rengi (2026-12-23):**~~ (arşiv) Orijinal sembolün yalnızca rengi gri → krem-beyaz çevrilir; şekil, çizgi, oran ve kıvrımlar değişmez; orijinal dosya ayrıca korunur. Taşıma, döndürme, orantılı ölçekleme serbest; eğme, bükme, perspektif, orantısız ölçekleme yasak.
- ~~❓ **Kalan:** Nihai üretim yöntemi, ilk koşu pozu teknik denemesinden sonra yeniden değerlendirilebilir.~~ Revizyonla kapandı. Renk paleti ve çizim standartları OD-32'de.

### OD-18 — Bölüm üretim yöntemi
**Soru:** Bölümler nasıl oluşturulacak?
**Öneri:** Elle tasarlanmış, rastgelelik içermeyen bölümler; tekrar kullanılabilir segment prefab'larıyla kurulur; tek Game sahnesine prefab olarak yüklenir.
**Karar:** ⏳

### OD-19 — Düşman karakterler
**Soru:** Hareketli düşmanlar olacak mı? Olacaksa kesilebilir mi, ölümcül mü?
**Öneri:** Dünya 2'den itibaren basit, öngörülebilir hareketli düşmanlar: kılıçla kesilebilir, dokunulduğunda ölümcül. Dünya 1'de yalnızca statik engeller ve kesilebilir nesneler.
**Karar:** ⏳

### OD-21 — Yetenek öğretme yöntemi
**Soru:** Yeni yetenek oyuncuya nasıl öğretilecek?
**Seçenekler:** A. Oyun kısa süre yavaşlar, ekranda hareket ikonu belirir · B. Sadece bölüm tasarımıyla, metin olmadan · C. Ayrı eğitim ekranı
**Öneri:** **A + B:** İlk karşılaşmada kısa yavaşlama ve basit ikon (ör. yerde takla için aşağı ok), sonrasında yalnızca bölüm tasarımı. Metin minimumda (yerelleştirme yükü azalır).
**Karar:** ⏳

### OD-23 — "Son anda sıyırma", "Perfect" ve "Perfect yerde takla" tanımı
**Soru:** Bir geçiş ne zaman "Perfect" sayılır?
**Öneri:** Koji'nin ölüm alanının çevresinde ince bir "sıyırma alanı"; engel bu alana girip ölüm alanına dokunmadan çıkarsa near-miss. Kusursuz zamanlama için engel başına tanımlı ideal zaman penceresi. Perfect yerde takla: alçak engelin önündeki dar bir "geç başlatma" bölgesinde başlatılan yerde takla. Eşik değerleri testle belirlenir.
**Karar:** ⏳

### OD-24 — Bölüm bitiş biçimi
**Soru:** Bölüm nasıl biter?
**Seçenekler:** Bitiş kapısı/torii · Belirli bir mesafe · Dünya finallerinde özel bir "gösteri" sekansı
**Öneri:** Her bölümde görünür bir bitiş noktası (dünya temasına uygun kapı); dünya finali bölümlerinde özel kapanış sekansı.
**Karar:** ⏳

### OD-32 — Koji renk paleti ve teknik çizim standartları
**Soru:** Koji'nin kesin renk paleti (HEX değerleri) ve teknik çizim standartları (dış hat kalınlığı, gölgelendirme, ışık yönü, kenar kuralları) ne olacak?
**Öneri:** `ART_PIPELINE.md` §3.2 (referans görselden ölçülmüş yaklaşık palet) ve §3.4 (kalın koyu dış hat, iki tonlu sert gölge, sabit ışık yönü, şeffaf ve temiz kenar). Değerler yüksek çözünürlüklü referans geldiğinde yeniden ölçülür ve ilk koşu pozu denemesinde (`ART_PIPELINE.md` §8) tablette doğrulanır.
**✅ Kesinleşen (2026-12-23):** Renk paletinde mevcut ana referans (master) ana renk kaynağıdır. Character Concept v1'deki daha sıcak turuncu ve morumsu lacivert tonları alternatif olarak saklanır (`ART_PIPELINE.md` §3.2).
**Not:** HEX değerleri ve çizim standartları ürün sahibinin onayı olmadan kesinleştirilmez (2026-12-23 talimatı).
**Karar:** ⏳

---

## 🟢 Sonra

### OD-08 — Koşu hızı davranışı
**✅ Kesinleşen (2026-12-22):**
- Aynı bölüm içinde koşu hızı **sabit.**
- Dünyalar ilerledikçe temel koşu hızı **artabilir.**
- Bölüm zorluğu yalnızca hızla değil, **engel düzeni ve zamanlamayla** da artırılır.
**⏳ Açık kalan:** Aynı dünyanın bölümleri arasında temel hız değişebilir mi, yoksa hız dünya başına mı sabit?
**Öneri:** Hız dünya başına sabit olsun; gerekirse dünya finalinde küçük bir artış. Böylece bölüm ölçü birimleri bir dünya boyunca aynı kalır.
**Not:** Önceki öneri olan "bölüm içi hızlanma bölgeleri" bu kararla **kaldırıldı.**
**Karar:** 🟡

### OD-12 — Slogan ve tür tanımı
**✅ Kesinleşen (2026-12-22):**
- "Endless Arcade" tanımı kaldırıldı.
- Tür: **2D Stylish Action Platformer / Level-Based Runner.**
- Oyun bölüm bazlı ilerler.
- "One Tap. One More Run." şimdilik **kesin marka sloganı olarak kullanılmaz.**
**⏳ Açık kalan:** Yeni slogan (varsa).
**Öneri:** Mağaza hazırlığına (Faz 14) kadar beklemek. "One More Run" çekirdeği checkpoint'siz yeniden deneme hissine hâlâ uygun; bir seçenek olarak tutulabilir.
**Karar:** 🟡

### OD-05 — Dünya kilidi skor eşiği
**Soru:** Minimum toplam skor kaç olacak, nasıl hesaplanacak?
**Öneri:** Dünya toplamı = o dünyadaki bölümlerin en iyi skorlarının toplamı. Eşik Faz 11 testlerinden sonra, "güvenli yoldan bitiren oyuncunun biraz üzeri" olarak belirlenir.
**Karar:** ⏳

### OD-09 — Skor dışı değerlendirme
**Soru:** Liderlik tablosu, başarımlar (achievements), skor rozetleri olacak mı?
**Kesin olan:** Yıldız sistemi şimdilik yok; ana değerlendirme toplam skor.
**Öneri:** İlk sürümde yalnızca yerel en iyi skor. Online liderlik tablosu sonraya.
**Karar:** ⏳

### OD-10 — Para kazanma modeli
**Soru:** Oyun ücretsiz mi (reklam/IAP), ücretli mi?
**Not:** Brief'te geçmiyor. Mimariyi etkilemesi düşük, ama yeniden deneme akışını (OD-13) ve oyuncu deneyimini etkileyebilir.
**Öneri:** Oynanış kilitlendikten sonra (Faz 11 civarı) konuşmak. Hangi model seçilirse seçilsin ölüm sonrası anında deneme korunmalı.
**Karar:** ⏳

### OD-14 — Erişilebilirlik ve kontrol seçenekleri
**Sorular:** Sol el modu, titreşim/kamera sarsıntısı kapatma, renk körlüğü dostu engel renkleri?
**Öneri:** Titreşim ve kamera sarsıntısı kapatma ilk sürümde; OD-07 görsel dili renk dışında **biçimle** de ayrışmalı. OD-26'da bölünmüş ekran seçilirse, bölgelerin yer değiştirmesi (sol el modu) önerilir.
**Karar:** ⏳

### OD-16 — Müzik
**Soru:** Müzik nasıl ve nereden sağlanacak? Ritimle senkron mu?
**Öneri:** Dünya başına bir müzik teması, lisansı ticari kullanıma uygun kaynaklardan veya özel üretim. Ritim senkronu ilk sürüm için önerilmez (karmaşıklık).
**Karar:** ⏳

### OD-20 — Bulut kayıt / Google Play Games
**Öneri:** İlk sürümde yalnızca yerel kayıt. Bulut kayıt ileride; yeni bağımlılık gerektirdiği için ayrıca onaylanmalı.
**Karar:** ⏳

### OD-22 — Hikâye
**Soru:** Koji'nin bir hikâyesi / motivasyonu olacak mı?
**Öneri:** Hafif bir çerçeve hikâye (dünya geçişlerinde 1–2 görsellik kısa anlatım) yeterli; oynanışı yavaşlatmamalı.
**Karar:** ⏳

### OD-25 — iOS derleme ortamı
**Soru:** iOS sürümü için Mac nasıl sağlanacak (kendi Mac, bulut derleme servisi vb.)?
**Not:** Unity iOS derlemesi Xcode gerektirir; Xcode yalnızca macOS'ta çalışır. Ücretli Apple Developer Program üyeliği de gerekir.
**Karar:** ⏳

---

## Karar kaydı

| Tarih | Kod | Karar | Onaylayan |
|---|---|---|---|
| 2026-12-22 | OD-01 (kısmen) | İlk dokunuş anında zıplama; ilk dokunuş geciktirilmez; havada ikinci dokunuş + Takla açık = takla; Takla açık değilse özel hareket yok. Saldırı girdisi açık. | PARANAKS (ürün sahibi) |
| 2026-12-22 | OD-02 | Zıplama yüksekliği sabit; ilk prototipte basılı tutmayla değişken yükseklik yok. | PARANAKS (ürün sahibi) |
| 2026-12-22 | OD-08 (kısmen) | Bölüm içinde koşu hızı sabit; dünyalar ilerledikçe temel hız artabilir; zorluk engel düzeni ve zamanlamayla da artırılır. | PARANAKS (ürün sahibi) |
| 2026-12-22 | OD-12 (kısmen) | "Endless Arcade" kaldırıldı; tür: 2D Stylish Action Platformer / Level-Based Runner; bölüm bazlı; "One Tap. One More Run." kesin slogan değil. | PARANAKS (ürün sahibi) |
| 2026-12-22 | OD-03 (kısmen) | İlk bölümler ~45–90 sn, sonra 2–4 dk'ya kadar; checkpoint kesinlikle yok; tek ölüm bütün bölümü yeniden başlatır. | PARANAKS (ürün sahibi) |
| 2026-12-22 | OD-17 (kısmen) | Hedef cihazlarda 60 FPS; mobil performans öncelikli. | PARANAKS (ürün sahibi) |
| 2026-12-22 | Mimari | Modüler mimari prensip olarak kabul edildi. | PARANAKS (ürün sahibi) |
| 2026-12-22 | OD-27 | Hareket motoru hibrit yaklaşımla: Dynamic gövde, hız/zıplama/yerçekimi kodda, çarpışma Unity'de. | PARANAKS (ürün sahibi) |
| 2026-12-22 | OD-17 | Ana test cihazı Samsung Galaxy Tab S9 FE; hedef 60 FPS; dokunmatik gecikme, yatay düzen ve ekran oranları bu cihazda test edilir; telefonlarda da rahat oynanan responsive ekran/kontrol tasarımı. | PARANAKS (ürün sahibi) |
| 2026-12-22 | Yeni mekanik | Yerde Takla (Ground Roll): aşağı kaydırma, alçak engel/yatay tuzak altından geçiş, küçülen çarpışma alanı, 3 animasyon aşaması, koşu kesilmez, skor/komboya katkı, atkı/bandana dahil. Ayrıntılar OD-28…OD-31. | PARANAKS (ürün sahibi) |
| 2026-12-23 | Faz 03 kapanışı | Galaxy Tab S9 FE testinde otomatik koşu, zıplama hissi ve Yerde Takla başarılı bulundu; genel hareket hissi onaylandı. OD-26 ve OD-28…OD-31 açık kalır (prototipteki değerler yalnızca varsayılan öneridir). | PARANAKS (ürün sahibi) |
| 2026-12-23 | Animasyon hissi | Faz 03 prototipindeki iniş squash & stretch yaklaşımı gerçek Koji animasyonlarında korunur (`ANIMATION_AND_FEEL.md` §3.5). OD-15 (üretim yöntemi) açık kalır. | PARANAKS (ürün sahibi) |
| 2026-12-23 | Yol haritası | Faz 04 "Sunum katmanı ve animasyon altyapısı" onaylandı; sıralama değişti (eski Faz 04–14 → Faz 05–15). Son sanat Faz 12'de kalır. | PARANAKS (ürün sahibi) |
| 2026-12-23 | OD-15 (kısmen) | Maket karakterde parçalı yapı; prototipte Animator tabanlı altyapı; atkı prosedürel zincir (6–10 nokta, tek uzun kuyruk, basit sistem, gerçekçi kumaş simülasyonu yok); kafa bandının kısa sarkan uçları atkıdan bağımsız ve daha küçük hareketle. Nihai animasyon tekniği ve görsel üreticisi açık. | PARANAKS (ürün sahibi) |
| 2026-12-23 | Koji ana referansı | `Docs/ArtReferences/Koji/Design/koji-master-reference.png` ana karakter referansı (MASTER CHARACTER REFERENCE) olarak kabul edildi; üretim sprite'ı değildir. Korunacak özellikler: lacivert/siyah kıyafet, sivri dağınık koyu saç, turuncu kafa bandı ve özgün beyaz sembol, kararlı gözler, turuncu/kırmızı uzun atkı, turuncu detaylı kemer ve aksesuarlar, Stylized Cartoon Action tarzı. | PARANAKS (ürün sahibi) |
| 2026-12-23 | OD-15 (kısmen) | İri kafa oranı (~2,5–3 baş boyu) korunur; arkadaki büyük turuncu parça atkıdır, kafa bandında ayrıca iki kısa turuncu uç vardır, ikisi bağımsız hareket eder; kemikli parçalı 2D rig + gerektiğinde alternatif sprite; atkı prosedürel kalır; görseller ürün sahibi (ChatGPT ile), Unity entegrasyonu/rig/animasyon/optimizasyon teknik lider; sembol değiştirilmez, kaynak dosyadan kilitli katman. Yöntem ilk koşu pozu denemesinden sonra yeniden değerlendirilebilir. Palet ve çizim standartları öneri olarak kalır (OD-32). | PARANAKS (ürün sahibi) |
| 2026-12-23 | OD-15 / OD-32 (ek notlar) | Palette ana referans esas alınır, HEX değerleri öneri olarak kalır; atkı ince ip/şerit gibi görünmez, geniş ve doğal dalgalanan kumaş formundadır; iki kısa turuncu bant ucu atkıdan bağımsız hareket eder; 4 karelik koşu döngüsü yalnızca teknik doğrulama içindir, nihai animasyonda daha fazla kare kullanılabilir; alın sembolü orijinal kaynak dosyadan birebir alınır, şekli, oranları ve çizgileri değişmez. | PARANAKS (ürün sahibi) |
| 2026-12-23 | OD-15 / OD-32 (Concept v1) | Character Concept v1 gerçek görünüm ve koşu için ana görsel referans kabul edildi (öncelik: master → Concept v1 → orijinal sembol). Rig nötr hafif A-pose üzerine kurulur; ilk deneme yalnızca koşu rig altyapısı + 4 karelik teknik animasyon, ayrı test sahnesinde. Sembol: yalnızca renk krem-beyaza çevrilir, orijinal korunur; taşıma/döndürme/orantılı ölçek serbest, eğme/bükme/perspektif/orantısız ölçek yasak. Palet: master ana kaynak, Concept v1 tonları alternatif; HEX kilitlenmez. | PARANAKS (ürün sahibi) |
| 2026-12-23 | OD-15 (A-pose referansı) | `Docs/ArtReferences/Koji/_Archive/koji-apose-base_v001.png` rig ve animasyon üretimi için A-pose referansı olarak kabul edildi; tasarım ve poz bu görselden alınır, görsel yeniden üretilmez veya tek parça sprite olarak kullanılmaz. Rig bölge adları ürün sahibinin listesine göre (`Head`, `Torso`, `UpperArm_L/R`, `Forearm_L/R`, `Hand_L/R`, `Thigh_L/R`, `Shin_L/R`, `Foot_L/R`, `Hair`, `Headband`, `Scarf`); atkı gövdeden bağımsız ve prosedürel. Pivot koordinatları ve katman listesi `ART_PIPELINE.md` §3.6 ve §9 (öneri). | PARANAKS (ürün sahibi) |
| 2026-12-23 | OD-15 (A-pose netleştirme) | Yakın taraf (`Foot_R`) ayakkabının burnu sağa bakacak şekilde aynalanmadan, ışık ve gölge yönü korunarak yeniden çizilir. A-pose tanımı: kollar omuzdan yataydan 30–45° aşağı, dirsekler yalnızca hafif kırık. Alfa değerleri otomatik 255'e çevrilmez; kenar yumuşatması ve orijinal saydamlık korunur. Koordinat sistemleri ve dönüşüm formülleri `ART_PIPELINE.md` §9.2'de. Mevcut referansta kol açılarının düzeltilmesi (parçaların eklem etrafında döndürülmesi) ⏳ onay bekliyor. | PARANAKS (ürün sahibi) |
| 2026-12-23 | OD-15 (A-pose kol düzeltmesi) | Kollar A-pose standardına getirilir, yalnızca katmanlı üretim dosyasında (orijinal PNG değişmez): sağ üst kol 38° korunur, sağ ön kol + el dirsek etrafında ≈ 17° (onaylanan 15–20°) açılır; sol kol bütün olarak omuz etrafında ≈ 10° kaldırılır, sol dirsek 7° korunur. Boşluk, örtüşme ve eksik alanlar tamamlanır; silüet ve sol üst ışık yönü korunur. Hedef açılar, koordinatlar ve doğrulama yöntemi `ART_PIPELINE.md` §9.1.2 ve §9.3. | PARANAKS (ürün sahibi) |
| 2026-12-23 | OD-15 (A-pose kol düzeltmesi uygulandı) | Teknik plan ve hedef açılar onaylandı; düzeltmeyi teknik lider uyguladı. Sonuç PSD/PSB değil, çalışma kopyasıdır: `ArtSource/Koji/_Archive/APose/Work/koji-apose-armfix_v001/` (tam tuval PNG katmanları + gizli `_Work/`). Kontrol görseli: `ArtSource/Koji/_Archive/APose/Checks/koji-apose-armfix-check_v001.png`. Ölçülen değerler: sağ üst kol 38,2°, sağ dirsek 10,1°; sol üst kol 43,7°, sol dirsek 6,5°; tümü kabul aralığında. Orijinal PNG değişmedi. Katmanlı üretim dosyası ve Unity entegrasyonu ⏳ ayrı onay bekliyor. Ayrıntılar `ART_PIPELINE.md` §9.1.3. | PARANAKS (ürün sahibi) |
| 2026-12-23 | OD-15 (katmanlı üretim dosyası) | Kol düzeltmesinin genel pozu ve açıları onaylandı. Teknik lider onaylı çalışma kopyasından `ArtSource/Koji/_Archive/APose/koji-apose_v001.psd` dosyasını hazırladı: 21 katman, 7 grup, gizli `_Alt`/`_Work`/`_Guide`/`_Reference`; `HeadbandSymbol` boş ve kilitli yer tutucu. Orijinal PNG değişmedi. ⏳ Karar bekleyenler: §3.6 ile §10 arasındaki iki sıra uyumsuzluğu (Scarf/Head, Torso/Leg_R), `Foot_R` yeniden çizimi, sol omuz kapağı rötuşu. Unity entegrasyonu yapılmadı. Ayrıntılar `ART_PIPELINE.md` §9.6.1. | PARANAKS (ürün sahibi) |
| 2026-12-23 | OD-15 (revizyon: kare kare animasyon) | Koji'nin animasyon sistemi tamamen **kare kare sprite animasyonu** olur (Animator + SpriteRenderer; Run, Jump = Rise/Apex/Fall, Flip, GroundRoll, Slash, Land). Skeletal rig ana yöntem değildir. Kararlar: (1) Flip ve GroundRoll dönüşleri karelerde çizilir, kodla döndürme kullanılmaz; fizik ve mesafe mevcut sistemde kalır. (2) Squash & stretch tek sprite üzerinde kodla, destekleyici efekt olarak korunur. (3) Atkı ve kafa bandı uçları karelerde çizilir; `ClothChain` karakterde kullanılmaz, kod silinmez. (4) Jump üç alt durum: Rise, Apex, Fall. (5) Başlangıç standardı 656 × 600 px, 282,5 PPU; cihaz testinde yeniden değerlendirilir. Ek: atlas kapasitesi gerçek kare boyutuyla hesaplanır (gerekirse çok atlas), ortak tuval/pivot/ölçek, Flip ve GroundRoll için ayrı görsel dönüş merkezi, animasyon fizik ve çarpışmayı değiştirmez, Animation Event yalnızca görsel efekt, 55 test korunur ve genişletilir. G1–G5 geçiş planı onaylandı; G1 (dokümanlar) yapıldı, G2 ayrı onay bekliyor. Önceki rig kararları ve `koji-apose_v001.psd` üzerindeki açık işler arşivlendi; PSD model sayfası olarak korunur. Ayrıntılar `ART_PIPELINE.md` §7 ve §11. | PARANAKS (ürün sahibi) |
| 2026-12-24 | OD-15 (profil rig oyunda) | Profil parça sayfası ve nötr poz geldi. Ürün sahibi kararıyla bilek ve ayak bileği birleşik parçalardan kesildi. `Koji_Profile_v001.psd` (21 katman) üretildi, 35 kemikli rig kuruldu, Run / Jump (Rise, Apex, Fall, Land) / Flip / GroundRoll / Dead klipleri üretildi. Rig Koji Game.unity'de varsayılan görsel oldu, Phase 03 değişmedi. Testler: EditMode 50 (46 geçti, 4 atlandı), PlayMode 62 (57 geçti, 5 atlandı). Ayrıntılar `ART_PIPELINE.md` §9.12.2. | PARANAKS (ürün sahibi) |
| 2026-12-24 | OD-15 (rig bakış açısı) | R1 içe aktarma testi geçti (35 kemik, 20 Sprite Skin, 14 eklemin 12'si boşluksuz). A-pose 3/4 açılı, Run v2 profil olduğu için rig karakteri **sağa bakan profil** görünümde yeniden çizilir. A-pose PSD korunur. R2 şartnamesi `ART_PIPELINE.md` §9.12. | PARANAKS (ürün sahibi) |
| 2026-12-23 | OD-15 (revizyon 2: skeletal rig) | Kare kare yöntem solo üretimde fazla zaman aldığı için 2D skeletal rig sistemine dönüldü (2D Animation + PSD Importer). Gövde rig; saç kontrollü ikincil hareket; atkı ve bant uçları ayrı kemik zincirleri; fizik/hareket/çarpışma bağımsız; Flip ve GroundRoll rig animasyonu (`Spin` kemiği); squash & stretch korunur; state resolver korunur. Esas tasarım yeni Run kareleri (gümüş bilek koruyucu, sırtta kın). Kafa bandı sembolü kaldırıldı (düz turuncu). Kare kare çalışmalar silinmez. Geçiş R0–R5, her aşama ayrı onayla. |
