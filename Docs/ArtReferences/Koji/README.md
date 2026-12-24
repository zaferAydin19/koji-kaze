# Koji görsel referansları

Bu klasör yalnızca **referans** görselleri içerir; oyunda doğrudan kullanılmaz. Kaynak (katmanlı) dosyalar `ArtSource/Koji/` altındadır. Kural ve standartlar: `Docs/ART_PIPELINE.md` (§9.12, §10).

| Klasör | İçerik | Durum |
|---|---|---|
| `Design/` | Ana karakter referansı ve ilk konsept | ✅ Tasarım referansı |
| `Rig/` | Rig'in kaynağı: `koji-profile-pose_v001.png` (sağa bakan nötr profil poz) ve `koji-profile-parts_v001.png` (parça sayfası) | ⏳ Bekleniyor (R2) |
| `Poses/Run/` | Run v2 kareleri `koji-pose-run-01…07_v001.png`: **esas tasarım** ve koşu anahtar pozu referansı | ✅ |
| `Poses/Jump/` | `koji-pose-rise/apex/fall/land_v001.png`: zıplama ve iniş anahtar pozları | ✅ |
| `Poses/Roll/` | `koji-pose-roll_v001.png`: yerde takla (top) pozu | ✅ |
| `_Archive/` | Artık uygulanmayan referanslar: 3/4 A-pose, kafa bandı sembolü, kare kare konsept ve eski Run taslak sayfası | 📦 Arşiv, silinmez |

**Adlandırma:** `koji-<tür>-<ad>_v<NNN>.png`, küçük harf, sürüm numarası yükseltilerek yeni sürüm eklenir; eski sürümün üzerine yazılmaz.
