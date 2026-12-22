# KOJI KAZE — Level Design

**Belge sürümü:** Foundation v1.1 (taslak) · **Son güncelleme:** 2026-12-22
Etiketler: ✅ KESİN · 💡 ÖNERİ · ❓ AÇIK (bkz. `OPEN_DESIGN_DECISIONS.md`)

---

## 1. Kesin çerçeve

✅ **KESİN**
- Bölüm bazlı yapı. Sonsuz koşu değil.
- 3 dünya × 10 bölüm = ilk sürüm için **30 bölüm** hedefi.
  - Dünya 1: **Bamboo Forest**
  - Dünya 2: **Silent Village**
  - Dünya 3: **Shadow Temple**
- Yeni dünya: önceki dünyanın tüm bölümleri tamamlanmış **ve** minimum toplam skora ulaşılmış olmalı.
- **Bölüm uzunluğu:** İlk bölümler yaklaşık **45–90 saniye**. Oyuncu yeni mekaniklere alıştıkça bölümler **2–4 dakikaya** kadar uzayabilir. Gerçek süreler testle ayarlanır.
- **Checkpoint kesinlikle yok.** Tek ölümde bütün bölüm baştan başlar.
- **Koşu hızı bölüm içinde sabittir;** dünyalar ilerledikçe temel hız artabilir.
- Zorluk yalnızca hızla değil, **engel düzeni ve zamanlamayla** da artırılır.
- Her yetenek **önce öğretilir, sonra kullanılır.**
- Oyun zorlayıcıdır ama **adil** olmalıdır.
- Oyuncu önceki bölümlere dönüp skorunu geliştirebilir.

---

## 2. Uzun bölüm + checkpoint yok

Bölüm uzunluğunun kademeli artması ✅ kararlaştırıldı. Bu, gerilimin büyük kısmını çözüyor. Ancak 2–4 dakikalık bölümlerde 3. dakikadaki tek hata oyuncuyu yine en başa döndürür. Bu, "bir daha deneyeyim" hissini ya güçlendirir ya da oyuncuyu yıldırır.

❓ **AÇIK — OD-03 (kalan kısım):** Uzun bölümlerde zorluğun nasıl dengeleneceği.

💡 **ÖNERİ — checkpoint eklemeden riski azaltmanın yolları:**
1. **Zorluk eğrisi bölüm içinde dalgalı olur.** Bölümün sonu en zor yer değildir; zor zirve ~%60–75 civarında, son kısım "zafer koşusu" olur.
2. **Ezberlenebilir tasarım:** Engel dizilimi her denemede aynıdır (rastgelelik yok). Her deneme oyuncuya bir sonrakinde kullanacağı bilgi verir.
3. **İlerleme göstergesi:** Ekranda bölümün yüzde kaçının geçildiği görünür; "%92'deydim!" hissi tekrar deneme motivasyonu yaratır.
4. **Ölüm ekranı yok denecek kadar kısa** (ayrıntı OD-13).

---

## 3. Bölüm tasarım prensipleri

💡 **ÖNERİ — temel ilkeler**

### 3.1 Öğret → Test et → Çeşitlendir → Ustalaş
Her yeni mekanik dört adımda sunulur:
1. **Öğret:** Güvenli ortamda, başarısız olsa bile ölümcül olmayan ilk karşılaşma (ör. kesilmesi gereken bambu, altında boşluk olmadan).
2. **Test et:** Aynı mekanik ölümcül bir bağlamda.
3. **Çeşitlendir:** Mekanik başka bir mekanikle birleşir (zıpla + havada kes).
4. **Ustalaş:** Yüksek skor için mekaniğin zor/riskli kullanımı.

### 3.2 Okunabilirlik
- Koji otomatik ve hızlı koştuğu için oyuncunun **tepki süresi** her zaman yeterli olmalı: ekranın sağ tarafında engel görünür olduktan sonra en az ~0,6–0,8 sn tepki süresi (hıza göre). Bu süre desteklenen **en dar ekran oranına** göre hesaplanır (bkz. `ANIMATION_AND_FEEL.md` §6.1).
- Kamera Koji'yi ekranın **sol üçte birinde** tutar, sağ tarafa daha geniş görüş verir (bkz. `ANIMATION_AND_FEEL.md`).
- **Kör zıplama yok:** Oyuncunun göremediği bir yere zorunlu zıplama tasarlanmaz.
- Oyuncu her engelde **"üstünden mi, altından mı, kesip mi?"** sorusunu engelin görünüşünden anında yanıtlayabilmeli.

