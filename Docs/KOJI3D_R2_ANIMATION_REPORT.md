# KOJI 3D — R2 Animasyon Raporu (V001)

Tarih: 2026-12-24 · Yaklaşım: **Humanoid gövde klipleri + Unity yay zinciri (saç, kafa bandı)** · Durum: **onay bekliyor** (Game.unity entegrasyonu yapılmadı, commit/push yok) · Güncelleme: §6/1 ve §6/2 onayla düzeltildi (§6a)

## 1. Özet

- Blender'da 9 klip üretildi, tek animasyon FBX'i olarak dışa aktarıldı, Unity'de Humanoid olarak içe aktarıldı (Avatar model FBX'inden kopyalanır).
- KojiAnimationDriver ile uyumlu: 3D görsel, maket ve 2D rig ile aynı katman düzenini (Squash → Spin → Rig) kullanıyor; takla ve yerde takla dönüşü yine sürücüde, kodla yapılıyor. Sürücüde onayla tek bir değişiklik yapıldı: inişteki Fall → Apex geri dönüşü engellendi (§6a/1).
- Saç ve bant kuyrukları yeni `KojiSpringChain` bileşeniyle hareket ediyor: sabit adımlı, ölçekli zamanlı, açı sınırlı.
- Ayrı test sahnesi: `Assets/Scenes/Tests/Koji3DR2Test.unity` (Faz 03 parkuru + 3D Koji). Game.unity ve Faz 03 kodu değişmedi (Game.unity SHA-256 öncesi/sonrası aynı: `b7d28ac9ca554261…`); Faz 04 kodunda yalnızca onaylı §6a/1 değişikliği var.
- Testler (düzeltmelerden sonra): EditMode 63 (59 geçti, 4 atlandı), PlayMode 73 (67 geçti, 6 atlandı); başarısız yok. R2 testleri: 13 EditMode + 11 PlayMode, hepsi geçti.

## 2. R1'de atlanan 4 test (devre dışı bırakılmadı)

Dördü de `Assets/Tests/EditMode/G3RealRunEditModeTests.cs` içinde ve **koşullu** olarak atlanıyor (`Assert.Ignore`); hiçbiri `[Ignore]` ile kapatılmadı:

| Test | Atlanma nedeni |
|---|---|
| `RealRunFrames_PassPreflight` | "Gerçek Run kareleri henüz yok." — G3 kare kare hattı gerçek Run karelerini bekliyor. |
| `RealRunFrames_ImportedWithStandardSettings` | "G3 kurulumu henüz yapılmadı." |
| `G3Controller_RunUsesRealFrames_OthersUsePlaceholders_NoTransitions` | aynı |
| `G3RunAtlas_OnePage_WithinMemoryBudget` | aynı |

Neden: OD-15 revizyonu ile yön kare kare çizimden iskelet animasyonuna döndü; G3 için gerçek kareler hiç teslim edilmedi. Kareler gelirse testler kendiliğinden çalışır. Olumsuz yol testi (`Preflight_WithoutRealFrames…`) her koşuda çalışıyor ve geçiyor.

PlayMode'daki atlamalar da aynı türden: `G3RealRunPlayModeTests` (3 test, G3 sahnesi yok), `PresentationPlayModeTests(Rig|Mannequin).Capture_Screenshots` ve yeni `Koji3DR2PlayModeTests.Capture_Screenshots` (`[Explicit]`, elle çalıştırılan ekran görüntüsü üreticileri).

## 3. Klip listesi (24 FPS)

| Klip | Kare | Süre | Döngü | Oyunda nasıl sürülür | İçerik |
|---|---|---|---|---|---|
| Run | 24 | 1,000 sn | evet | `RunRate` ≈ 4,21 döngü/sn (8 / 1,9) | kesintisiz koşu döngüsü |
| Rise | 12 | 0,500 sn | hayır | normal zaman | kalkış → yükseliş |
| Apex | 12 | 0,500 sn | hayır | normal zaman | yükseliş → tepe |
| Fall | 12 | 0,500 sn | hayır | normal zaman | tepe → düşüş |
| Land | 12 | ilerleme ile (0,12 sn) | hayır | `Progress` | çarpma → Run kare 0 |
| Flip | 24 | ilerleme ile (0,32 sn) | hayır | `Progress` | tepe → toplanma (0,22) → tut (0,72) → tepe |
| GroundRollStart | 6 | ilerleme ile (0,06 sn) | hayır | `Progress` | Run → top |
| GroundRollActive | 12 | 0,500 sn | evet | normal zaman | sabit top pozu |
| GroundRollEnd | 6 | ilerleme ile (0,10 sn) | hayır | `Progress` | top → Run |

