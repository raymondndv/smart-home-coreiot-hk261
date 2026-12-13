HUONG DAN MO VA XUAT ANDROID .APK BANG UNITY 6 (09-mobile-3d-app)
==================================================================
Du an Unity 6 (6000.6.7f1) da duoc dung day du trong thu muc:
  09-mobile-3d-app/SmartHome3D-Unity/

Tinh nang da tich hop san (khong can keo tha thu cong):
- Mo hinh can ho 3D 6 phong (living, bed1, bed2, kitchen, wc1, wc2) + 18 thiet bi tuong tac truc tiep:
  + 6 Den LED phat sang PointLight, che do Ngay / Dem
  + 3 Quat tran xoay muot 60fps
  + 3 TV man hinh sang xanh, 3 May lanh co luong gio lanh + nhan nhiet do
  + Bep dien phat sang do cam tang dan theo PWM 0..9, Lo nuong sang cam, Tu lanh canh bao nong > 8C
  + Hieu ung 3D Rule Chain: khoi canh bao Gas > 60% (R1), anh sang bao nong > 30C (R2), song radar WC (R4/R5)
- Mobile HUD 4 tab doc (3D Home, Thiet bi, Canh bao, AES & RPC) + Bottom Sheet khi cham vao do vat 3D
- Ket noi HTTPS truc tiep https://app.coreiot.io (khong can server.py / khong bi CORS khi cai len dien thoai!)
- Giai ma AES-128-CBC truc tiep bang C# native (da kiem chung khop 100% voi ESP32 Wokwi)

CAC BUOC CHAY & XUAT FILE .APK:
1. Mo Unity Hub -> dang nhap tai khoan Unity (kich hoat Personal License mien phi).
2. De xuat file .apk Android:
   Unity Hub -> Installs -> 6000.6.7f1 (banh rang) -> Add modules ->
   tich chon "Android Build Support" (kem OpenJDK + Android SDK & NDK Tools) -> Install.
3. Trong Unity Hub -> Projects -> Add -> Add project from disk -> chon thu muc:
   c:\Users\Vinh\Desktop\SmartHome-CoreIoT\09-mobile-3d-app\SmartHome3D-Unity
4. Khi project mo len trong Unity 6:
   - Tren thanh menu tren cung, bam: SmartHome24 -> 1. Setup Scene & Android Settings
   - Bam nut Play de test ngay tren PC (chuyen Game View sang ty le 1080x2400 cho dep).
   - Dang nhap bang tai khoan da dien san (member@smarthome24.vn / YOUR_PASSWORD) va bam thu do vat 3D
     de thay den/quat tren Wokwi (https://wokwi.com/projects/481898092016650241) bat/tat tuc thi!
5. Xuat file Android .apk:
   - Bam menu: SmartHome24 -> 2. Build Android APK (SmartHome24-3D.apk)
   - File .apk se xuat ra tai: 09-mobile-3d-app/SmartHome24-3D.apk
   - Copy file .apk sang dien thoai Android, cai dat va chay doc lap qua Wi-Fi / 4G / 5G!