### 3.3 Tutarlı görsel dil
- Ölümcül engeller, kesilebilir nesneler, **altından geçilecek alçak engeller**, zararsız dekor ve platformlar **renk/biçim olarak net ayrışır** (OD-07).
- Aynı görünen nesne her yerde aynı davranır. Bir dünyada kesilebilen bambu, başka bir bölümde ölümcül olmaz.

### 3.4 Ritim
- Bölüm, **10–20 saniyelik bölümlerden (segment)** oluşur. Her segmentin bir "fikri" vardır (ör. "alçak tavanlar altında zamanlamalı zıplamalar").
- Segmentler arasında kısa **nefes alanları** (1–3 sn sakin koşu) bulunur.
- Yoğunluk eğrisi: Isınma → Gerilim → Zirve → Nefes → Zirve → Zafer koşusu.
- Koşu hızı bölüm içinde sabit olduğundan ritim **engel aralıklarıyla** kurulur: sık engel = hızlı ritim, seyrek engel = nefes.

### 3.5 Risk / ödül rotaları
- Bazı bölümlerde iki yol olur: **güvenli yol** (bölümü bitirmek kolay, az puan) ve **riskli yol** (zor, kombo/puan fırsatı çok).
- Bu, "Easy to Learn, Hard to Master" hedefini doğrudan bölüm tasarımına taşır: yeni oyuncu güvenli yoldan bitirir, usta oyuncu skor için geri döner.

### 3.6 Adalet kontrol listesi (her bölüm için)
- [ ] Her ölümcül engel önceden görülebiliyor mu?
- [ ] Her zorunlu hareket, o ana kadar öğretilmiş bir yetenekle mi yapılıyor?
- [ ] Engelin çarpışma alanı görselinden büyük değil mi?
- [ ] Her alçak engelin altındaki boşluk, "yerde takla yüksekliği + güvenlik payı"ndan büyük mü? (§4.2)
- [ ] Bölüm, tasarımcı tarafından en az 3 kez arka arkaya hatasız bitirilebildi mi?
- [ ] Yeni bir oyuncu ilk 5 denemede belirgin ilerleme kaydedebiliyor mu?

---

## 4. Yerde Takla (Ground Roll) gerektiren engeller

✅ **KESİN:** Yerde Takla, alçak engellerin ve yatay tuzakların altından geçmeyi sağlar. Her yetenek gibi önce öğretilir, sonra kullanılır.

❓ **AÇIK:** Yerde Takla'nın hangi bölümde öğretileceği (OD-04); süresi ve yüksekliği (OD-28); alçak engelin altındayken bitme davranışı (OD-31).

### 4.1 Engel türleri

💡 **ÖNERİ — temel kategoriler:**

| Tür | Tanım | Oyuncudan beklenen |
|---|---|---|
| **Alçak engel (statik)** | Baş/gövde hizasında duran, altında boşluk olan sabit nesne | Zamanında yerde takla |
| **Yatay tuzak (hareketli/zamanlı)** | Baş hizasında yatay hareket eden veya belirli aralıklarla açılıp kapanan tehlike | Doğru anda yerde takla; bazen beklemeden geçme |
| **Alçak tünel** | Birden fazla yerde takla süresi uzunluğunda alçak tavan | Zincirleme yerde takla veya otomatik uzama (OD-29, OD-31) |
| **Karar engeli** | Hem üstünden zıplanabilen hem altından geçilebilen engel; iki yolun riski/puanı farklı | Oyuncu seçer (risk/ödül) |

### 4.2 Ölçü kuralları

