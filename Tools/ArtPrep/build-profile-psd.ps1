# KOJI KAZE — profil rig PSD'sini parça sayfasından üretir (R2). Var olan PSD'nin üzerine yazmaz.
# Çalıştırma (proje kökünden): powershell -NoProfile -File Tools/ArtPrep/build-profile-psd.ps1
param(
    [string]$Parts = "Docs/ArtReferences/Koji/Rig/koji-profile-parts_v001.png",
    [string]$Pose = "Docs/ArtReferences/Koji/Rig/koji-profile-pose_v001.png",
    [string]$Psd = "ArtSource/Koji/Rig/Koji_Profile_v001.psd",
    [string]$CheckFolder = "ArtSource/Koji/Rig/Checks",
    [double]$LimbScale = 0.6
)
$ErrorActionPreference = "Stop"
$root = (Resolve-Path "$PSScriptRoot/../..").Path
Add-Type -Path "$PSScriptRoot/ProfilePsdBuilder.cs", "$PSScriptRoot/ProfileLayout.cs" -ReferencedAssemblies System.Drawing
$partsPath = Join-Path $root $Parts; $posePath = Join-Path $root $Pose; $psdPath = Join-Path $root $Psd
$check = Join-Path $root $CheckFolder
New-Item -ItemType Directory -Force $check | Out-Null
$before = @([Builder]::Sha256($partsPath), [Builder]::Sha256($posePath))
$p = [Layout]::Cut($partsPath)
$layers = [Layout]::Place($p, $LimbScale)
[Layout]::Preview($posePath, $layers, (Join-Path $check "koji-profile-layout-check_v001.png"))
[Builder]::WritePsd($psdPath, [Layout]::CanvasW, [Layout]::CanvasH, $layers)
$report = New-Object System.Text.StringBuilder
[void]$report.AppendLine("Koji_Profile_v001.psd — tuval $([Layout]::CanvasW) x $([Layout]::CanvasH), uzuv ölçeği $LimbScale, yumruk/ayakkabı ölçeği $([Math]::Min(1.0, $LimbScale * [Layout]::EndScaleRatio))")
[void]$report.AppendLine([Layout]::Log.ToString())
[void]$report.AppendLine("Katmanlar (arkadan öne, tuval px, sol üst başlangıç, y aşağı):")
foreach ($l in $layers) { [void]$report.AppendLine("  $($l.Name) x $($l.X)..$($l.X + $l.Image.W) y $($l.Y)..$($l.Y + $l.Image.H) ($($l.Image.W)x$($l.Image.H))") }
$after = @([Builder]::Sha256($partsPath), [Builder]::Sha256($posePath))
[void]$report.AppendLine("Kaynaklar değişmedi: $(($before[0] -eq $after[0]) -and ($before[1] -eq $after[1]))")
[void]$report.AppendLine("PSD SHA-256 (ilk 16): $([Builder]::Sha256($psdPath))")
[System.IO.File]::WriteAllText((Join-Path $check "koji-profile-psd-report_v001.txt"), $report.ToString(), (New-Object System.Text.UTF8Encoding $true))
$report.ToString()
