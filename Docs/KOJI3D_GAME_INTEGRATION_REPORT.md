# KOJI 3D — Game.unity Prototip Entegrasyonu (V001)

Tarih: 2026-12-24 · Durum: **V001 görsel olarak kabul edildi** (kullanıcı, Galaxy Tab S9 FE'de koşu v2 ile denedi; 2026-12-24) · Commit/push yok

Kabul, V001'i prototip görseli olarak onaylar; nihai karakter kilidi değildir. Cihaz FPS değerleri rapora henüz eklenmedi.

V001 bu aşamada **oynanabilir prototip** olarak entegre edildi; nihai karakter olarak kilitlenmedi.

## 1. Özet

- 3D Koji V001, Game.unity'de Koji'nin altına `PresentationModel3D` olarak eklendi ve **varsayılan görsel** yapıldı.
- KojiVisualSwitcher'a **3D** modu eklendi. Geçiş sırası: 3D → Rig → Maket → Kutu (→ Sprite, varsa). Editörde F3 tuşu, cihazda sağ üstteki "Görsel" düğmesi kullanılıyor.
- **Mevcut görseller korundu:** maket, 2D rig ve kutu görseli yerinde. Hiçbiri silinmedi. Yalnızca seçili görselin sürücüsü çalışıyor.
- **Değişmeyenler:**
  - 2D fizik, collider, hareket motoru, girdi ve oynanış kuralları.
  - Faz 03 kodu.
- **Sahnedeki değişiklik:** Game.unity'de mevcut nesnelerden yalnızca iki değer değişti: switcher modu (Rig → 3D) ve rig'in etkinliği (açık → kapalı, anahtarla açılır). Geri kalan her şey yeni eklenen 3D nesneleri. Sahne veya prefab düzeni yeniden yapılandırılmadı.
- **Fizik:** Entegrasyon öncesi ve sonrası aynı girdiyle alınan 300 adımlık fizik izi **bit bit aynı**.
- **Testler:** Başarısız test yok. Önceki 136 testin tamamı korundu ve sonuçları değişmedi.

## 2. Yapılan değişiklikler

| Dosya | Değişiklik |
|---|---|
| `Assets/Scripts/Presentation/KojiVisualSwitcher.cs` | `VisualMode.Model3D`, `Bind3D`, `Has3D`, "3D" etiketi. Enum sonuna eklendiği için sahnelerde kayıtlı modlar kaymıyor. |
| `Assets/Scripts/Editor/Koji3D/Koji3DGameIntegration.cs` (yeni) | Game.unity kurucusu (tekrar çalıştırılabilir) ve APK. Menü: KOJI KAZE > Koji 3D. |
| `Assets/Scripts/Presentation/Koji3D/Koji3DStateTint.cs` (yeni) | Ölümde kırmızı ton. Sürücünün 2D görsellere uyguladığı tonla aynı. Sürücü ton için yalnızca SpriteRenderer kullandığı için 3D mesh ölümde değişmiyordu; ton MaterialPropertyBlock ile uygulanıyor, paylaşılan materyal değişmiyor. |
| `Assets/Scripts/Presentation/Koji3D/Koji3DVisualFactory.cs` | Ton bileşenini ekliyor. |
| `Assets/Scenes/Game.unity` | 3D Koji eklendi, varsayılan mod 3D. |
| `Assets/Tests/PlayMode/PresentationPlayModeTests.cs` | 3D fixture'ı eklendi; aynı kare kuralı testleri artık 3D ile de çalışıyor (ayrıntı §4). |
| `Assets/Tests/PlayMode/Koji3D/Koji3DGamePlayModeTests.cs` (yeni) | Game.unity entegrasyon testleri. |
| `Tools/Blender/r2_animate.py` | Kaymasız koşu döngüsü (§5a). |
| `Assets/Scripts/Editor/Koji3D/Koji3DR2Setup.cs` | Animasyon kaynağı `Koji3D_V001_Anims_v2.fbx`; Unity kopyasını bilerek değiştiren `ReplaceAnimationsFromCommandLine`. |
| `Assets/Animation/Koji3D/Koji3D_V001_Anims.fbx` (+ Generic karşılaştırma kopyası) | v2 içeriğiyle değiştirildi; GUID, klip adları ve controller aynı. |

## 3. Yön, ölçek, konum, kamera, sıralama

- **Yön:** Model −Z'ye bakıyor; Y'de −90° döndürülerek oyundaki gibi sağa (+X) bakıyor.
- **Ölçek:** 1. Boy, oynanış kutusunun boyuyla (1,6 birim) uyumlu.
- **Zemindeki konum:** Ayaklar Koji'nin taban çizgisinde. Model merkezi, Koji'nin oynanış konumundan en fazla 0,38 birim uzaklaşıyor (koşu sırasında gövde öne eğik).
- **Kamera:** Game.unity kamerası değişmedi (ortografik, boyut 5,5, z −10, yakın kırpma 0,3). 241 karelik senaryolu koşuda model **hiçbir karede** ekrandan taşmadı.
- **SortingGroup:** 3D görsel, 2D rig ile aynı katman ve sırada (Default/20). Parkur ve arka planla sıralama, rig ile aynı.
- **Animator:** Kök hareketi kapalı ve ölçekli zaman kullanıyor; duraklatma ve hit-stop animasyonu durduruyor.

## 4. Test sonuçları

| Takım | Toplam | Geçti | Atlandı | Başarısız |
|---|---|---|---|---|
| EditMode | 63 | 59 | 4 | 0 |
| PlayMode | 92 | 82 | 10 | 0 |

- **Korunan testler:** Entegrasyon öncesi tam koşudaki 136 testin (63 EditMode + 73 PlayMode) her biri hâlâ var ve sonuçları aynı. Eksik test yok, sonucu değişen test yok. R2 testleri (13 EditMode + 11 PlayMode) bunların içinde.
- **Yeni PlayMode testleri (19):** 12'si sunum testlerinin 3D fixture'ı, 7'si Game entegrasyon testleri.
- **Atlananlar:**
  - **Önceki 6 atlama, aynı nedenlerle:** 4 EditMode ve 3 PlayMode G3 testi gerçek Run karelerini bekliyor; Capture testleri elle çalıştırılıyor.
  - **Yeni 4 atlama:**
    - 3 elle çalıştırılan test: `Capture_Screenshots` (3D), `Capture_GameScreenshots` ve `Physics_TraceDump`.
    - 1 bilinçli atlama: `Scarf_ReactsToMoves_StaysBehindAndAboveFloor` (3D fixture'ı). V001'de atkı kuyruğu yok. Atlama gerekçesi test mesajında yazılı; maket ve rig fixture'larında test çalışmaya devam ediyor.
  - Hiçbir test sessizce kapatılmadı.
- **Yeniden doğma testi:** `Respawn_ResetsScarf_WithoutStreak`, 3D'de hiç şerit olmadığı için boşuna geçiyordu. 3D için 5 yay zincirinin yeniden doğmada savrulmadığını kontrol edecek şekilde genişletildi.

### Game.unity entegrasyon testleri
| Test | Sonuç |
|---|---|
| Varsayılan görsel ve korunan görseller | Varsayılan 3D. Rig, maket ve kutu var; tek sürücü etkin. 3D'de collider ve rigidbody yok. |
| Mod döngüsü | 3D → Rig → Maket → Kutu → 3D; her modda yalnızca bir görsel etkin. |
| Fizik bağımsızlığı | Senaryolu koşu (zıplama, takla, yerde takla, yerde taklayken zıplama), 200 fizik adımı. 3D, Rig, Maket ve Kutu arasında konum farkı **0**. |
| Entegrasyon öncesi/sonrası | 300 adımlık fizik izi: öncesi (Rig varsayılanı) ile sonrası (3D varsayılanı) **bit bit aynı**. |
| Aynı kare kuralı (3D) | Dokunuşla aynı karede zıplama ve Rise; inişte, yerde taklada ve takla anında dokunuş da aynı karede. Aşağı kaydırmada collider ve RollStart aynı karede. |
| Kamera ve yerleşim | 0/241 karede ekran dışı. |
| Yaylar (oyun) | Saç en fazla 10,00°, bant 35,98° (sınır 36°). Yeniden doğmada savrulma yok. |
| Ayak kayması (oyun) | Yere basan ayağın dünya hızı ortalama 0,20 br/sn, %90'da 0,54 br/sn (koşu hızı 8; %3). Sınır: ortalama < %10, %90 < %25. |
| Ölüm | Dead → Fall klibi (geçici eşleme), kırmızı ton açık; yeniden başlayınca ton kalkıyor. |

## 5. Görsel değerlendirme (gerçek oyun sahnesi)

Ekran görüntüleri: `ArtSource/Koji3D/V001/Checks/Game/` (11 kare: koşu ×2, yükseliş, tepe, takla, düşüş, iniş, yerde takla ×3, ölüm).

| Durum | Değerlendirme |
|---|---|
| **Normal koşu** | Silüet ve kimlik okunuyor: dikenli saç, turuncu bant ve atkı, lacivert kıyafet. Ekranda küçük: 720 piksellik yükseklikte yaklaşık 80 piksel, Tab S9 FE'de (2560×1600) yaklaşık 180 piksel. |
| **Ayak kayması** | **Düzeltildi (§5a).** Yere basan ayak dünyada ortalama 0,20 br/sn (koşu hızının %3'ü); önceki koşuda 5,2 br/sn (%65). |
| **Zıplama ve iniş** | Rise → Apex → Fall → Land → Run; Apex sızıntısı yok (R2 düzeltmesi). Land pozu Progress ile sürülüyor. |
| **Havada takla** | Tam tur, oynanış süresiyle aynı. Küçük ölçekte top pozunda saç kütlesi baskın; vücut ayrıntısı zor okunuyor. |
| **Yerde takla** | Başlangıç, aktif ve bitiş oynanışla aynı karede. Top zemine değiyor, batmıyor (R2 düzeltmesi). Top oval olduğu için gövde merkezi hafifçe iniş çıkış yapıyor. |
| **Ölüm** | Kırmızı ton okunuyor. Poz geçici olarak Fall (aşağıda). |
| **Saç ve bant yayları** | Saç koşuda çoğunlukla 10° sınırında, titreşim yok. Bant kuyrukları koşu ve taklada belirgin savruluyor. |

### 5a. Ayak kayması düzeltmesi (koşu döngüsü v2)

- **Neden kayıyordu?** Oyunda bir koşu döngüsü 1,9 birim yol alıyor (`runStrideLength`; klip hızı = koşu hızı / 1,9). Kaymaması için yere basan ayağın modele göre döngü başına 1,9 birim geri gitmesi gerekir. Eski döngüde ayak döngünün yarısı boyunca yerdeydi ama yalnızca 0,4 birim gidiyordu.
- **Yeni döngü:**
  - Yer teması kısa: her ayak döngünün %16'sında yerde ve bu sürede tam 1,9 br/döngü hızla geri gidiyor (zemine göre sabit). Kısa chibi bacağın (uyluk + baldır yaklaşık 0,28) yerdeyken ulaşabildiği yol 0,30 birim.
  - Arada iki ayak da havada; uzun sıçramalı bir sprint koşusu.
  - Basışta kalça çöküyor, uçuşta yükseliyor. Salınımda ayak 0,15 kalkıyor ve öne uzanıyor; gövde biraz daha öne eğik, kollar daha geniş sallanıyor.
  - Bacak, IK hedefine her karede ulaşıyor (menzilin en fazla %95,6'sı).
- **Doğrulama:**
  - **Blender:** Yerdeki ayak kare başına 0,065–0,082 birim geri gidiyor (hedef 0,079).
  - **Oyun:** Ayak dünyada 0–0,5 br/sn arasında, yani yerinde duruyor.
  - **Ölçüm notu:** Run'a girilen ilk kare ölçüm dışında. O karede Animator yeni pozu henüz uygulamıyor ve model bir kare eski pozla ilerliyor; bu bir geçiş karesi, ayak kayması değil.
- **Değişmeyenler:**
  - Diğer 8 klip (Rise, Apex, Fall, Land, Flip, GroundRoll ×3) v1 ile aynı.
  - Oynanış ve fizik ayarları; `runStrideLength` da değişmedi.
- **Kaynaklar korundu:** Eski dosyalar (`koji_v001_anim.blend`, `Koji3D_V001_Anims.fbx`) yerinde. Yenileri `koji_v001_anim_v2.blend` ve `Koji3D_V001_Anims_v2.fbx`.
- **Görüntüler:** `ArtSource/Koji3D/V001/Checks/Game_RunFix/`.

### Geçici animasyon eşlemeleri (açıkça)
- **Dead → Fall klibi.** Ayrı bir ölüm klibi yok; ölüm, kırmızı ton ve düşüş pozuyla gösteriliyor.
- **RollDrop → GroundRollActive klibi.** Havadan yere dalışta ayrı bir klip yok; top pozu kullanılıyor.

### Atkı kuyruğu
V001'de atkı kuyruğu geometrisi yok ve yeni geometri eklenmedi. **V002 için ayrı tasarım işi** olarak bırakıldı.

## 6. Performans ve APK

| Ölçüm | Değer |
|---|---|
| APK | `Builds/Android/KojiKaze-Koji3D-Game.apk` (koşu v2 ile yeniden derlendi): 35,4 MB, yalnızca **arm64-v8a**, IL2CPP; 0 hata, 0 uyarı. Paket `com.paranaks.kojikaze`, sürüm 0.1.0, minimum Android 8.0 (API 26). |
| Mesh | 13.747 köşe, 20.646 üçgen, 33 kemik, 1 materyal (tek çizim çağrısı), gölge yok |
| Yay zincirleri (Editor CPU) | ~0,033 ms/kare |
| Takla kaldırması (Editor CPU) | ~0,055 ms/kare, yalnızca takla sırasında |

**Cihaz ölçümü: yapılamadı.** adb'de bağlı cihaz yok. FPS, en kötü kare süresi ve takılma sayısı için tablet ölçümü gerekiyor.

### Galaxy Tab S9 FE'de test
1. **Kurulum:**
   - **Kablo ile:** Tablette Geliştirici seçenekleri > USB hata ayıklama açılır, tablet USB ile bağlanır. Sonra: `adb install -r Builds/Android/KojiKaze-Koji3D-Game.apk`.
   - **Kablosuz:** APK dosyası tablete kopyalanır, Dosyalarım'dan açılıp kurulur. "Bilinmeyen uygulamalar" izni istenebilir.
2. **Ölçüm:** Oyun açılınca sol üstteki performans paneli 10 saniyelik pencerelerle FPS, en kötü kare süresi ve takılma sayısını (20 ms üstü kare) gösterir.
   - Önce 3D modunda 30–60 sn koşun; zıplayın, takla atın, yerde takla yapın.
   - Karşılaştırma için sağ üstteki "Görsel" düğmesiyle Rig moduna geçip aynısını tekrarlayın.
   - Not: düğmeye dokunmak oyunda zıplama olarak da algılanabilir.
3. **Rapora eklenmesi:** Paneldeki değerleri (veya ekran görüntüsünü) iletin, rapora eklerim. Tablet bağlıysa adb ile ben de ölçebilirim.

## 7. Bilinen sorunlar

1. **Ayak kayması giderildi** (§5a). Yeni koşu, uzun sıçramalı bir sprint görünümünde; ayak her adımda kısa süre yerde kalıyor. Bu stilin beğenilip beğenilmediği görsel kabulün parçası.
2. **Küçük ekran boyu:** Model, oynanış kutusuyla aynı boyda (1,6 birim). Ayrıntı küçük ölçekte kayboluyor; takla pozlarında saç kütlesi baskın. Ölçek, oynanış okunabilirliğini değiştirmemek için bilerek kutuya eşit tutuldu.
3. **Dead ve RollDrop geçici klipler** (§5).
4. **Atkı kuyruğu yok** (V002 işi).
5. **Materyal:** URP/Unlit ve dokuda pişmiş ışık; sahne ışığından etkilenmiyor.
6. **Cihaz performansı henüz ölçülmedi** (§6).

## 8. Geri alma

- **Görsel olarak:** "Görsel" düğmesi ya da F3 ile Rig veya Maket'e geçilir.
- **Sahnede:** Game.unity'deki `PresentationModel3D` silinip switcher modu Rig'e alınırsa entegrasyon öncesine dönülür. Entegrasyon öncesi sahnenin bir kopyası oturumun geçici klasöründe duruyor; git'teki değişiklik de geri alınabilir.
