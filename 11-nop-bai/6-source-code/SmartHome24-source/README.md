# SmartHome IoT trên CoreIoT — Mã nguồn (Nhóm 24, BTL Hệ thống nhúng)

## Cấu trúc
| Thư mục | Nội dung |
|---|---|
| `01-contract/` | Đặc tả chung (contract v1.2): mã phòng/thiết bị, chân, frame, telemetry, RPC |
| `02-wokwi-firmware/` | Firmware ESP32 (Gateway + End Device, FreeRTOS), `diagram.json`, 2 Custom Chip (PCA9685, BME280) |
| `03-lib-frame/` | Thư viện Hamming(7,4) + CRC-8 + frame 16 byte, kèm unit test |
| `04-lib-crypto/` | Thư viện AES-128-CBC + PKCS#7 + Base64, kèm unit test |
| `05-web-app/` | Web App 6 phòng + proxy Python (`server.py`, cổng 8080) |
| `06-coreiot/` | JSON dashboard, Rule Chain R1–R5, script triển khai qua REST API |
| `07-kiem-thu/` | Kịch bản TC1–TC10, log, script kiểm thử end-to-end |
| `09-mobile-3d-app/` | Dự án Unity 6 (Assets, Packages, ProjectSettings) và cấu hình CI build iOS |

## Thông tin bí mật đã được thay bằng placeholder
Trước khi chạy, điền giá trị thật vào:
- `YOUR_DEVICE_TOKEN` — Access Token thiết bị CoreIoT (`02-wokwi-firmware/config.h`)
- `YOUR_AES_KEY_16B` — khóa AES 16 ký tự, phải giống nhau ở firmware, Web App, Mobile App và script test
- `YOUR_PASSWORD`, `YOUR_TENANT_EMAIL`, `YOUR_TENANT_PASSWORD` — tài khoản CoreIoT

## Chạy nhanh
1. **Firmware**: mở https://wokwi.com/projects/481898092016650241 hoặc tạo project ESP32 mới, chép toàn bộ file trong `02-wokwi-firmware/`, cài thư viện theo `libraries.txt`, bấm Run.
2. **Unit test PC**:
   ```
   g++ -O2 -Wall 03-lib-frame/test_frame_ecc.cpp 03-lib-frame/frame_ecc.cpp -o test_frame && ./test_frame
   g++ -O2 -Wall 04-lib-crypto/test_crypto_aes.cpp 04-lib-crypto/crypto_aes.cpp -o test_aes && ./test_aes
   ```
3. **Web App**: `python 05-web-app/server.py` rồi mở http://127.0.0.1:8080
4. **Mobile 3D**: mở `09-mobile-3d-app/SmartHome3D-Unity` bằng Unity 6000.x, scene `Assets/Scenes/SmartHomeMain.unity`, build Android.
