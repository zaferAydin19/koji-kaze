# KOJI KAZE — Art Pipeline

**Belge sürümü:** Foundation v1.1 (taslak) · **Son güncelleme:** 2026-12-23
Etiketler: ✅ KESİN · 💡 ÖNERİ · ❓ AÇIK (bkz. `OPEN_DESIGN_DECISIONS.md`)

Bu belge, gerçek Koji çizimi ve dünya görselleri üretilirken uyulacak teknik şartnameyi ve Faz 04'te kurulan sunum katmanının yapısını tanımlar. Amaç: son sanat geldiğinde **oyun koduna dokunmadan** yalnızca görsel parçaların değiştirilmesi.

> ⚠ **Animasyon mimarisi yeniden değişti (OD-15 revizyon 2, 2026-12-23).** Koji artık **2D skeletal rig** ile canlandırılır (Unity 2D Animation + PSD Importer). Geçerli bölümler: §1, §3, §4, §5, §7 (R0–R5), §9 (A-pose, katmanlı dosya, kemikler; yeni tasarım farkları ve kemik mimarisi §9.10). **§11 (kare kare standardı) 📦 ARŞİV**tir; G2/G3 çalışmaları silinmez, Run v2 kareleri anahtar poz referansıdır. Kafa bandı **sembolsüzdür** (§3.3).
>
> 📦 Önceki not (revizyon 1, arşiv): **Animasyon mimarisi değişti (OD-15 revizyonu, 2026-12-23).** Koji'nin animasyonları artık tamamen **kare kare (frame-by-frame) sprite animasyonudur**. Geçerli standart: **§11**. Kemikli parçalı rig için yazılmış bölümler silinmedi, **📦 ARŞİV** olarak işaretlendi ve artık uygulanmaz: §3.6, §3.7'nin prosedürel kısmı, §3.8, §8, §9 (tümü) ve §10'daki PSD katman ağacı. A-pose referansı ve `koji-apose_v001.psd` model sayfası / ölçü şablonu olarak korunur.

---

## 1. Temel kurallar

✅ **KESİN**
- Animasyon ve görseller oyun durumunu **yalnızca okur**; hareket motorunu, girdiyi ve yetenekleri değiştirmez.
- Animasyon hiçbir koşulda zıplamanın veya diğer hareketlerin **fiziksel başlangıcını geciktirmez** (`ANIMATION_AND_FEEL.md` §2).
- İniş squash & stretch davranışı korunur: %15 sıkışma, ~0,12 sn geri dönüş, ayaklar zeminde (`ANIMATION_AND_FEEL.md` §3.5).
- **Animasyon tekniği (OD-15 revizyon 2, 2026-12-23):** Koji **2D skeletal rig** ile canlandırılır: katmanlı PSD → PSD Importer → kemikler, Sprite Skin ve gerektiğinde IK (2D Animation). Run, Jump, Flip, GroundRoll, Land, Dead ve Slash aynı rig üzerinden üretilir. Mevcut state resolver ve animasyon yürütücüsü korunur.
- **Saç** kontrollü ikincil hareket kullanır: ana pozlar kliplerde anahtar kareyle, üstüne açısı sınırlı küçük bir yay sönümleyici. Serbest fizik yok.
- **Atkı ve kafa bandı uçları** ayrı kemik zincirleridir (§9.10); açıları sunum katmanındaki zincir simülasyonuyla (`ClothChain` mantığı) sürülür.
- **Flip ve GroundRoll** rig animasyonudur: kliplerde `Spin` kemiği döner; sunum katmanı kodla döndürmez.
- **Squash & stretch** rig'in üstündeki ayak pivotlu katmanda kodla uygulanır; yalnızca destekleyici görsel efekttir.
- 📦 Arşiv (revizyon 1 kuralları, aşağıdaki dört madde): ~~Koji'nin bütün animasyonları **kare kare sprite animasyonudur** (Unity Animator + tek `SpriteRenderer`). Kemikli rig, kemik tabanlı karakter animasyonu ve prosedürel iskelet deformasyonu ana yöntem olarak **kullanılmaz**. Her animasyon ayrı bir Sprite Animation Clip'tir (§11).~~
- ~~**Atkı ve kafa bandı uçları her karenin içinde çizilir** (tek uzun kuyruk, geniş kumaş formu; iki kısa turuncu bant ucu, atkıdan bağımsız görünür). `ClothChain` karakterin atkı ve kafa bandı animasyonunda kullanılmaz; kod şimdilik silinmez.~~
- ~~**Takla (Flip) ve Yerde Takla (GroundRoll) dönüşleri karelerde çizilir.** Bütün sprite'ı kodla döndüren dönüş katmanı bu animasyonlarda kullanılmaz. Fizik ve kat edilen mesafe mevcut hareket sisteminde kalır.~~
- ~~**Squash & stretch** tek sprite üzerinde kodla uygulanmaya devam eder~~ (yukarıdaki geçerli madde rig için aynı kuralı korur).
- Görsel animasyon hiçbir koşulda **fizik konumunu veya çarpışma sistemini** değiştirmez. **Animation Event** yalnızca görsel efektler için kullanılır, oyun mantığına bağlanmaz.
- ~~Atkı: prosedürel zincir, tek uzun kuyruk, 6–10 nokta.~~ ~~Animasyon tekniği: kemikli parçalı 2D rig.~~ 📦 Arşiv (önceki OD-15 kararları, karar kaydında duruyor).
- **Görev dağılımı (OD-15, 2026-12-23):** Koji'nin görsel tasarımı, ana çizimleri, **rig parçaları** ve görsel varlıkları ürün sahibi tarafından (ChatGPT ile birlikte) hazırlanır. Teknik lider Unity entegrasyonu, rig kurulumu (kemik, ağırlık, IK), animasyon klipleri, ikincil hareket sistemi ve teknik optimizasyondan sorumludur; **karakter görseli üretmez**.

---

## 2. Ölçüler ve birimler

Oyun dünyasında **1 birim** (Unity unit) temel ölçüdür. Aşağıdaki değerler Faz 03 hareket ayarlarından gelir (`KojiMovementSettings`).

| Ölçü | Değer | Not |
|---|---|---|
| Koji çarpışma kutusu (ayakta) | 0,8 × 1,6 birim | Görsel silüetin gövdesi bu kutuya oturmalı |
| Koji yerde takla yüksekliği | 0,8 birim | Top pozu bu yüksekliği aşmamalı |
| Ölüm alanı (hurtbox) | 0,56 × 1,4 birim | Kutudan her yanda biraz küçük (adalet payı) |
| Kameranın gösterdiği yükseklik | 11 birim | Her cihazda aynı (ortografik boyut 5,5) |
| Koji'nin ekran yüksekliğine oranı | ~%14,5 | |
| Tab S9 FE'de (1440 px yükseklik) | ~131 px/birim · Koji ≈ 210 px | |
| 1080p telefonda | ~98 px/birim · Koji ≈ 157 px | |

✅ **KESİN (başlangıç standardı, 2026-12-23) — çizim çözünürlüğü:** Kareler 1312 × 1199 px ana tuvalde (565 px = 1 birim) çizilir, Unity'ye **%50 küçültülmüş 656 × 600 px, 282,5 PPU** olarak aktarılır (§11.1). Gerçek cihaz testinde görsel kalite ve performans yeniden değerlendirilir.

📦 **ARŞİV — eski öneri (yerine yukarıdaki standart geçti)**
- **Oyun içi kaynak:** 256 piksel = 1 birim (Pixels Per Unit 256). Koji ayakta yaklaşık **410 px** boyunda (saç sivrileri hariç). Bu, Tab S9 FE'de yaklaşık 2 kat kaynak çözünürlüğü verir; keskinlik ile bellek arasında dengeli bir değerdir.
- **Ana çalışma dosyası (master):** A-pose referansının kendi ölçeği (ayak tabanından kafatası üstüne ≈ 880 px, saçla ≈ 1170 px; ≈ 565 px = 1 birim, §9.2). Görsel yeniden ölçeklenmez; Unity'ye aktarılırken gerekirse küçültülür.

---

## 3. Koji karakter şartnamesi

### 3.1 Ana referans

✅ **KESİN (2026-12-23)**
- **Ana karakter referansı (MASTER CHARACTER REFERENCE):** `Docs/ArtReferences/Koji/Design/koji-master-reference.png`
- Bu görsel **tasarım referansıdır, üretim sprite'ı değildir.** Doğrudan oyuna alınmaz, otomatik olarak parçalara ayrılmaz.
- Mevcut dosya 436 × 578 px, arka planlı ve kırpılmış bir görseldir. Tasarım kararları için yeterli; ölçü ve çizgi kalınlığı için Character Concept v1 ve A-pose referansı kullanılır.
- **Referans önceliği (2026-12-23):** 1) Master referans — genel kimlik, renkler, tasarım dili. 2) Character Concept v1 (`koji-character-concept-v1.png`) — gerçek görünüm ve koşu pozu. 3) ~~Orijinal sembol (`koji-symbol-original.png`) — değiştirilemez kaynak~~ (📦 sembol kaldırıldı, §3.3). **Rig için (2026-12-23, revizyon 2):** esas tasarım **yeni Run kareleri** (`Docs/ArtReferences/Koji/Poses/Run/koji-pose-run-01…07_v001.png`); katman yapısı, duruş ve kemik konumları A-pose referansından (`koji-apose-base_v001.png`, §9). İkisi çeliştiğinde tasarım Run karelerinden alınır; farklar §9.10'da listelenir.

✅ **KESİN (GDD §2 ve 2026-12-23 kararları) — korunacak özellikler**
- Lacivert/siyah ninja kıyafeti.
- Sivri, dağınık ve karakteristik koyu saçlar (ana silüet unsuru).
- **Düz turuncu kafa bandı; üzerinde sembol, logo veya işaret yok** (2026-12-23, §3.3).
- **Gümüş (metal) bilek koruyucular** ve **sırtta kın** (yeni Run tasarımı, 2026-12-23).
- Kafa bandının arkasında **iki kısa turuncu uç**; atkıdan bağımsız hareket eder.
- İfadeli, kararlı gözler (büyük göz beyazları, çatık kaşlar). Yüzün alt kısmı maskeyle kapalı.
- **Turuncu/kırmızı uzun atkı** (imza unsur). Arkaya savrulan büyük turuncu parça atkıdır. Geniş, kumaş hissi veren form korunur.
- Turuncu detaylı kemer (ip gibi, önde düğüm) ve aksesuarlar (kol ve bacak sargıları, turuncu ayakkabılar).
- **Stylized Cartoon Action** sanat tarzı.
- **Oranlar:** Referanstaki iri kafa oranı korunur; hedef yaklaşık **2,5–3 baş boyu.** Atletik ve çevik görünüm korunur; küçük ekranda güçlü silüet önceliklidir.
- **Yön:** Koji sağa bakar ve sağa koşar (referans da sağa bakar; tek yön çizilir).

### 3.2 Renk paleti

✅ **KESİN (2026-12-23):** Renk paletinde **ana referans (`koji-master-reference.png`) ana renk kaynağıdır.** Character Concept v1'deki daha sıcak turuncu ve morumsu lacivert tonları **alternatif** olarak saklanır. Nihai HEX değerleri henüz kilitlenmez.

💡 **ÖNERİ — HEX değerleri, ürün sahibinin onayı bekleniyor (OD-32).** Değerler görsellerden piksel ölçümüyle çıkarılmış **yaklaşık** değerlerdir.

