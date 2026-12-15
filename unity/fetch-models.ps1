# Downloads the 9 CC BY model archives from the GitHub Release models-v1
# and installs them into Assets/Models/<slot>/ plus the StreamingAssets
# copies Android builds need. Run from the unity/ project folder:
#   powershell -ExecutionPolicy Bypass -File .\fetch-models.ps1
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
$Base = "https://github.com/Art010102/bor-wieza-przetrwania/releases/download/models-v1"
$Slots = @("tree-scene-nicholas", "trees-djmaesen", "stone-pack", "hero-viking", "palisade", "viking-house", "watchtower", "catapult", "fire-pit")
foreach ($Slot in $Slots) {
    $ModelDir = "Assets/Models/$Slot"
    $StreamDir = "Assets/StreamingAssets/Models/$Slot"
    if ((Test-Path "$ModelDir/scene.gltf") -and (Test-Path "$StreamDir/scene.gltf")) {
        Write-Host "$Slot already installed, skipping"
        continue
    }
    Write-Host "Downloading $Slot.zip"
    $Zip = Join-Path $env:TEMP "$Slot.zip"
    Invoke-WebRequest -Uri "$Base/$Slot.zip" -OutFile $Zip
    New-Item -ItemType Directory -Force -Path $ModelDir, $StreamDir | Out-Null
    Expand-Archive -Path $Zip -DestinationPath $ModelDir -Force
    Copy-Item -Path "$ModelDir/*" -Destination $StreamDir -Recurse -Force
    Remove-Item $Zip -Force
    Write-Host "$Slot installed"
}
Write-Host "All 9 models are in Assets/Models and Assets/StreamingAssets/Models."
