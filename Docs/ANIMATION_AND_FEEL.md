# KOJI KAZE — Animation & Game Feel

**Belge sürümü:** Foundation v1.1 (taslak) · **Son güncelleme:** 2026-12-23
Etiketler: ✅ KESİN · 💡 ÖNERİ · ❓ AÇIK (bkz. `OPEN_DESIGN_DECISIONS.md`)

---

## 1. Kesin beklentiler

✅ **KESİN** — Hareket estetiği projenin en önemli kalite kriterlerinden biridir.
- Yumuşak hızlanma ve yavaşlama
- Akıcı animasyon geçişleri
- Doğal zıplama ve iniş
- Hareket sırasında **atkı fiziği** veya uygun animasyon
- Kılıç hareketlerinde **görsel iz**
- Kesilen nesnelerin **parçalanması**
- Hareketlere uygun **parçacık efektleri**
- Tatmin edici **ses efektleri**
- Başarılı hareketlerde kısa ve kontrollü **hit-stop**
- Gerektiğinde mobil **haptic feedback**
- Hareketler **mekanik ve robotik görünmemeli**
- Kesme hissinde referans: kesme odaklı arcade oyunlarının tatmin edici kesme hissi (birebir kopyalama değil)

---

## 2. Temel kural: his, kontrolü asla bozmaz

💡 **ÖNERİ — en önemli ilke:** Görsel efektler ve animasyonlar **oyuncunun kontrolünü geciktirmez.**
- Zıplama dokunuşu, animasyon ne durumda olursa olsun **aynı karede** fiziksel zıplamayı başlatır. Animasyon fiziğe uyar, fizik animasyona değil.
- "Hazırlık" (anticipation) animasyonları fiziksel hareketi geciktirmez; sadece birkaç karelik görsel vurgu olarak kullanılır.
- Hit-stop sırasında girdi tamponlanır, kaybolmaz.

Bu ilke, checkpoint'siz ve adil bir oyun için zorunludur.

---

## 3. Hareket hissi (Motion Feel)

💡 **ÖNERİ**

### 3.1 Zıplama yayı
- Yükselme: hızlı ve güçlü.
- Tepe noktası: çok kısa bir "asılı kalma" (yerçekimi tepe noktasında biraz azaltılır) → oyuncuya havada karar anı verir, takla/kesme için zaman penceresi açar.
- Düşüş: yükselişe göre ~1,5–2 kat yerçekimi → keskin, ağırlığı hissedilen iniş.
- Maksimum düşüş hızı sınırlanır (ekrandan aşırı hızlı kaybolmayı önler).

### 3.2 İniş
- Kısa **squash** (ezilme, 2–4 kare) ve ayaklardan toz parçacığı.
- Yüksekten inişte daha belirgin squash + hafif kamera sarsıntısı (çok küçük).

### 3.3 Koşu
- Koşu döngüsü hıza göre oynatma hızı ayarlanan animasyon; ayak kayması (foot sliding) olmamalı.
- Hız arttığında gövde hafifçe öne eğilir, atkı daha yatay dalgalanır.