| Kullanım | Ana renk (master) | Gölge / ikincil (master) | Alternatif (Concept v1) |
|---|---|---|---|
| Dış hat | `#030303` | iç çizgiler `#020715` | `#020101` · `#060814` |
| Kıyafet, maske, saç (lacivert) | `#242F55` | gölge `#111A37` · en koyu `#0E152D` | `#23264D` · gölge `#14142C` |
| Saç parlaması | `#2A375F` | en açık nokta `#495274` | `#373C75` |
| Turuncu (kafa bandı, atkı, ayakkabı) | `#FD6803` | gölge `#C92902` · `#DA2E02` | `#FC4F01` / `#FD5301` · gölge `#CA2206` |
| Kemer turuncusu | `#F57603` | `#EE5302` | `#FC6901` |
| Ayakkabı detayı | `#B04318` | vurgu `#FDB723` (kesin değil) | — |
| Ten | `#FDC08D` | gölge: ölçülemedi | `#FDC18E` · `#FCB17B` |
| Göz beyazı / göz bebeği | `#FDFDFD` | `#030303` | — |
| ~~Kafa bandı sembolü~~ (📦 kaldırıldı) | ~~`#FDF5E8`~~ | — | — |
| Bilek koruyucu (gümüş), kın | ölçülmedi (Run karelerinden R1'de ölçülür) | — | — |
| Bacak sargısı | `#C6CAE0` | `#8B8CB3` | `#C1B9DD` (lavanta) |

Notlar:
- Saç, kıyafet ve maske aynı lacivert ailesindedir; birbirinden yalnızca dış hatla ayrılır. Küçük ekranda tek bir koyu kütle gibi görünme riski ilk koşu pozu denemesinde kontrol edilir (§8).
- Turuncu, yeşil-gri bambu arka plan üzerinde güçlü biçimde öne çıkar; imza unsurlar (atkı, bant) renk açısından korunur.

### 3.3 Kafa bandı sembolü

✅ **KESİN (2026-12-23, revizyon):** Kafa bandı **tamamen düz turuncudur**. Üzerinde siyah veya beyaz sembol, logo ya da işaret **yoktur**. Rig'de `HeadbandSymbol` katmanı kullanılmaz (PSD'de boş ve gizli kalabilir, Unity'ye alınmaz). Sembol dosyaları (`koji-symbol-original.png`, `koji-symbol-cream.png`) arşiv olarak saklanır, **silinmez**; kullanılmaları ürün sahibinin yeni kararına bağlıdır.

📦 **ARŞİV — önceki sembol kuralları (artık uygulanmaz):**

- Sembol ürün sahibinin özgün tasarımıdır. **Şekli, oranları ve çizgileri hiçbir şekilde değiştirilmez**; yeniden yorumlanmaz, yeniden çizilmez ve Japonca veya başka bir karakterle **değiştirilmez.**
- Sembol, ürün sahibinin **orijinal kaynak dosyasından birebir** alınır ve karakter dosyasında **kilitli, ayrı bir katman** (`HeadbandSymbol`) olarak kullanılır.
- Görsel üretim araçlarıyla üretilen çizimlerdeki sembol kullanılmaz; her pozda kaynak dosyadaki sembol yerleştirilir. (Character Concept v1'deki sembol araç tarafından yeniden çizilmiştir ve orijinalden farklıdır; kullanılmaz.)
- **Dosyalar:**
  - Orijinal kaynak (değiştirilmez, korunur): `Docs/ArtReferences/Koji/_Archive/koji-symbol-original.png` — 512 × 512, şeffaf zemin, gri `#808080`.
  - Üretim kopyası: `ArtSource/Koji/_Archive/Symbol/koji-symbol-cream.png` — yalnızca renk krem-beyaza (`#FDF5E8`) çevrildi (ürün sahibi onayı, 2026-12-23). Her pikselin saydamlık değeri orijinalle **birebir aynıdır** (512 × 512 pikselin tamamı karşılaştırıldı, fark 0); şekil, çizgi, oran ve kıvrımlar değişmedi.
- **İzin verilen dönüşümler:** taşıma, döndürme, **orantılı** ölçekleme. **Yasak:** eğme, bükme, perspektif, orantısız ölçekleme, yeniden çizme, kenar/şekil düzeltme.

💡 **ÖNERİ**
- Oyunda Tab S9 FE'de sembol yaklaşık 12–15 px yükseklikte görünür. Okunabilirliği ilk koşu pozu denemesinde ölçülür. Okunabilirlik sorunu çıkarsa sembole dokunulmaz; çözüm ürün sahibine sunulur ve onayıyla yalnızca sembolün **bütün olarak ölçeği** (oranları korunarak) veya doku filtreleme/çözünürlük ayarı değiştirilir.

### 3.4 Teknik çizim standartları

💡 **ÖNERİ — ürün sahibinin onayı bekleniyor (OD-32)**
- **Dış hat:** Kalın, neredeyse siyah (`#030303`). Oyun içi kaynakta (410 px boy) yaklaşık 4 px; iç çizgiler bunun yarısı. Ekranda yaklaşık 2 px'e karşılık gelir. Kesin değer yüksek çözünürlüklü referanstan ölçülür.
- **Gölgelendirme:** Her renk için iki ton (ana + gölge), sert geçiş. Saçta küçük parlama alanları. Yumuşak geçiş (gradient) kullanılmaz.
- **Işık yönü:** Tüm pozlarda aynı (referansa göre sol üstten). Pozlar arasında gölge yönü değişmez.
- **Kenar:** Şeffaf arka plan, düzgün kenar yumuşatma (anti-aliasing). Kenarda arka plan rengi kalıntısı (beyaz hale) olmaz.
- **Tutarlılık:** Aynı parça tüm pozlarda aynı renk, çizgi kalınlığı ve ölçekte çizilir.

### 3.5 Oranlar, silüet ve çarpışma kutusu

✅ **KESİN:** İri kafa oranı (~2,5–3 baş boyu), güçlü silüet.

💡 **ÖNERİ — oyun içi yerleşim**
- **Pivot (dayanak noktası):** İki ayağın ortası, ayak tabanı hizası (0, 0). Tüm parçalar bu noktaya göre yerleşir.
- **Baş:** Saç hariç baş yaklaşık 0,6 birim (Tab S9 FE'de ≈ 80 px). Kafatası üstü ≈ 1,56 birim. A-pose referansında saç sivrileri ≈ 2,07 birime kadar çıkar, yani 1,6 birimlik kutunun ≈ 0,47 birim üstüne taşar (önceki ~0,3 birim tahmininden fazla; §9.5).
- **Taşma:** Saç, kafa bandı uçları ve atkı çarpışma kutusunun dışına taşabilir. Gövde, kollar ve bacaklar ayakta 0,8 × 1,6 birimlik kutuya yakın kalır; aksi halde oyuncu görsel ile ölüm alanı arasında tutarsızlık hisseder.
- **Yerde takla ve takla:** Çarpışma yüksekliği 0,8 birime iner. İri kafa ve saçla oluşan top şekli alçak engellerin içinden geçiyormuş gibi görünebilir. Bu pozlarda **basık saç** alternatif sprite'ı (`Hair_Tuck`) kullanılır; en alçak engelin altında ekranda kontrol edilir.
- **Silüet:** Siyah dolguyla bile tanınabilir; top pozunda kafa bandı ve atkı rengi görünür kalır.

### 3.6 Parça listesi ve katman sırası

> ✅ **YENİDEN GEÇERLİ (OD-15 revizyon 2, 2026-12-23).** Bu tablo rig'in katman listesidir. Yeni Run tasarımına göre değişiklikler (ayrıntı §9.10):
> - `Forearm_R` / `Forearm_L`: lacivert sargı yerine **gümüş bilek koruyucu**.
> - Yeni katmanlar: `Scabbard` (sırttaki kın, `Spine`, gövdenin arkasında), `Scarf_Tail` ve `BandTail_Upper` / `BandTail_Lower` (kemik zincirine ağırlıklandırılan tek parça dokular, §3.7), Slash aşamasında `Katana` (`Hand_R`).
> - `HeadbandSymbol` kullanılmaz (§3.3).
> - Kemik sütunu §9.10'daki genişletilmiş mimariye göre okunur.
>
> 📦 Önceki not (revizyon 1, arşiv): Bu bölüm kemikli rig için yazılmıştı ve artık uygulanmaz.

💡 **ÖNERİ (2026-12-23, A-pose referansına göre).** Katman adları katmanlı dosyada ve Unity'de aynıdır.

**Taraf adları:** `_R` = Koji'nin **sağ** tarafı, `_L` = **sol** tarafı. Koji sağa dönük 3/4 açıyla durduğu için **sağ taraf kameraya yakındır** (A-pose referansında görselin solunda kalan kol ve bacak), **sol taraf uzaktır** (görselin sağında kalan kol ve bacak).

| Katman | İçerik | Kemik (§9.3) | Sıra (arkadan öne) |
|---|---|---|---|
| *(atkı kuyruğu)* | Prosedürel şerit — katman değil, ayrı doku (§9.8) | — (`ScarfAnchor`) | 10 |
| *(kafa bandı uçları ×2)* | Prosedürel şerit — katman değil, ayrı doku (§9.8) | — (`HeadbandTailAnchor_*`) | 20 |
| `Hand_L` | Sol yumruk | `Hand_L` | 30 |
| `Forearm_L` | Sol ön kol, ten + lacivert sargı | `Forearm_L` | 31 |
| `UpperArm_L` | Sol üst kol, lacivert kol ağzı | `UpperArm_L` | 32 |
| `Shin_L` | Sol baldır, beyaz/lavanta sargı | `Shin_L` | 40 |
| `Foot_L` | Sol ayakkabı | `Foot_L` | 41 |
| `Thigh_L` | Sol bol pantolon bacağı (dizi örter) | `Thigh_L` | 42 |
| `Hair_Back` | Kulağın ve başın arkasında kalan saç | `Head` | 50 |
| `Torso` | Gövde (kimono üstü, yaka, kemer altı etek parçaları) | `Spine` | 60 |
| `Shin_R` | Sağ baldır, sargı | `Shin_R` | 70 |
| `Foot_R` | Sağ ayakkabı | `Foot_R` | 71 |
| `Thigh_R` | Sağ bol pantolon bacağı | `Thigh_R` | 72 |
| `Belt` | Turuncu kemer, düğüm, sarkan iki uç (kalça eklemlerini örter) | `Hips` | 75 |
| `Hand_R` | Sağ yumruk | `Hand_R` | 80 |
| `Forearm_R` | Sağ ön kol, ten + sargı | `Forearm_R` | 81 |
| `UpperArm_R` | Sağ üst kol, kol ağzı | `UpperArm_R` | 82 |
| `Head` | Baş: yüz, kulak, gözler, kaşlar, maske | `Head` | 90 |
| `Scarf_Wrap` | Boyna ve omuzlara sarılı atkı (boynu, omuz üstlerini ve çeneyi örter) | `Spine` | 95 |
| `Hair` | Ana saç kütlesi | `Head` | 100 |
| `Headband` | Düz turuncu kafa bandı (sembolsüz, §3.3) | `Head` | 110 |
| ~~`HeadbandSymbol`~~ | 📦 Kullanılmaz (§3.3); PSD'de boş ve gizli kalabilir | — | — |
| `Hair_Front` | Bandın üstüne düşen ön saç tutamları | `Head` | 120 |

Notlar:
- Ürün sahibinin istediği bölgeler (`Head`, `Torso`, `UpperArm_L/R`, `Forearm_L/R`, `Hand_L/R`, `Thigh_L/R`, `Shin_L/R`, `Foot_L/R`, `Hair`, `Headband`, `Scarf`) bu listede yer alır. Rig için gereken üç ek ayrım önerilir: `Hair` → `Hair_Back` / `Hair` / `Hair_Front` (kulak saçın önünde, bazı tutamlar bandın üstünde); `Scarf` → `Scarf_Wrap` (sprite) + prosedürel kuyruk; `Belt` (kemer uçları bacakların önünde kalmalı).
- İlk teknik denemede gözler ve kaşlar `Head` içinde kalır. İfade alternatifleri (`Eye_*`, `Brow_*`), açık el (`Hand_*_Open`) ve basık saç (`Hair_Tuck`) sonraki aşamada eklenir.

**Eklem örtüşmeleri:** `Scarf_Wrap` boynu ve omuz üstlerini; kol ağzı (`UpperArm`) dirseği; sargı (`Forearm`) bileği; `Belt` ve kimono eteği kalçayı; bol pantolon (`Thigh`) dizi; ayakkabının üst kenarı (`Foot`) ayak bileğini örter. Uzak (sol) uzuvlar gövdenin altında, yakın (sağ) uzuvlar üstünde kalır. Dönüş aralıkları (kapaklar bu açılarda kapalı kalmalı): omuz ±120°, dirsek 0–140°, kalça ±100°, diz 0–150° (takla pozunda dizler göğse çekilir).

**Çizim kuralları (rig için zorunlu):**
- Her parça **ayrı katmanda ve tam** çizilir. Başka bir parçanın arkasında kalan bölge de doldurulur; eklem dönünce boşluk görünmez.
- Eklem uçları (omuz, dirsek, kalça, diz, bilek, ayak bileği) **yuvarlak ve üst üste binen** biçimde çizilir.
- Katmanlar birleştirilmez (merge yok), katman efekti kullanılmaz; her katman düz piksel.

### 3.7 Atkı ve kafa bandı uçları

✅ **KESİN:** Atkı tek uzun kuyruk, geniş ve kumaş hissi veren form; **ince bir ip veya şerit gibi görünmez**, hareket sırasında doğal dalgalanır. Kafa bandı arkasında iki kısa turuncu uç. Atkı ve bant uçları birbirinden bağımsız hareket eder.

✅ **KESİN (OD-15 revizyon 2, 2026-12-23):** Atkı ve iki kafa bandı ucu **ayrı kemik zincirleridir**: `Scarf_Tail` ≈ 6 kemik, `BandTail_Upper` ve `BandTail_Lower` ≈ 3'er kemik (§9.10). Her biri **tek parça bir doku**dur ve Sprite Skin ile zincir boyunca ağırlıklandırılır (kök sert, uca doğru yumuşak). Kemik açılarını sunum katmanındaki zincir simülasyonu (mevcut `ClothChain` mantığı) sürer: koşu hızı, zıplama, takla ve yerde takla dönüşüne tepki verir; fiziğe ve çarpışmaya hiçbir şey yazmaz. Dokular **dinlenme pozunda** (geriye doğru, hafif dalgalı) çizilir; biçim, renk ve uç şekli yeni Run karelerinden alınır. Atkı ince bir ip gibi görünmez; geniş kumaş formu korunur.

📦 Arşiv (revizyon 1): ~~Atkı ve kafa bandı uçları **her animasyon karesinin içinde çizilir**. Hareketleri (savrulma, dalgalanma, takla ve yerde taklada dönüşün arkasında kalma) çizimle verilir; kareler arasında biçim, renk ve uzunluk tutarlı tutulur. `ClothChain` bu iş için kullanılmaz. Kural: atkı ve bant uçları **ana tuvalin dışına taşmaz** (§11.1).~~

📦 **ARŞİV — prosedürel şerit yöntemi** (düz şerit + zincir fikri revizyon 2'de kemik zinciri olarak geri döndü; doku ölçüleri §9.8'den başlangıç önerisi olarak alınabilir)
- Atkı kuyruğu, düz (yatay) çizilmiş tek bir **şerit dokusu** olarak hazırlanır: uzunluk boyunca daralan genişlik, dış hat ve iki ton gölge dokunun içinde. Prosedürel zincir bu dokuyu boyuna gerer.
- Kafa bandı uçları için aynı yöntemle daha kısa bir şerit dokusu.
- Faz 04 atkı sistemi korunur; görünüm (doku, genişlik, renk) değişir. Maketteki atkı ince bir çizgi olduğu için gerçek atkıda genişlik, uca doğru daralma ve dalgalanma ayarları referanstaki geniş kumaş formuna göre yeniden yapılır.
- Kumaş hissi için öneriler: atkı genişliği boyun tarafında geniş, uca doğru daralan; kıvrım yerlerinde gölge tonuyla katlanma hissi; dalgalanma uca doğru artar.

### 3.8 Bağlantı noktaları

> ✅ **YENİDEN GEÇERLİ (revizyon 2, 2026-12-23):** Bağlantı noktaları artık zincirlerin **kök kemikleridir** (`Scarf_1`, `BandTail_U_1`, `BandTail_L_1`; §9.10). Konumlar §9.4'ten başlar, yeni Run tasarımına göre R1'de yeniden ölçülür.
>
> 📦 Önceki not (arşiv): Prosedürel zincirler ve kemikli rig kullanılmadığı için bağlantı noktalarına gerek kalmadı.

- **Atkı bağlantısı:** `ScarfAnchor`, `Scarf_Wrap`'in sırt tarafı. **Kafa bandı uçları bağlantısı:** `HeadbandTailAnchor_Upper` / `_Lower`, başın arkasında bant hizası. Koordinatlar §9.4.
- Gerçek rig'in eklem konumları maketten farklıdır (iri kafa, kısa bacaklar, dirsek/diz eklemleri). **Animasyon durum adları ve Animator yapısı korunur; klipler yeni rig için yeniden oluşturulur.**

---

## 4. Animasyon durumları

Animasyon yürütücüsü (`KojiAnimationDriver`) her karede oyun durumunu okuyup aşağıdaki animasyon durumlarından birini seçer. Geçişler Animator'ın geçiş (transition) sistemiyle değil **doğrudan** yapılır; böylece görsel tepki aynı karede başlar.

| Animasyon durumu | Ne zaman | Zamanlama |
|---|---|---|
| `Run` | Yerde koşu | Döngü; oynatma hızı koşu hızına göre ayarlanır |
| `Land` | İnişten sonraki kısa an (koşu durumunda) | İlerlemeye bağlı (0 → 1) |
| `Rise` / `Apex` / `Fall` | Havada; dikey hıza göre | Sabit poz |
| `Flip` | Havada takla | Takla ilerlemesine bağlı; tam tur dönüş klipte `Spin` kemiğiyle, ease-in-out eğrisi klibin içinde (revizyon 2) |
| `RollStart` / `RollActive` / `RollEnd` | Yerde takla aşamaları | Aşama ilerlemesine bağlı; yuvarlanma klipte `Spin` kemiğiyle; `RollActive` bir döngüde bir tur döner, hızı kat edilen mesafeye göre (`RollRate`) ayarlanır |
| `RollDrop` | Havadan yerde taklaya dalış (OD-30 açılırsa) | Döngü (`RollActive` kareleri) |
| `Slash` | Kesme (yetenek yazıldığında) | Yetenek ilerlemesine bağlı; ayrı katman olabilir |
| `Dead` | Ölüm | Sabit poz |

Ayrıntılı state ve geçiş tablosu: §11.3 (📦 arşiv bölümünde; state adları, ilerlemeyle sürme ve doğrudan `Animator.Play` kuralları rig için de geçerlidir).

✅ **KESİN (revizyon 2, 2026-12-23) — katman ayrımı:** Klipler yalnızca `Rig` altındaki kemikleri (ve Sprite Library ile parça değişimini) hareket ettirir; `Koji`, `Presentation` ve `Squash` nesnelerine eğri yazmaz, root motion kapalıdır. Kodla uygulanan görsel katmanlar: **squash & stretch** (ayak pivotlu ölçek) ve **ikincil hareket** (saç yayı, atkı ve bant zincirleri). Animation Event yalnızca görsel efektler içindir.

📦 Arşiv (revizyon 1): ~~**katman ayrımı:** Bir animasyon klibi yalnızca **sprite değişimini** (`SpriteRenderer.sprite`) taşır; hiçbir Transform'u hareket ettirmez. Kodla, kliplerden bağımsız uygulanan tek görsel katman **squash & stretch**'tir (ayak pivotlu ölçek, destekleyici efekt). 📦 Arşiv: takla/yerde takla dönüşleri artık kodla değil karelerde yapılır; atkı ve kafa bandı uçları artık prosedürel değil, karelerde çizilidir.~~

---

## 5. Sunum katmanı hiyerarşisi (Faz 04)

✅ **Hedef hiyerarşi (skeletal rig, revizyon 2):**

```
Koji                      ← hareket motoru, çarpışma, controller (Faz 03, değişmez)
├─ Hurtbox
├─ Visual                 ← Faz 03 kutu görseli (karşılaştırma için)
└─ Presentation           ← KojiAnimationDriver (+ ikincil hareket bileşenleri)
   └─ Squash              ← ayak pivotlu ölçek (kod, destekleyici efekt)
      └─ Rig              ← PSD Importer ile oluşan karakter + Animator + Sorting Group
         └─ Root (kemik)  ← ayak pivotu, animasyonsuz
            └─ Spin       ← gövde merkezi; Flip/Roll dönüşü klipte
               └─ Hips → Spine → … (§9.10)
```

Sunum katmanındaki kod `Spin` nesnesi (Faz 04) rig modunda dönmez (`codeRotation = false`); dönüş rig içindeki `Spin` kemiğindedir. Animator `applyRootMotion = false`.

📦 **ARŞİV — kare kare hedef hiyerarşi (revizyon 1, G2 test sahnesinde duruyor):**

```
Koji                      ← hareket motoru, çarpışma, controller (Faz 03, değişmez)
├─ Hurtbox
├─ Visual                 ← Faz 03 kutu görseli (karşılaştırma için)
└─ Presentation           ← KojiAnimationDriver
   └─ Squash              ← ayak pivotlu ölçek (kod, destekleyici efekt)
      └─ Sprite           ← SpriteRenderer + Animator (klipler yalnızca sprite değiştirir)
```

`Spin` katmanı Flip ve GroundRoll'da kullanılmaz (dönüş karelerde). Animator `applyRootMotion = false`; hiçbir klip `Koji`, `Presentation` veya `Squash` nesnesine eğri yazmaz.

📦 **ARŞİV — Faz 04 maket hiyerarşisi:**

```
Koji                      ← hareket motoru, çarpışma, controller (Faz 03, değişmez)
├─ Hurtbox
├─ Visual                 ← Faz 03 kutu görseli (karşılaştırma için açılıp kapatılabilir)
└─ Presentation           ← KojiAnimationDriver
   └─ Squash              ← ayak pivotlu ölçek (kod)
      └─ Spin             ← gövde merkezli dönüş (kod)
         └─ Rig           ← Animator (klipler yalnızca bunun altını hareket ettirir)
            └─ Hips → Torso → Neck → Head …
```

Atkı ve kafa bandı zincirleri dünya koordinatında çalışır; bağlantı noktaları `Rig` içindedir. Gerçek Koji'de yalnızca `Rig` altı değişir (§7).

---

## 6. Arka plan ve parallax şartnamesi

💡 **ÖNERİ**
- **Katmanlar:** Gökyüzü (kamera arka plan rengi) + 3 parallax katmanı: Uzak, Orta, Yakın. Oynanış katmanının önünde, okunabilirliği bozacak bir ön plan katmanı kullanılmaz.
- **Takip oranı:** Katmanın kamerayı ne kadar takip ettiği (1 = ekranda sabit, 0 = dünya ile birlikte). Faz 04 başlangıç değerleri (yatay / dikey): Uzak 0,9 / 0,9 · Orta 0,65 / 0,75 · Yakın 0,40 / 0,55. Döşeme genişlikleri: Uzak 18 · Orta 14 · Yakın 11 birim.
- **Kod kuralı:** Her `MonoBehaviour` sınıfı kendi adını taşıyan dosyada olmalıdır (ör. `ParallaxLayer` → `ParallaxLayer.cs`). Aksi halde Unity sahneyi yeniden açtığında bileşeni bulamaz ("missing script").
- **Döşeme (tile):** Her katman yatayda kesintisiz tekrar eden döşemelerden oluşur; döşemenin sol ve sağ kenarı birbirine dikişsiz bağlanmalıdır.
- **Kapsama:** Katmanlar en geniş desteklenen oranda (20:9, ~24,4 birim genişlik) ve en dar oranda (4:3, ~14,7 birim) boşluk bırakmamalıdır. Dikeyde zeminin altına kadar uzanmalıdır.
- **Okunabilirlik:** Arka plan katmanları oynanış nesnelerinden daha düşük kontrast ve doygunlukta olur (`ANIMATION_AND_FEEL.md` §10); öne yaklaştıkça koyulaşır, uzaklaştıkça açılır ve gökyüzü rengine yaklaşır.
- **Performans:** Katman başına az sayıda büyük sprite; Sprite Atlas ile gruplanır.

❓ **AÇIK:** Bamboo Forest'ın son görsel tasarımı (Faz 12).

---

## 7. Gerçek Koji üretim akışı

✅ **KESİN (2026-12-23, revizyon 2) — skeletal rig geçiş planı (R0–R5):** Her aşama ayrı onayla yapılır. `Game.unity` R5 sonrasına kadar değişmez; Phase 03 sistemleri değişmez; G2/G3 çalışmaları silinmez.

| Aşama | Sorumlu | İçerik | Test ölçütleri |
|---|---|---|---|
| **R0: Dokümanlar** | Teknik lider | OD-15 revizyon 2; rig bölümlerinin geri alınması; kare kare bölümlerinin arşivlenmesi; sembolün kaldırılması | Belgeler arasında çelişki yok |
| **R1: İçe aktarma testi** | Teknik lider (ayrı test klasörü ve sahnesi) | `koji-apose_v001.psd`'nin **kopyası** ile PSD Importer, kemikler (§9.10), ağırlıklar; A-pose ile Run tasarımının aynı ölçekte karşılaştırılması ve farkların raporu | Kemik sayısı ve hiyerarşi; eklemlerde ±30° boşluk testi; Tab S9 FE'de bellek ve FPS ölçümü |
| **R2: Sanat düzeltmeleri** | Ürün sahibi (ChatGPT ile) | §9.10'daki yeniden çizim ve yeni katman listesi | Katman kalite kontrolü (§9.6 adım 7) |
| **R3: Rig modu ve ikincil hareket** | Teknik lider | Sürücüye rig modu, atkı/bant zincirleri, saç yayı; yeni testler | Mevcut 55 + 18 test geçer; fizik ve çarpışma değişmez |
| **R4: Klipler** | Teknik lider (+ ürün sahibi görsel onayı) | Önce Run (Run v2 kareleri anahtar poz referansı), sonra Rise/Apex/Fall, Land, Flip, GroundRoll, Dead; ayrı test sahnesi; cihaz testi | Tab S9 FE'de 60 FPS; aynı kare tepki; ayak kayması yok; Roll'da kayma görüntüsü yok |
| **R5: Slash ve Game.unity** | Teknik lider (ayrı onaylarla) | Slash (OD-01 kararından sonra, üst gövde katmanı); rig Koji'nin `Game.unity`'de varsayılan olması | Bütün testler geçer, APK cihazda çalışır |

📦 **ARŞİV — kare kare geçiş planı (G1–G5; G1, G2 tamamlandı, G3 taslak aşamasında durduruldu):**

| Aşama | Sorumlu | İçerik | Test ölçütleri |
|---|---|---|---|
| **G1: Dokümanlar** | Teknik lider | Karar kaydı, kare standardı (§11), rig bölümlerinin arşivlenmesi | Belgeler arasında çelişki yok |
| **G2: Yer tutucu karelerle altyapı** | Teknik lider (ayrı test sahnesi, ayrı onayla) | Kodla üretilen numaralı yer tutucu kareler; sprite kurulumu, klip üretici, Animator Controller, atlas paketleme raporu. `Game.unity` ve Faz 03 koduna dokunulmaz | §11.8 |
| **G3: İlk gerçek klip — Run** | Ürün sahibi (8 kare) + teknik lider | Import, atlas, kare hizalama kontrolü, cihaz testi | Tab S9 FE'de 60 FPS, bellek ölçümü, kareler arası titreme yok, atkı tutarlı |
| **G4: Diğer klipler** | Ürün sahibi + teknik lider | Rise/Apex/Fall, Land, Flip, GroundRoll; Slash yetenek hazır olunca | Her klip için §11.8; takla ve yerde takla okunabilirliği cihazda |
| **G5: Game.unity'ye geçiş** | Teknik lider (ayrı onayla) | Sprite Koji varsayılan olur; maketin kaldırılması ayrıca onaylanır | Bütün testler geçer, APK cihazda çalışır |

**Görsel üretim araçlarıyla çalışırken (ChatGPT vb.) — arşiv:** Her kare §11.1 tuvalinde, aynı ölçek ve pivotla teslim edilir. Araçlar kareden kareye ölçek, renk ve oran kaydırabildiği için her teslimde §11.7 hizalama kontrol görseli üretilir. Sembol hiçbir zaman araçla üretilmez veya düzeltilmez; her karede kaynak dosyadan yerleştirilir (§3.3).

📦 **ARŞİV — ilk rig tabanlı üretim akışı** (revizyon 2'de yerini R0–R5 aldı; araçlarla çalışma kuralları geçerlidir, sembol kuralı hariç)

| Adım | Sorumlu | Çıktı |
|---|---|---|
| 1. Referanslar | Ürün sahibi | ✅ Master referans, Character Concept v1, orijinal sembol (2026-12-23) |
| 2. Palet ve çizim standartları onayı (OD-32) | Ürün sahibi | §3.2 ve §3.4 ✅ KESİN olur |
| 3. Nötr A-pose rig referansı (§9) | Ürün sahibi | ✅ `koji-apose-base_v001.png` (2026-12-23) |
| 3b. Katmanlı dosya ve şerit dokuları (§9.6–§9.8) | Ürün sahibi | `Koji.psd` / `Koji.psb`, şerit dokuları |
| 4. İlk teknik deneme (§8) | Teknik lider (ayrı test sahnesinde) | Rig altyapısı, 4 karelik teknik koşu, deneme raporu; yöntemin yeniden değerlendirilmesi |
| 5. Diğer hareketler (deneme başarılıysa) | Ürün sahibi + teknik lider | §4'teki durumlar için alternatif sprite'lar ve klipler; nihai koşu Concept v1 ile görsel olarak uyumlu, daha fazla anahtar kareyle |
| 6. Maketin yerini alma | Teknik lider (ayrı onayla) | Gerçek rig `Rig` altına takılır; maket ve kutu görünümü yedek kalır; aynı kare tepki ve hareket farkı testleri |

**Görsel üretim araçlarıyla çalışırken (ChatGPT vb.):**
- Üretilen görseller tek parça (düz) resimlerdir; doğrudan rig'lenemez. Parçalara ayırma, arkada kalan bölgeleri tamamlama ve katman adlandırma bir görüntü düzenleme programında (ör. Krita, Photoshop, Photopea) ürün sahibi tarafından yapılır.
- Her yeni pozda renkler §3.2 paletine, çizgi kalınlığı §3.4'e göre kontrol edilir; araçlar pozdan poza renk ve oran kaydırabilir.
- Sembol hiçbir zaman araçla üretilmez veya düzeltilmez; her pozda kaynak dosyadan yerleştirilir (§3.3).

---

## 8. İlk teknik deneme: koşu rig altyapısı

> 📦 **ARŞİV (revizyon 2 notu, 2026-12-23):** Bu deneme planının yerini R1 ve R4 aldı (§7); kabul ölçütleri (silüet, eklem boşluğu, atkı formu, 60 FPS, testler) R1/R4'te geçerlidir, sembol ölçütü hariç.
>
> 📦 Önceki not: Rig denemesi kare kare animasyon kararıyla iptal edildi. Yerine G2 (yer tutucu karelerle altyapı) ve G3 (ilk gerçek Run klibi) geçti (§7, §11). Aşağıdaki metin kayıt için korunur.

📦 ~~**KESİN (2026-12-23):**~~ İlk denemede yalnızca **koşunun rig altyapısı** ve **4 karelik teknik koşu animasyonu** hazırlanır. Deneme başarılı olursa diğer hareketlere geçilir. Rig, nötr **A-pose** çizimi (§9) üzerine kurulur; A-pose yalnızca rig kurulumu içindir. Nihai koşu animasyonu Character Concept v1 ile görsel olarak uyumlu olur.

**Çalışma sınırları (2026-12-23):** Yalnızca ayrı bir test sahnesi kullanılır; `Game.unity` ve Faz 04 kodları değiştirilmez; mevcut 55 test korunur; test APK'sı ve tablet performansı ayrıca raporlanır.

**Ürün sahibinden gelecekler**
1. Nötr A-pose katmanlı dosya (`Koji.psd` veya `Koji.psb`, §9–§10).
2. Atkı ve kafa bandı ucu şerit dokuları (§9.6).
3. ✅ Orijinal sembol ve krem-beyaz üretim kopyası mevcut (§3.3).

**Teknik lider yapacakları (ayrı onayla; Game sahnesine ve Faz 04 koduna dokunmadan, ayrı bir test sahnesinde)**
1. Katmanlı dosyayı PSD Importer ile aktarma (karakter rig modu, `_Guide` ve `_Reference` hariç), Sprite Atlas. Çözünürlük (A-pose ölçeğinde ≈ 565 PPU tam çözünürlük, §9.2 / içe aktarmada küçültülmüş) keskinlik ve belleğe bakılarak seçilir.
2. Kemik yapısı: §9.3'teki 16 kemik (`Hips` kök → `Spine` → `Neck` → `Head`; her kol ve bacakta üç kemik). Parçalar tek kemiğe %100 bağlı (kesik parça görünümü, ağ deformasyonu yok). Kemik konumları `_Guide/Joints` işaretlerinden alınır.
3. Bağlantı noktaları (§9.4): `ScarfAnchor` (Spine), `HeadbandTailAnchor_Upper/Lower` (Head); pivot ayak tabanında. Sorting Group ile karakter ve zincirler tek grupta sıralanır.
4. A-pose'dan kemik döndürerek 4 anahtar karelik teknik koşu döngüsü. **Bu döngü yalnızca teknik doğrulama içindir** (rig'in eklemlerde boşluk bırakıp bırakmadığını görmek); nihai koşu animasyonunda akıcılık için daha fazla anahtar kare ve ara poz kullanılır.
5. Atkı şerit dokusunun prosedürel zincire uygulanması.
6. Ölçüm ve kontrol: gerçek boyutta (Tab S9 FE'de ≈ 210 px) ekran görüntüleri; Tab S9 FE'de FPS, kare süresi ve çizim çağrısı sayısı.

**Kabul ölçütleri**
- Silüet 210 px boyda tanınabilir; saç, maske ve kıyafet tek bir koyu kütleye dönüşmez.
- Sembol tanınabilir; şekli kaynak dosyayla birebir aynı.
- Koşu döngüsü boyunca eklemlerde boşluk veya kopukluk yok.
- Atkı geniş kumaş formunu koruyor; kafa bandı uçları ayrı ve daha küçük hareket ediyor.
- Tab S9 FE'de 60 FPS korunuyor.
- Mevcut 55 otomatik test geçmeye devam ediyor.
- Sonuç raporlanır; ürün sahibi yöntemi onaylar veya değiştirir (OD-15).

---

## 9. A-pose rig referansı ve katmanlı dosya hazırlama

> ✅ **YENİDEN GEÇERLİ (revizyon 2, 2026-12-23):** Bu bölümün tamamı rig için geçerlidir. Değişiklikler: esas tasarım yeni Run kareleridir, kemik mimarisi genişletildi, sembol kaldırıldı ve açık işler yeniden açıldı — hepsi §9.10'da.
>
> 📦 Önceki not (revizyon 1, arşiv): Bu bölümün rig'e ait kısımları artık uygulanmaz. O dönemde geçerli kalanlar:
> - A-pose referansı, kol düzeltmesi çalışma kopyası ve `ArtSource/Koji/_Archive/APose/koji-apose_v001.psd` **silinmez**; kare çizimleri için **model sayfası ve ölçü şablonu** olarak kullanılır (oranlar, renkler, `_Guide` katmanındaki zemin çizgisi, pivot ve çarpışma kutusu).
> - §9.1'deki saydamlık kuralı (alfa otomatik 255'e çekilmez, kenar yumuşatması korunur) ve §9.2'deki koordinat sistemleri kare çiziminde de geçerlidir.
> - §9.6.1'deki açık işler (Scarf/Head ve Torso/Leg_R sıra uyumsuzlukları, `Foot_R` yeniden çizimi, sol omuz kapağı rötuşu) rig için gerekliydi; ~~artık kapandı~~ → **revizyon 2'de yeniden açık** (§9.10).

### 9.1 Referans dosyası

✅ **KESİN (2026-12-23)**
- **A-pose rig referansı:** `Docs/ArtReferences/Koji/_Archive/koji-apose-base_v001.png`. Koji'nin rig ve animasyon üretiminde kullanılacak ana A-pose referansıdır. Karakter tasarımı ve poz bu görselden alınır; teknik lider tasarımı yeniden yorumlamaz.
- Görsel **tek parça (düz) bir resimdir; katmanlı PSD/PSB değildir.** Tek parça sprite olarak Unity'ye alınmaz, otomatik olarak parçalanmaz ve araçla değiştirilmez. Parçalar §9.6'daki süreçle ürün sahibi tarafından ayrılır.
- **Korunacak özellikler:** chibi oranlar ve büyük kafa, sivri koyu lacivert saç, turuncu kafa bandı, koyu lacivert yüz maskesi ve kıyafet, turuncu geniş ve akışkan atkı, turuncu kemer, beyaz (lavanta tonlu) bacak sargıları, turuncu-lacivert ayakkabılar, kalın dış hat ve cel-shading.

**Dosya ölçümleri:** 1312 × 1199 px, arka plan şeffaf, sembol alanı boş (✓). Karakterin iç pikselleri ≈ %99 opak (alfa 253; Concept v1'de de aynı).

✅ **KESİN (2026-12-23) — saydamlık:** Alfa değerleri **otomatik olarak 255'e dönüştürülmez.** Katman ayrıştırma sırasında kenar yumuşatması (anti-aliasing) ve orijinal saydamlık korunur. Seçimler keskin kenarlı (yumuşatmasız, büyütme/küçültme yapılmadan) alınır; parça kenarındaki yarı saydam pikseller olduğu gibi parçayla gider. İç bölgedeki alfa 253 değeri de değiştirilmez; etkisi ilk teknik denemede ekranda kontrol edilir ve gerekirse çözüm ürün sahibine sunulur.

### 9.1.1 A-pose tanımı

✅ **KESİN (2026-12-23)**
- **Kollar:** omuzdan **yataydan (T-pose çizgisinden) yaklaşık 30–45° aşağıya** açık. (Açı, omuz eklemi → dirsek eklemi doğrusunun yatayla yaptığı açıdır; 0° = T-pose, 90° = kol gövdeye yapışık.)
- **Dirsekler:** yalnızca **hafif kırık.** 💡 Ölçü önerisi: üst kol ile ön kol arasındaki kırık **≤ 10–15°**; 35–40° gibi belirgin bükülme kullanılmaz.
- **Bacaklar:** hafif açık, dizler hafif kırık; ayakların ikisi de **sağa** (koşu yönüne) bakar.
- **Gövde ve baş:** dik, sağa dönük 3/4 açı (Concept v1 ile aynı yön).

**Mevcut referansın değerlendirmesi (2D görüntü üzerindeki açılar, ±5°):**

| Ölçü | Sağ kol (`_R`, yakın) | Sol kol (`_L`, uzak) | Hedef | Sonuç |
|---|---|---|---|---|
| Üst kol, yataydan aşağı | ≈ 38° | ≈ 54° | 30–45° | Sağ ✓ · Sol ✗ (≈ 9° fazla kapalı) |
| Dirsek kırığı | ≈ 27° | ≈ 7° | ≤ 10–15° | Sağ ✗ (fazla bükük) · Sol ✓ |
| Ayak yönü | sola ✗ | sağa ✓ | sağa | `Foot_R` yeniden çizilir (§9.5 madde 1) |

Önceki raporda dirsekler için verilen "35–40°" değeri kaba bir tahmindi; yakın ölçümde yukarıdaki değerler bulundu.

**Değerlendirme:** Referans, tanıma **tam olarak uymuyor** (sağ dirsek ve sol üst kol). Kesik parça rig'inde dinlenme açısı çizim kalitesini bozmaz; ancak A-pose standardı ve eklem kapaklarının doğru çizilmesi için kollar düzeltilir.

### 9.1.2 Kol düzeltmesi (A-pose standardına getirme)

✅ **KESİN (2026-12-23, ürün sahibi onayı)**
- Düzeltme **yalnızca katmanlı üretim dosyasında** yapılır. **Orijinal PNG referansı (`koji-apose-base_v001.png`) değiştirilmez.**
- Yeniden çizim değil, ayrılmış parçaların **eklem pivotu etrafında döndürülmesidir**; ardından eklem bölgeleri tamamlanır. Silüet bütünlüğü ve mevcut ışık yönü (sol üst) korunur.

| Kol | Döndürülen parçalar | Dönme merkezi | Döndürme | Korunan |
|---|---|---|---|---|
| Sağ (`_R`) | `Forearm_R` + `Hand_R` (birlikte) | Sağ dirsek (615, 785) | **17°** (onaylanan aralık 15–20°), dirseği düzleştiren yönde: el yukarı ve dışa (sola) gider | `UpperArm_R` hiç dönmez → üst kol **38°** kalır |
| Sol (`_L`) | `UpperArm_L` + `Forearm_L` + `Hand_L` (birlikte) | Sol omuz (960, 725) | **10°** yukarı: el yukarı ve dışa (sağa) gider | Ön kol üst kolla birlikte döner → dirsek kırığı **7°** kalır |

💡 Döndürme yönü Krita'da açı işaretine göre değil, **hedef koordinatlara göre** doğrulanır: döndürmeden sonra bilek ve yumruk ucu işaretleri aşağıdaki hedef noktalara (±3 px) oturmalıdır.

**Hedef açılar** (2D görüntü üzerinde; döndürme sonrası `_Guide/Joints`'ten ölçülerek doğrulanır):

| Ölçü | Sağ kol önce → **hedef** | Sol kol önce → **hedef** | Tanım | Kabul aralığı |
|---|---|---|---|---|
| Üst kol, yataydan aşağı | 38° → **38°** | 54° → **44°** | 30–45° | Sağ 36–40°, sol 40–45° |
| Ön kol, yataydan aşağı | 65° → **48°** | 47° → **37°** | — | — |
| Dirsek kırığı | 27° → **10°** | 7° → **7°** | ≤ 10–15° | Sağ 7–12°, sol 5–9° |
| Parça uzunlukları (değişmez) | üst kol 102 px · ön kol 96 px · el 74 px | üst kol 93 px · ön kol 88 px · el 72 px | — | ±2 px |

⚠ Sol üst kol hedefi (44°), tanımın üst sınırına (45°) yakındır. Doğrulamada 45°'yi aşarsa döndürme 12°'ye çıkarılır (hedef 42°); bu, onaylanan "yaklaşık 10°" içinde kabul edilir.

**Hedef eklem koordinatları:** §9.3 tablosu artık **döndürme sonrası hedef** değerleri gösterir. Referanstaki (döndürme öncesi) değerler karşılaştırma için aşağıdadır.

| Nokta | Referans A (px) | **Hedef A (px)** | **Hedef C (birim)** |
|---|---|---|---|
| Sağ omuz | (695, 722) | (695, 722) — değişmez | (−0,204, 0,811) |
| Sağ dirsek | (615, 785) | (615, 785) — dönme merkezi | (−0,345, 0,699) |
| Sağ bilek | (575, 872) | **(551, 857)** | (−0,458, 0,572) |
| Sağ yumruk ucu | (545, 940) | **(503, 913)** | (−0,543, 0,473) |
| Sol omuz | (960, 725) | (960, 725) — dönme merkezi | (0,265, 0,805) |
| Sol dirsek | (1015, 800) | **(1027, 789)** | (0,384, 0,692) |
| Sol bilek | (1075, 865) | **(1098, 843)** | (0,510, 0,596) |
| Sol yumruk ucu | (1115, 925) | **(1147, 895)** | (0,596, 0,504) |

**Döndürme sonrası oluşacak boşluk, örtüşme ve eksik alanlar** (sırayla `Hand` < `Forearm` < `UpperArm`; yakın kol gövdenin önünde, uzak kol arkasında — §3.6):

| Bölge | Ne olur | Yapılacak |
|---|---|---|
| **Sağ dirsek — iç taraf** (gövdeye bakan alt-sağ yüz) | Kol düzleşince dirseğin iç tarafı açılır; kol ağzı ile sargı arasında **boşluk** oluşur | `Forearm_R`'nin üst ucu (dirsekteki ten bandı) dirsek pivotu (615, 785) merkezli **tam yuvarlak kapak** olarak tamamlanır (yarıçap ≈ 35 px, ön kolun dirsekteki yarı genişliği); ten rengi ve gölge tonu mevcut banttan alınır |
| **Sağ dirsek — dış taraf** (üst-sol yüz) | Ön kolun üst ucu kol ağzının **altına girer** (örtüşme) | `UpperArm_R` üstte olduğu için gizlenir; kol ağzının alt dış hattı kesintisiz kalmalı. Ten bandının görünen boyu biraz kısalır — kabul |
| **Sağ bilek** | Bilek açısı değişmez (el ön kolla birlikte döner) | Ek iş yok; mevcut bilek kapağı §9.7'ye göre tamamlanır |
| **Sağ omuz** | Değişmez | Ek iş yok |
| **Sol omuz — koltuk altı** (alt-iç taraf) | Kol 10° açılınca üst kol ile gövde arasında **boşluk** oluşur; gövdenin daha önce kolun arkasında kalan **yan kenarı görünür hâle gelir** | `UpperArm_L`'nin üst ucu omuz pivotu (960, 725) merkezli **yuvarlak kapak** olarak tamamlanır (yarıçap ≈ 40 px); `Torso`'nun sağ yan kenarı ve dış hattı koltuk altı bölgesinde çizilir (≈ x 965–1000, y 745–800) |
| **Sol omuz — üst taraf** | Üst kolun üst ucu gövdenin ve `Scarf_Wrap`'in **altına girer** | Uzak kol gövdenin arkasında olduğu için gizlenir; ek iş yok |
| **Sol dirsek ve bilek** | Kırık açıları değişmez (kol bütün olarak döner) | Ek iş yok; mevcut kapaklar §9.7'ye göre tamamlanır |
| **Silüet** | Sağ yumruk ≈ 50 px sola-yukarı, sol yumruk ≈ 44 px sağa-yukarı kayar; kol ile gövde arasındaki boşluk büyür (okunabilirlik artar) | Her iki yumruk tuval içinde kalır (sol yumruk dış kenarı ≈ x 1185 < 1312); kollar zaten çarpışma kutusunun dışındaydı, değişiklik yok |
| **Işık** | Döndürülen parçaların içindeki parlak/gölge tonları da döner (sağda 17°, solda 10°) | Parlak tonlar hâlâ üst/sol yüzde kalır; ışık yönünden sapma gözle görülürse yalnızca parlak kenar şeritleri sol üst ışığa göre rötuşlanır (biçim değişmez) |

**Uygulama kuralları (katmanlı dosyada):**
1. Parçalar önce §9.6 adım 3'e göre ayrılır ve tamamlanır; **döndürülmemiş kopyalar** düzenlenebilir çalışma dosyasında gizli `_Work` grubunda saklanır (Unity'ye alınmaz).
2. Her kol grubu **tek seferde**, ayrılmış orijinal piksellerden döndürülür; aynı parça tekrar tekrar döndürülmez (her döndürme kenarı biraz yumuşatır). Krita dönüştürme aracında dönme merkezi eklem işaretine taşınır; süzme (filter) **Bicubic**.
3. Döndürme kenar yumuşatmasını yeniden hesaplar; bu kabul edilir. Alfa **elle veya otomatik 255'e çekilmez** (§9.1).
4. Boşluklar yukarıdaki tabloya göre tamamlanır; dış hat kalınlığı ve gölge tonları referansla aynı tutulur.
5. `_Guide/Joints` kol işaretleri hedef koordinatlara taşınır.

**Doğrulama:** Ürün sahibi döndürme ve tamamlama sonrasında, `_Guide/Joints` görünür hâlde düz bir kontrol görüntüsü dışa aktarır: `ArtSource/Koji/_Archive/APose/Checks/koji-apose-armfix-check_v001.png` (aynı 1312 × 1199 tuval). Teknik lider bu görüntüde açıları ve parça uzunluklarını **salt okunur** ölçer, yukarıdaki kabul aralıklarıyla karşılaştırır ve §9.3'ü ölçülen değerlerle günceller.

#### 9.1.3 Uygulama sonucu: çalışma kopyası v001 (2026-12-23)

Ürün sahibinin onayıyla düzeltmeyi teknik lider uyguladı. Döndürme ve dolgu bir betikle yapıldı; görsel yapay zekâ ile yeniden üretilmedi.

- **Çalışma kopyası:** `ArtSource/Koji/_Archive/APose/Work/koji-apose-armfix_v001/`.
  - İçinde tam tuval PNG katmanları, gizli `_Work/` klasörü ve birleştirme sırasını açıklayan `LAYERS.md` var.
  - Bu klasör PSD/PSB değildir. Katmanlı üretim dosyası ayrı onayla hazırlanacak.
- **Kontrol görseli:** `ArtSource/Koji/_Archive/APose/Checks/koji-apose-armfix-check_v001.png`. Görselde eklemler, eski konumlar, omuz yatayı, açı yayları ve ölçüm etiketleri işaretli.
- **Orijinal PNG değişmedi:** SHA-256 değeri işlem öncesinde ve sonrasında aynı (`27A18604…392D`).

| Ölçüm | Sağ kol (yakın) | Kabul | Sol kol (uzak) | Kabul |
|---|---|---|---|---|
| Uygulanan döndürme | Ön kol + el, dirsek (615,785) etrafında 17° | 15–20° | Tüm kol, omuz (960,725) etrafında 10° yukarı | 10° (gerekirse 12°) |
| Piksel kütle ekseniyle doğrulanan döndürme | **17,0°** | — | **−10,0°** | — |
| Üst kolun yataya göre açısı | **38,2°** | 36–40 ✅ | **43,7°** | 40–45 ✅ |
| Ön kolun yataya göre açısı | 48,3° | — | 37,3° | — |
| Dirsek bükülmesi | **10,1°** | 7–12 ✅ | **6,5°** | 5–9 ✅ |
| Parça boyları üst kol / ön kol / el (px) | 102 / 96 / 74 | ±2 ✅ | 93 / 88 / 72 | ±2 ✅ |

- **Ölçüm yöntemi:**
  - Döndürme açısı, her katmanın alfa kütlesinin ana ekseninden ölçüldü (döndürme öncesine ve sonrasına bakıldı). Bu ölçüm görüntüdeki piksellerin gerçekten 17° ve 10° döndüğünü doğrular.
  - Eklem konumları, referans eklemlerin aynı pivot ve açıyla döndürülmesinden hesaplandı.
  - Parça boyları döndürmeyle değişmez.
- **Tamamlanan bölgeler:**
  1. Sağ dirsek: ön kolun üst ucu, manşet altında ten rengiyle kapak olarak uzatıldı. Dış yandaki manşet içi ile manşet ve ön kol konturunun birleştiği köşe, kenar yumuşatmalı siyah dolguyla kapatıldı.
  2. Sol koltuk altı: açılan boşluk siyah konturla dolduruldu ve içine gölgedeki gövde yan yüzü lacivert (24,25,55) tonla çizildi. Alt kenar yuvarlatıldı.
  3. Sol omuz üstü: omuz pedi ile yükselen kol konturunun birleştiği iç köşe yumuşatıldı.
  4. Bilekler ve sol dirsek: açıları değişmediği için ek iş gerekmedi.
- **Katman kararı:** Omuz pedi (sol) gövdede bırakıldı. Kol, gövdenin, pedin ve atkı sargısının arkasında kalır. Bu, §3.6'daki sırayla uyumludur.
- **Alfa:**
  - 255'e zorlama yapılmadı; kenar yumuşatma korundu.
  - Alfası 255 olan piksel sayısı kaynakta 1369, sonuçta 1396. Fark, katmanların birleştiği dikişlerdeki yuvarlamadan geliyor.
  - Kenar piksel sayısı (a < 250) kaynakta 37 066, sonuçta 35 893.
  - Üst üste binen katmanlar birleştirmede kaynağın 253 tavanını aşmasın diye o noktalarda alfa 253'te tutuldu. Bu yüzden katmanlar yeniden birleştirildiğinde birleştirilmiş dosyadan en fazla 3/255 sapma olur.
- **Siluet:**
  - Sağ yumruk sola ve yukarı kaydı: parçanın x aralığı 497–669 → 463–669, alt sınırı y 955 → 935.
  - Sol yumruk sağa ve yukarı kaydı: x aralığı 944–1152 → 955–1178, alt sınırı y 953 → 929.
  - İçeriğin dış sınırı değişmedi (x 110–1243, y 1–1189); tuvalin içinde kalıyor.
- **Ürün sahibinin bakması gereken yerler** (kontrol görselinde, %200 yakınlaştırarak):
  - sol koltuk altındaki yeni lacivert gövde yan yüzü;
  - sağ manşet açıklığının iç tarafı;
  - döndürülen parçalardaki fırınlanmış ışıkların sol üst ışık yönüyle uyumu (17° ve 10° döndüler; şu an göze batan bir sapma görülmüyor).

### 9.2 Koordinat sistemi ve ölçek

💡 **ÖNERİ**
- **Katmanlı dosya aynı tuval boyutunda (1312 × 1199 px) ve aynı konumda hazırlanır.** Referans yeniden ölçeklenmez ve kaydırılmaz; böylece aşağıdaki koordinatlar katmanlı dosyada da birebir geçerlidir ve çizgi kalitesi bozulmaz. (Önceki 2048 × 2048 tuval önerisinin yerini alır.)
- **Ölçek:** ≈ **565 px = 1 birim** (PPU 565). Bu ölçekte kafatası üstü ≈ 1,56 birim, saç sivrilerinin en üstü ≈ 2,07 birim olur. Kesin değer ilk teknik denemede belirlenir.
- **Ölçüm hassasiyeti:** Eklem noktaları görselden ölçülmüştür (yaklaşık ±10 px). Kesin konumlar katmanlı dosyadaki `_Guide/Joints` işaretleriyle belirlenir; işaretler değişirse bu tablolar güncellenir.

**Üç koordinat sistemi — karıştırılmaması gerekir:**

| Sistem | Başlangıç (0, 0) | x yönü | y yönü | Birim | Nerede kullanılır |
|---|---|---|---|---|---|
| **A) Çizim pikseli** (bu belgedeki tüm `px` değerleri) | Tuvalin **sol üst** köşesi | sağa + | **aşağı +** | piksel | Krita / Photoshop imleç konumu, `_Guide/Joints` |
| **B) Unity sprite pikseli** | Tuvalin **sol alt** köşesi | sağa + | **yukarı +** | piksel | Unity Sprite Editor / Skinning Editor |
| **C) Unity dünya (karakter yerel)** | **Koji'nin kök pivotu** = iki ayağın ortası, ayak tabanı: A'da **(810, 1180)** | sağa + | **yukarı +** | birim (1 birim = PPU piksel) | Kemik konumları, `Koji` nesnesinin yerel koordinatları, çarpışma kutusu |

**Dönüşüm formülleri** (W = 1312 tuval genişliği, H = 1199 tuval yüksekliği, PPU = 565):

```
A → B :  x_B = x_A                 y_B = H − y_A            ( = 1199 − y_A )
A → C :  x_C = (x_A − 810) / PPU   y_C = (1180 − y_A) / PPU
C → A :  x_A = 810 + x_C · PPU      y_A = 1180 − y_C · PPU
A → normalize sprite pivotu (0–1, sol alt başlangıç):
         u = x_A / W               v = (H − y_A) / H
```

- **Kök pivot normalize:** u = 810 / 1312 = **0,6174**, v = 19 / 1199 = **0,0158**. Unity'de PSD Importer → Character Rig → **Pivot = Custom** alanına bu değer girilir. (Paket belgesi Custom pivot'un X/Y değeri aldığını söylüyor; değerin 0–1 normalize ve sol alt başlangıçlı olduğu, Unity sprite pivot kuralıdır — ilk içe aktarmada sahnede ölçülerek **doğrulanacak.**)
- **Küçültülerek içe aktarılırsa:** dokular s oranında küçültülürse (ör. s = 0,5) PPU da aynı oranla çarpılır (565 · s). C koordinatları (birim) değişmez; A ve B piksel değerleri s ile çarpılır.
- **Çalışılmış örnek — sağ diz:** A = (700, 1015) → B = (700, 184) → C = ((700 − 810) / 565, (1180 − 1015) / 565) = **(−0,195, 0,292)** birim.
- **Krita notu:** Krita cetvel ve imleç konumunu sol üstten verir (A). Ölçü birimi **piksel** seçilmeli, belge çözünürlüğü değiştirilmemelidir. Kılavuz işaretleri tam piksel değerlerine konur.
- **Çarpışma kutusu (0,8 × 1,6 birim):** A'da x 584–1036, y 276–1180.

