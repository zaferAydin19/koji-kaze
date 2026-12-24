# KOJI KAZE — Koji 3D V001: R1 rig prototipi raporu

**Tarih:** 2026-12-24 · **Önceki aşama:** [R0 model analizi](KOJI3D_R0_MODEL_ANALYSIS.md)
**Araçlar:** Blender 3.4.1 (arka plan betikleri `Tools/Blender/r1_*.py`), Unity 6000.7.1f1 (`Assets/Scripts/Editor/Koji3D/Koji3DR1Probe.cs`)

## 0. Dosyalar

| Dosya | Açıklama |
|---|---|
| `ArtSource/Koji3D/V001/koji_v001_original.glb` | Orijinal. Dokunulmadı, Windows salt okunur özniteliği verildi. SHA-256 `ac78530b535ff934…` değişmedi. |
| `ArtSource/Koji3D/V001/Working/koji_v001_working.glb` | Çalışma kopyası (orijinalle aynı bayt) |
| `ArtSource/Koji3D/V001/Working/koji_v001_rig.blend` | Rig, ağırlıklar ve iki test aksiyonu. **Test sahnesi budur.** |
| `ArtSource/Koji3D/V001/Export/Koji3D_V001.fbx` | Unity'ye giden FBX (2,8 MB, doku gömülü) |
| `ArtSource/Koji3D/V001/Checks/R1/` | Test görselleri, delik, FBX ve Unity raporları |
| `Assets/Art/Characters/Koji3D/V001/Koji3D_V001.fbx` | Unity içe aktarması (Humanoid) |
| `Assets/Art/Characters/Koji3D/V001/_R1Test/Koji3D_V001_Generic.fbx` | Karşılaştırma için Generic kopya |

