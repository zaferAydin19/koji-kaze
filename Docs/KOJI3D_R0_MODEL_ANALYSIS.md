# KOJI KAZE — Koji 3D V001: R0 model analizi

**Tarih:** 2026-12-24 · **Kaynak:** `ArtSource/Koji3D/V001/koji_v001_original.glb` (Tripo P2, 1,63 MB, SHA-256 `ac78530b535ff934…`)
**Araç:** Blender 3.4.1, arka planda betikle çalıştırıldı (`Tools/Blender/r0_*.py`). Orijinal dosya değiştirilmedi; analizden sonraki SHA aynı.
**Kontrol görselleri:** `ArtSource/Koji3D/V001/Checks/`

## 1. Ölçümler

| Konu | Sonuç |
|---|---|
| Hiyerarşi | Tek nesne `tripo_node_…`: 1 mesh, ölçek 0,5. Armature yok, animasyon yok, shape key yok. |
| Köşe / yüz | 13.751 köşe (UV dikişleri kaynaştırılınca 10.526), 20.646 yüz |
| Üçgen / dörtgen | 20.646 üçgen, 0 dörtgen, 0 n-gon: tamamen üçgenlenmiş |
| Materyal | 1 materyal (Principled BSDF), yalnızca Base Color dokusu |
| Doku | 1 adet 2048×2048, GLB'ye gömülü, sRGB. Normal, roughness ve metal haritası yok. |
| Pişmiş ışık | Var: düz ışıkta da saç, pantolon ve ayakkabıda gölge geçişleri görünüyor (`koji3d-v001-r0-flat-side.png`). |
| UV | 1 UV kanalı (0–1 aralığında), 289 UV adası |
| Ölçek | 0,271 × 0,277 × **0,50** birim (yaklaşık 50 cm). Oyundaki karakter yaklaşık 1,6 birim, yani ×3,2 gerekiyor. |
| Yön | Blender Z yukarı. Karakter **+X yönüne** bakıyor (glTF standardı olan −Y/+Z değil). Kökte 90° düzeltme gerekiyor. |
| Poz | A-pozu: kollar yaklaşık 45° aşağıda, bacaklar hafif açık |
| Geometri adası | 26 ayrı parça |
| Açık kenar / delik | 556 sınır kenarı, 39 delik halkası. En büyüğü (104 kenar) baş ile gövdenin birleştiği yerde; ayakkabı ve el bileği içinde küçük delikler var. Dejenere yüz yok. |
| Non-manifold kenar | 708. Neredeyse hepsi delik kenarı ve iç içe geçen parçalardan kaynaklanıyor. |

## 2. Parça listesi (kaynaştırılmış geometri adaları)

| # | Parça | Köşe | Not |
|---|---|---|---|
| 0 | Saç + kafa bandı halkası | 2652 | **Tek parça**: bant saçtan ayrılmıyor |
| 1 | Yüz/kafa + gövde + kollar + atkı yakası | 2243 | Baş, gövde ve kollar kaynaşık |
| 2 | Arka ve yan saç (kulak çevresi) | 699 | Ayrı |
| 3 | Pantolon (iki bacak) | 641 | İki bacak **tek parça**, kasıkta birleşik |
| 4, 5 | Eller | 380 + 380 | Ayrı, bilekliğin içine gömülü |
| 6, 7 | Ayakkabılar | 341 + 340 | Ayrı |
| 21, 22 | Ayakkabı detayları | 93 + 93 | Ayrı |
| 10, 11 | Bileklikler (metal) | 233 + 233 | Ayrı |
| 14, 15 | Bileklik manşetleri | 154 + 154 | Ayrı |
| 8, 17, 20 | Kemer düğümü + iki kemer ucu | 296 + 133 + 122 | Ayrı |
| 9 | Kafa bandı düğümü (arka) | 281 | Ayrı |
| 12, 13 | Kafa bandı kuyrukları | 230 + 170 | **Ayrı**, kemik zinciri için uygun |
| 16, 23–25 | Kın ve kılıç kabzası | 138 + 91 + 85 + 82 | Ayrı, katı parça |
| 18, 19 | Kaşlar | 131 + 131 | Ayrı |

**Eksik:** Atkının uzun kuyruğu yok, atkı yalnızca boyundaki yaka olarak var (gövdeyle kaynaşık). Kafa bandı kuyrukları da kısa ve sarkık modellenmiş.

## 3. Görünüm

