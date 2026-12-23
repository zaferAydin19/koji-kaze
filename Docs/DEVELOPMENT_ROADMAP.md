# KOJI KAZE — Development Roadmap

**Belge sürümü:** Foundation v1.1 (taslak) · **Son güncelleme:** 2026-12-23
Etiketler: ✅ KESİN · 💡 ÖNERİ · ❓ AÇIK (bkz. `OPEN_DESIGN_DECISIONS.md`)

---

## Çalışma kuralları

✅ **KESİN**
- Proje küçük ve kontrollü adımlarla geliştirilir.
- **Ürün sahibinin onayı olmadan bir sonraki faza geçilmez.**
- Önce oynanış, sonra görsel zenginlik.
- Her aşamada test edilebilir küçük teslimatlar.
- Gereksiz paket veya bağımlılık eklenmez.
- Git commit ve uzak depo (GitHub) işlemleri yalnızca ürün sahibinin onayıyla yapılır.

💡 **ÖNERİ — her fazın sonunda:**
1. Faz raporu (ne yapıldı, nasıl test edildi, bilinen sorunlar).
2. Ürün sahibinin Editor'da (gerektiğinde Android cihazda) kendi testi.
3. Onaydan sonra Git commit.
4. İlgili tasarım belgelerinin güncellenmesi.

---

## Yol haritası

Süreler tahmini değildir; her faz "çıkış kriteri" sağlanınca biter.

### ✅ Faz 01 — Geliştirme ortamı *(tamamlandı)*
Unity 6000.7.1f1 LTS, Android araçları, Universal 2D projesi, klasör yapısı, Git + LFS, ilk commit'ler.

### ✅ Faz 02 — Tasarım temeli *(tamamlandı)*
- `Docs/` altındaki altı belge (Foundation v1.1).
- **Çıkış kriteri:** Ürün sahibi belgeleri onaylar; Faz 03 öncesi kritik açık kararlar verilir (aşağıya bakın).

### ✅ Faz 03 — Hareket prototipi (graybox) *(tamamlandı — 2026-12-23)*
Basit kutu ve şekillerle, sanat olmadan:
- Otomatik koşu (bölüm içinde sabit hız), dokunuşla **anında** sabit yükseklikte zıplama, yerçekimi, iniş.
- Hareket motoru **hibrit yaklaşımla** (✅ OD-27) ve küçük bir arayüzün arkasında; doğrulama kriterlerinin ölçümü (`GAMEPLAY_SYSTEMS.md` §3.1).
- Kamera ve ekran düzeninin 16:10, 20:9 ve 4:3 oranlarında Editor'da kontrolü (`ANIMATION_AND_FEEL.md` §6.1).
- Girdi katmanı, ileride kaydırma girdilerini (OD-26) ekleyebilecek şekilde kurulur; bu fazda yalnızca dokunuş kullanılır.
- Input buffer + coyote time.
- Kamera takibi.
- Düz bir test parkuru.
- Hareket ayarlarının Editor'da canlı değiştirilebilmesi.
- **İlk Android cihaz testi** (APK kurulumu) ana test cihazı **Samsung Galaxy Tab S9 FE** üzerinde: dokunmatik gecikme, FPS, yatay ekran düzeni.
- **Çıkış kriteri:** Cihazda kararlı 60 FPS; zıplama "anında ve güvenilir" hissettiriyor (ürün sahibi onayı).

**Faz 03 kapanış kaydı (2026-12-23)**

Teslimat (plandan fazlası dahil): otomatik koşu, anında zıplama, coyote time ve girdi tamponu, havada takla (Flip), Yerde Takla (Ground Roll, OD-28…OD-31 önerilen varsayılanlarla, ayarlanabilir), OD-26 için iki girdi stratejisi (A ve B, çalışırken değiştirilebilir), dikenler, alçak engeller, tünel, çukur, duvar çarpması, ölümde baştan başlama, bitiş çizgisi, kamera takibi, ölçüm paneli (FPS, en kötü kare), Android APK derleme menüsü. Böylece Faz 04 ve Faz 06'nın graybox kısımlarının bir bölümü de prototip düzeyinde karşılandı; yol haritasının bu fazlara göre yeniden düzenlenmesi ürün sahibinin onayına bağlıdır.

