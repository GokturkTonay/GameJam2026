# Build/Web icindeki son web ciktisini GitHub Pages'e yukler.
# Unity menusu: Oyun > Web ciktisi al ve yayinla. Elle: powershell -ExecutionPolicy Bypass -File Araclar\yayinla.ps1
$ErrorActionPreference = 'Stop'
$repo = 'https://github.com/GokturkTonay/harput-kalesinden-kacis.git'
$site = 'https://gokturktonay.github.io/harput-kalesinden-kacis/'
$root = Split-Path $PSScriptRoot -Parent
$web = Join-Path $root 'Build\Web'
$pub = Join-Path $root 'Build\Yayin'   # Git'e girmez (.gitignore: Build)

function Invoke-Git {
    & git -C $pub @args
    if ($LASTEXITCODE -ne 0) { throw "git $($args[0]) basarisiz oldu" }
}

$index = Join-Path $web 'index.html'
if (-not (Test-Path $index)) { throw 'Build\Web bos. Once Unity''de web ciktisi alin.' }
$html = [IO.File]::ReadAllText($index)

# Yalnizca index.html'in kullandigi dosyalar yuklenir, onceki ciktidan kalanlar atlanir
$files = @(Get-ChildItem (Join-Path $web 'Build') -File | Where-Object { $html.Contains('/' + $_.Name + '"') })
if ($files.Count -lt 4) { throw 'Web ciktisi eksik gorunuyor, yayinlanmadi.' }

if (-not (Test-Path (Join-Path $pub '.git'))) {
    & git clone --quiet --depth 1 $repo $pub
    if ($LASTEXITCODE -ne 0) { throw 'Yayin reposu indirilemedi' }
}
Invoke-Git fetch --quiet origin main
Invoke-Git reset --quiet --hard origin/main
Invoke-Git config core.autocrlf false

foreach ($d in 'Build', 'TemplateData') {
    $t = Join-Path $pub $d
    if (Test-Path $t) { Remove-Item $t -Recurse -Force }
}
New-Item -ItemType Directory (Join-Path $pub 'Build') | Out-Null
$files | Copy-Item -Destination (Join-Path $pub 'Build')
Copy-Item (Join-Path $web 'TemplateData') $pub -Recurse
Copy-Item $index $pub

Invoke-Git add -A
& git -C $pub diff --cached --quiet
if ($LASTEXITCODE -eq 0) { Write-Output "Degisiklik yok, site zaten guncel: $site"; exit 0 }

# Repo herkese acik: kisisel e-posta commit'e yazilmasin
Invoke-Git -c user.name=GameJam2026 -c user.email=yayin@example.invalid commit --quiet -m ('Oyunu guncelle ' + (Get-Date -Format 'yyyy-MM-dd HH:mm'))
Invoke-Git push --quiet origin HEAD:main
Write-Output "Yuklendi, birkac dakika icinde yayinda: $site"