### 9.3 Kemikler ve pivot noktaları (16 kemik)

Her kemik **başlangıç noktasında (pivot)** döner ve **bitiş noktasına** doğru uzanır. Zincir içindeki bir kemiğin bitişi, çocuk kemiğinin başlangıcıyla aynı noktadır; uç kemiklerin (baş, eller, ayaklar) bitişi ayrıca ölçülmüştür. `Hips` ve `Spine` birden fazla çocuğa sahiptir; bunların bitişi omurga zincirindeki çocuğun (`Spine`, `Neck`) başlangıcıdır. Koordinatlar: **A** = çizim pikseli (sol üst başlangıç, y aşağı), **C** = Unity birimi (kök pivot başlangıç, y yukarı); §9.2.

| # | Kemik | Ebeveyn | Başlangıç (pivot / eklem) | Başlangıç A (px) | Başlangıç C (birim) | Bitiş | Bitiş A (px) | Bitiş C (birim) | Bağlı sprite'lar |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `Hips` | — (kök) | Leğen merkezi | (838, 885) | (0,050, 0,522) | `Spine` başlangıcı | (845, 760) | (0,062, 0,743) | `Belt` |
| 2 | `Spine` | `Hips` | Göğüs | (845, 760) | (0,062, 0,743) | `Neck` başlangıcı | (848, 705) | (0,067, 0,841) | `Torso`, `Scarf_Wrap` |
| 3 | `Neck` | `Spine` | Boyun kökü (atkının altında) | (848, 705) | (0,067, 0,841) | `Head` başlangıcı | (850, 655) | (0,071, 0,929) | — (yalnızca eklem) |
| 4 | `Head` | `Neck` | Baş dönüş noktası (çene altı) | (850, 655) | (0,071, 0,929) | Kafatası üstü (tahmini) | (850, 320) | (0,071, 1,522) | `Head`, `Hair_Back`, `Hair`, `Hair_Front`, `Headband`, `HeadbandSymbol` |
| 5 | `UpperArm_R` | `Spine` | **Sağ omuz** (atkı altında, tahmini) | (695, 722) | (−0,204, 0,811) | Sağ dirsek | (615, 785) | (−0,345, 0,699) | `UpperArm_R` |
| 6 | `Forearm_R` | `UpperArm_R` | **Sağ dirsek** | (615, 785) | (−0,345, 0,699) | Sağ bilek ◆ | (551, 857) | (−0,458, 0,572) | `Forearm_R` |
| 7 | `Hand_R` | `Forearm_R` | **Sağ bilek** ◆ | (551, 857) | (−0,458, 0,572) | Yumruk ucu ◆ | (503, 913) | (−0,543, 0,473) | `Hand_R` |
| 8 | `UpperArm_L` | `Spine` | **Sol omuz** (atkı altında, tahmini) | (960, 725) | (0,265, 0,805) | Sol dirsek ◆ | (1027, 789) | (0,384, 0,692) | `UpperArm_L` |
| 9 | `Forearm_L` | `UpperArm_L` | **Sol dirsek** ◆ | (1027, 789) | (0,384, 0,692) | Sol bilek ◆ | (1098, 843) | (0,510, 0,596) | `Forearm_L` |
| 10 | `Hand_L` | `Forearm_L` | **Sol bilek** ◆ | (1098, 843) | (0,510, 0,596) | Yumruk ucu ◆ | (1147, 895) | (0,596, 0,504) | `Hand_L` |
| 11 | `Thigh_R` | `Hips` | **Sağ kalça** | (770, 900) | (−0,071, 0,496) | Sağ diz | (700, 1015) | (−0,195, 0,292) | `Thigh_R` |
| 12 | `Shin_R` | `Thigh_R` | **Sağ diz** | (700, 1015) | (−0,195, 0,292) | Sağ ayak bileği | (690, 1105) | (−0,212, 0,133) | `Shin_R` |
| 13 | `Foot_R` | `Shin_R` | **Sağ ayak bileği** | (690, 1105) | (−0,212, 0,133) | Ayakkabı burnu ⚠ | (590, 1150) | (−0,389, 0,053) | `Foot_R` |
| 14 | `Thigh_L` | `Hips` | **Sol kalça** | (905, 900) | (0,168, 0,496) | Sol diz | (932, 1020) | (0,216, 0,283) | `Thigh_L` |
| 15 | `Shin_L` | `Thigh_L` | **Sol diz** | (932, 1020) | (0,216, 0,283) | Sol ayak bileği | (935, 1105) | (0,221, 0,133) | `Shin_L` |
| 16 | `Foot_L` | `Shin_L` | **Sol ayak bileği** | (935, 1105) | (0,221, 0,133) | Ayakkabı burnu | (1040, 1150) | (0,407, 0,053) | `Foot_L` |

