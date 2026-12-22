# KOJI KAZE — Development Roadmap

**Belge sürümü:** Foundation v1.1 (taslak) · **Son güncelleme:** 2026-12-22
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

### 🔄 Faz 02 — Tasarım temeli *(şu an)*
- `Docs/` altındaki altı belge.
- **Çıkış kriteri:** Ürün sahibi belgeleri onaylar; Faz 03 öncesi kritik açık kararlar verilir (aşağıya bakın).

### 💡 Faz 03 — Hareket prototipi (graybox)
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

### 💡 Faz 04 — Engeller, ölüm ve yeniden deneme
- Ölümcül engel türleri (diken, çukur) — graybox.
- Adil çarpışma alanları.
- Ölüm → anında yeniden başlama akışı.
- Bölüm başlangıcı ve bitişi, ilerleme yüzdesi.
- **Çıkış kriteri:** Ölümden yeniden oynamaya geçiş ≤ 1,5 sn; 60–90 sn'lik bir test bölümü baştan sona oynanabiliyor.

### 💡 Faz 05 — Olay, skor ve kombo temeli
- Gameplay olay sistemi.
- Skor ve kombo sistemleri (olayları dinleyen bağımsız modüller).
- Near-miss / "son anda sıyırma" algılama.
- Basit HUD: skor, kombo, çarpan.
- Skor/kombo kuralları için birim testleri.
- **Çıkış kriteri:** Puan tablosu ve kombo kuralları test bölümünde doğru çalışıyor; birim testleri geçiyor.

### 💡 Faz 06 — Yetenek altyapısı + Takla + Yerde Takla
- Yetenek modül yapısı ve ilerleme verisi (hangi yetenek açık).
- **Takla (Flip):** havada ikinci dokunuş (✅ OD-01).
- **Yerde Takla (Ground Roll):** aşağı kaydırma, çarpışma alanı küçültme, tavan kontrolü, alçak engel ve yatay tuzak graybox'ları. Öncesinde OD-26, OD-28…OD-31 kararları gerekir.
- Dokunuş/kaydırma ayrımının (OD-26) Android cihazda testi.
- **Çıkış kriteri:** İki yetenek de mevcut zıplama koduna dokunmadan yeni modüller olarak eklenmiş, açılıp kapatılabiliyor. Cihazda aşağı kaydırma yanlışlıkla zıplama üretmiyor veya üretse bile seçilen kurala göre doğru davranıyor.

### 💡 Faz 07 — Kılıç, kesme ve parçalanma
- Kılıç kesmesi, havada kesme, (opsiyonel) zincirleme kesme.
- Kesilebilir nesne altyapısı, önceden bölünmüş parçalarla parçalanma.
- Kılıç izi, temel hit-stop.
- **Çıkış kriteri:** Kesme girdisi zıplamayla karışmıyor; kesme tatmin edici hissettiriyor (ürün sahibi onayı).

### 💡 Faz 08 — Oyun hissi turu 1 *(hareket kilidi)*
- Squash & stretch, iniş tozu, parçacıklar, temel ses efektleri, haptic.
- Prosedürel atkı prototipi (graybox karaktere bağlı).
- Hareket değerlerinin son ayarı.
- **Çıkış kriteri:** **Hareket değerleri kilitlenir.** Bölüm üretimi bu değerlere göre yapılacağı için bu faz sonrasında hareket fiziği büyük ölçüde değiştirilmez.

### 💡 Faz 09 — Oyun akışı ve kayıt
- Ana menü, dünya/bölüm seçimi, sonuç ekranı, duraklatma, ayarlar (ses, titreşim, kamera sarsıntısı).
- Yerel kayıt: en iyi skorlar, açılan bölümler/dünyalar/yetenekler.
- Dünya kilidi kuralı.
- **Çıkış kriteri:** Uygulama kapatılıp açıldığında ilerleme korunuyor; dünya kilidi doğru çalışıyor.

### 💡 Faz 10 — Dünya 1 graybox (10 bölüm) + ilk oyun testi
- Bamboo Forest'ın 10 bölümü, sanat olmadan.
- Yetenek öğretim bölümleri.
- Dış oyuncularla ilk test (birkaç kişi): bölüm süreleri, ölüm noktaları, zorluk.
- **Çıkış kriteri:** Bölüm süreleri ve dünya kilit eşiği gerçek verilerle belirlenir (OD-03, OD-05).