`.gitattributes` dosyasına `*.glb` LFS kuralı eklendi (`*.fbx` ve `*.blend` zaten LFS'teydi).

**Blender'da inceleme:** `koji_v001_rig.blend` dosyasını aç ve zaman çizelgesini 0–100 arasında kaydır. Her 10 karede bir test pozu var; işaretçiler testlerin adını gösteriyor. Zincir testleri için Action Editor'da `R1_ChainTests` aksiyonunu seç (0–50). `Cam_Side` kamerası oyundaki gibi sağa bakan profili gösteriyor. Dokuyu görmek için görünümü Material Preview veya Solid + Texture yap.

## 1. Model hazırlığı

- Geometri yeniden modellenmedi ve retopoloji yapılmadı. Köşe (13.751) ve üçgen (20.646) sayısı aynı, köşe kaynaştırma yok, materyal ve doku aynı.
- Yalnızca dönüş ve ölçek uygulandı: karakter Blender standardında −Y'ye bakıyor, boyu 1,6 birim, ayak tabanı z = 0'da.
- **Unity'de:** model −Z'ye bakıyor ve sağ eli −X tarafında (ayna yok). Unity FBX'in eksen bilgisini okuyup kendisi dönüştürüyor; dışa aktarmadaki eksen ayarını değiştirmek sonucu etkilemedi (denendi). Oyunda yan görünüm için prefab'da Y ekseninde −90° dönüş gerekecek. Bu dönüş sürüm prefab'ında (Variant) tutulmalı.

## 2. Rig hiyerarşisi: 33 kemik (32'si deform)

```
Root (deform değil)
└─ Hips
   ├─ Spine ─ Chest
   │          ├─ Neck ─ Head
   │          │         ├─ Hair_Top_1 ─ Hair_Top_2
   │          │         ├─ Hair_Back_1 ─ Hair_Back_2
   │          │         ├─ Hair_Front_1 ─ Hair_Front_2
   │          │         ├─ BandTail.L_1 ─ BandTail.L_2 ─ BandTail.L_3
   │          │         └─ BandTail.R_1 ─ BandTail.R_2 ─ BandTail.R_3
   │          ├─ Shoulder.L ─ UpperArm.L ─ Forearm.L ─ Hand.L
   │          ├─ Shoulder.R ─ UpperArm.R ─ Forearm.R ─ Hand.R
   │          └─ Scabbard
   ├─ UpperLeg.L ─ LowerLeg.L ─ Foot.L
   └─ UpperLeg.R ─ LowerLeg.R ─ Foot.R
```

- **Gövde:** 20 kemik (Root dahil). **İkincil:** saç 6, kafa bandı kuyrukları 6, kın 1.
- Parmak, ayak parmağı, burgu (twist) ve yardımcı kemik yok.
- Kafa bandı kuyruğu zincirlerinin yeri geometriden ölçüldü: düğümden kuyruk ucuna kadar mesafeye göre üç dilim.
- **Atkı kuyruğu:** modelde yok. Bunun için yeni geometri gerekir, yani tasarım değişikliği. Bu yüzden eklenmedi ve atkı zinciri kurulmadı. Yaka gövdeye kaynaşık, Chest ve Neck ile hareket ediyor.

## 3. Ağırlıklar

Blender'ın Automatic Weights yöntemi bu mesh'te güvenilir değil: 26 ayrı parça, 39 delik ve 708 non-manifold kenar var. Bu yüzden ağırlıklar betikle, tekrarlanabilir şekilde hesaplandı (`r1_build_rig.py`). Yöntem kemik parçasına uzaklık ve üstel yumuşak geçiş (σ = 0,025), bölge maskeleriyle sınırlanıyor.

- **Baş:** yüz elipsoidinin içi Head'e bağlı. Çenenin altında (z 0,585–0,635) Neck'e yumuşak geçiş var.
- **Kol maskesi (elle düzeltme 1):** gövde yanı (|x| < 0,172) kol kemiklerinden etkilenmiyor. Kol yüzeyi (|x| > 0,195) ise Hips ve Spine'dan etkilenmiyor. İlk denemede omuz 60° açılınca gövde yanı kanat gibi çekiliyordu.
- **Etek maskesi (elle düzeltme 2):** gömlek eteği (z < 0,44) dışa doğru genişlediği için kol maskesinin dışında bırakıldı. İkinci denemede omuz açılınca etek sivri bir parça halinde çekiliyordu.
- **Pantolon:** Hips, UpperLeg ve LowerLeg. Sağ ve sol ayrı, kasık ortasında iki uyluk karışıyor. Gömlek eteği bacaklara değil Hips'e bağlı.
- **Saç:** kafa bandı halkası dokudaki turuncu renkle ayrıldı (336 köşe) ve Head'e katı bağlandı. Mor saç, banda uzaklığına göre en yakın saç zincirine geçiyor. Saçın en fazla %85'i zincire geçiyor, uçlar bile başa bağlı kalıyor.
- **Katı parçalar:** her ada tek kemiğe ağırlık 1 ile bağlı. Eller ve manşetler Hand'e, bileklikler Forearm'a, ayakkabılar Foot'a, kemer düğümü ve uçları Hips'e, kaşlar, bant düğümü ve yan saç Head'e, kının 4 parçası Scabbard'a bağlı.
- **Sonuç:** ağırlıksız köşe 0. Köşe başına en fazla 4 kemik (Unity varsayılanı). Toplam ağırlık her köşede 1.

## 4. Büküm testleri (`R1_BendTests`, sağ taraf, yani yakın taraf)

Görseller `Checks/R1/koji3d-v001-r1-bend-sheet1.png`, `bend-sheet2.png` ve `renders/` altında. Her test yan, ön ve yakın çekim olarak var.

| Test | Sonuç |
|---|---|
| Dirsek 90° | İyi. Bileklik katı olduğu için dirsekteki kol kısa; hacim kaybı görünmüyor. |
| Diz 90° | Kabul edilebilir. Bol pantolon kıvrımı gizliyor, içe doğru hafif çökme var. |
| Kalça 45° | İyi. Uyluk öne çıkınca pantolon üst kısmı esniyor, yırtılma yok. Gömlek eteği yerinde kalıyor. |
| Omuz 60° yana | Düzeltmeden sonra iyi. Koltuk altında küçük bir kırışma var. |
| Omuz 60° öne | İyi |
| Gövde öne eğilme (Spine 20° + Chest 20°) | İyi. Kemer bölgesinde düzgün kıvrılıyor. |
| Kafa dönüşü (Neck 15° + Head 30°) | İyi. Yaka sabit, baş ve saç birlikte dönüyor. |
| Koşu (geniş adım) | İyi |
| Top pozu (GroundRoll): uyluk 100°, diz 120°, gövde 45° | **Mümkün.** Uyluklar gövdenin içine giriyor, ancak yandan görünmüyor. Dizde hacim kaybı pantolon içinde kalıyor. |
| Takla (Flip): uyluk 80°, diz 110° | **Mümkün**, top pozuyla aynı gözlemler |

## 5. Açık delikler

- **Yöntem:** her görüntü iki kez render edildi, biri arka yüzler kaldırılarak. İlkinde görünüp ikincisinde kaybolan pikseller, mesh'in içinden görünen bölgedir (açık delik veya ters yüz). Bu pikseller görselde magenta ile işaretli.
- **Sonuç:** 17 pozda ve 45 görüntüde (600×700 ve 600×600) en fazla 6 piksel çıktı. Dinlenme pozunda zaten 1 piksel var; yakın çekimlerin hepsinde 0.
- **Yorum:** 39 delik bu büküm açılarında görünür hale gelmiyor. Boyun bağlantısı baş dönüşünde kapalı kalıyor.

## 6. Saç ve kafa bandı zincirleri (`R1_ChainTests`)

Görsel: `Checks/R1/koji3d-v001-r1-chain-sheet.png`

| Test | Sonuç |
|---|---|
| Saç geri ve ileri (8° + 16°) | Yumuşak hareket ediyor, bant halkası sabit kalıyor. Arkadan bakınca saç kütlesi biraz topaklanıyor: üst saç tek parça bir kabuk gibi dönüyor. **Oyunda 10°'yi geçmemeli.** |
| Bant rüzgâr (her halka 25°) | İyi. Kuyruklar arkaya ve yukarı açılıyor. |
| Bant yana (15°) | İyi |
| Koşu rüzgârı (bant 30°, saç 5°/10°, gövde 8°) | İyi. Oyundaki koşu için hedef görünüm bu. |

## 7. Unity: Humanoid ve Generic

| Konu | Humanoid | Generic |
|---|---|---|
| Avatar | Geçerli, insan. Unity'nin otomatik eşlemesi 19 kemiğin 19'unu doğru buldu. Sonra açık eşleme yazıldı. | Geçerli |
| Gövde kemikleri | Generic'e göre en büyük fark **0,002 birim**. 11 büküm pozunun hepsinde, top ve takla dahil. | Blender ile aynı |
| Saç, bant, kın | **Klip bu kemiklerin hareketini taşımıyor** (zincir testlerinde fark = hareketin tamamı). Avatar Mask'ta bu kemikleri açmak gerekir. | Tüm kemikler oynuyor |
| Başka modele aktarma | Var: aynı klip V002'nin Avatar'ı üzerinden yeniden hedeflenir. | Yok: V002'nin kemik adları ve dinlenme pozu birebir aynı olmalı. |
| Maliyet | Retarget çözümü kare başına küçük bir CPU yükü getirir. Tek karakter için önemsiz. | En ucuz |
| Chibi oranlar | Bu testte sorun çıkmadı: kısa kollar ve iri baş Avatar'ı bozmadı. Kas sınırları varsayılan. | Sorun yok |

**Öneri (karar senin):** gövde animasyonları için **Humanoid**, ikincil zincirler için çalışma anında yay (spring) bileşeni.

- **Neden Humanoid:** V002'ye geçiş için klipleri yeniden üretmek gerekmiyor ve gövdede bu modelde kalite kaybı ölçülmedi.
- **İkincil zincirler:** Humanoid zaten taşımıyor. Saç ve bant hareketi koşu hızına bağlı olduğu için kodla üretilmesi daha uygun.
- **Kın:** Chest'e bağlı olduğu için ayrıca animasyon gerekmiyor.
- **Generic ne zaman:** saç ve bant hareketinin elle anime edilip pişirilmesi istenirse Generic, ya da Humanoid + Avatar Mask seçilmeli. Bu, R2'de karar verilecek bir konu.

## 8. FBX doğrulaması

- Blender'da geri yükleme testi geçti (`Checks/R1/koji3d-v001-r1-fbx-validation.json`):
  - 33 kemik; adlar ve ebeveynler birebir aynı.
  - 13.751 köşe, 20.646 üçgen, köşe grupları aynı. Materyal ve doku gömülü.
  - İki aksiyonun 17 test karesinde, .blend ile FBX arasında deforme olmuş köşe konumlarındaki en büyük fark **0,000003 birim**.
- Blender FBX içe aktarıcısı aksiyonları 1 kare kaydırıyor (0 yerine 1'den başlıyor). Doğrulama bunu hesaba katıyor. Unity'de klipler 0'dan başlıyor: 100 ve 50 kare.
- Unity: 13.747 köşe (Unity aynı konumdaki 4 köşeyi birleştiriyor), 20.646 üçgen, 33 kemik. Materyal URP/Lit olarak geliyor.

## 9. Bilinen sorunlar

1. **Burgu yok:** ön kolda burgu (twist) kemiği yok. Bileği eksen etrafında 60°'nin üstünde çevirmek kolu büker. Koji'nin animasyonlarında bu gerekmiyor.
2. **İç içe geçme:** top ve takla pozlarında uyluklar ve kollar gövdenin içine giriyor. Yandan görünmüyor, ama 3/4 açıda görünür.
3. **Saç:** üst saç tek bir kabuk gibi dönüyor, sivri uçlar ayrı ayrı sallanmıyor. Bunun için saç parçalarının ayrı mesh olması gerekir (V002 isteği).
4. **Atkı kuyruğu modelde yok:** tasarım kararı bekliyor.
5. **Materyal:** Unity'de materyal URP/Lit olarak geliyor. Doku pişmiş ışık içerdiği için R2'de unlit shader'a geçilmeli; URP 2D Renderer'da 3D ışık da yok.
6. **Yön:** model Unity'de −Z'ye bakıyor. Bunu sürüm prefab'ında dönüşle sabitlemek gerekiyor.

## 10. R2 için öneriler

1. **Rig tipi:** R2 başında rig tipine karar verilmeli (öneri: Humanoid + yay bileşeni).
2. **Klipler:** sekiz klip (Run, Rise, Apex, Fall, Land, Flip, GroundRoll, Death) Blender'da bu rig üzerinde anime edilip FBX ile alınabilir. Süreler mevcut maket zamanlamasıyla eşleşmeli (`KojiAnimationDriver` durum adları).
3. **Yay bileşeni:** saç ve bant için küçük bir yay bileşeni yazılmalı. Sınırlar: saç ≤ 10°, bant ≤ 35°.
4. **Prefab:** unlit materyal ve `Koji3DVisual` taban prefab'ı ile Variant. Game.unity'ye bağlantı ayrı bir aşamada yapılmalı.
5. **V002 modelinden beklentiler:**
   - dörtgen topoloji ve eklem halkaları,
   - ayrı saç tutamları,
   - atkı kuyruğu (istenirse),
   - aynı kemik adları ve aynı yön.
