# KOJI KAZE — Open Design Decisions

**Belge sürümü:** Foundation v1.1 (taslak) · **Son güncelleme:** 2026-12-22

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
| OD-15 | Sanat ve animasyon üretim yöntemi (atkı, kafa bandı dahil) | 🟠 | ⏳ | ANIMATION_AND_FEEL |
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
- Tablet orta-üst segment bir cihaz. Yayından önce (Faz 13) en az bir orta segment telefonda da performans ve kontrol testi yapılması önerilir.
**Not:** Desteklenecek en düşük cihaz özelliği (alt sınır) için ayrı bir karar verilmedi; Faz 13 testlerinde ölçülerek önerilecek.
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
Değerler Faz 06 prototipinde cihazda ayarlanır.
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
**Öneri:** Zorluk zirvesini bölümün sonuna değil ~%60–75'ine koymak; ilerleme yüzdesi göstergesi; ezberlenebilir (rastgele olmayan) tasarım. Skor kaydı olmayan bir "Alıştırma modu" ise Faz 10 test sonuçlarına göre ayrıca konuşulabilir; bu checkpoint değildir ama ayrı bir tasarım kararı gerektirir.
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
**Öneri:** Karakter için kemik animasyonu (2D Animation + PSD Importer, projede mevcut); hızlı hareketlerde (takla, yerde takla) birkaç smear çizimi. Atkı (ve varsa kafa bandı uçları) için prosedürel zincir. Ayrıntılar `ANIMATION_AND_FEEL.md` §3.6, §4 ve §10.
**Karar:** ⏳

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
**Öneri:** Mağaza hazırlığına (Faz 13) kadar beklemek. "One More Run" çekirdeği checkpoint'siz yeniden deneme hissine hâlâ uygun; bir seçenek olarak tutulabilir.
**Karar:** 🟡

### OD-05 — Dünya kilidi skor eşiği
**Soru:** Minimum toplam skor kaç olacak, nasıl hesaplanacak?
**Öneri:** Dünya toplamı = o dünyadaki bölümlerin en iyi skorlarının toplamı. Eşik Faz 10 testlerinden sonra, "güvenli yoldan bitiren oyuncunun biraz üzeri" olarak belirlenir.
**Karar:** ⏳

### OD-09 — Skor dışı değerlendirme
**Soru:** Liderlik tablosu, başarımlar (achievements), skor rozetleri olacak mı?
**Kesin olan:** Yıldız sistemi şimdilik yok; ana değerlendirme toplam skor.
**Öneri:** İlk sürümde yalnızca yerel en iyi skor. Online liderlik tablosu sonraya.
**Karar:** ⏳

### OD-10 — Para kazanma modeli
**Soru:** Oyun ücretsiz mi (reklam/IAP), ücretli mi?
**Not:** Brief'te geçmiyor. Mimariyi etkilemesi düşük, ama yeniden deneme akışını (OD-13) ve oyuncu deneyimini etkileyebilir.
**Öneri:** Oynanış kilitlendikten sonra (Faz 10 civarı) konuşmak. Hangi model seçilirse seçilsin ölüm sonrası anında deneme korunmalı.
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