⚠ `Foot_R` bitişi şu an sola bakan ayakkabının burnudur. Ayakkabı sağa bakacak şekilde yeniden çizilince (§9.5 madde 1) bitiş noktası sağa, yaklaşık **(790, 1150)** civarına taşınır ve `_Guide/Joints`'ten yeniden ölçülür.

◆ **Kol düzeltmesi sonrası değer** (§9.1.2): sağ ön kol ve el dirsek etrafında 17°, sol kol omuz etrafında 10° döndürülmüş konumlar. Referans PNG'deki (döndürme öncesi) değerler §9.1.2'deki karşılaştırma tablosundadır. Omuz konumları değişmez.

✅ **Çalışma kopyası v001'de doğrulandı** (§9.1.3). Ölçülen ondalıklı konumlar:
- sağ bilek (551,3; 856,5), sağ yumruk ucu (502,7; 912,8);
- sol dirsek (1027,2; 789,3), sol bilek (1097,6; 842,9), sol yumruk ucu (1147,4; 895,0).

Tablodaki yuvarlanmış değerler bunlarla ±1 px içinde uyumlu. Açılar kabul aralıklarında.

**Eşleşme kontrolü (2026-12-23):**
- 16 kemik = 16 başlangıç noktası + 16 bitiş noktası; tabloda boş alan yok.
- §3.6'daki 21 sprite katmanının her biri **tam olarak bir** kemiğe bağlı; açıkta kalan katman yok. Hiçbir katman iki kemiğe bağlı değil.
- Sprite'ı olmayan tek kemik `Neck` — bilinçli: başın gövdeden ayrı eğilmesi için eklem olarak kalır; boyun `Scarf_Wrap` altında görünmez.
- Her eklem (omuz, dirsek, bilek, kalça, diz, ayak bileği) iki tarafta da tek bir kemiğin başlangıcıdır; ebeveyn zinciri hiyerarşi şemasıyla aynıdır.
- Atkı ve kafa bandı uçları kemik değildir; bağlantı noktaları §9.4'tedir (16 kemik sayısına dahil değil).