💡 **ÖNERİ**
- Alçak engelin alt kenarı ile zemin arasındaki boşluk ≥ **yerde takla çarpışma yüksekliği + güvenlik payı** (öneri: pay, ayakta boyun ~%15'i).
- Aynı boşluk, **ayakta boydan belirgin şekilde küçük** olmalı. Böylece "takla atmasam da geçerdim mi?" belirsizliği oluşmaz.
- Alçak engelin görünür olmasından yerde taklanın başlatılması gereken son ana kadar en az ~0,6–0,8 sn olmalı (§3.2).
- OD-26'da "A. tüm ekran + dönüştürme" seçilirse, yerde taklayı başlatan kısa "mini sıçrama" sırasında Koji'nin alçak engele çarpmaması için engelin önünde boşluk bırakılır.
- Yerde takla ile bir sonraki zıplama gerektiren engel arasında, yerde takla süresi + tepki payı kadar mesafe bırakılır (öğretme bölümlerinde daha geniş).

### 4.3 Dünyalara göre örnekler

💡 **ÖNERİ** (görsel dil OD-07'ye bağlı):

| Dünya | Alçak engel örnekleri | Yatay tuzak örnekleri |
|---|---|---|
| Bamboo Forest | Devrilmiş, iki kayaya yaslanmış kalın bambu gövdesi; alçak kaya kemeri; yatay uzanan dikenli dallar | Baş hizasında yatay fırlayan sivri bambu kazıkları; sallanan kütük |
| Silent Village | Alçak saçak ve ahşap kirişler; çit üstü yatay direkler; asılı zincirler | Yatay kayan bıçak; aralıklarla açılıp kapanan sürgülü kapı kanatları |
| Shadow Temple | Yıkık sütunların arasında kalan alçak geçitler; düşük taş lentolar | Baş hizasında yatay alev püskürtücüleri; yatay gölge ışınları; kayan duvar bırakan alçak geçitler |

⚠️ **Görsel dil uyarısı:** Silent Village'da **fenerler kesilebilir nesne** olarak önerildi (§5). Alçak engel olarak fener kullanılmamalı; aksi hâlde aynı görünen nesne farklı davranır (§3.3).

### 4.4 Örnek segment fikirleri

💡 **ÖNERİ**
1. **Öğretme:** Uzun düz koşu, ardından ölümcül olmayan alçak bir dal; çarpılırsa Koji sadece sendeler (yalnızca öğretme bölümünde). İkinci karşılaşma ölümcül.
2. **Ritim:** Zıpla → yerde takla → zıpla dizisi; aralıklar her tekrarda biraz kısalır.
3. **Zamanlı tuzak:** Yatay bıçak belirli aralıklarla geçer; oyuncu yerde taklayı bıçağın ritmine göre zamanlar.
4. **Alçak tünel:** Uzun alçak tavan; içinde altından geçilen kesilebilir nesneler (OD-30 kılıç etkileşimine bağlı).
5. **Karar:** Üstünden zıplanırsa havada kesilebilir nesneler (yüksek puan, yüksek risk), altından geçilirse güvenli ama az puan.
6. **Ustalık:** Zıpla → takla → dalış → yerde takla zinciri (OD-30'da dalış kabul edilirse).

---

## 5. Dünya kimlikleri

✅ **KESİN:** Dünyaların isimleri ve sırası.
💡 **ÖNERİ:** Her dünyanın kendine özgü görsel teması **ve** baskın mekaniği olsun. Aşağıdakiler taslaktır.

| | Bamboo Forest | Silent Village | Shadow Temple |
|---|---|---|---|
| Atmosfer | Gün ışığı, yeşil-sarı, canlı, rüzgârda sallanan bambular | Akşam üstü, kiremit çatılar, fenerler, sakinlik içinde gerilim | Gece, karanlık, mor-kırmızı vurgular, gizem |
| Rol | Temel öğrenme dünyası | Akrobasi ve ritim dünyası | Ustalık dünyası |
| Öğretilen ağırlıklı yetenekler | Zıplama, yerde takla, takla, temel kılıç kesmesi | Havada kesme, zincirleme kesme, duvar sıçraması | Özel kombolar, tüm yeteneklerin birleşimi |
| Kesilebilir nesne örnekleri | Bambu gövdeleri, asılı halatlar | Fenerler, bayraklar, ahşap barikatlar | Kâğıt tılsımlar, gölge varlıklar |
| Ölümcül engel örnekleri | Diken tuzakları, keskin bambu kazıkları, çukurlar | Düşen kiremitler, dönen bıçaklar, çatı boşlukları | Alev tuzakları, kayan duvarlar, karanlıkta beliren tuzaklar |
| Alçak engel örnekleri | Devrilmiş bambu, kaya kemeri | Saçaklar, kirişler, yatay bıçaklar | Taş lentolar, yatay alev, gölge ışınları |
| Özel mekanik fikri | Rüzgâr esintisi zıplama yayını hafifçe etkiler | Çatılar arası uzun boşluklar, duvar sıçraması | Kısmi karanlık (ışık alanı içinde görünürlük) |

❓ **AÇIK:** Düşman karakterler olacak mı, olacaksa davranışları (OD-19). Hikâye (OD-22).

---

## 6. Bir dünyanın 10 bölümlük yapısı

💡 **ÖNERİ — şablon:**

| Bölüm | Amaç |
|---|---|
| 1 | Dünyanın teması + önceki yeteneklerin hatırlatılması |
| 2 | **Yeni yetenek A** öğretilir |
| 3 | Yetenek A test edilir |
| 4 | Yetenek A eski yeteneklerle birleşir |
| 5 | Ara zirve: dünyanın ilk zor bölümü |
| 6 | **Yeni yetenek B** öğretilir (veya dünyanın özel mekaniği) |
| 7 | Yetenek B test edilir |
| 8 | A + B birleşimi |
| 9 | Zorluk zirvesi |
| 10 | Dünya finali: tüm dünyanın mekaniklerini kullanan "gösteri" bölümü |

- Bölüm uzunlukları ✅ kararına uygun olarak dünya ve bölüm ilerledikçe artar: Dünya 1'in ilk bölümleri ~45–90 sn; ileri bölümler 2–4 dk'ya kadar.
- Dünya 1'de Yerde Takla da öğretilecekse, bu şablona üçüncü bir yetenek girer. Önerilen çözüm OD-04'te.

Kesin yetenek-bölüm eşleşmesi: ❓ OD-04.

---

## 7. Bölüm üretim yöntemi

❓ **AÇIK — OD-18:** Bölümler elle mi tasarlanacak, hazır parçaların birleştirilmesiyle mi?

💡 **ÖNERİ — hibrit yaklaşım:**
- Bölüm **elle tasarlanır** (ezberlenebilir, adil, rastgelelik yok).
- Ancak tekrar kullanılabilir **segment prefab'ları** (hazır parça şablonları) ile kurulur. Bir segment bir kez iyi ayarlandığında birçok bölümde kullanılabilir.
- Zemin ve platformlar için Tilemap veya SpriteShape (projede mevcut, ek paket gerekmez).
- Her bölüm kendi Unity sahnesi **veya** tek oyun sahnesine yüklenen bir prefab olabilir. Öneri: **tek "Game" sahnesi + bölüm prefab'ı**. Sahne geçiş süresi kısalır ve anında yeniden deneme kolaylaşır.

💡 **ÖNERİ — ölçü birimleri:** Bölüm tasarımı karakterin hareket değerlerinden türetilen sabit ölçülerle yapılır:
- "1 zıplama yüksekliği", "1 zıplama mesafesi" (koşu hızında)
- "1 yerde takla uzunluğu" (= koşu hızı × yerde takla süresi)
- "yerde takla yüksekliği" (alçak engel boşluğunun alt sınırı)

Koşu hızı bölüm içinde sabit olduğu için bu ölçüler bölüm boyunca geçerlidir. Hareket değerleri değişirse bölümlerin nereden bozulacağı önceden bilinir. Bu yüzden **hareket hissi bölüm üretimine başlamadan önce kilitlenmelidir** (bkz. `DEVELOPMENT_ROADMAP.md`).

---

## 8. Bölüm tamamlama ve skor geliştirme

✅ **KESİN:** Değerlendirme toplam skorla; yıldız yok; önceki bölümler tekrar oynanabilir.

💡 **ÖNERİ**
- Bölüm sonu ekranı: bölüm skoru, en iyi skor, yeni rekor vurgusu, en uzun kombo, perfect sayısı.
- Dünya ekranında her bölümün en iyi skoru ve dünya toplamının kilit eşiğine göre durumu görünür.
- Dünya kilidi eşiği, "tüm bölümleri güvenli yoldan bitiren" bir oyuncunun **biraz üzerinde** belirlenir. Böylece oyuncu en az birkaç bölüme dönüp skorunu geliştirmeye teşvik edilir, ama duvara çarpmaz (değerler OD-05).

❓ **AÇIK:** Bölüm sonu hedefinin biçimi: bitiş çizgisi / kapı / boss (OD-24).
