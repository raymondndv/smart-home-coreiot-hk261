# Run after Unity exports 09-mobile-3d-app\Build-iOS-Xcode:
#   powershell -ExecutionPolicy Bypass -File 09-mobile-3d-app\ios-ipa-ci\prepare_ios_repo.ps1

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$xcodeDir = Join-Path $root "Build-iOS-Xcode"
$ciDir = Join-Path $root "ios-ipa-ci"

if (-not (Test-Path (Join-Path $xcodeDir "Unity-iPhone.xcodeproj"))) {
    throw "Chua co thu muc Build-iOS-Xcode! Hay cai 'iOS Build Support' trong Unity Hub roi xuat Xcode project truoc."
}

$wfDir = Join-Path $xcodeDir ".github\workflows"
New-Item -ItemType Directory -Force -Path $wfDir | Out-Null
Copy-Item (Join-Path $ciDir "build-ios-ipa.yml") (Join-Path $wfDir "build-ios-ipa.yml") -Force
Copy-Item (Join-Path $ciDir "gitattributes.template") (Join-Path $xcodeDir ".gitattributes") -Force

Push-Location $xcodeDir
try {
    if (-not (Test-Path ".git")) {
        git init -b main
    }
    git lfs install
    git add .gitattributes .github
    git add .
    git status --short | Select-Object -First 20
    Write-Output ""
    Write-Output "[OK] Da chuan bi xong repo Build-iOS-Xcode (kem Git LFS + GitHub Actions macOS workflow)!"
    Write-Output "Buoc tiep theo:"
    Write-Output "  cd `"$xcodeDir`""
    Write-Output "  git commit -m `"Export Unity 6 iOS Xcode project`""
    Write-Output "  git remote add origin https://github.com/<USER>/<REPO>.git"
    Write-Output "  git push -u origin main"
    Write-Output "Sau do mo tab Actions tren GitHub -> tai file SmartHome24-3D.ipa -> cai len iPhone bang Sideloadly!"
} finally {
    Pop-Location
}