Sürücü durumu → klip: Run, Rise, Apex, Fall, Land, Flip birebir; RollStart/RollActive/RollEnd → GroundRoll klipleri; **RollDrop → GroundRollActive**, **Dead → Fall (yer tutucu)**. Death klibi R2 listesinde yoktu.

Klipler yalnızca gövde kemiklerini ve kalça yükseklik ofsetini anahtarlar. Root, saç, bant ve kın anahtarlanmaz. Unity kliplerinde kök dönüşü, yüksekliği ve XZ konumu kilitli (`keepOriginal`): **klipler dünya konumunu değiştirmez**, zıplama yüksekliğini fizik belirler.

## 4. Test sonuçları

### Blender (ölçüm: `Checks/R2/koji3d-v001-r2-anim-report.json`)
- Run döngü dikişi: kemik farkı 0,0; dikiş ivmesi 0,0169 ≤ döngü içi en büyük ivme 0,0592 → kesintisiz.
- En alçak köşe (zemin = 0): Run 0,001–0,036 · Rise ≥ 0,010 · Apex/Fall ≥ 0,010 · Land −0,0019 · Flip ≥ 0,071.
- Delik kontrolü (yan + 3/4 görünüm, 62 render): en fazla 8 piksel (R1'de kabul edilen gürültü düzeyi). İlk Land sürümündeki 163 px'lik göz deliği baş eğimi azaltılarak giderildi.
- FBX geri yükleme doğrulaması: en büyük kemik hatası 2e-6.

### Unity EditMode (yeni 13)
- Humanoid Avatar geçerli; saç, bant ve kın kemikleri hiyerarşide erişilebilir; kın Chest altında; Optimize Game Objects kapalı.
- 9 klip Humanoid, süreler ve döngü ayarları doğru; kliplerde saç/bant/kın eğrisi yok.
- Controller 11 sürücü durumunu birebir içeriyor, geçiş yok, Progress ve RunRate parametreleri doğru durumlarda.
- Run döngüsü Unity'de de kesintisiz (konum farkı 0,00000; dikiş ivmesi 0,0169 / döngü içi 0,0581).
- Klipler modeli yerinde oynatıyor (kalça yanal kayması 0,0000); ayaklar zeminde (Land −0,0019 hariç ≥ 0).
- **Humanoid = Blender pozu:** Generic kopyasıyla karşılaştırmada en büyük kemik farkı 0,0062 birim (GroundRollStart/End), diğerleri ≤ 0,002.
- Takla kaldırması: tüm takla pozlarında ve her 2,5°'lik dönüşte yoklama köşelerinin en alt noktası = mesh'in en alt noktası (fark 0,00000; 4 ve 2 kemik etkisiyle).
- Yay birim testleri: 30/60/144/240 FPS sonuç farkı **0,0000°**; saç ani duruşta en fazla **10,00°**; bant 2,6 sn içinde dinlenmeye dönüyor (0,000°); `dt = 0` zinciri donduruyor; ışınlanmada savrulma yok.

### Unity PlayMode (yeni 11, test sahnesinde gerçek oynanış)
| Test | Sonuç |
|---|---|
| Sahne kurulumu | Humanoid, kök hareketi kapalı, ölçekli zaman, 3 saç + 2 bant zinciri, Unlit materyal, kutu görseli gizli |
| Run hızı | 1 sn'de 4,07 döngü (RunRate ile eşleşiyor) |
| Zıplama | Rise (21 kare) → Apex (8) → Fall (16) → Land (8) → Run; **Apex sızıntısı 0 kare**; her karede Animator durumu = sürücü durumu |
| Yerde takla | RollStart (4) → RollActive (21) → RollEnd (6) → Run; her karede animasyon evresi = oynanış evresi, poz ilerlemesi oynanışla birebir; **gerçek mesh (yay salınımı dahil) en alt noktası 0,0000** (31 takla karesinin 29'unda kaldırma, batma yok, havada kalma yok) |
| Takla | 20 kare = 0,333 sn (oynanış 0,32 sn; 60 FPS'te kare yuvarlaması), Progress birebir, tam tur sonrası dönüş 0,0° |
| Fizik ayrımı | 3D görselde collider/rigidbody yok; aynı girdi dizisi görselli ve görselsiz: 150 karede konum farkı **0** |
| Yay sınırları | saç ≤ 10,00°, bant ≤ 35,96°, kare başına en büyük saç adımı 4,0°, NaN yok |
| timeScale = 0 | 20 karede Koji, animasyon zamanı, saç ve bant hareketsiz; devamda fizik sürüyor |
| Hit-stop (0,12 sn) | ~8 kare donma, sonrasında tepme yok (saç 9,92° ≤ öncesi 10,00°) |
| Performans | aşağıda |

Ekran görüntüleri: `ArtSource/Koji3D/V001/Checks/R2/unity/` (ilk teslim) ve `Checks/R2/unity_fix/` (düzeltmelerden sonra; aynı 10 kare).

## 5. Performans

| Ölçüm | Değer |
|---|---|
| Mesh | 13.747 köşe, 20.646 üçgen, 33 kemik, 1 materyal (tek çizim çağrısı), gölge yok |
| Doku | 2048² sRGB, mipmap'li, Android platform varsayılan sıkıştırması |
| 5 yay zinciri (Editor CPU) | ortalama 0,033 ms/kare, en kötü 0,037 ms |
| Takla kaldırması (Editor CPU) | 0,055 ms/kare, yalnızca takla sırasında (1.376 yoklama köşesi, 23 kemik) |
| APK | `Builds/Android/KojiKaze-Koji3D-R2.apk`: 35,2 MB (33,6 MiB), yalnızca arm64-v8a, IL2CPP; düzeltmelerden sonra yeniden derlendi, 0 hata |

**Cihaz ölçümü yapılamadı:** adb'de bağlı cihaz yok. APK'da sol üstte PerformanceProbe paneli (FPS, en kötü kare, takılma sayısı) ve sağ altta R2 paneli var: hız 1 / 0,25 / duraklat / hit-stop düğmeleri ve yay zinciri maliyeti. Tablette açıp 30 sn koşturup paneldeki değerleri iletirseniz rapora eklerim.

## 6. Bilinen sorunlar

1. ~~İnişte 1 karelik Apex sızıntısı~~ → **düzeltildi** (§6a/1).
2. ~~Yerde takla topu zemine giriyor~~ → **düzeltildi** (§6a/2).
3. **Ayak kayması.** Chibi bacağın adım boyu (±0,2), koşu hızında bir adımda alınan 0,95 birimlik yolu karşılayamıyor. Yandan bakışta hafif fark ediliyor; adım genişliğini artırmak oransız görünüm üretir. Öneri: kabul veya koşu döngüsünü 2 adım yerine 1 adım/döngüye çevirmek (RunRate değişir).
4. **RollDrop ve Dead için ayrı klip yok** (yer tutucu eşlemeler, §3).
5. **Saç koşuda çoğunlukla 10° sınırında.** Koşudaki kalça sallanması 5 cm'lik saç zincirini sınıra itiyor. Sınır korunuyor ve titreşim yok, ama hareket sürekli "tam açık". İstenirse saç ataleti (0,25) düşürülerek daha sakin yapılabilir.
6. **Takla süresi 60 FPS'te 20 kare (0,333 sn), oynanış 0,32 sn.** Kare yuvarlaması; fark 1 karenin altında ve test toleransı içinde.
7. **Materyal:** URP/Unlit + orijinal doku (dokuda pişmiş ışık var). Sahne ışığından etkilenmez; 2D renderer'da sıralama SortingGroup (sıra 20) ile.

## 6a. Düzeltmeler (R2 sonrası, onaylı)

1. **Apex sızıntısı — `Assets/Scripts/Presentation/KojiAnimationDriver.cs` (Faz 04).** Neden: fizik inişte dikey hızı FixedUpdate'te sıfırlar, controller yere değmeyi bir sonraki güncellemede görür; arada "havada + vy ≈ 0" Apex'e geri dönüş gibi görünüyordu. Değişiklik: sürücü Fall'dayken Apex'e ancak gerçekten yukarı hız varsa (vy > 0) döner. `KojiAnimStateResolver` (saf işlev) ve testleri değişmedi; maket, 2D rig ve 3D görsel birlikte düzeldi. Test artık sızıntıya izin vermiyor (0 kare) ve diziyi filtresiz kontrol ediyor.
2. **Takla topu zemine girmesi — yeni `Assets/Scripts/Presentation/Koji3D/KojiRollLift.cs` (yalnızca 3D görsel).** İlk rapordaki 0,09 değeri yanlıştı: yalnızca dönmemiş pozun batmasıydı. Top pozu oval (1,32 × 0,98 birim: kalça, ayaklar, saç, kın); dönerken batma **0,31'e kadar** çıkıyordu. Sabit bir kaldırma işe yaramaz (ya batar ya havada kalır). Çözüm: takla süresince Squash katmanı, o karedeki en alt nokta tam zemine değecek kadar kaldırılır — yuvarlanan oval gibi (0,02–0,31 arası değişir). En alt nokta, kurulumda seçilen 1.376 dış sınır köşesinden her karede Unity'nin deri ağırlıklarıyla hesaplanır; bu yüzden takla dönüşü, Start/End poz geçişi ve yay zincirli saç/bant salınımı birlikte hesaba girer. Kalite ayarındaki kemik etkisi sayısına uyar (Android varsayılanı 2). Fizik, collider ve sürücü değişmedi; fizik izi testi yine 0 fark.
   - Görsel not: oval yuvarlandığı için gövde merkezi takla boyunca hafifçe iner-çıkar (gerçek bir oval cisim gibi). Daha yuvarlak bir yuvarlanma istenirse seçenek, Blender'da top pozunu daha sıkı toplamaktır (görsel karar).

## 7. Atkı kuyruğu (eklenmedi)

Model V001'de atkı kuyruğu geometrisi yok (R0'da tespit edildi). Bu aşamada eklenmedi. Öneri:
- **A (önerilen):** Tripo/ChatGPT'den atkı kuyruğu olan V002 modeli istemek; aynı rig betikleri yeniden çalıştırılır, kuyruk için `KojiSpringChain` (bant ayarlarıyla) eklenir.
- **B:** Ayrı, basit bir kuyruk meshi modellemek (3–4 kemikli şerit) ve Chest/Neck'e bağlamak. Tasarım değişikliği olduğu için onayınız gerekir.

## 8. Teslim dosyaları

| Dosya | Açıklama |
|---|---|
| `ArtSource/Koji3D/V001/Working/koji_v001_anim.blend` | Blender kaynak (rig + 9 aksiyon) |
| `ArtSource/Koji3D/V001/Export/Koji3D_V001_Anims.fbx` | Animasyon FBX'i (yalnızca armatür) |
| `ArtSource/Koji3D/V001/Export/Koji3D_V001_Color.png` | Unlit materyal dokusu (FBX'teki gömülü dokudan çıkarıldı) |
| `ArtSource/Koji3D/V001/Checks/R2/` | Blender render'ları (62), Unity ekran görüntüleri (10 + düzeltme sonrası 10), ölçüm JSON'ları |
| `Assets/Animation/Koji3D/Koji3D_V001_Anims.fbx`, `Koji3D.controller` | Unity içe aktarımı ve Animator Controller |
| `Assets/Art/Characters/Koji3D/V001/Koji3D_V001_Unlit.mat`, `Koji3D_V001_Color.png` | Materyal ve doku |
| `Assets/Scenes/Tests/Koji3DR2Test.unity` | R2 test sahnesi |
| `Assets/Scripts/Presentation/Koji3D/` | `KojiSpringChain`, `KojiRollLift`, `Koji3DVisualFactory`, `Koji3DTestOverlay` |
| `Assets/Scripts/Presentation/KojiAnimationDriver.cs` | Faz 04 sürücüsü: onaylı Apex düzeltmesi (§6a/1) |
| `Assets/Scripts/Editor/Koji3D/Koji3DR2Setup.cs` | Kurulum ve APK menüsü (komut satırı) |
| `Assets/Tests/EditMode/Koji3D/`, `Assets/Tests/PlayMode/Koji3D/` | R2 testleri |
| `Tools/Blender/r2_animate.py`, `r2_render_clips.py`, `r2_export_anims.py` | Blender betikleri |
| `Builds/Android/KojiKaze-Koji3D-R2.apk` | Android ARM64 test APK'sı (Git dışında) |

## 9. Ana oyun entegrasyonu için öneri (onay bekliyor)

Game.unity'ye `Koji3DVisualFactory.Build` ile 3D görsel eklenir ve KojiVisualSwitcher'a "3D" modu eklenir. Maket ve 2D rig kalır, kutu görseli gizlenir. §6/1 ve §6/2 düzeltildi (§6a); entegrasyon için onayınız bekleniyor.