**Hiyerarşi:**

```
Hips
├─ Spine
│  ├─ Neck → Head
│  ├─ UpperArm_R → Forearm_R → Hand_R
│  └─ UpperArm_L → Forearm_L → Hand_L
├─ Thigh_R → Shin_R → Foot_R
└─ Thigh_L → Shin_L → Foot_L
```

### 9.4 Atkı ve kafa bandı uçlarının bağlantı noktaları

Bu noktalar kemik değildir; ilgili kemiğin altında boş nesnelerdir (Transform). Prosedürel zincirler buradan başlar ve gövde parçalarından bağımsız hareket eder.

| Nokta | Ebeveyn kemik | Konum | Piksel (x, y) | Birim (x, y) |
|---|---|---|---|---|
| `ScarfAnchor` | `Spine` | `Scarf_Wrap`'in sırt (sol) tarafı, kuyruğun çıktığı yer | (605, 680) | (−0,363, 0,885) |
| `HeadbandTailAnchor_Upper` | `Head` | Başın arkası, üst uç çıkışı | (600, 415) | (−0,372, 1,354) |
| `HeadbandTailAnchor_Lower` | `Head` | Başın arkası, alt uç çıkışı | (590, 470) | (−0,389, 1,257) |

- Atkı kuyruğu `Scarf_Wrap`'in kenarının biraz **içinden** başlar; kökü sargının altında kaldığı için ek yeri görünmez.
- Kafa bandı uçlarının kökü saçın (`Hair_Back`) altında kalır.
- 📦 **Sembol yerleşimi (arşiv; sembol kullanılmıyor, §3.3):** bandın ön yüz merkezi ≈ (935, 410); bant bu noktada ≈ 90 px yüksekliğinde ve hafif eğik. Sembol yüksekliği ≈ 60–65 px (bandın ~%70'i). Yerleştirme yalnızca taşıma, döndürme ve orantılı ölçekleme ile yapılır (§3.3).

**Referanstaki boyutlar ve Faz 04 ayarlarıyla karşılaştırma** (Faz 04 ayarları **değiştirilmedi**; ilk teknik denemede ürün sahibinin onayıyla güncellenir):

| Ölçü | A-pose referansı | Faz 04 ayarı |
|---|---|---|
| Atkı kuyruğu uzunluğu | ≈ 0,92 birim | ≈ 1,19 birim |
| Atkı kuyruğu genişliği | kökte ≈ 0,21, en geniş yerde ≈ 0,34 birim | 0,16 → 0,06 birim |
| Kafa bandı uçları uzunluğu | ≈ 0,53–0,54 birim | ≈ 0,34 birim |

### 9.5 Rigging açısından sorunlu bölgeler

| # | Bölge | Sorun | Öneri |
|---|---|---|---|
| 1 | **Sağ (yakın taraf) ayakkabı (`Foot_R`)** | Burnu **sola** (dışa) bakıyor; sol ayakkabı sağa bakıyor. Sağa koşan karakterde iki ayak da sağa bakmalı; aksi halde koşu döngüsünde ayak geri geri basıyormuş gibi görünür | ✅ **KESİN (2026-12-23):** `Foot_R` burnu sağa bakacak şekilde **yeniden çizilir. Aynalama (yatay çevirme) yapılmaz.** Işık yönü (sol üst) ve gölgelendirme yönü korunur: parlak tonlar üst/sol yüzde, gölge tonları alt/sağ yüzde kalır. Biçim, renk, dış hat kalınlığı ve taban rengi için `Foot_L` örnek alınır, ancak kopyalanıp çevrilmez. Yakın taraf olduğu için `Foot_L`'den biraz büyük görünebilir (3/4 açı) |
| 2 | **Atkı kuyruğu** | Görselde gövdeye bağlı, savrulmuş hâlde çizili | Kuyruk katmanlı dosyaya alınmaz; `Scarf_Wrap` ayrı katman olur; kuyruk düz şerit doku olarak ayrıca çizilir (§9.8). Kuyruğun arkasında kalan alan boşluktur; tamamlanacak gövde bölgesi yok |
| 3 | **Kafa bandı uçları** | Görselde çizili ve arka saç sivrilerinin üstünden geçiyor | Uçlar katmanlı dosyaya alınmaz (prosedürel); altlarında kalan **arka saç sivrileri tamamlanır** (x ≈ 300–620, y ≈ 340–560 bölgesi) |
| 4 | **Atkı sargısı (`Scarf_Wrap`)** | Boynu, iki omzu ve göğsün üstünü örtüyor | Avantaj: boyun ve omuz eklemlerini gizler. Altında kalan **omuz kapakları, boyun ve göğüs** tamamlanmalı; çenenin alt kenarı sargının altına uzatılmalı |
| 5 | **Bol pantolon** | İki bacak kasıkta tek şekil gibi birleşik; diz pantolonun içinde | `Thigh_R` / `Thigh_L` ayrılır; iç bacak bölgeleri tamamlanır. Diz pivotu pantolon ağzının hemen üstünde; `Shin` sargısı yukarı doğru pantolonun içine uzatılır (yuvarlak kapak) |
| 6 | **Kimono eteği ve kemer** | Kemerin altındaki etek parçaları kalçanın üstünde | Etek `Torso` içinde kalır, kemer (`Belt`) ayrı katman olur ve sağ bacağın önünde çizilir; kemer altındaki bel bölgesi tamamlanır |
| 7 | **Kollar** | Sağ dirsek ≈ 27° kırık (hedef ≤ 10–15°); sol üst kol yataydan ≈ 54° aşağı (hedef 30–45°); §9.1.1 | ✅ Katmanlı dosyada parçalar eklem pivotları etrafında döndürülür; boşluk ve örtüşmeler §9.1.2'deki tabloya göre tamamlanır. Ayrıca: sol kolun gövdeye yakın iç kısmı ve sağ kolun kol ağzı altında kalan ten bölgesi tamamlanır; dirsek kapakları 0–140° aralığına göre çizilir |
| 8 | **Saç ve kulak** | Kulak saçın önünde, bazı tutamlar bandın üstünde | `Hair_Back` / `Hair` / `Hair_Front` ayrımı (§3.6); saçın altında kalan kafatası tamamlanır |
| 9 | **Saç taşması** | Saç sivrileri ≈ 2,07 birime çıkıyor (kutunun ≈ 0,47 birim üstü); yerde taklada (0,8 birim) top pozu büyük görünebilir | Takla pozları için `Hair_Tuck` alternatif sprite'ı (sonraki aşama); ilk denemede en alçak engel altında görsel kontrol |
| 10 | **Gövde açısı** | Gövde Concept v1'e göre kameraya daha dönük | Koşuda yan görünüm biraz azalabilir; ilk denemede Concept v1 ile karşılaştırılır |
| 11 | **Saydamlık** | İç pikseller ≈ %99 opak (alfa 253) | ✅ Alfa **otomatik olarak 255'e çevrilmez**; kenar yumuşatması ve orijinal saydamlık korunur (§9.1). İki yarı saydam parça üst üste bindiğinde altta kalan renk çok hafif sızabilir; ilk teknik denemede ekranda kontrol edilir |
| 12 | **Ölçek** | Karakter ≈ 880 px; tablette ≈ 210 px görünür | Kaynak ≈ 4 kat büyük; doku belleği ilk denemede ölçülür, gerekirse içe aktarmada küçültülür |

### 9.6 Katmanlı dosyanın hazırlanması (adım adım)

1. **Çalışma dosyası:** Krita (ücretsiz) veya Photoshop'ta **1312 × 1199 px** tuval açılır. A-pose referansı `_Reference` katmanına **ölçeklemeden ve kaydırmadan** (0, 0) konumuna yerleştirilir; kilitlenir, saydamlığı %30–50'ye indirilir.
2. **Kılavuz (`_Guide`, gizli, Unity'ye alınmaz):**
   - `Ground`: y = 1180 zemin çizgisi.
   - `Pivot`: (810, 1180) artı işareti.
   - `Collider`: x 584–1036, y 276–1180 çerçevesi.
   - `Joints`: §9.3'teki 16 kemik başlangıcı, 5 uç bitişi (kafatası üstü, iki yumruk ucu, iki ayakkabı burnu) ve §9.4'teki 3 bağlantı noktası için küçük artı işaretleri (toplam 24). Konumlar **A sistemindedir** (sol üst başlangıç, y aşağı; §9.2). Ürün sahibi bir noktayı daha doğru bulursa işareti kaydırır; tablolar buna göre güncellenir.
3. **Parçalar:** §3.6'daki her katman için:
   1. Parçanın alanı `_Reference` üzerinden seçilir, yeni katmana kopyalanır ve katman adlandırılır. Seçim **yumuşatmasız ve kenar büyütme/küçültme olmadan** yapılır; kopyalanan piksellerin alfa değerleri değiştirilmez (§9.1).
   2. Başka parçanın altında kalan bölgeler tamamlanır (§9.7).
   3. Eklem uçları dairesel kapak olarak çizilir: merkez = `_Guide/Joints` işareti, yarıçap = parçanın o noktadaki yarı genişliği. Kapağın örtülen kısmına dış hat çizilmez.
   4. Dış hat kalınlığı ve gölge tonları referansla aynı tutulur.
4. **Kaldırılacaklar:** atkı kuyruğu ve kafa bandı uçları katmanlara alınmaz (§9.5 madde 2–3).
5. **Düzeltilecekler:**
   - `Foot_R` burnu sağa bakacak şekilde **yeniden çizilir; aynalama yapılmaz**, ışık (sol üst) ve gölge yönü korunur (§9.5 madde 1).
   - Kollar eklem pivotları etrafında döndürülerek A-pose tanımına getirilir: sağ ön kol + el dirsek etrafında 17°, sol kol bütün olarak omuz etrafında 10° (§9.1.2). Ardından boşluklar tamamlanır, `_Guide/Joints` kol işaretleri hedef koordinatlara taşınır ve kontrol görüntüsü dışa aktarılır. Orijinal PNG referansı değiştirilmez.
6. 📦 ~~**Sembol:**~~ (revizyon 2: sembol kullanılmaz, §3.3; aşağıdaki adım arşivdir) `ArtSource/Koji/_Archive/Symbol/koji-symbol-cream.png`, `HeadbandSymbol` katmanı olarak alınır; yalnızca taşıma, döndürme ve **orantılı** ölçekleme ile ≈ (935, 410) merkezine yerleştirilir; katman kilitlenir. Eğme, bükme, perspektif, orantısız ölçekleme yasaktır (§3.3).
7. **Kalite kontrolü:** Her katman tek başına gösterilerek kontrol edilir: kenar yumuşatması ve orijinal saydamlık korunmuş (alfa elle veya otomatik 255'e çekilmemiş), kenarda arka plan rengi kalıntısı (hale) yok, efekt/maske/karışım modu yok, metin katmanı yok, katman adları §10'a uygun. Yeni çizilen (tamamlanan) bölgelerin iç saydamlığı çevresindeki orijinal piksellerle aynı tutulur.
8. **Dışa aktarma:** Krita → `Koji.psd`; Photoshop → `Koji.psb` (Maximize Compatibility açık). Düzenlenebilir çalışma dosyası `ArtSource/Koji/_Archive/APose/koji-apose_v001.kra` (veya `.psd`) olarak saklanır.

#### 9.6.1 Uygulama sonucu: `koji-apose_v001.psd` (2026-12-23)

- **Kaynak:** `Work/koji-apose-armfix_v001/koji-apose-armfix_v001.png` (onaylı kol düzeltmesi). Orijinal referans PNG ve çalışma kopyası değişmedi (SHA-256 önce/sonra aynı).
- **Biçim:** PSD sürüm 1, RGB, 8 bit, 1312 × 1199, katman başına RLE, birleştirilmiş görüntü saydamlıklı. 21 üretim katmanı 7 grupta; her katman tam tuval koordinatında (konum kaydırılmadı). Efekt, maske, metin katmanı yok; karışım modu `Normal`.
- **Gizli gruplar:** `_Alt` (boş), `_Work` (düz çalışma kopyası, döndürülmemiş kol parçaları, `ScarfTail_Source`, `HeadbandTails_Source`), `_Guide` (`Joints` 24 işaret, `Collider`, `Pivot`, `Ground`), `_Reference` (orijinal PNG, kilitli, %40).
- **`HeadbandSymbol`:** boş ve kilitli yer tutucu. ~~Sembol daha sonra orijinal dosyadan eklenir (§3.3).~~ Revizyon 2: sembol kullanılmaz; katman boş kalır ve Unity'ye alınmaz.
- **Atkı kuyruğu ve bant uçları** üretim katmanlarından çıkarıldı (prosedürel); kaynak görüntüleri `_Work` içinde.
- **Tamamlanan gizli bölgeler (piksel):** Head 82 699, Torso 55 844, Thigh_R 13 321, Thigh_L 14 245, Shin_R 7 868, Shin_L 7 003, UpperArm_L 6 872, UpperArm_R 2 589, Hair_Back 2 364, Hand_L 1 477, Hand_R 1 443, Forearm_R 1 087, Forearm_L 1 059; Foot_R/L ve Belt 0. Tamamlama otomatik renk yayma ile yapıldı (alfa 253, çevreyle aynı); örtülü kaldığı sürece görünmez, ancak ⚠ çizim kalitesi taslak düzeyindedir (düz/çizgili dolgu). Ürün sahibi gerekirse elle rötuş yapar.
- **Doğrulama:** Photoshop 2021 dosyayı katmanlı açtı (10 grup + `_Reference`; adlar, gizlilik ve kilit doğru). Bağımsız okuyucu: 41 piksel katmanının tamamı bellektekiyle birebir; birleştirilmiş görüntü ile katmanlardan yeniden birleştirme arasındaki fark en çok 2/255. Önizleme, çalışma kopyasıyla karşılaştırıldığında (uçlar hariç 536 247 piksel) 374 pikselde 3/255'ten büyük fark var; bunların 200'ü bant ucu kesiklerine eklenen yeni dış hattır.
- **Eklem testi (±15°, ±30°):** 13 eklemin 11'inde çekirdekte boşluk yok. `Bilek_R` −30°'de 1 piksel, `Omuz_L` +15°/+30°'de 6/13 piksel boşluk ⚠ (sol omzun gövde tarafı kapağı yetersiz; rötuş gerekir).
- **Kontrol görüntüleri:** `Checks/koji-apose-layered-preview_v001.png`, `-compare_v001.png`, `-layers_v001.png`, `-joints_v001.png`.

⚠ **Belgeyle uyumsuzluklar (öneri, karar bekliyor):**
1. Görselde atkı sargısı çenenin önünde; §3.6 sırası (Scarf_Wrap 95 > Head 90) ile uyumlu, §10 ağacıyla çelişkili. Dosyada `Scarf/` grubu `Head/` grubunun **üstüne** konuldu. Öneri: §10 ağacı buna göre düzeltilsin.
2. Görselde kimono eteği pantolon üstlerinin önünde; §10 ağacıyla (Body > Leg_R) uyumlu, §3.6'daki Thigh_R 72 / Shin_R 70 / Foot_R 71 değerleriyle (Torso 60'ın üstü) çelişkili. Dosya §10 ağacını izler. Öneri: Leg_R değerleri Torso'nun altına (ör. 52–54) çekilsin.
3. `Foot_R` henüz yeniden çizilmedi (orijinal, burnu sola bakıyor); §9.6 adım 5 açık.

### 9.7 Tamamlanması gereken gizli bölgeler

| Katman | Tamamlanacak bölge |
|---|---|
| `Head` | Saçın altındaki kafatası; kulağın arkası; çenenin `Scarf_Wrap` altına giren kısmı |
| `Hair_Back` | Kafa bandı uçlarının altında kalan arka saç sivrileri |
| `Torso` | `Scarf_Wrap` altındaki göğüs ve omuzlar; kol ağızlarının altındaki gövde kenarları; `Belt` altındaki bel |
| `UpperArm_R/L` | `Scarf_Wrap` altındaki omuz kapağı |
| `Forearm_R/L` | Kol ağzının altına giren üst uç (dirsek kapağı) |
| `Hand_R/L` | Sargının altına giren bilek kapağı |
| `Thigh_R/L` | Kasıkta birleşik görünen iç bacak; kemer ve etek altındaki kalça kapağı |
| `Shin_R/L` | Pantolon ağzının içine giren üst uç (diz kapağı) |
| `Foot_R/L` | Sargının altına giren ayak bileği; `Foot_R` yeniden çizim |

### 9.8 Şerit dokuları

| Dosya | Tuval | İçerik |
|---|---|---|
| `Koji_ScarfStrip.png` | 1024 × 256 px | Atkı kuyruğu **düz ve yatay**. **Sol uç = kök** (boyun tarafı), **sağ uç = serbest uç** (tırtıklı, referanstaki çatallı uç gibi). Genişlik oranı referanstaki gibi: kökte orta, ortada en geniş, uca doğru daralan. Kıvrım ve katlanma gölge tonuyla dokunun içinde; dış hat dahil; şeffaf zemin |
| `Koji_HeadbandTailStrip.png` | 512 × 128 px | Kafa bandı ucu, düz ve yatay; sol uç = düğüm tarafı, sağ uç = sivri/dalgalı uç. İki uç aynı dokuyu kullanır |

Referanstaki savrulmuş atkı ve bant uçları, düz dokular çizilirken renk, gölge ve uç biçimi için kaynak olarak kullanılır.

### 9.9 Yardımcı yöntem

Gizli bölgeleri tamamlamak için ChatGPT'den aynı karakterin **ayrık parça sayfası** (her parça ayrı, aynı ölçekte, düz arka planda) istenebilir. Bu sayfa yalnızca yardımcıdır; parçalar `_Reference` ölçeğine ve renklerine uydurulur. Sembol bu sayfadan **asla** alınmaz.

### 9.10 Revizyon 2: yeni Run tasarımı farkları ve genişletilmiş kemik mimarisi (2026-12-23)

✅ **KESİN:** Esas tasarım yeni Run kareleridir (`Docs/ArtReferences/Koji/Poses/Run/koji-pose-run-01…07_v001.png`). `koji-apose_v001.psd`'nin katman yapısı, duruşu ve kemik konumları temel alınır.

**Yeniden çizilecek veya eklenecek parçalar (R2, ürün sahibi):**

| Katman | Değişiklik | Kemik |
|---|---|---|
| `Forearm_R`, `Forearm_L` | Lacivert sargı yerine gümüş bilek koruyucu | `Forearm_R/L` |
| `Scabbard` (yeni) | Sırttaki kın; gövdenin arkasında, tek parça | `Scabbard` (`Spine`) |
| `Scarf_Tail` (yeni) | Dinlenme pozunda atkı kuyruğu, tek parça, geniş kumaş formu | `Scarf_1–6` |
| `BandTail_Upper`, `BandTail_Lower` (yeni) | Dinlenme pozunda iki kısa bant ucu | `BandTail_U_1–3`, `BandTail_L_1–3` |
| `Headband` | Düz turuncu (sembol alanı yok) | `Head` |
| `HeadbandSymbol` | Kullanılmaz | — |
| Eklem kapakları ve gizli bölgeler (§9.7) | Taslak dolgular (çizgili renk yayması) **elle yeniden çizilir**: kafatası, omuz, kalça, diz, bilek | ilgili kemik |
| `Foot_R` | Burnu sağa bakacak şekilde yeniden çizim (§9.5 madde 1) | `Foot_R` |
| `UpperArm_L` | Sol omuz kapağı rötuşu (+15°/+30°'de 6–13 px boşluk, §9.6.1) | `UpperArm_L` |
| `Katana` (R5) | Slash için kılıç | `Katana` (`Hand_R`) |
| `_Alt` | `Hair_Tuck` (takla), `Hand_R/L_Open`, göz/kaş ifadeleri — Sprite Library ile değişim | ilgili kemik |

⚠ A-pose ile Run kareleri arasında göz şekli, saç sivrileri ve oranlarda fark olabilir. R1'de aynı ölçekte karşılaştırılır ve ürün sahibine raporlanır; teknik lider farkları kendiliğinden kapatmaz.

**Genişletilmiş kemik mimarisi (§9.3'teki 16 kemik + 19; toplam 35; R1'de doğrulandı):**

✅ Unity'de kemik nesneleri `B_` önekiyle adlandırılır (`B_Head`, `B_UpperArm_R` …). Kemik adı bir katman adıyla aynı olursa PSD Importer kemiğe `_1` ekler; önek bu çakışmayı önler ve animasyon yollarını sabit tutar.

```
Root (ayak pivotu (810, 1180), animasyonsuz)
└─ Spin (gövde merkezi; Flip/Roll dönüşü klipte)
   └─ Hips
      ├─ Spine
      │  ├─ Neck → Head
      │  │   ├─ Hair_1 → Hair_2 → Hair_3      (ana saç kütlesi)
      │  │   ├─ Hair_Front
      │  │   ├─ BandTail_U_1 → _2 → _3
      │  │   └─ BandTail_L_1 → _2 → _3
      │  ├─ Scarf_1 → … → Scarf_6
      │  ├─ Scabbard
      │  ├─ UpperArm_R → Forearm_R → Hand_R (→ Katana, R5)
      │  └─ UpperArm_L → Forearm_L → Hand_L
      ├─ Thigh_R → Shin_R → Foot_R
      └─ Thigh_L → Shin_L → Foot_L
IK hedefleri (Spin altında): Foot_R_Target, Foot_L_Target (Limb IK); Hand_R_Target (isteğe bağlı, Slash)
```

💡 **Başlangıç önerileri (R1'de ölçülerek kesinleşir):**
- Gövde parçaları tek kemiğe %100 bağlıdır (kesik parça görünümü). Mesh deformasyonu yalnızca `Scarf_Tail`, `BandTail_*` ve saç kütlesinde kullanılır.
- `Spin` kemiğinin konumu Flip ve Roll dönüş merkezlerine göre seçilir: Unity karesinde Flip (405, 364) ve Roll (405, 477) (§11.2); ana tuvalde iki katı. Klipler gerektiğinde `Spin` konumunu da anahtarlar (ayaktan top pozuna geçiş).
- Saç yayı: en fazla ±8°, sönümlü; takla ve yerde taklada `Hair_Tuck` ile basık saç.
- Zincir simülasyonu sabit adımlı çalışır, kare hızından bağımsızdır; yalnızca sunum katmanındadır.

### 9.11 R1 sonucu: PSD içe aktarma testi (2026-12-23)

- **Kopya:** `ArtSource/Koji/_Archive/APose/koji-apose_v001.psd` → `Assets/Art/Characters/Koji/Rig/R1Test/Koji_R1.psd` (SHA-256 birebir aynı; kaynak değişmedi). İçe aktarıcı: PSD Importer (override), Multiple + Mosaic + Character mode, 565 PPU, mipmap kapalı, gizli katmanlar alınmaz.
- **Sonuç:** 20 parça (boş `HeadbandSymbol` otomatik dışarıda), doku 1024 × 2048. Parça konumları tuvalde sol alt başlangıçlıdır.
- **Rig:** 35 kemik `R1RigImportSetup` ile kodla kuruldu (`KojiRigDefinition`); hiyerarşi ve konumlar tabloyla birebir (±0,002 birim). 20 Sprite Skin'in her biri tek kemiğe %100 bağlı, dikdörtgen mesh. Saç, atkı, bant ucu ve kın kemikleri tahmini konumda ve henüz ağırlıksız (katmanları R2'de gelir).
- **Eklem testi (±15°, ±30°, çekirdek ≈ 28 ana tuval px):** 14 eklemin 12'sinde boşluk yok. `Omuz_L` −15°/−30°'de 22/48 px, `Dirsek_L` −15°/−30°'de 1 px boşluk ⚠ (§9.6.1'deki sol omuz kapağı sorunu; R2'de rötuş).
- **Taban:** ayakkabının en alt pikseli pivotun ≈ 4–6 ana tuval px altında (kenar yumuşatması dahil). Pivot (810, 1180) korunur; gerekirse R3'te ayrı onayla düzeltilir.
- ✅ **Karar (2026-12-24):** rig karakteri sağa bakan profil görünümde yeniden çizilir (§9.12).
- ⚠ **Tasarım bulgusu:** A-pose **kameraya dönük 3/4 açıdır** (iki göz görünür), yeni Run kareleri **sağa bakan profildir** (tek göz, kulak görünür). Kemik döndürmek bakış açısını değiştiremez; Run tasarımıyla uyum için baş, gövde, kollar ve ayakların profil (yan) görünümde yeniden çizilmesi gerekir. Karar ürün sahibinde.
- **Testler:** EditMode 50 (46 geçti, 4 atlandı — G3), PlayMode 47 (43 geçti, 4 atlandı). Yeni: 7 EditMode + 4 PlayMode rig testi.
- **Test sahnesi ve APK:** `Assets/Scenes/Tests/RigR1Test.unity` (oyun ölçeğinde 3 Koji, ikisi eklem egzersizinde), `Builds/Android/KojiKaze-R1-RigTest.apk`. Cihaz ölçümü bekleniyor.

### 9.12 R2 şartnamesi: profil rig karakteri (2026-12-24)

✅ Karar: rig karakteri **sağa bakan profil** görünümdedir (Run v2 ile aynı açı). Kameraya yakın taraf Koji'nin **sağ** tarafıdır (`_R` = yakın, `_L` = uzak; ad kuralı değişmez).

**Üretim (ürün sahibi, ChatGPT ile), iki görsel:**
1. **Birleşik nötr poz** (`Docs/ArtReferences/Koji/Rig/koji-profile-pose_v001.png`): ayakta, sağa bakan profil; kollar gövdeden hafifçe ayrık ve hafif bükük, yakın bacak biraz önde; ayak tabanı düz bir zemin çizgisinde. Kafa / gövde oranı Run v2 `koji-pose-run-01_v001.png` ile aynı.
2. **Parça sayfası** (`Docs/ArtReferences/Koji/Rig/koji-profile-parts_v001.png`): aynı ölçekte, her parça ayrı ve **tam** çizilmiş (eklemlerde üst üste binecek gizli bölgeler dahil: omuz, dirsek, bilek, kalça, diz, ayak bileği yuvarlak uçlu), parçalar arasında boşluk.

**Teknik şartlar:** gerçek saydam arka plan (PNG), gölge / zemin / yazı yok; karakter boyu ≈ 1100 px; aynı kontur kalınlığı ve palet (§3.2); düz turuncu bant, sembol yok; gümüş bilek koruyucu; sırtta çapraz kın.

**Profil katman listesi (arkadan öne):** `BandTail_Lower`, `BandTail_Upper`, `Scarf_Tail`, `Hand_L`, `Forearm_L`, `UpperArm_L`, `Shin_L`, `Foot_L`, `Thigh_L`, `Scabbard`, `Hair_Back`, `Torso`, `Belt`, `Shin_R`, `Foot_R`, `Thigh_R`, `Head`, `Hair`, `Headband`, `Scarf_Wrap`, `UpperArm_R`, `Forearm_R`, `Hand_R`.

**Teknik lider (görseller gelince):** görsel analizi (saydamlık, ölçek, tutarlılık), parça sayfasından katmanlı `Koji_Profile_v001.psd` hazırlama (yalnızca kesme ve hizalama; büyütme, keskinleştirme veya AI ile tamamlama yok), kemik konumlarını yeniden ölçme, R1 araçları ve testleriyle tekrar içe aktarma ve eklem testi.

#### 9.12.1 Gelen anahtar pozlar ve klasör düzeni (2026-12-24)

- **Gelen:** `Poses/Jump/koji-pose-rise/apex/fall/land_v001.png`, `Poses/Roll/koji-pose-roll_v001.png`. Hepsi 1024 × 1024, gerçek saydam arka plan (%45–70 saydam, %1 yarı saydam kenar), sağa bakan profil, sembolsüz düz turuncu bant, gümüş bilek koruyucu, sırtta kın (Roll'da kın görünmez). Her görselde karakter tuvali dolduracak şekilde ölçeklenmiş, yani görseller arasında ölçek aynı değil. Bu görseller yalnızca açı referansı olduğu için sorun değil, oyunda kullanılmazlar.
- `koji-pose-apex_v001.png`: saç ucu tuvalin üst kenarına değiyor (en üst satır 0); referans için önemsiz.
- ✅ **Geldi (2026-12-24):** `Rig/koji-profile-pose_v001.png` (1536 × 1024, karakter 797 × 998 px) ve `Rig/koji-profile-parts_v001.png` (1254 × 1254, 23 ayrı parça). İkisinin de arka planı gerçekten saydam. Pozdaki koyu arka plan ve turuncu parlama yalnızca saydam piksellerin renginde kalmış, oyunda görünmez.
- ⚠ **Ölçek uyumsuzluğu:** parça sayfasında baş, gövdeye göre yaklaşık yarı boyutta. Saçlı baş 310 px, gövde 259 px genişliğinde. Pozda saçlı baş ≈ 510 px, gövde ≈ 245 px. Yani pozla eşlemek için baş parçaları ×1,0, gövde ve uzuvlar ≈ ×0,5–0,55 küçültülmeli. Büyütme yapılmadığı için tek çözüm bu. Sonuç: karakter ≈ 600 px boyunda olur (çözünürlük yeterli), ama gövde ve uzuvların kontur çizgisi başınkinin yarısı kalınlıkta görünür.
- ⚠ **Parça içeriği:** `Head` parçasında saç ve kafa bandı çizili (saçsız olmalıydı). Ayrı saç ve kafa bandı parçaları da var; baş üstünde aynı saç iki kez olur, saç yayı küçük açılarla sınırlanır. `Torso` parçasında kemer ve uzak omzun kol çıkıntısı çizili; ayrı kemer de var.
- ✅ **Parça sayfası yenilendi (2026-12-24, aynı adla, 864 × 1152, 22 parça):** ölçek artık pozla tutarlı. Saç 314 px, kel baş 183 px, gövde 151 px; poza oturtmak için hepsi ≈ ×1,6 ölçekte, kontur kalınlığı aynı. Karakter ≈ 615 px boyunda olur. Baş saçsız ve bantsız, gövde kemersiz ve kolsuz. Arka plan saydam (%2,3 yarı saydam kenar).
- ⚠ **Yenilenen sayfada eksik veya birleşik parçalar:** atkı kuyruğu yok (bunun yerine kafa bandı uçları iki kez çizilmiş). Ön kol ile yumruk tek parça, bilek bükülmez. Baldır ile ayakkabı tek parça, ayak bileği bükülmez; koşuda ayakkabı baldırla birlikte eğilir. İki fazladan yatay pantolon parçası var ve kullanılmayacak. Arka saç ayrı çizilmemiş; ikinci saç parçası arka saç olarak kullanılabilir.
- ℹ️ Pozda eller açık, parçalarda yumruk var. Esas tasarım (Run) yumruk olduğu için parçalar geçerli; poz yalnızca yerleşim şablonudur. Pozdaki kın dik, Run'da çapraz; kemikle döndürülür.
- **Klasör düzeni:** `Docs/ArtReferences/Koji/{Design, Rig, Poses/Run, Poses/Jump, Poses/Roll, _Archive}`, `ArtSource/Koji/{Rig, _Archive/APose, _Archive/Symbol}`. Her klasörün içeriği README'de. Eski referanslar silinmedi, arşive taşındı. Birebir kopya olan `ArtSource/Koji/Frames/Source/Koji_Animation_Concept_v001.png` silindi (aynısı `_Archive/` altında).

#### 9.12.2 Profil PSD, rig ve oyun entegrasyonu (2026-12-24)

- **PSD:** `ArtSource/Koji/Rig/Koji_Profile_v001.psd` (700 × 760, 21 katman), `Tools/ArtPrep/build-profile-psd.ps1` ile parça sayfasından üretildi. Yalnızca kesme, küçültme ve yerleştirme yapıldı (döndürme, büyütme, keskinleştirme, tamamlama yok). Kaynak görseller değişmedi (SHA kontrolü). Yerleşim kontrolü ve katman raporu `ArtSource/Koji/Rig/Checks/`.
  - Uzuvlar ×0,60, yumruk ve ayakkabı ×0,81 küçültüldü (parça sayfasında uzuvlar pozdaki chibi orana göre uzun çizilmiş). Baş, saç, gövde ve aksesuarlar ×1,0. Uzuvların kontur çizgisi bu yüzden biraz incedir.
  - Bilek ve ayak bileği ürün sahibi kararıyla kesildi: yumruk sargıdaki ten sınırından, ayakkabı sargının alt satırından ayrıldı. Kesilen yerin altı çizili değil.
  - Kullanılmayan parçalar: tek bant uçları ×2, kopya düğümlü bant ucu çifti, yatay pantolon ×2. Kafa bandı uçları düğümlü çift olarak tek katmandır (`BandTails`).
- **Rig:** 35 kemik (`KojiRigDefinition`, 375 PPU, pivot (430, 664)). Karakter ≈ 1,66 birim. 21 Sprite Skin, her biri tek kemiğe %100 bağlı.
- **Eklem testi (±15°, ±30°):** 14 eklemin 9'u temiz. Ayak bilekleri 47–115 px, sağ bilek 35–66 px, diz −30°'de 6–39 px boşluk gösteriyor (kesilen yerin altı çizili olmadığı için beklenen sonuç).
- **Klipler:** `Assets/Animation/Koji/Rig/` (Run, Land, Rise, Apex, Fall, Flip, RollStart/Active/End/Drop, Dead), maket zamanlamasından türetildi (`RigAnimationBuilder`). Takla ve yerde takla dönüşü sürücünün Spin katmanında.
- **Game.unity:** Koji'ye `PresentationRig` eklendi, varsayılan görsel **Rig**. Maket ve kutu görseli anahtarla seçilebilir. Phase 03 (parkur, hareket, girdi, çarpışma) değişmedi.
- **Geçici:** atkı kuyruğu şerit (ClothChain) olarak çizilir, çünkü parça sayfasında atkı kuyruğu yok. Kafa bandı uçları ve saç şimdilik sabittir; ikincil hareket R3'te gelecek.
- **APK:** `Builds/Android/KojiKaze-Rig.apk` (32,7 MB). Cihaz testi bekleniyor.

---

## 10. Dosya ve katman adlandırma standardı

💡 **ÖNERİ**

| Dosya | Konum |
|---|---|
| A-pose referansı | `Docs/ArtReferences/Koji/_Archive/koji-apose-base_v001.png` |
| ✅ Rig kaynak PSD (düzenlenen dosya; yeni sürümler `_v002` vb., eski sürümlerin üzerine yazılmaz) | `ArtSource/Koji/_Archive/APose/koji-apose_v001.psd` (§9.6.1) |
| ✅ Rig tasarım referansı (Run v2) | `Docs/ArtReferences/Koji/Poses/Run/koji-pose-run-01…07_v001.png` |
| 📦 Animasyon kareleri — ana tuval kaynakları (1312 × 1199) | `ArtSource/Koji/Frames/<Clip>/Koji_<Clip>_<NN>.png` (§11.4) |
| 📦 Animasyon kareleri — Unity (656 × 600, 282,5 PPU) | `Assets/Art/Characters/Koji/Frames/<Clip>/Koji_<Clip>_<NN>.png` (§11.4; G3'ten itibaren, onayla) |
| 📦 Kare hizalama kontrol görselleri | `ArtSource/Koji/Checks/Frames/<Clip>_check_v<NNN>.png` (§11.7) |
| 📦 Sembol üretim kopyası (kullanılmaz, silinmez) | `ArtSource/Koji/_Archive/Symbol/koji-symbol-cream.png` |
| Kontrol görüntüleri (düz PNG, `_Guide/Joints` görünür) | `ArtSource/Koji/_Archive/APose/Checks/koji-apose-armfix-check_v001.png` |
| Kol düzeltmesi çalışma kopyası (tam tuval PNG katmanları + gizli `_Work/`, PSD/PSB değil) | `ArtSource/Koji/_Archive/APose/Work/koji-apose-armfix_v001/` (`LAYERS.md` birleştirme sırasını verir) |
| ✅ Unity'ye giren rig dosyası (R1'de test klasörüne kopya; kesin yol R1 raporunda) | `Assets/Art/Characters/Koji/Rig/Koji.psb` (öneri) |
| ✅ Atkı ve bant ucu dokuları | PSD içinde `Scarf_Tail`, `BandTail_Upper`, `BandTail_Lower` katmanları (§9.10) |
| Referanslar | `Docs/ArtReferences/Koji/` |

- Unity'deki dosya adı **sabit** kalır (Unity referansları bozulmasın); sürümleri Git tutar. Sürüm numarası yalnızca `ArtSource` ve `Docs/ArtReferences` altındaki dosyalarda kullanılır.
- `.psd`, `.psb`, `.kra`, `.png` dosyaları Git LFS ile saklanır (`.gitattributes` kuralları mevcut).
- `.psd` dosyası Unity'de varsayılan olarak düz doku olarak alınır; PSD Importer için içe aktarıcı **UnityEditor.U2D.PSD.PSDImporter** olarak seçilir (paket belgesi). `.psb` doğrudan PSD Importer ile alınır.

✅ **Rig için PSD katman yapısı (revizyon 2'de yeniden geçerli; üstteki öndedir).** Ekler (§9.10): `Head/` içine `BandTail_Upper`, `BandTail_Lower`; `Scarf/` içine `Scarf_Tail`; `Body/` içine `Scabbard` (gövdenin arkasında); `HeadbandSymbol` kullanılmaz.

```
Koji.psd / Koji.psb   (1312 × 1199 px)
├─ Head/        Hair_Front, HeadbandSymbol (kilitli), Headband, Hair, Head, Hair_Back
├─ Scarf/       Scarf_Wrap
├─ Arm_R/       UpperArm_R, Forearm_R, Hand_R
├─ Body/        Belt, Torso
├─ Leg_R/       Thigh_R, Foot_R, Shin_R
├─ Leg_L/       Thigh_L, Foot_L, Shin_L
├─ Arm_L/       UpperArm_L, Forearm_L, Hand_L
├─ _Alt/        (gizli, sonraki aşama) Hair_Tuck, Hand_R_Open, Hand_L_Open, Eye_*, Brow_* …
├─ _Work/       (gizli, alınmaz; yalnızca düzenlenebilir çalışma dosyasında) kolların döndürülmemiş kopyaları
├─ _Guide/      (gizli, alınmaz) Ground, Pivot, Collider, Joints
└─ _Reference   (gizli, alınmaz) koji-apose-base_v001.png
```

Not: `Hair_Back` başın arkasında kaldığı halde `Head/` grubunda tutulur; Unity'deki çizim sırası §3.6'daki sıra numaralarıyla ayrıca verilir (grup sırası yalnızca düzen içindir).

**Katman adı kuralları:** Ürün sahibinin bölge adları kullanılır (`UpperArm_L` gibi); `_R` = Koji'nin sağı (kameraya yakın), `_L` = solu (uzak); Türkçe karakter ve boşluk yok; her ad benzersiz (aynı adlı iki katman Unity'de sprite eşleşmesini bozar); `_` ile başlayan gruplar Unity'ye alınmaz; alternatif sprite'lar asıl parçayla **aynı konumda** çizilir.

---

## 11. Kare kare (frame-by-frame) animasyon standardı

> 📦 **ARŞİV (OD-15 revizyon 2, 2026-12-23):** Bu bölüm artık uygulanmaz; G2 test sahnesi, araçlar ve testleri için kayıt olarak korunur. Rig için hâlâ geçerli olanlar: §11.2 dönüş merkezleri (`Spin` kemiği için başlangıç), §11.3 state adları ve ilerlemeyle sürme kuralları, §11.8 fizik bağımsızlığı.

📦 ~~✅ **KESİN (OD-15 revizyonu, 2026-12-23).**~~ Bu bölüm Koji'nin bütün animasyonları için geçerli standarttı. 💡 işaretli değerler başlangıç önerisidir; G2–G3'te ölçülerek kesinleşir.

### 11.1 Tuval, pivot ve ölçek (bütün karelerde ortak)

| | Ana tuval (çizim, `ArtSource`) | Unity karesi (dışa aktarma) |
|---|---|---|
| Boyut | **1312 × 1199 px** | **656 × 600 px** (%50) |
| Ölçek | 565 px = 1 birim | **282,5 PPU** |
| Zemin çizgisi (y, üstten) | 1180 | 590 |
| Karakter pivotu (ayak ortası, zeminde) | (810, 1180) | (405, 590) → normalleştirilmiş **(0,6174, 0,0167)** |
| Ayakta çarpışma kutusu (0,8 × 1,6 birim) | x 584–1036, y 276–1180 | x 292–518, y 138–590 |

- Bütün kliplerin bütün kareleri **aynı tuval, aynı pivot ve aynı karakter ölçeğini** kullanır. Karakter karede ileri-geri kaymaz; ileri hareketi fizik yapar. Koşuda ayaklar zemin çizgisine basar.
- Ana tuvalin 1199 px yüksekliği %50'de 599,5 px eder; Unity karesi **600 px** yapılır ve zemin çizgisi y = 590'a sabitlenir (alta 10 px boşluk). Dışa aktarma bu yerleşimi korur.
- Karenin içeriği tuvalin dışına taşmaz (atkı ve bant uçları dahil). Taşan kare kontrolde reddedilir.
- Saydamlık: alfa otomatik 255'e çekilmez, kenar yumuşatması korunur (§9.1); arka plan şeffaf; kenarda arka plan rengi kalıntısı (hale) olmaz.
- Şablon: `koji-apose_v001.psd` içindeki `_Guide` (zemin, pivot, çarpışma kutusu) ve `_Reference` katmanları her yeni karede kılavuz olarak kullanılabilir.

### 11.2 Görsel dönüş merkezleri (Flip ve GroundRoll)

Dönüşler karelerde çizilir. Çizim sırasında karakter aşağıdaki **görsel dönüş merkezleri** etrafında döndürülerek konumlanır. Sprite pivotu değişmez (§11.1); dönüş merkezi yalnızca çizim ve kontrol kılavuzudur.

| Animasyon | Dönüş merkezi | Ana tuval | Unity karesi | Gerekçe |
|---|---|---|---|---|
| `Flip` | Ayakta çarpışma kutusunun merkezi, zeminden **0,8 birim** yukarıda | (810, 728) | (405, 364) | Fiziksel kutunun merkezi; takla havada bu nokta etrafında görünür |
| `RollStart` / `RollActive` / `RollEnd` / `RollDrop` | Yerde takla kutusunun merkezi, zeminden **0,4 birim** yukarıda | (810, 954) | (405, 477) | Yerde takla yüksekliği 0,8 birim (`rollHeightRatio` 0,5) |

- **Flip:** Takla pozundaki karakter, her açıda tuvalin içinde kalmalıdır. Merkezden alt kenara 471 px (ana tuval) olduğu için dönen gövde bu yarıçapı aşmamalıdır (toplanmış/tuck poz).
- **GroundRoll:** Top pozu 0,8 birim yüksekliği aşmaz (merkezden her yöne ≈ 226 px ana tuval); topun altı zemin çizgisine değer. Atkı ve bant uçları topun dışına taşabilir ama tuvalden taşamaz.
- Dönüş merkezleri `KojiMovementSettings` değerlerinden türetilmiştir. `bodySize` veya `rollHeightRatio` değişirse bu tablo güncellenir.

### 11.3 Animator Controller, state ve geçiş tablosu

```
KojiSprite.controller   (tek katman; geçiş oku yok)
├─ Run            döngü, hız = RunRate
├─ Land           ilerleme ile
├─ Jump/          alt durum makinesi: Rise, Apex, Fall (her biri döngü)
├─ Flip           ilerleme ile
├─ GroundRoll/    alt durum makinesi: RollStart (ilerleme), RollActive (döngü, hız = RollRate), RollEnd (ilerleme), RollDrop (döngü)
├─ Slash          ileride (yetenek yazıldığında; ayrı katman olabilir)
└─ Dead
Parametreler: Progress (float), RunRate (float), RollRate (float, G2'de eklenir)
```

- Durumlar mevcut `KojiAnimationDriver` tarafından `Animator.Play` ile **aynı karede** başlatılır; Animator geçişi (exit time, blend) kullanılmaz. Kare kare animasyonda iki kare arasında karışım zaten yapılamaz.
- Durum adları bugünkü adlarla aynıdır; `KojiAnimStateResolver` ve testleri değişmeden çalışır.
- Öncelik: Dead > Rolling > Airborne (Flip > Rise/Apex/Fall) > Running (Land > Run).

| State | Oyun koşulu | Klip türü | Kare (💡) | Zamanlama |
|---|---|---|---|---|
| `Run` | `Running`, iniş süresi bitmiş | Döngü | 8 | `RunRate` = koşu hızı / adım uzunluğu (8 / 1,9 ≈ 4,2 döngü/sn) |
| `Land` | `Running` ve inişten sonraki 0,12 sn | İlerleme | 3 | 0,12 sn |
| `Rise` | `Airborne`, dikey hız > 1,5 | Döngü | 2 | Sabit fps |
| `Apex` | `Airborne`, \|dikey hız\| ≤ 1,5 | Döngü | 2 | Sabit fps |
| `Fall` | `Airborne`, dikey hız < −1,5 | Döngü | 2 | Sabit fps |
| `Flip` | `Airborne` ve takla sürüyor | İlerleme | 8 (45°'lik adımlar) | 0,32 sn; kare zamanları ease-in-out (aşağıda) |
| `RollStart` | `Rolling`, Start | İlerleme | 2 | 0,06 sn |
| `RollActive` | `Rolling`, Active | Döngü | 8 (bir tam tur) | `RollRate` = koşu hızı / (π × 0,8) ≈ 3,18 tur/sn; aktif 0,34 sn ≈ 1,1 tur |
| `RollEnd` | `Rolling`, End | İlerleme | 2 | 0,10 sn |
| `RollDrop` | `Rolling`, Dropping | Döngü | `RollActive` kareleri | `RollRate` |
| `Slash` | Kesme yeteneği (henüz yok, OD-01) | İlerleme | ~6 | Yetenek süresi |
| `Dead` | `Dead` | Tek kare / kısa | 2 | — |

- **İlerleme ile sürülen klipler:** Gösterilen kare oyundaki gerçek ilerlemeden (0..1) seçilir. Süre ayarı değişse bile görüntü fizikle senkron kalır; kareleri yeniden çizmek gerekmez. İlerleme 1'e ulaştığında son kare gösterilir.
- **Flip kare zamanları:** Kareler eşit açı adımlarıyla (0°, 45°, …, 315°) çizilir. Eski kod dönüşünün ease-in-out hissi, karelerin klipteki zamanlarıyla korunur: açı = 360° × (3t² − 2t³). 8 kare için normalleştirilmiş başlangıç zamanları: **0 · 0,221 · 0,326 · 0,416 · 0,500 · 0,584 · 0,674 · 0,779**.
- **RollActive:** Bir döngü bir tam turdur. Döngü hızı kat edilen mesafeyle eşleşir; Koji zeminde "kayıyor" gibi görünmez. Zincirleme yerde taklada döngü kesintisiz devam eder.

### 11.4 Dosya adları ve klasörler

- Ana tuval kaynağı: `ArtSource/Koji/Frames/<Clip>/Koji_<Clip>_<NN>.png` (ör. `Koji_Run_00.png` … `Koji_Run_07.png`).
- Unity: `Assets/Art/Characters/Koji/Frames/<Clip>/Koji_<Clip>_<NN>.png`. Klip adları state adlarıyla aynıdır (`Run`, `Land`, `Rise`, `Apex`, `Fall`, `Flip`, `RollStart`, `RollActive`, `RollEnd`, `Slash`, `Dead`).
- Numara iki hanelidir ve 00'dan başlar; klipteki sırayı verir. Türkçe karakter ve boşluk kullanılmaz.
- Klipler kare klasörlerinden editör aracıyla otomatik üretilir (G2); elle klip düzenlemesi gerekmez.

### 11.5 Sprite import ayarları (💡 başlangıç)

| Ayar | Değer |
|---|---|
| Texture Type / Sprite Mode | Sprite (2D and UI) / Single |
| Pixels Per Unit | 282,5 |
| Pivot | Custom (0,6174, 0,0167) |
| Mesh Type | Tight |
| Filter / Wrap | Bilinear / Clamp |
| Generate Mip Maps | Kapalı |
| Alpha Is Transparency | Açık |
| Read/Write | Kapalı |
| Sıkıştırma | Atlas ayarından (§11.6) |

### 11.6 Sprite Atlas kapasitesi (gerçek kare boyutlarıyla)

Kapasite, sığacağı varsayılarak değil **gerçek kare boyutundan** hesaplanır.

**En kötü durum (kırpılmamış 656 × 600 kare, atlas dolgusu 4 px):**
- Yatayda ⌊2048 / 660⌋ = 3, dikeyde ⌊2048 / 604⌋ = 3 → **2048 × 2048 atlas başına en fazla 9 kare**.
- 4096 atlas: ⌊4096 / 660⌋ × ⌊4096 / 604⌋ = 6 × 6 = 36 kare; ancak bellek açısından 2048'lik atlaslardan verimsizdir (aşağıda).
- A-pose karakterinin atkı ve bant uçları dahil kırpılmış boyutu %50'de ≈ 567 × 595 px'tir; yani ayakta pozlarda kırpma kapasiteyi **artırmaz** (yine 9). Kapasite yalnızca top pozu gibi küçük karelerde artar.

**Kare listesi (💡 öneri): toplam 39 kare + Slash 6 = 45 kare.**

| Atlas | İçerik | Kare | Doluluk (en kötü durum) |
|---|---|---|---|
| `KojiAtlas_Run` | Run | 8 | 8 / 9 |
| `KojiAtlas_Air` | Rise 2 + Apex 2 + Fall 2 + Land 3 | 9 | 9 / 9 ⚠ sınırda |
| `KojiAtlas_Flip` | Flip | 8 | 8 / 9 |
| `KojiAtlas_RollActive` | RollActive (RollDrop aynı kareler) | 8 | 8 / 9 |
| `KojiAtlas_RollMisc` | RollStart 2 + RollEnd 2 + Dead 2 | 6 | 6 / 9 |
| `KojiAtlas_Slash` | Slash (yetenek gelince) | 6 | 6 / 9 |

- **Sonuç:** 45 kare tek bir 2048 atlasa **sığmaz**; başlangıçta **5 atlas** (Slash ile 6) gerekir. Bir klibin bütün kareleri aynı atlasta tutulur (döngü içinde doku değişmez).
- **Bellek (ASTC 6×6, mipmap yok):** 2048² atlas = 342 × 342 blok × 16 bayt ≈ **1,78 MiB**. 5 atlas ≈ 8,9 MiB; 6 atlas ≈ 10,7 MiB. Karşılaştırma: ASTC 4×4 ≈ 4 MiB/atlas; sıkıştırmasız RGBA32 16 MiB/atlas (kabul edilmez). 4096 atlas ASTC 6×6 ≈ 7,1 MiB; iki tanesi (≈ 14,3 MiB) beş 2048 atlastan fazla bellek kullanır.
- **Çizim çağrısı:** Koji her an tek bir sprite gösterir → atlas sayısı ne olursa olsun Koji **1 çizim çağrısıdır**. Atlas sayısı yalnızca belleği etkiler.
- **Atlas ayarları (💡):** Sprite Atlas V2, Tight Packing açık, Allow Rotation kapalı, Padding 4, en büyük boyut 2048, Android ASTC 6×6, Include in Build açık.
- Kare sayıları veya boyutları değişirse tablo yeniden hesaplanır. G2'de yer tutucu karelerle gerçek paketleme raporu (atlas başına kare, doluluk, bellek) alınır; G3–G4'te gerçek karelerle tekrarlanır.

### 11.7 Kare hizalama kontrolü

Her teslim edilen klip için teknik lider bir kontrol görseli üretir (`ArtSource/Koji/Checks/Frames/`):
- Bütün kareler yan yana ve üst üste (onion skin), zemin çizgisi, pivot, çarpışma kutusu ve (Flip/GroundRoll için) dönüş merkezi işaretli.
- Ölçülenler: tuval boyutu, ayak tabanının zemin çizgisinden sapması (koşu temas karelerinde ≤ 1 px, Unity karesinde), karakter yüksekliğinin kareler arası değişimi, tuvalden taşma, alfa ve hale kontrolü, palet sapması (§3.2), sembolün varlığı ve biçimi (§3.3).
- Uygun olmayan kareler ürün sahibine raporlanır; teknik lider kareleri yeniden çizmez.

### 11.8 Fizik bağımsızlığı, efektler ve test ölçütleri

**Kurallar**
- Sprite animasyonu `Koji` nesnesinin konumunu, hızını, çarpışma kutusunu veya hurtbox'ı değiştirmez. Klipler yalnızca `SpriteRenderer.sprite` eğrisi içerir; `applyRootMotion` kapalıdır.
- Squash & stretch yalnızca sprite'ın üst nesnesini (`Squash`) ölçekler; çarpışma bileşenleri bu nesnenin altında değildir.
- **Animation Event** yalnızca görsel/işitsel süs efektleri (adım tozu, kumaş hışırtısı gibi) için kullanılır. Oyun mantığı (hasar, kesme isabeti, yetenek bitişi, skor) asla Animation Event'e bağlanmaz; bunlar `KojiController` olaylarından ve yetenek kodundan gelir.
- VFX ve hit-stop sprite animasyonundan bağımsızdır: efektler `KojiController` olaylarını (`Jumped`, `Landed`, `RollStarted` …, ileride `Slashed`) dinler. Hit-stop zaman ölçeğiyle uygulanırsa Animator (`Normal` güncelleme) kendiliğinden durur; girdi `unscaledTime` ile okunduğu için kaybolmaz.

**Test ölçütleri (G2'den itibaren)**
- Mevcut 55 testin tamamı geçer.
- Yeni sprite testleri:
  - Fizik konumları kutu, maket ve sprite modlarında **birebir aynı** (aynı girdi dizisiyle).
  - Durum değişimi aynı karede görünür (zıplama dokunuşu → `Rise` aynı karede).
  - Her klibin her karesi aynı boyut ve pivotta; ayak tabanı zeminde.
  - İlerleme ile sürülen kliplerde son kare tam yetenek bitişinde gösterilir.
  - `Run` ve `RollActive` döngü hızları `RunRate` / `RollRate` ile eşleşir.
  - Flip ve GroundRoll sırasında dönüş katmanının açısı 0 kalır (dönüş yalnızca karelerde).
  - Kliplerde `SpriteRenderer.sprite` dışında eğri yoktur.
  - Hiçbir klipte oyun mantığına bağlı Animation Event yoktur.
  - Zaman ölçeği 0 iken animasyon durur, tamponlanan girdi kaybolmaz.
- Cihaz (G3+): Tab S9 FE'de 60 FPS, doku belleği §11.6 hesabıyla uyumlu.

### 11.9 G2 sonucu: yer tutucu karelerle altyapı (2026-12-23)

> G2 yalnızca **yer tutucu** karelerle yapıldı; gerçek Koji görseli üretilmedi veya kullanılmadı. `Game.unity` değişmedi (SHA-256 öncesi/sonrası aynı); test sahnesi onun bir kopyasıdır.

**Kurulan yapı**
- Test sahnesi: `Assets/Scenes/Tests/FrameByFrameTest.unity` (build ayarlarında yok; yalnızca G2 APK'sına girer). Kutu, maket ve sprite görselleri arasında F3 / ekran düğmesiyle geçilir.
- Hiyerarşi: `Koji → PresentationSprite (KojiAnimationDriver, codeRotation kapalı) → Squash → Sprite (tek SpriteRenderer + Animator)`. ClothChain, LineRenderer ve çarpışma bileşeni yok.
- Yer tutucu kareler: `Assets/Art/Characters/Koji/Placeholder/Frames/<Klasör>/KojiPH_<Klasör>_<NN>.png`, 45 kare, 656 × 600, pivot (405, 10), 282,5 PPU. Atkı ve kafa bandı uçları karelerin içinde; kare numarası gövdede yazılı.
- Klipler ve controller: `Assets/Animation/Koji/Sprite/Placeholder/` (12 klip; `Jump` ve `GroundRoll` alt durum makineleri; geçiş oku yok; parametreler `Progress`, `RunRate`, `RollRate`).
- Atlaslar: `Assets/Art/Characters/Koji/Placeholder/Atlases/` (6 adet Sprite Atlas V2).
- Araçlar (menü `KOJI KAZE > Frame-by-Frame (G2)`): kare üretici, klip/controller üretici, atlas üretici + Unity paketleme raporu, kare hizalama kontrolü, test sahnesi kurucu, G2 APK derleyici. Klip, atlas ve hizalama araçları G3'te gerçek karelerle aynen kullanılır.
- Sürücü uyumu: durumlar aynı `KojiAnimStateResolver` ile çözülür; sürücü controller'daki durum yolunu (`Base Layer.Jump.Rise` gibi) kendisi bulur. Maketin kodla dönüşü değişmedi (varsayılan açık).
- Teknik not: Unity'de sprite eğrili klibin uzunluğu "son anahtar + 1 örnek" olur. Bu yüzden son anahtar bir örnek (1/120 sn) önce konur; aksi halde koşu döngüsü %0,8 yavaşlardı.

**Ölçümler (editör)**
- Testler: EditMode 34/34, PlayMode 39/39 geçti + 1 açık (explicit) ekran görüntüsü testi atlandı; eski 55 test dahil, 18 yeni test.
- Fizik konumu farkı (aynı girdi, 200 fizik adımı): maket / kutu / sprite arasında **0** birim.
- Pivot sapması **0 px**; sprite'ın Koji'ye göre konum sapması **0 px**; sprite dönüşü **0°**.
- Yerdeki 31 karenin ayak tabanı zemin çizgisinde (**sapma 0 px**).
- RunRate: beklenen 4,211, ölçülen 4,211 döngü/sn (adım iki katına çıkınca 2,105 / 2,105).
- RollRate: beklenen 3,183, ölçülen 3,183 tur/sn. Flip: 8 karenin tamamı 0,32 sn takla içinde gösterildi, kare seçimi ilerlemeyle eşleşti.
- Zaman ölçeği 0: animasyon ve fizik durdu, hit-stop sırasında gelen dokunuş kaybolmadı. Zaman ölçeği 0,25: klip hızı 1,053 (beklenen 1,053).

**Unity atlas paketleme raporu (Android, ASTC 6×6)**

| Atlas | Kare | Sayfa | Sayfa boyutu | Doluluk | Bellek |
|---|---|---|---|---|---|
| Run | 8 | 1 | 2048 × 2048 | %55 | 1,78 MiB |
| Air | 9 | 1 | 2048 × 2048 | %64 | 1,78 MiB |
| Flip | 8 | 1 | 1024 × 2048 | %67 | 0,89 MiB |
| RollMisc | 6 | 1 | 1024 × 1024 | %65 | 0,45 MiB |
| RollActive | 8 | 1 | 1024 × 1024 | %75 | 0,45 MiB |
| Slash | 6 | 1 | 2048 × 2048 | %42 | 1,78 MiB |
| **Toplam** | **45** | **6** | | | **7,14 MiB** |

- Her klip grubu tek sayfaya sığdı. Yer tutucu top kareleri gerçek karelerden küçük olduğu için Flip/Roll atlasları küçüldü; gerçek karelerde §11.6'daki en kötü durum (2048 sayfa, ≈ 1,78 MiB) beklenmelidir. Rapor G3'te gerçek karelerle yinelenir.

**Cihaz ölçümü (bekliyor)**
- G2 APK: `Builds/Android/KojiKaze-G2-FrameTest.apk` — 33 177 318 bayt (≈ 31,6 MiB; Faz 04 APK'sından +0,68 MiB). Derleme raporu: dokular 10,1 MB (sıkıştırmasız), 6 atlas toplam ≈ 7,2 MB. Ekranda `[KOJI-PERF]` (FPS) ve `[KOJI-MEM]` (atlas belleği, toplam bellek, cihaz) okunur; ürün sahibi Tab S9 FE'de ölçecek.