- **Yan profil** (`koji3d-v001-r0-views.png`, `flat-side.png`): sağa bakan profil temiz okunuyor. İri baş (boyun yaklaşık %45'i), sivri saç, arkaya düşen bant uçları ve sırttaki kın siluette belli. 2.5D yandan görünüm için uygun.
- **Ön, arka, 3/4:** simetrik ve tutarlı. Arka sırtta turuncu bir sembol var, kın sırtta çapraz duruyor.

## 4. Rig uygunluğu ve topoloji

- **Uygun (prototip için):** model kapalı ve okunaklı bir A-pozunda, kollar gövdeden ayrık, bacaklar arasında boşluk var. Otomatik ağırlık (Blender "Automatic Weights") çalışır.
- **Sorunlu:** tüm mesh üçgen, eklemlerde kenar halkası (edge loop) yok. Omuz, dirsek, kalça ve dizde büküm sırasında **çökme ve şeker ambalajı (candy-wrapper) etkisi** beklenir, özellikle 90°'yi geçen diz (koşu, top pozu) ve kol açılarında. Chibi oranda uzuvlar kısa ve kalın olduğu için etki sınırlı kalır, ancak GroundRoll ve Flip'teki sıkı katlanma en riskli pozlardır.
- **Kaynaşık bölgeler:** saç ile bant, iki pantolon bacağı, baş ile gövde. İki pantolon bacağının tek parça olması kasıkta ağırlık geçişi gerektirir. Saç ile bandın tek parça olması saçın ikincil hareketini sınırlar: bant halkası kafa kemiğine katı bağlanmalı, yalnızca saç uçları hareket etmeli.
- **İç içe parçalar:** eller bileklik içine, bileklikler kola gömülü. Bunlar katı (tek kemik, ağırlık 1) bağlanmalı, yoksa dönüşte aralık açılır.
- **Delikler:** görünmeyen bölgelerde (boyun bağlantısı, ayakkabı içi). Kamera yandan sabit olduğu için görsel sorun yaratmaz; ancak dirsek ve diz bükülünce içi görünebilecek açıklıklar R1'de kontrol edilmeli.

## 5. Önerilen rig (R1)

Unity Humanoid adlandırmasına uyumlu, elle kurulan bir Blender armature:

- **Gövde:** Root (zeminde) → Hips (Pelvis) → Spine → Chest → Neck → Head
- **Kol ×2:** Shoulder → UpperArm → LowerArm → Hand. Parmak kemiği yok (eller katı).
- **Bacak ×2:** UpperLeg → LowerLeg → Foot → Toes (isteğe bağlı)
- **İkincil:** Hair_1..4 (Head'in çocuğu, sivri uç grupları için kısa zincirler) · BandTail_L_1..3 ve BandTail_R_1..3 (düğümden başlar) · Scarf_1..2 (yaka için kısa zincir; uzun kuyruk modelde yok) · Scabbard (Chest'e katı bağlı)
- **Toplam:** yaklaşık 30–34 kemik.
- **Ağırlık:** önce Automatic Weights, ardından katı parçalar (eller, bileklikler, ayakkabılar, kın, kaşlar, kemer düğümü) için tek kemik ve ağırlık 1. Omuz, kalça ve kasık için elle ağırlık düzeltmesi.
- **İkincil hareket:** Unity'de çalışma anında bir yay (spring) bileşeniyle yumuşak ve sınırlı hareket. Pişirilmiş animasyon yerine bu yöntem kullanılır, çünkü oyun hızından bağımsız çalışır ve kontrol edilebilir.
- **Yöntem tercihi:** Rigify'ın kontrol kemikleri Unity'ye aktarımda gereksiz yük getirir. Ücretli Auto-Rig Pro ve dış servise yükleme gerektiren Mixamo ise onaysız kullanılamaz. Bu yüzden elle armature en sade ve kontrol edilebilir yol.

## 6. Unity ve mobil performans

- 20,6 bin üçgen, 1 materyal, 1 çizim çağrısı ve yaklaşık 34 kemik, Tab S9 FE için rahat. İstenirse ileride yaklaşık 12 bin üçgene azaltılabilir.
- Doku 2048 ETC2 olarak yaklaşık 2,7 MB (mipmap ile). Mobilde 1024 yeterli olabilir, cihazda karşılaştırılmalı.
- **URP 2D Renderer:** 2D ışık 3D mesh'i aydınlatmaz. Doku zaten pişmiş ışık içerdiği için **unlit** bir shader kullanmak hem doğru hem ucuz. Sprite'larla sıralama için `SortingGroup` gerekir; R2'de doğrulanacak.
- **İçe aktarma:** Unity 6'da yerleşik GLB içe aktarıcı yok (glTFast paketi gerekir, kurmak onay ister). Önerilen yol, Blender'dan rigli **FBX** dışa aktarmak. Unity'nin yerleşik FBX içe aktarıcısı Humanoid'i destekliyor.
- **Git:** `.gitattributes`'ta `*.glb` LFS kuralı yok. Commit'ten önce eklenmeli.

## 7. Değiştirilebilir mimari önerisi

```
ArtSource/Koji3D/
  V001/koji_v001_original.glb      salt okunur kaynak
  V001/koji_v001_rig.blend         rig ve ağırlık çalışması
  V001/Export/Koji3D_V001.fbx      Unity'ye giden dosya
  V001/Checks/                     kontrol görselleri
Assets/Art/Characters/Koji3D/V001/  FBX, doku, materyal (sürüme özel)
Assets/Animation/Koji3D/            Humanoid klipler (sürümden bağımsız)
Assets/Prefabs/Koji3D/Koji3DVisual.prefab           taban prefab (sürücü, Animator, sıralama)
Assets/Prefabs/Koji3D/Koji3DVisual_V001.prefab      Prefab Variant: yalnızca model ve Avatar
```

- **Sözleşme:** her model sürümü aynı kemik adlarını (Humanoid eşlemesi + ikincil zincir adları), aynı zemin pivotunu, +X bakış yönünü ve aynı boy hedefini (1,6 birim) karşılar. Bu, bir test ile denetlenir.
- **Klipler** Humanoid olduğu için V002'ye yeniden hedeflenir, yeniden üretilmez. İkincil zincirler isimle bulunur. V002'de eksik zincir varsa uyarı verilir, oyun bozulmaz.
- Sunum katmanı mevcut `KojiAnimationDriver` arayüzünü kullanır: aynı durum adları ve parametreler. `KojiVisualSwitcher`'a yeni bir mod (`Model3D`) eklenir. Phase 03, Rigidbody2D ve Collider2D'ye dokunulmaz; Z sabit kalır.
