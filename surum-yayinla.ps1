# Tek komutla yeni sürüm: exe üret -> kaynağı herkese açık repoya (oddoexplore/tamga) gönder -> release aç.
# Kullanım:  .\surum-yayinla.ps1 -Surum 1.0.2 -Not "Ne değişti"
# Çalışma alanı reposuna (özel) commit/push bu betiğin işi değil; onu ayrıca yap.
param(
    [Parameter(Mandatory)][string]$Surum,
    [Parameter(Mandatory)][string]$Not,
    [string]$Repo = 'oddoexplore/tamga',
    [switch]$Deneme   # push ve release yapmaz, sadece nelerin gideceğini gösterir
)
$ErrorActionPreference = 'Continue'   # git/gh uyarıları (stderr) betiği durdurmasın; hataları Calistir kontrol eder
$kok = $PSScriptRoot
$tag = "v$Surum"
$disarida = 'DURUM.md', 'KARARLAR.md', 'README.md', 'README.acik.md'   # iç notlar açık repoya gitmez

function Calistir([string]$aciklama, [scriptblock]$is) {
    & $is
    if ($LASTEXITCODE -ne 0) { throw "$aciklama başarısız (çıkış kodu $LASTEXITCODE)" }
}

# 1) Sürüm zaten var mı?
gh release view $tag --repo $Repo *> $null
$varMi = $LASTEXITCODE -eq 0
if ($varMi) { throw "$tag zaten yayınlanmış. Yeni bir sürüm numarası ver." }

# 2) Testler (SQLTEST_CONN yoksa gerçek SQL testleri atlanır) ve exe
if (-not $Deneme) { Calistir 'Test' { dotnet test "$kok\tests\Tamga.Tests" -c Release --nologo -v q } }
Calistir 'Yayınlama' { & "$kok\yayinla.ps1" }
$exe = "$kok\publish\Tamga.exe"
if (-not (Test-Path $exe)) { throw "Tamga.exe üretilemedi" }

# 3) Açık repoyu yerel klasöre çek/güncelle
$klon = Join-Path $env:LOCALAPPDATA 'tamga-acik-repo'
if (Test-Path "$klon\.git") {
    Calistir 'Çekme' { git -C $klon pull -q --ff-only }
} else {
    Calistir 'Klonlama' { gh repo clone $Repo $klon -- -q }
}

# 4) Kaynağı eşitle (git'e girenler; iç notlar hariç)
Get-ChildItem $klon -Force | Where-Object Name -ne '.git' | Remove-Item -Recurse -Force
Push-Location $kok
$dosyalar = git ls-files | Where-Object { $_ -notin $disarida }
Pop-Location
foreach ($f in $dosyalar) {
    $hedef = Join-Path $klon $f
    New-Item -ItemType Directory -Force (Split-Path $hedef) | Out-Null
    Copy-Item (Join-Path $kok $f) $hedef
}
# Açık repoya özel kısa README (amaç, indirme linki, kullanım)
Copy-Item "$kok\README.acik.md" (Join-Path $klon 'README.md')

# 5) Commit + push (değişiklik yoksa atla) ve release
git -C $klon add -A
if ($Deneme) { git -C $klon status --short; Write-Host "Deneme: push ve release yapılmadı."; return }
git -C $klon diff --cached --quiet
if ($LASTEXITCODE -ne 0) {
    Calistir 'Commit' { git -C $klon commit -q -m "Tamga ${Surum}: $Not" }
    Calistir 'Push' { git -C $klon push -q }
} else { Write-Host 'Kaynakta değişiklik yok, sadece release açılıyor.' }

$notDosya = New-TemporaryFile
Set-Content $notDosya $Not -Encoding utf8
Calistir 'Release' { gh release create $tag $exe --repo $Repo --title "Tamga $Surum" --notes-file $notDosya }
Remove-Item $notDosya -Force
Write-Host "Hazır: https://github.com/$Repo/releases/tag/$tag"

