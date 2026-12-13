HUONG DAN XUAT FILE .IPA CHO IPHONE (KHONG CAN MAY MAC)
=======================================================
Quy trinh 3 buoc: Unity 6 (Windows) -> GitHub Actions (macOS mien phi) -> Sideloadly (cai vao iPhone)

BUOC 1: Cai module iOS Build Support trong Unity Hub (589 MB)
  - Mo Unity Hub -> Installs -> 6000.6.7f1 (banh rang) -> Add modules
  - Tich chon "iOS Build Support" -> Install (mat ~1-2 phut)

BUOC 2: Xuat thu muc Xcode Project tu Unity 6
  - Chay 1 lenh (hoac chon menu SmartHome24 -> 3. Export iOS Xcode Project trong Unity):
    Unity.exe -batchmode -nographics -quit -buildTarget iOS -projectPath "...\SmartHome3D-Unity" -executeMethod SmartHome24.EditorTools.SmartHomeAutoSetup.ExportIosXcodeProject
  - Sau do chay script dong goi Git LFS + GitHub Actions workflow:
    powershell -ExecutionPolicy Bypass -File 09-mobile-3d-app\ios-ipa-ci\prepare_ios_repo.ps1

BUOC 3: Build file SmartHome24-3D.ipa tren GitHub Actions macOS & cai len iPhone
  1. Tao 1 repo GitHub trong (private hay public deu duoc).
  2. Push thu muc 09-mobile-3d-app\Build-iOS-Xcode len repo do (Git LFS tu xu ly file .a > 100MB).
  3. Vao tab "Actions" tren GitHub -> doi workflow "Build SmartHome24-3D iOS IPA" chay (~5-8 phut tren macos-15).
  4. Tai Artifact "SmartHome24-3D-iOS-IPA" ve may (chua file SmartHome24-3D.ipa).
  5. Cai Sideloadly (https://sideloadly.io) tren Windows, cam cap iPhone, keo file SmartHome24-3D.ipa vao,
     dien Apple ID mien phi -> bam Start.
  6. Tren iPhone: Cai dat -> Cai dat chung -> Quan ly VPN & Thiet bi -> Tin cay Apple ID cua ban -> mo app!