Otomatik testler: 35/35 başarılı (EditMode 17, PlayMode 18). Ölçümler: 50 zıplamada tepe yüksekliği farkı %0,00; gerçek tepe 2,50 birim (ayardaki hedef 2,6); hava süresi 0,75 sn; bir yerde takla 4,1 birim; test parkuru otomatik girdiyle ölümsüz 18,9 sn'de bitti.

Ürün sahibinin Galaxy Tab S9 FE testi (2026-12-23) — **genel hareket hissi onaylandı:**
- Otomatik koşu: başarılı.
- Zıplama hissi: başarılı.
- Yerde Takla (Ground Roll): başarılı.
- İnişteki squash & stretch özellikle beğenildi; bu yaklaşım gerçek Koji animasyonlarında korunacak (bkz. `ANIMATION_AND_FEEL.md` §3.5).

Bu testte ayrıca raporlanmayanlar (sonraki fazlarda ölçülecek): cihazdaki FPS ve en kötü kare süresi değerleri, OD-26 A/B stratejilerinin karşılaştırması, havada taklanın hissi.

### 🔄 Faz 04 — Sunum katmanı ve animasyon altyapısı *(şu an — 2026-12-23'te onaylandı)*
Yol haritası sırası ürün sahibinin onayıyla değiştirildi (2026-12-23): eski Faz 08'in squash & stretch ve atkı prototipi maddeleri ile eski Faz 11'in teknik altyapı kısmı (karakter hiyerarşisi, Animator hattı, parallax) öne alındı. **Son sanat (gerçek Koji çizimi, Bamboo Forest son görselleri) Faz 12'de kalır.**
- Animasyon yürütücüsü: Koji'nin oyun durumlarını (koşu, yükselme, tepe, düşüş, iniş, takla, yerde takla aşamaları, ölüm) Animator durumlarına eşler. Animasyon oyun durumunu yalnızca okur; hareket motoruna, girdiye ve yeteneklere dokunmaz.
- Ayak pivotlu squash & stretch katmanı: iniş davranışı Faz 03 ile aynı (%15 sıkışma, 0,12 sn geri dönüş).
- Parçalı **maket Koji** (son sanat değil; doğru oranlar, lacivert/siyah kıyafet, turuncu atkı, kafa bandı, gözler).
- Prosedürel atkı (tek uzun kuyruk, 6–10 nokta) ve kafa bandının kısa sarkan uçları (atkıdan bağımsız, daha küçük hareket). *(Maket için. Gerçek Koji'de atkı ve bant uçları kemik zincirleridir ve aynı zincir mantığıyla sürülür — OD-15 revizyon 2, 2026-12-23.)*
- 3–4 katmanlı parallax arka plan sistemi, yer tutucu katmanlarla; 16:10, 20:9 ve 4:3 oranlarında test.
- Kutu görseli ile maket arasında geçiş (karşılaştırma için).
- Karakter ve arka plan çizim şartnamesi: `ART_PIPELINE.md`.
- **Kapsam dışı:** Gerçek Koji'nin nihai çizimi, Bamboo Forest son görsel tasarımı, kılıç/saldırı/kombo, ses, parçacık efektleri, nihai arayüz.
- **Çıkış kriteri:** Animasyon hiçbir koşulda hareketin fiziksel başlangıcını geciktirmiyor (otomatik test); önceki 35 testin tamamı geçiyor; Galaxy Tab S9 FE'de performans ölçülüyor (60 FPS hedefi); ürün sahibi maketi cihazda deneyip hissin kutu prototipinden geri gitmediğini onaylıyor.

### 💡 Faz 05 — Engeller, ölüm ve yeniden deneme *(eski Faz 04; graybox kısmının çoğu Faz 03'te yapıldı)*
- Ölümcül engel türleri (diken, çukur) — graybox. *(Faz 03'te prototip düzeyinde var.)*
- Adil çarpışma alanları.
- Ölüm → anında yeniden başlama akışı. *(Faz 03'te prototip düzeyinde var.)*
- Bölüm başlangıcı ve bitişi, ilerleme yüzdesi.
- **Çıkış kriteri:** Ölümden yeniden oynamaya geçiş ≤ 1,5 sn; 60–90 sn'lik bir test bölümü baştan sona oynanabiliyor.

### 💡 Faz 06 — Olay, skor ve kombo temeli
- Gameplay olay sistemi.
- Skor ve kombo sistemleri (olayları dinleyen bağımsız modüller).
- Near-miss / "son anda sıyırma" algılama.
- Basit HUD: skor, kombo, çarpan.
- Skor/kombo kuralları için birim testleri.
- **Çıkış kriteri:** Puan tablosu ve kombo kuralları test bölümünde doğru çalışıyor; birim testleri geçiyor.

### 💡 Faz 07 — Yetenek altyapısı + Takla + Yerde Takla *(eski Faz 06; iki yeteneğin graybox prototipi Faz 03'te yapıldı)*
- Yetenek modül yapısı ve ilerleme verisi (hangi yetenek açık).
- **Takla (Flip):** havada ikinci dokunuş (✅ OD-01).
- **Yerde Takla (Ground Roll):** aşağı kaydırma, çarpışma alanı küçültme, tavan kontrolü, alçak engel ve yatay tuzak graybox'ları. Öncesinde OD-26, OD-28…OD-31 kararları gerekir.
- Dokunuş/kaydırma ayrımının (OD-26) Android cihazda testi.
- **Çıkış kriteri:** İki yetenek de mevcut zıplama koduna dokunmadan yeni modüller olarak eklenmiş, açılıp kapatılabiliyor. Cihazda aşağı kaydırma yanlışlıkla zıplama üretmiyor veya üretse bile seçilen kurala göre doğru davranıyor.

### 💡 Faz 08 — Kılıç, kesme ve parçalanma *(eski Faz 07)*
- Kılıç kesmesi, havada kesme, (opsiyonel) zincirleme kesme.
- Kesilebilir nesne altyapısı, önceden bölünmüş parçalarla parçalanma.
- Kılıç izi, temel hit-stop.
- **Çıkış kriteri:** Kesme girdisi zıplamayla karışmıyor; kesme tatmin edici hissettiriyor (ürün sahibi onayı).

### 💡 Faz 09 — Oyun hissi turu 1 *(hareket kilidi; eski Faz 08)*
- İniş tozu, parçacıklar, temel ses efektleri, haptic.
- Squash & stretch ince ayarı (altyapısı Faz 04'te kuruldu). Atkı ve bant ucu zincirlerinin, saç yayının ince ayarı (OD-15 revizyon 2; R3–R4).
- Hareket değerlerinin son ayarı.
- **Çıkış kriteri:** **Hareket değerleri kilitlenir.** Bölüm üretimi bu değerlere göre yapılacağı için bu faz sonrasında hareket fiziği büyük ölçüde değiştirilmez.

### 💡 Faz 10 — Oyun akışı ve kayıt *(eski Faz 09)*
- Ana menü, dünya/bölüm seçimi, sonuç ekranı, duraklatma, ayarlar (ses, titreşim, kamera sarsıntısı).
- Yerel kayıt: en iyi skorlar, açılan bölümler/dünyalar/yetenekler.
- Dünya kilidi kuralı.
- **Çıkış kriteri:** Uygulama kapatılıp açıldığında ilerleme korunuyor; dünya kilidi doğru çalışıyor.

### 💡 Faz 11 — Dünya 1 graybox (10 bölüm) + ilk oyun testi *(eski Faz 10)*
- Bamboo Forest'ın 10 bölümü, sanat olmadan.
- Yetenek öğretim bölümleri.
- Dış oyuncularla ilk test (birkaç kişi): bölüm süreleri, ölüm noktaları, zorluk.
- **Çıkış kriteri:** Bölüm süreleri ve dünya kilit eşiği gerçek verilerle belirlenir (OD-03, OD-05).

### 💡 Faz 12 — Görsel üretim + gerçek Koji *(eski Faz 11; teknik altyapı Faz 04'te kuruldu)*
- Koji'nin nihai karakter tasarımı ve çizimi, `ART_PIPELINE.md` şartnamesine göre.
- ✅ Animasyon tekniği: **2D skeletal rig** (OD-15 revizyon 2, 2026-12-23). Geçiş R0–R5 aşamalarıyla, her biri ayrı onayla (`ART_PIPELINE.md` §7): R0 dokümanlar · R1 PSD içe aktarma testi (kopya, ayrı test klasörü) · R2 sanat düzeltmeleri (ürün sahibi) · R3 rig modu ve ikincil hareket · R4 klipler ve cihaz testi · R5 Slash ve `Game.unity`'ye geçiş. Animasyon yürütücüsü, state resolver ve squash & stretch katmanı korunur. Kare kare çalışmalar (G2 test sahnesi, araçlar, testler, Run taslakları) silinmez.
- 📦 ~~Animasyon tekniği: **kare kare sprite animasyonu** (OD-15 revizyonu, 2026-12-23).~~ Geçiş G1–G5 aşamalarıyla yapılır (`ART_PIPELINE.md` §7 ve §11): G1 dokümanlar · G2 yer tutucu karelerle altyapı (ayrı test sahnesi) · G3 ilk gerçek klip (Run) ve cihaz testi · G4 diğer klipler · G5 `Game.unity`'ye geçiş. G2–G4 bu fazı beklemeden, her biri ayrı onayla yapılabilir. Faz 04'teki animasyon yürütücüsü (durum seçimi, aynı karede oynatma) ve squash & stretch katmanı korunur. (📦 Bu madde revizyon 1'e aittir; G1 ve G2 tamamlandı, G3 taslak aşamasında durduruldu.)
- Bamboo Forest görsel seti (arka plan, platformlar, engeller, kesilebilirler).
- Sprite Atlas ve performans kontrolü.
- **Çıkış kriteri:** Dünya 1 tamamen görselleştirilmiş, cihazda 60 FPS.

### 💡 Faz 13 — Dünya 2 ve Dünya 3 *(eski Faz 12)*
- Silent Village ve Shadow Temple: yeni yetenekler, mekanikler, 20 bölüm.
- Her dünya kendi içinde graybox → test → görsel sırasıyla.

### 💡 Faz 14 — Cila ve yayına hazırlık (Android) *(eski Faz 13)*
- Müzik, son ses tasarımı, son efekt turu.
- Performans optimizasyonu, farklı cihazlarda test: en az bir orta segment Android telefonda 60 FPS ve kontrol rahatlığı (öneri); desteklenecek en düşük cihaz özelliğinin önerilmesi.
- Uygulama ikonu, açılış ekranı, mağaza görselleri.
- İmza anahtarı (keystore) oluşturma ve güvenli yedekleme, AAB derleme.
- Google Play Console: dahili test → kapalı test.
- **Not:** Google Play geliştirici hesabı ve mağaza işlemlerini ürün sahibi yapar.

### 💡 Faz 15 — iOS *(eski Faz 14)*
- iOS derlemesi için Mac + Xcode gerekir (❓ OD-25).

---

## Faz 03'ten önce verilmesi gereken kararlar

Bu kararlar olmadan hareket prototipine başlamak, sonradan yeniden yazma riski taşır:

| Kod | Konu | Durum |
|---|---|---|
| **OD-01** | Kontrol şeması (zıplama + takla girdisi) | ✅ Zıplama/takla kararı verildi (saldırı girdisi Faz 08'den önce) |
| **OD-02** | Zıplama modeli | ✅ Sabit yükseklik |
| **OD-08** | Koşu hızı davranışı | ✅ Bölüm içinde sabit (dünya içi bölümler arası fark sonra) |
| **OD-17** | Test cihazı ve FPS | ✅ Galaxy Tab S9 FE, 60 FPS, telefonlara da uyumlu responsive tasarım |
| **OD-27** | Hareket motorunun fizik yaklaşımı | ✅ Hibrit |

**Faz 03 öncesi kritik kararların hepsi verildi.** Faz 03 tamamlandı (2026-12-23); Faz 04 onaylandı ve başladı (2026-12-23).

Faz 04 için verilen kararlar (2026-12-23): OD-15'in prototip kısmı (parçalı maket, Animator tabanlı prototip altyapısı, prosedürel atkı, kafa bandının kısa sarkan uçları). ~~Gerçek Koji'nin nihai animasyon tekniği açık kalır (Faz 12 öncesi).~~ ~~Nihai teknik 2026-12-23'te kesinleşti: kare kare sprite animasyonu (OD-15 revizyonu).~~ Geçerli teknik (revizyon 2, 2026-12-23): 2D skeletal rig.

Faz 07'den önce: **OD-04, OD-26, OD-28, OD-29, OD-30, OD-31.** Diğer açık kararlar ilgili fazdan önce ele alınabilir.

---

## Riskler

| Risk | Etki | Önlem (öneri) |
|---|---|---|
| Kapsam büyümesi (30 bölüm + 7+ yetenek) | Yüksek | Önce Dünya 1'i tamamen bitirmek; Dünya 2–3 kapsamını Faz 11 test sonuçlarına göre yeniden değerlendirmek |
| Checkpoint'siz uzun bölümlerin oyuncuyu yıldırması | Yüksek | Erken oyun testi (Faz 11), bölüm uzunluğunu verilere göre ayarlamak (OD-03) |
| Girdi karmaşıklığı (çok yetenek, az girdi) | Orta | Kontrol şemasını Faz 03/07/08'de cihazda prototiple doğrulamak |
| "Dokunuş anında zıpla" ile kaydırma girdilerinin çakışması | Yüksek | OD-26 kararını cihazda iki seçenekle test ederek vermek; girdi katmanını Faz 03'ten itibaren buna hazır kurmak |
| Hibrit fizik yaklaşımında beklenmeyen davranış (takılma, itilme) | Orta | Motoru küçük bir arayüzün arkasında tutmak; Faz 03 ölçüm kriterleri sağlanmazsa onayınızla kinematik yaklaşıma geçmek (OD-27) |
| Yalnızca tablette test edilip telefonda kontrollerin rahatsız olması | Orta | Fiziksel ölçüyle (mm) tanımlı kontroller; Editor'da 20:9 oran testi; Faz 14'te gerçek telefon testi |
| Görsel üretimin tek kişi için ağır olması | Yüksek | Graybox ile oynanışı önce kilitlemek; görsel üretim hattını Faz 04'te maket karakterle erkenden denemek; yeniden kullanılabilir parçalar |
| Rig parçalarının kalitesi ve A-pose ile yeni Run tasarımı arasındaki farklar (eklem kapakları, gizli bölgeler, oranlar) | Yüksek | Katman kalite kontrolü (`ART_PIPELINE.md` §9.6 adım 7), R1'de aynı ölçekte karşılaştırma ve ±30° eklem testi, farkların ürün sahibine raporlanması |
| 📦 Kare kare animasyonda kareler arası tutarsızlık (revizyon 1 riski; G3'te gerçekleşti) | Yüksek | Ortak tuval/pivot standardı, her teslimde otomatik hizalama kontrol görseli (`ART_PIPELINE.md` §11.7), G3'te tek klip ile erken deneme |
| Kare sayısıyla artan üretim yükü ve doku belleği | Orta | Kare sayılarını klip bazında sınırlamak; atlas kapasitesini gerçek kare boyutuyla hesaplamak (§11.6); cihazda bellek ölçümü |
| Animasyonun kontrolü geciktirmesi | Yüksek | Animator geçişleri yerine durumların doğrudan oynatılması; aynı karede başlamayı kanıtlayan otomatik test (Faz 04) |
| Unity 6.7'nin çok yeni olması (eklenti uyumu) | Düşük–Orta | Ek eklenti ihtiyacını en aza indirmek; reklam/servis eklentilerini gerektiğinde ayrıca doğrulamak |
| C: diskinde az boş alan | Düşük | Tüm Unity verisi D:'de; düzenli kontrol |
