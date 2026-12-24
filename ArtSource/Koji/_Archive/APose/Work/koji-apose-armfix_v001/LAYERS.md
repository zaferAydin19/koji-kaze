# koji-apose-armfix_v001: A-pose kol düzeltmesi çalışma kopyası

Kaynak dosya: `Docs/ArtReferences/Koji/koji-apose-base_v001.png`. Bu dosya değiştirilmedi; SHA-256 değeri işlemden önce ve sonra aynı: `27A18604…392D`.

Bu klasör PSD/PSB değildir. Katmanlı üretim dosyası ayrıca onay bekliyor. Buradaki PNG'lerin her biri 1312×1199 tam tuval boyutundadır, bu yüzden üst üste konduklarında konumları korunur. `_Work/` klasörü gizli `_Work` grubunun karşılığıdır ve görüntüye birleştirilmez.

## Birleştirme sırası (alttan üste, normal "over" karışımı)

| # | Dosya | İçerik |
|---|---|---|
| 01 | `01_Fill_Gaps.png` | Boşluk dolguları. En altta durur, yalnızca açılan boşluklarda görünür. Kapsadığı yerler: sol koltuk altındaki gövde yan yüzü ve kontur, sağ dirsekteki manşet içi ile kontur köşesi, sol omuz üstündeki iç köşe. |
| 02 | `02_Arm_L_rot-10.png` | UpperArm_L + Forearm_L + Hand_L. Omuz pivotu (960,725) etrafında 10° yukarı döndürüldü. Omuz pedi bu katmanda değil, gövdede kaldı. |
| 03 | `03_Body_Base.png` | Gövde, baş, bacaklar ve atkı. Kol pikselleri çıkarıldı. |
| 04 | `04_Forearm_R+Hand_R_rot+17.png` | Forearm_R + Hand_R. Dirsek pivotu (615,785) etrafında 17° döndürüldü. Üst ucu manşet altında yuvarlak kapak olarak tamamlandı. |
| 05 | `05_UpperArm_R_Cuff.png` | UpperArm_R kol manşeti. Döndürülmedi; ön kolun üstünde durur. |
| 06 | `06_Fix_CuffSpeck_R.png` | Manşet iç konturunda kalan birkaç ten pikseli için küçük kontur rötuşu. |

`koji-apose-armfix_v001.png`: yukarıdaki katmanların birleştirilmiş hâlidir. Üst üste binen iki adet 253 alfalı katman birleştirmede yaklaşık 255 alfa üretir; bu piksellerde alfa, kaynaktaki 253 değerine sabitlendi. Bu yüzden katmanlar yeniden birleştirildiğinde birleştirilmiş dosyadan en fazla 3/255 sapma olur.

## _Work (gizli, birleştirilmez)

- `Arm_L_unrotated.png`: sol kolun döndürülmemiş orijinal pikselleri.
- `Forearm_R+Hand_R_unrotated.png`: sağ ön kol ve elin döndürülmemiş orijinal pikselleri.
- `Forearm_R+Hand_R_unrotated_withCap.png`: aynı parça, döndürmeden önce manşet altına ten rengi kapak uzatması eklenmiş hâli. Döndürme bu dosyadan yapıldı.

## Kurallar

- Her parça, orijinal piksellerden tek seferde döndürüldü. Filtre bicubic (Catmull-Rom); 2×2 komşulukta taşma (ringing) sınırı uygulandı.
- Alfa 255'e zorlanmadı; kenar yumuşatma korundu. Dolgular kaynağın alfa tavanı olan 253 ile ve kenar yumuşatmalı çizildi.
- Kontrol görseli: `ArtSource/Koji/Checks/koji-apose-armfix-check_v001.png`.