### 3.4 Takla (Flip — havada)
- ✅ **(2026-12-23)** Tam tur dönüş **karelerde çizilir** (8 kare, 45°'lik adımlar); sprite'ı kodla döndüren katman kullanılmaz. Fizik ve takla süresi (0,32 sn) hareket sisteminde kalır. Ayrıntı: `ART_PIPELINE.md` §11.2–§11.3.
- Dönüş **ease-in-out** eğrisiyle: başta hızlı, sonda yavaşlayarak iniş pozuna oturma. Rig'de (revizyon 2) bu eğri Flip klibindeki `Spin` kemiğinin anahtar karelerine yazılır; klip takla ilerlemesiyle sürülür.
- Takla sırasında atkı dönüş yönünün tersine savrulur.

### 3.5 Squash & Stretch
- Zıplama anında hafif **stretch** (uzama), inişte **squash**. Abartı seviyesi Bold 2D Cartoon tarzına uygun, ama silüeti bozmayacak kadar.

✅ **KESİN (ürün sahibi, 2026-12-23):** Faz 03 graybox prototipindeki iniş squash & stretch yaklaşımı gerçek Koji karakterinin animasyonlarında **korunur.**

📝 **Test gözlemi — Faz 03, Galaxy Tab S9 FE (2026-12-23):** Ürün sahibi inişteki squash & stretch detayını özellikle beğendi. Prototipteki uygulama (`KojiGrayboxVisual`): yere değdiği anda gövde %15 basıklaşır ve aynı oranda yana genişler, ardından ~0,12 sn'de doğrusal olarak normale döner. Ayaklar zeminde kalır (Koji yere gömülmez veya havalanmaz); çarpışma alanı bu görsel efektten etkilenmez. Prototipte zıplama anında ayrı bir stretch (dikey uzama) yoktur; bu, §3.5'teki öneriye göre gerçek animasyon aşamasında eklenip cihazda değerlendirilecektir.

✅ **KESİN (revizyon 2, 2026-12-23) — korunma yöntemi:** Squash & stretch, skeletal rig'in üstündeki ayak pivotlu ölçek katmanında (`Squash`) kodla uygulanır; yalnızca destekleyici görsel efekttir, fiziği ve çarpışmayı etkilemez.

📦 Arşiv (revizyon 1): Squash & stretch, kare kare çizilmiş tek `SpriteRenderer`'ın üstündeki ayak pivotlu ölçek katmanında kodla uygulanmaya devam eder. **Yalnızca destekleyici görsel efekttir**; fizik hareketini ve çarpışma alanını etkilemez. Animasyon klipleri yalnızca sprite değişimini taşır. (Önceki öneri kemik animasyonuna göre yazılmıştı; 📦 arşiv.)

### 3.6 Yerde Takla (Ground Roll)

✅ **KESİN:** Başlangıç, aktif ve bitiş animasyon aşamaları vardır. Animasyon akıcı, hızlı ve görsel olarak tatmin edici olmalıdır. Atkı/bandana hareketi animasyona dahildir. Hareket otomatik koşuyu kesmez.

❓ **AÇIK:** Aşama süreleri (OD-28).

💡 **ÖNERİ — temel kural:** Çarpışma alanı girdinin geldiği karede küçülür; animasyon buna **yetişir**, oyun animasyonu beklemez (§2).

💡 **ÖNERİ — aşamalar** (süreler `GAMEPLAY_SYSTEMS.md` §5.1'deki önerilerle aynı):

| Aşama | Süre (öneri) | Poz ve hareket | Atkı / bandana | Efekt |
|---|---|---|---|---|
| **Başlangıç (dalış)** | ~0,06 sn | Koji öne eğilir, başını içeri çeker, kollarını dizlerine sarar. 1 hafif squash karesi. Kalkış hissi için çok kısa bir öne "atılma" | Ani hareketle yukarı ve geriye savrulur | Ayaklardan küçük bir toz patlaması, kısa "vuuş" sesi |
| **Aktif (yuvarlanma)** | ~0,34 sn | Sıkı top pozu; gövde ileri yönde döner (✅ dönüş karelerde çizilir: bir tam tur = 8 kare, döngü hızı kat edilen mesafeye göre, `ART_PIPELINE.md` §11.3). Dönüş hızı, kat edilen mesafeyle uyumlu olur (Koji zeminde "kayıyor" gibi görünmez). Öneri: aktif aşamada ~1 tam tur | Dönüşün arkasından şerit gibi uzayarak iz bırakır | Yere her temasta küçük toz; hafif hız çizgileri; kumaş hışırtısı |
| **Bitiş (açılma)** | ~0,10 sn | Top açılır, Koji bir ayağını yere basarak koşu pozuna kalkar. 1 hafif stretch karesi; koşu döngüsüne doğru karede bağlanır | Geriye doğru "kırbaç" gibi açılır, sonra normal koşu dalgalanmasına döner | Kalkış tozu, kısa ayak sesi |

💡 **ÖNERİ — görsel his**
- **Hız hissi:** Aktif aşamada Koji'nin çizgileri sıkı ve kompakt; atkı ise uzun ve dinamik. Bu kontrast hareketi "hızlı" gösterir.
- **Smear kareleri:** Dönüşün en hızlı anlarında 1–2 özel "bulanık" çizim (smear frame), hareketi robotik görünmekten kurtarır. Rig'de bunlar Sprite Library ile değiştirilen alternatif parçalar (ör. uzatılmış saç/atkı, `Hair_Tuck`) olarak eklenebilir; gerekip gerekmediği R4 cihaz testinde değerlendirilir.
- **Silüet:** Top pozunda bile atkının rengi ve kafa bandı görünür kalır, Koji tanınabilir.
- **Perfect yerde takla:** Alçak engelin altından kıl payı geçişte kısa beyaz parlama + "PERFECT" metni. Yerde taklada **hit-stop önerilmez**; geçiş anında oyunu dondurmak zamanlama hissini bozar.
- **Kamera:** Yerde takla sırasında kamera dikey olarak oynamaz (dikey takip gecikmeli, §6).
- **Zincirleme yerde takla:** İkinci tur, bitiş aşamasına girmeden doğrudan aktif aşamaya bağlanır. Arada açılma pozu gösterilmez.

💡 **ÖNERİ — dalış (OD-30'da kabul edilirse)**
- Havadayken aşağı kaydırmada Koji gövdesini aşağı doğrultur (aşağı yönlü stretch), atkı yukarı savrulur, dikey hız çizgileri çıkar.
- Yere değdiği karede kısa ve sert bir squash, büyük toz halkası, ardından doğrudan yerde takla aktif aşaması.

💡 **ÖNERİ — OD-26'da "A. tüm ekran + dönüştürme" seçilirse:** Zıplamanın yerde taklaya dönüştüğü durum, ayrı bir kısa geçiş animasyonuyla örtülür: "sıçra-yuvarlan". Böylece mini sıçrama bir hata gibi değil, kasıtlı bir ninja hareketi gibi görünür.

---

## 4. Atkı (Scarf) — imza unsur

✅ **KESİN:** Turuncu/kırmızı atkı karakterin imza görsel unsurudur ve hareketle akıcı biçimde tepki vermelidir.

✅ **KESİN (OD-15 revizyon 2, 2026-12-23) — geçerli karar:**
- Atkı (`Scarf_Tail`, ≈ 6 kemik) ve kafa bandının iki kısa ucu (`BandTail_Upper/Lower`, ≈ 3'er kemik) **ayrı kemik zincirleridir** (`ART_PIPELINE.md` §3.7, §9.10). Her biri tek parça dokudur ve zincir boyunca ağırlıklandırılır.
- Kemik açılarını sunum katmanındaki zincir simülasyonu (mevcut `ClothChain` mantığı) sürer: koşu, zıplama, iniş, takla ve Yerde Takla'ya doğal tepki verir; ani durma ve dönüşte gerçek zamanlı tepki verir. Gerçekçi kumaş simülasyonu yapılmaz; fiziğe ve çarpışmaya hiçbir şey yazmaz.
- Bant uçları atkıdan bağımsız, daha küçük hareket eder.
- **Saç:** kontrollü ikincil hareket — ana pozlar kliplerde, üstüne açısı sınırlı (öneri ±8°) sönümlü yay.
- Atkının biçimi değişmez: tek uzun kuyruk; ince ip veya şerit gibi değil, geniş, kumaş hissi veren, uca doğru daralan form.

📦 **ARŞİV — revizyon 1 (kare kare):**
- Atkı **her animasyon karesinin içinde çizilir** (kare kare animasyon, `ART_PIPELINE.md` §3.7 ve §11). Koşu, zıplama, iniş, takla ve Yerde Takla'daki savrulma ve dalgalanma çizimle verilir.
- Kafa bandının **iki kısa turuncu ucu** da karelerin içinde çizilir; atkıdan bağımsız ve daha küçük hareketle görünür.
- `ClothChain` (prosedürel zincir) karakterin atkı ve kafa bandı animasyonunda **kullanılmaz**; kod şimdilik silinmez (ileride başka kumaş/şerit öğeleri için kullanılabilir).
- Atkının biçimi değişmez: tek uzun kuyruk; ince ip veya şerit gibi değil, geniş, kumaş hissi veren, uca doğru daralan form.
- Kabul edilen sonuç: Karelere çizilen atkı, dış kuvvetlere (ani durma, rüzgâr) gerçek zamanlı tepki vermez.

📦 **ARŞİV — önceki kararlar (yerine yukarıdaki geçti; kayıt için korunur)**

~~✅ **KESİN (OD-15 kısmen, 2026-12-23):**~~
- Prototipte **prosedürel zincir** (yöntem A) kullanılır: 6–10 bağlantı noktası, **tek uzun atkı kuyruğu**.
- Koşu, zıplama, iniş, takla ve Yerde Takla'da atkı karakterin hareketine doğal tepki verir.
- İlk aşamada gerçekçi kumaş simülasyonu yapılmaz; performans ve görsel kalite arasında dengeli, basit bir sistem kurulur.
- **Kafa bandı:** Arkasında **kısa sarkan uçlar** vardır. Uçlar atkıdan bağımsız, daha küçük hareketlerle canlandırılır ve maket karakterde de görünür.

~~✅ **KESİN (OD-15, 2026-12-23 — gerçek Koji):**~~ (📦 arşiv; biçim kuralları geçerli, prosedürel yöntem geçersiz)
- ~~Atkı gerçek karakterde de **prosedürel hareket sistemini** (yöntem A) korur.~~
- Ana referanstaki (`Docs/ArtReferences/Koji/Design/koji-master-reference.png`) arkaya savrulan büyük turuncu parça **uzun atkıdır.**
- Atkı **ince bir ip veya şerit gibi görünmez.** Geniş, kumaş hissi veren, hareket sırasında doğal dalgalanan bir formu vardır; genişliği uca doğru daralır, kıvrımlarda kumaş katlanması hissi verir.
- Kafa bandının arkasında **iki kısa turuncu uç** vardır. Bu uçlar atkıdan **bağımsız** hareket eder (ayrı zincir, daha kısa, daha az dalgalanma).
- Görsel uygulama: `ART_PIPELINE.md` §3.7.

💡 **ÖNERİ — seçenekler (karar öncesi değerlendirme, kayıt için):**

| Yöntem | Açıklama | Artı | Eksi |
|---|---|---|---|
| A. **Prosedürel zincir** (📦 önceden seçilmişti; 2026-12-23'te yerine kare içinde çizim geçti) | Atkının hareketi 6–10 noktalık hafif bir zincirle hesaplanır; noktalar Koji'nin boynunu takip eder; görünüm bu zincir boyunca gerilen geniş, dokulu bir kumaş şerididir | Her harekete doğal tepki, çok ucuz performans, ek paket gerekmez | Sanat yönetimi daha teknik; kontrol için ayar gerekir |
| B. Kemik animasyonu (2D Animation) | Atkı kemiklere bağlı, her animasyonda elle anime edilir | Tam sanatsal kontrol | Her yeni harekette ek iş; dış kuvvetlere (rüzgâr, ani durma) tepki vermez |
| C. Hibrit | Kemik animasyonu + uçta küçük prosedürel salınım | En iyi görünüm | En karmaşık |

~~Seçilen **A**: tek geliştirici için en sürdürülebilir yöntem ve "akıcı" hedefini en ucuza karşılıyor.~~ ~~Geçerli yöntem (2026-12-23): **D. Kare içinde çizim** (kare kare animasyonun parçası).~~ Geçerli yöntem (revizyon 2, 2026-12-23): **kemik zinciri + prosedürel sürüş** (A'nın kemik zincirine uygulanmış biçimi).

💡 **ÖNERİ — yerde takla ve takla için atkı kuralları** (çizim kuralı olarak geçerli: atkı dönüşün arkasında kalır, gövdenin içinden geçmez, zeminin altına inmez; hızlı dönüşte biraz uzayıp toparlanır). Aşağıdaki metin yöntem A için yazılmıştı:
- **Bağlantı noktası dönüşü:** Koji'nin gövdesi hızlı döndüğünde atkının bağlı olduğu boyun noktası da döner. Atkının gövdeye dolanıp içinden geçmemesi için bağlantı yönü hafifçe yumuşatılır ve atkı her zaman dönüşün **arkasında** kalacak şekilde sınırlanır.
- **Zemin sınırı:** Yerde takla sırasında atkı noktaları zeminin altına geçmez; zemine değince üstünde kayar.
- **Uzama:** Hızlı dönüşlerde atkı biraz uzayabilir (ör. %10–15) ve sonra toparlanır. Bu, "kırbaç" etkisini güçlendirir.
- **Kafa bandı uçları** (✅ iki kısa turuncu uç): aynı sistemin daha kısa, daha sert ve daha az dalgalanan, atkıdan bağımsız iki kopyasıyla canlandırılır.

---

## 5. Kılıç ve kesme hissi

💡 **ÖNERİ**

### 5.1 Kılıç izi (Slash Trail)
- Kılıç ucunun son ~0,1 sn'lik yolunu izleyen, giderek incelen ve solan bir şerit.
- Kesme yönü kaydırma yönünü takip eder (OD-01'de kaydırma seçilirse).

### 5.2 Parçalanma
- **Önerilen yöntem:** Her kesilebilir nesnenin görseli önceden **iki (veya daha fazla) parça** olarak hazırlanır; kesme anında nesne gizlenir, parçalar kesme açısına göre ayrılarak fırlatılır, döner ve solar.
- Çalışma anında gerçek geometri kesme (runtime mesh slicing) **önerilmez**: mobilde pahalı ve karmaşık. Önceden bölünmüş parçalar aynı hissi çok daha ucuza verir.
- Kesim çizgisi boyunca kısa bir parlama (flash) + kıvılcım/yaprak/kıymık parçacıkları (nesnenin malzemesine göre).

### 5.3 Hit-Stop
- Başarılı kesmede oyun **kısa süre donar/yavaşlar**.
- Öneri değerleri: normal kesme 30–50 ms, zincir kesme halkaları 40–60 ms, büyük/özel kesmeler 60–90 ms.
- **Üst sınır:** Art arda hit-stop'lar toplamda oyuncunun ritmini bozmamalı; 1 sn içindeki toplam hit-stop ~150 ms'yi aşmaz.
- Hit-stop sırasında girdi tamponlanır (bkz. Bölüm 2).

### 5.4 Zincirleme kesme
- Her yeni halkada ses perdesi biraz yükselir ("yükselen merdiven" hissi) ve iz rengi daha parlak olur.

---

## 6. Kamera

💡 **ÖNERİ**
- Koji ekranın **sol üçte birinde**; sağ taraf ileriyi görmek için geniş.
- Yatay takip sabit ve yumuşak; dikey takip **gecikmeli** (küçük zıplamalarda kamera oynamaz, büyük yükseklik değişimlerinde yumuşakça takip eder).
- Kamera sarsıntısı (shake) **çok ölçülü**: sadece büyük inişler, büyük kesmeler ve ölüm. Ayarlardan kapatılabilir.
- Projede Cinemachine paketi yok; ilk aşamada basit, özel bir kamera takip bileşeni yeterlidir (yeni paket gerekmez). İleride ihtiyaç olursa değerlendirilir.

### 6.1 Farklı ekran oranları

✅ **KESİN (OD-17):** Ana test cihazı Samsung Galaxy Tab S9 FE; farklı ekran oranlarına uyum bu cihazda test edilir. Oyun telefonlarda da rahat oynanabilmelidir.

💡 **ÖNERİ**
- Tab S9 FE 16:10 oranında, telefonların çoğu ~19,5:9–20:9 oranında. Yani telefon ekranı aynı yükseklikte daha **geniş** bir alan gösterir.
- **Görünen yükseklik sabit tutulur:** Kamera her cihazda dikeyde aynı oyun alanını gösterir. Geniş ekranlı telefonlar yalnızca yanlarda biraz daha fazla alan görür; zıplama yüksekliği, alçak engeller ve Koji'nin ekrandaki büyüklüğü her cihazda aynı oranda görünür.
- **Adalet kuralı:** LEVEL_DESIGN'daki en az ~0,6–0,8 sn tepki süresi, desteklenen **en dar** ekran oranına göre hesaplanır (16:10, gerekirse 4:3 tabletler). Böylece hiçbir cihazda engel geç görünmez. Geniş ekranlar biraz daha fazla ileriyi görür; bu bir dezavantaj yaratmaz.
- Koji'nin "sol üçte bir" konumu ekran genişliğine göre oransal kalır.
- **Arayüz (HUD):** Skor ve kombo göstergeleri ekran köşelerine sabitlenir ve `Screen.safeArea` içinde kalır (telefon çentikleri için). Yazı ve simge boyutları fiziksel boyuta göre ayarlanır; tablette dev, telefonda minik görünmez.
- Editor'daki Game görünümünde en az 16:10, 20:9 ve 4:3 oranları sabit test ayarı olarak tutulur.

---

## 7. Parçacık efektleri

💡 **ÖNERİ — efekt listesi (ilk sürüm)**

| Olay | Efekt |
|---|---|
| Koşu | Ayaklarda ara sıra küçük toz |
| Zıplama | Kalkış tozu |
| İniş | İniş tozu (yüksekliğe göre büyüklük) |
| Takla | Hafif hız çizgileri / atkı izi |
| Yerde takla | Başlangıçta toz patlaması, yuvarlanırken yer temas tozu, kalkışta toz |
| Dalış (öneri) | Dikey hız çizgileri, inişte toz halkası |
| Kesme | Kılıç izi + malzemeye özel parçacık |
| Perfect / Near-miss | Kısa parlama + "PERFECT" metni |
| Kombo basamağı | HUD'da çarpan vurgusu |
| Ölüm | Ani donma + duman/parçalanma |

**Performans kuralı:** Aynı anda ekrandaki toplam parçacık sayısı sınırlanır; efektler hazır havuzdan (object pool) kullanılır, sürekli oluşturulup yok edilmez.

---

## 8. Ses

💡 **ÖNERİ**
- Her önemli harekette ses: zıplama, iniş, takla (rüzgâr "vuuş"), yerde takla (kısa "vuuş" + kumaş hışırtısı + yumuşak yer teması), kesme ("şing" + malzeme sesi), perfect, kombo basamağı, ölüm.
- **Perde varyasyonu:** Aynı ses her çalışta ±%5–8 perde farkıyla çalar (tekrar eden robotik his oluşmaz).
- **Kombo sesi:** Kombo büyüdükçe kesme/perfect seslerinin perdesi kademeli yükselir.
- Ölümde müzik anlık kısılır; yeniden denemede kesintisiz devam eder (bekleme hissini azaltır).

❓ **AÇIK — OD-16:** Müzik yaklaşımı ve kaynağı (ritimle senkron mu, lisanslı mı, özel üretim mi).

---

## 9. Haptic feedback (titreşim)

✅ **KESİN:** Gerektiğinde mobil haptic feedback.

💡 **ÖNERİ**
- Kullanım yerleri: kesme (çok kısa), perfect (kısa), ölüm (orta). **Zıplamada ve normal yerde taklada titreşim önerilmez** (çok sık, yorucu). Perfect yerde takla, "perfect" kapsamında kısa titreşim alabilir.
- Ayarlardan kapatılabilir.
- Teknik not: Unity'nin hazır titreşim fonksiyonu tek tip ve uzun bir titreşimdir. Kısa ve hafif dokunsal geri bildirim için Android'in kendi titreşim API'sine Unity'nin dahili Android köprüsüyle (AndroidJNI, projede mevcut) erişilebilir; **ek paket gerekmez.**

---

## 10. Görsel stil

✅ **KESİN:** Bold 2D Cartoon; Koji için **Stylized Cartoon Action** tarzı (2026-12-23, ana referans: `Docs/ArtReferences/Koji/Design/koji-master-reference.png`). İri kafa oranı (~2,5–3 baş boyu), atletik ve çevik görünüm, küçük ekranda güçlü silüet.

💡 **ÖNERİ — renk paleti ve çizim standartları (OD-32):** Ana referans esas alınır; referanstan ölçülen yaklaşık HEX değerleri ve çizim standartları `ART_PIPELINE.md` §3.2 ve §3.4'te **öneri** olarak durur, ürün sahibi onaylayana kadar kesinleşmez.

💡 **ÖNERİ**
- Kalın dış hatlar, net renk blokları, yüksek kontrast: oyun hızında okunabilirlik.
- Katmanlı **parallax** arka plan (3–4 katman) ile derinlik hissi.
- Oynanış katmanı (Koji, engeller, kesilebilirler) arka plandan **renk doygunluğu ve kontrastla** ayrışır.
- URP 2D ışıkları ölçülü kullanılır (özellikle Shadow Temple'daki karanlık mekaniği için).

✅ **KESİN (OD-15 revizyon 2, 2026-12-23) — animasyon tekniği:** Koji **2D skeletal rig** ile canlandırılır (Unity 2D Animation + PSD Importer). Run, Jump (Rise/Apex/Fall), Flip, GroundRoll, Land, Dead ve Slash aynı rig üzerinden üretilir.
- Gövde parçaları kemiklere bağlıdır; bacaklarda Limb IK kullanılabilir. Saç kontrollü ikincil hareket; atkı ve bant uçları ayrı kemik zincirleri.
- Flip ve GroundRoll rig animasyonudur (`Spin` kemiği); Flip, RollStart ve RollEnd ilerlemeyle, RollActive kat edilen mesafeyle eşleşen hızla oynar.
- Gameplay hareketi, fizik ve çarpışma animasyondan bağımsız kalır; root motion kapalıdır; Phase 03 sistemleri değişmez.
- Mevcut state resolver ve animasyon yürütücüsü korunur; squash & stretch destekleyici efekt olarak kalır.
- VFX ve hit-stop animasyondan bağımsız çalışır; Animation Event yalnızca görsel efektler içindir.
- Esas tasarım yeni Run kareleridir (gümüş bilek koruyucu, sırtta kın, sembolsüz düz turuncu kafa bandı). Geçiş planı (R0–R5): `ART_PIPELINE.md` §7.

📦 **ARŞİV — revizyon 1:** ~~Koji'nin bütün animasyonları **kare kare (frame-by-frame) sprite animasyonudur**: Unity Animator + tek `SpriteRenderer`, her animasyon ayrı bir Sprite Animation Clip (Run, Jump = Rise/Apex/Fall, Flip, GroundRoll, Slash, Land; ayrıca Dead). Kemikli rig, kemik tabanlı karakter animasyonu ve prosedürel iskelet deformasyonu ana yöntem olarak kullanılmaz.~~ (Aşağıdaki beş madde revizyon 1'e aittir; fizik bağımsızlığı ve VFX kuralları geçerliliğini korur.)
- Animasyon geçişleri mevcut oyun durumu ve yetenek sistemlerinden beslenir; gameplay hareketi ve fizik animasyondan bağımsız kalır, sprite animasyonu fizik konumunu değiştirmez.
- Bütün karelerde ortak tuval, pivot ve karakter ölçeği: 1312 × 1199 ana tuval, Unity'de 656 × 600 px, 282,5 PPU (başlangıç standardı; cihaz testinde yeniden değerlendirilir).
- Flip ve GroundRoll dönüşleri karelerde çizilir; atkı ve kafa bandı uçları karelerin içinde çizilir; squash & stretch kodla, destekleyici efekt olarak kalır.
- VFX ve hit-stop sprite animasyonundan bağımsız çalışır; Animation Event yalnızca görsel efektler içindir.
- Standart ve geçiş planı (G1–G5): `ART_PIPELINE.md` §7 ve §11.

✅ **KESİN (OD-15 kısmen, 2026-12-23):** Faz 04 maket karakteri parçalı yapıdadır ve Unity Animator tabanlı prototip altyapısıyla canlandırılır. Animasyon yürütücüsü ve squash & stretch katmanı, nihai teknik ne olursa olsun korunacak şekilde tasarlanır (bkz. `ART_PIPELINE.md`). Maket, rig Koji `Game.unity`'ye geçene kadar (R5) karşılaştırma için kalır.

📦 **ARŞİV:** ~~✅ **KESİN (OD-15, 2026-12-23):** Gerçek Koji **kemikli parçalı 2D rig** ile canlandırılır~~ (projede bulunan **2D Animation + PSD Importer** paketleri). Gerekli yerlerde **alternatif sprite** kullanılır (ör. ifade, el şekli, takla pozunda basık saç, hızlı hareketlerde smear çizimi). Atkı ve kafa bandı uçları prosedürel kalır (§4). Görseller ürün sahibi tarafından (ChatGPT ile) hazırlanır; Unity entegrasyonu, rig, animasyon ve optimizasyon teknik liderdedir.

📦 **ARŞİV:** ~~❓ AÇIK — OD-15 (kalan): Nihai üretim yöntemi, ilk koşu pozu teknik denemesinden sonra yeniden değerlendirilebilir.~~ Yöntem 2026-12-23'te kare kare olarak kesinleşti.

💡 **ÖNERİ — kare sayısı:** Başlangıç önerisi: Run 8, Land 3, Rise/Apex/Fall 2'şer, Flip 8, RollStart 2, RollActive 8, RollEnd 2, Dead 2, Slash ~6 (toplam ~45). Sayılar her klip G3–G4'te cihazda denenerek kesinleşir; Sprite Atlas kapasitesi bu sayılara göre hesaplanır (`ART_PIPELINE.md` §11.6). (Eski "4 anahtar karelik teknik koşu" rig denemesine aitti; 📦 arşiv.)

---

## 11. Mobil performans bütçesi

✅ **KESİN:** Hedef cihazlarda **60 FPS**. Mobil performans önceliklidir.

✅ **KESİN (OD-17):** Ana test cihazı **Samsung Galaxy Tab S9 FE.** Performans ölçümleri öncelikle bu cihazda yapılır.

💡 **ÖNERİ**
- Cihazın ekranı 60 Hz'in üzerinde yenilenebildiği için oyun kare hızı **60'a sabitlenir**; daha yüksek kare hızı pil ve ısınma maliyeti nedeniyle hedeflenmez.
- Tablet orta-üst segment bir cihazdır. Yayından önce (Faz 14) en az bir orta segment Android telefonda da 60 FPS ve kontrol testi yapılması önerilir. Desteklenecek en düşük cihaz özelliği bu testlerden sonra önerilir.
- Tablet ekranının çözünürlüğü yüksek olduğu için gerekirse oyun dahili olarak biraz daha düşük çözünürlükte çizilip ölçeklenebilir (URP render ölçeği); 60 FPS korunamazsa ilk başvurulacak ayarlardan biridir.
- Sprite'lar **Sprite Atlas** ile gruplanır (çizim çağrısı sayısı düşer).
- Efektler nesne havuzundan; çalışma anında bellek ayırma (GC) minimumda.
- Post-processing çok sınırlı (gerekirse sadece hafif bloom).
- Performans her geliştirme fazının sonunda **gerçek Android cihazda** ölçülür.