### 💡 Faz 11 — Görsel üretim hattı + Koji
- Koji'nin karakter tasarımı, katmanlı çizimi, kemik animasyonları.
- Bamboo Forest görsel seti (arka plan, platformlar, engeller, kesilebilirler).
- Sprite Atlas ve performans kontrolü.
- **Çıkış kriteri:** Dünya 1 tamamen görselleştirilmiş, cihazda 60 FPS.

### 💡 Faz 12 — Dünya 2 ve Dünya 3
- Silent Village ve Shadow Temple: yeni yetenekler, mekanikler, 20 bölüm.
- Her dünya kendi içinde graybox → test → görsel sırasıyla.

### 💡 Faz 13 — Cila ve yayına hazırlık (Android)
- Müzik, son ses tasarımı, son efekt turu.
- Performans optimizasyonu, farklı cihazlarda test: en az bir orta segment Android telefonda 60 FPS ve kontrol rahatlığı (öneri); desteklenecek en düşük cihaz özelliğinin önerilmesi.
- Uygulama ikonu, açılış ekranı, mağaza görselleri.
- İmza anahtarı (keystore) oluşturma ve güvenli yedekleme, AAB derleme.
- Google Play Console: dahili test → kapalı test.
- **Not:** Google Play geliştirici hesabı ve mağaza işlemlerini ürün sahibi yapar.

### 💡 Faz 14 — iOS
- iOS derlemesi için Mac + Xcode gerekir (❓ OD-25).

---

## Faz 03'ten önce verilmesi gereken kararlar

Bu kararlar olmadan hareket prototipine başlamak, sonradan yeniden yazma riski taşır:

| Kod | Konu | Durum |
|---|---|---|
| **OD-01** | Kontrol şeması (zıplama + takla girdisi) | ✅ Zıplama/takla kararı verildi (saldırı girdisi Faz 07'den önce) |
| **OD-02** | Zıplama modeli | ✅ Sabit yükseklik |
| **OD-08** | Koşu hızı davranışı | ✅ Bölüm içinde sabit (dünya içi bölümler arası fark sonra) |
| **OD-17** | Test cihazı ve FPS | ✅ Galaxy Tab S9 FE, 60 FPS, telefonlara da uyumlu responsive tasarım |
| **OD-27** | Hareket motorunun fizik yaklaşımı | ✅ Hibrit |

**Faz 03 öncesi kritik kararların hepsi verildi.** Faz 03'e geçiş ürün sahibinin onayını bekliyor.

Faz 06'dan önce: **OD-04, OD-26, OD-28, OD-29, OD-30, OD-31.** Diğer açık kararlar ilgili fazdan önce ele alınabilir.

---

## Riskler

| Risk | Etki | Önlem (öneri) |
|---|---|---|
| Kapsam büyümesi (30 bölüm + 7+ yetenek) | Yüksek | Önce Dünya 1'i tamamen bitirmek; Dünya 2–3 kapsamını Faz 10 test sonuçlarına göre yeniden değerlendirmek |
| Checkpoint'siz uzun bölümlerin oyuncuyu yıldırması | Yüksek | Erken oyun testi (Faz 10), bölüm uzunluğunu verilere göre ayarlamak (OD-03) |
| Girdi karmaşıklığı (çok yetenek, az girdi) | Orta | Kontrol şemasını Faz 03/06/07'de cihazda prototiple doğrulamak |
| "Dokunuş anında zıpla" ile kaydırma girdilerinin çakışması | Yüksek | OD-26 kararını cihazda iki seçenekle test ederek vermek; girdi katmanını Faz 03'ten itibaren buna hazır kurmak |
| Hibrit fizik yaklaşımında beklenmeyen davranış (takılma, itilme) | Orta | Motoru küçük bir arayüzün arkasında tutmak; Faz 03 ölçüm kriterleri sağlanmazsa onayınızla kinematik yaklaşıma geçmek (OD-27) |
| Yalnızca tablette test edilip telefonda kontrollerin rahatsız olması | Orta | Fiziksel ölçüyle (mm) tanımlı kontroller; Editor'da 20:9 oran testi; Faz 13'te gerçek telefon testi |
| Görsel üretimin tek kişi için ağır olması | Yüksek | Graybox ile oynanışı önce kilitlemek; kemik animasyonu + yeniden kullanılabilir parçalar |
| Unity 6.7'nin çok yeni olması (eklenti uyumu) | Düşük–Orta | Ek eklenti ihtiyacını en aza indirmek; reklam/servis eklentilerini gerektiğinde ayrıca doğrulamak |
| C: diskinde az boş alan | Düşük | Tüm Unity verisi D:'de; düzenli kontrol |
