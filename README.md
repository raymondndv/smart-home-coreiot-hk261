# SmartHome CoreIoT — Hệ thống Nhà Thông Minh IoT (Nhóm 24 · HK261)

Đồ án môn **Hệ thống Nhúng (HCMUT — Đại học Bách Khoa TP.HCM)** xây dựng hoàn chỉnh hệ thống nhà thông minh IoT mô phỏng từ tầng phần cứng nhúng **ESP32 (Wokwi)**, giao thức truyền tin tin cậy **UART Hamming(7,4) + CRC-8**, mã hóa đầu–cuối **AES-128-CBC**, nền tảng đám mây **CoreIoT (ThingsBoard)** với **5 luật tự động**, đến ứng dụng điều khiển thời gian thực **Web App** và **Mobile 3D (Unity 6)**.

- **Giảng viên hướng dẫn:** Nguyễn Hòa Hưng
- **Mô phỏng Wokwi trực tuyến:** https://wokwi.com/projects/481898092016650241
- **CoreIoT Dashboard (6 phòng):** https://app.coreiot.io/dashboards/all/630adcf0-eae6-11f1-8cb1-23c5ff51d6f6
- **Video Demo hệ thống:** [Xem trên Google Drive](https://drive.google.com/file/d/1qQhq2Qn1n1q4gdUBGfEuQI0azfwpVyrT/view?usp=sharing) (bản lưu trong repo: `11-nop-bai/7-video/SmartHome24-demo.mp4`)
- **Kho build iOS `.ipa` (GitHub Actions + Git LFS):** https://github.com/raymondndv/SmartHome24-iOS

---

## Thành viên Nhóm 24

| Thành viên | MSSV | Phụ trách chính |
| :--- | :---: | :--- |
| **Nguyễn Võ Anh Quân** | `2312847` | Gateway ESP32, Wi-Fi/MQTT, hàng đợi RPC FIFO, đồng bộ thuộc tính |
| **Nguyễn Đại Vinh** | `2053589` | End Device ESP32, mạch mô phỏng Wokwi, 2× PCA9685 & Custom Chips |
| **Trần Lê Minh** | `2312121` | Thư viện UART `frame_ecc` (Hamming(7,4) + CRC-8), `crypto_aes` (AES-128-CBC) & Kiểm thử |
| **Hồ Khánh Hưng** | `2111396` | CoreIoT (Dashboard, Rule Chain 5 luật), Web App, Mobile 3D Unity 6 & Báo cáo |

---

## Hình ảnh hệ thống

| Mô phỏng phần cứng Wokwi (29 linh kiện · 2 Custom Chips) | Web App điều khiển 6 phòng & giải mã AES-128 |
| :---: | :---: |
| ![Wokwi Simulation](10-tai-lieu-slide/images/01-wokwi-simulation.png) | ![Web App Dashboard](10-tai-lieu-slide/images/05-webapp-dashboard-top.png) |

| CoreIoT Dashboard & Rule Chain | Ứng dụng Mobile 3D căn hộ (Unity 6) |
| :---: | :---: |
| ![CoreIoT Dashboard](10-tai-lieu-slide/images/02-coreiot-dashboard-top.png) | ![Mobile 3D App](10-tai-lieu-slide/images/08-smarthome-3d-house-clean.png) |

---

## Kiến trúc & Điểm nổi bật kỹ thuật

1. **Phần cứng mô phỏng ESP32 Dual-Task (Wokwi):**
   - **2 FreeRTOS tasks độc lập** (`GatewayTask` trên Core 0, `EndDeviceTask` trên Core 1) giao tiếp qua **UART1 ↔ UART2 nối chéo (`115200 8N1`)** mô phỏng đúng mô hình 2 vi điều khiển.
   - **18 đầu ra** (15 LED + 3 Servo) qua **2 board PCA9685** (`0x40` cố định 50 Hz và `0x41` trên I2C1) và **7 đầu vào cảm biến** (BME280 trên I2C0, DS18B20 1-Wire, 3 biến trở ADC1, 2 nút nhấn ngắt GPIO cho WC).
   - Tự viết **2 Custom Chip Wokwi** (`pca9685.chip.c/.json`, `bme280.chip.c/.json`).
2. **Đường truyền UART tin cậy (`03-lib-frame`):**
   - Khung truyền cố định **16 byte**: `SOF (0xAA) | 14 byte payload mã hóa Hamming(7,4) | EOF (0xBB)`.
   - **Hamming(7,4)** tự sửa mọi lỗi 1 bit trên từng nibble (`3.584/3.584` test pass); **CRC-8** (đa thức `0x07`) phát hiện lỗi đa bit (`294/294` test pass) kết hợp **ACK theo số thứ tự `SEQ`** và cơ chế gửi lại tối đa 3 lần (timeout `1s`).
3. **Bảo mật AES-128-CBC (`04-lib-crypto`):**
   - Mã hóa payload cảm biến dạng JSON với **AES-128-CBC + PKCS#7 + Base64**, tạo mới **IV ngẫu nhiên 16 byte** (`esp_random()`) ở mỗi chu kỳ 5 giây.
   - Xác minh giải mã chéo khớp 100% trên 4 nền tảng: **C++ (ESP32)**, **Python (PyCryptodome)**, **JavaScript (Web Crypto API)** và **C# (.NET / Unity 6)**.
4. **CoreIoT Cloud & 5 Luật tự động (`06-coreiot`):**
   - Quản lý 1 thiết bị `SmartHome`, **23 thuộc tính trạng thái**, RPC hai chiều `setDevice` (hàng đợi FIFO 16 lệnh trên Gateway).
   - **5 Rule Chain (`R1`–`R5`):**
     - `R1`: Khí gas bếp `> 60%` → cảnh báo *"Gas bếp cao"* + tự tắt bếp (có chống spam RPC).
     - `R2`: Nhiệt độ phòng khách `> 30°C` → cảnh báo *"Nhiệt độ khách cao"* + tự bật máy lạnh (có chống spam RPC).
     - `R3`: Nhiệt độ tủ lạnh `> 8°C` → cảnh báo *"Tủ lạnh nóng"*.
     - `R4`, `R5`: Phát hiện người vào WC 1 / WC 2 → bật đèn ngay lập tức và tự động tắt sau **30 giây**.
5. **Ứng dụng điều khiển đa nền tảng:**
   - **Web App (`05-web-app`):** Giao diện 6 phòng, đồng bộ tuần tự `2.5s` chống hoàn nguyên trạng thái, xem cảnh báo, nhật ký RPC và khung kiểm chứng giải mã **AES-128 Verified** trực tiếp.
   - **Mobile 3D Unity 6 (`09-mobile-3d-app`):** Mô hình căn hộ 3D 6 phòng tương tác chạm trực tiếp 18 thiết bị, kết nối HTTPS thẳng tới CoreIoT, đóng gói sẵn `SmartHome24-3D.apk` (Android ARM64, 20.92 MB) và cấu hình CI/CD build iOS `.ipa`.

---

## Ánh xạ 6 phòng & Thiết bị

| Phòng (`ROOM`) | Thiết bị điều khiển (18 đầu ra) | Cảm biến / Đầu vào (7 đầu vào) |
| :--- | :--- | :--- |
| **Phòng khách** (`0` · `living`) | TV, Máy lạnh (+ cài °C), Quạt (Servo), Đèn 1, Đèn 2 | BME280 (Nhiệt độ, Độ ẩm — I2C0) |
| **Phòng ngủ 1** (`1` · `bed1`) | Máy lạnh (+ cài °C), Quạt (Servo), TV, Đèn | Biến trở ánh sáng (ADC1 · GPIO35) |
| **Phòng ngủ 2** (`2` · `bed2`) | Máy lạnh (+ cài °C), Quạt (Servo), TV, Đèn | Biến trở ánh sáng (ADC1 · GPIO32) |
| **Phòng bếp** (`3` · `kitchen`) | Bếp điện (PWM mức 0–9), Lò nướng (+ cài °C), Tủ lạnh | Biến trở khí gas (GPIO34), DS18B20 tủ lạnh (GPIO4) |
| **WC 1** (`4` · `wc1`) | Đèn WC 1 (PCA9685 Board B · CH0) | Nút nhấn hiện diện (Ngắt GPIO13) |
| **WC 2** (`5` · `wc2`) | Đèn WC 2 (PCA9685 Board B · CH1) | Nút nhấn hiện diện (Ngắt GPIO14) |

---

## Cấu trúc thư mục

```text
SmartHome-CoreIoT/
├── 00-tong-quan/             # Kế hoạch chi tiết dự án v2.0 & tài liệu định hướng
├── 01-contract/              # Contract kỹ thuật (Single Source of Truth)
├── 02-wokwi/                 # Firmware ESP32 (Gateway, End Device, 2 Custom Chips, diagram.json)
├── 03-lib-frame/             # Thư viện C/C++ Hamming(7,4) + CRC-8 + Frame 16B & Unit Test
├── 04-lib-crypto/            # Thư viện C/C++ AES-128-CBC + PKCS7 + Base64 & Unit Test
├── 05-web-app/               # Web App điều khiển 6 phòng + Python CORS proxy (server.py)
├── 06-coreiot/               # JSON Dashboard, Rule Chain (R1–R5) & script tự động cấu hình
├── 07-kiem-thu/              # 10 kịch bản kiểm thử (TC1–TC10), log thực tế & script E2E
├── 08-bao-cao/               # Bản thảo báo cáo & nội dung slide bảo vệ
├── 09-mobile-3d-app/         # Dự án Unity 6 Mobile 3D, SmartHome24-3D.apk & CI/CD iOS
├── 10-tai-lieu-slide/        # Slide PowerPoint/PDF, ảnh minh họa & tài liệu thuyết trình
├── 11-nop-bai/               # Hồ sơ nộp bài hoàn chỉnh (Report PDF, Slide, Poster, Source, Video)
├── smarthome-coreiot-latex/  # Mã nguồn LaTeX Beamer slide, video demo & kịch bản thuyết trình
└── HCMUT_Thesis_Template/    # Mẫu báo cáo LaTeX HCMUT
```

---

## Hướng dẫn chạy nhanh

### 1. Chạy mô phỏng phần cứng ESP32 (Wokwi)
- Mở trực tiếp dự án công khai: https://wokwi.com/projects/481898092016650241 và bấm **Play (Start Simulation)**.
- Hoặc tải toàn bộ 16 file trong `02-wokwi/upload-len-wokwi/` (hoặc `02-wokwi/SmartHome24-Wokwi-Bundle.zip`) lên một project ESP32 mới trên Wokwi, điền `COREIOT_TOKEN` của bạn trong `02-wokwi/config.h` rồi chạy.
- Có thể gõ lệnh `DEMO_ERR` vào Serial Monitor bất kỳ lúc nào để chèn lỗi 1 bit (Hamming tự sửa) và lỗi 2 bit (CRC loại bỏ + retry).

### 2. Chạy Web App cục bộ (`05-web-app`)
Yêu cầu Python 3 và thư viện `requests` (`pip install requests`):

```bash
cd 05-web-app
python server.py
```

Mở trình duyệt tại `http://127.0.0.1:8080`, đăng nhập bằng tài khoản CoreIoT (Customer User hoặc Tenant Admin), theo dõi 6 phòng, bật/tắt 18 thiết bị và kiểm chứng khung **Giải mã AES-128-CBC**.

### 3. Chạy Unit Test thư viện Frame/ECC & AES trên PC
```bash
# Biên dịch & chạy test Hamming(7,4) + CRC-8
g++ -O2 03-lib-frame/frame_ecc.cpp 03-lib-frame/test_frame_ecc.cpp -o test_frame_ecc
./test_frame_ecc

# Biên dịch & chạy test AES-128-CBC (FIPS-197 + Base64)
g++ -O2 04-lib-crypto/crypto_aes.cpp 04-lib-crypto/test_crypto_aes.cpp -o test_crypto_aes
./test_crypto_aes
```

### 4. Chạy ứng dụng Mobile 3D (Android / Unity 6)
- **Cài trực tiếp trên Android (8.0+ ARM64):** Cài file `09-mobile-3d-app/SmartHome24-3D.apk` và đăng nhập tài khoản CoreIoT để điều khiển trực tiếp qua Wi-Fi/4G/5G (không cần proxy).
- **Mở mã nguồn trong Unity 6 (`6000.6.7f1`):** Mở thư mục `09-mobile-3d-app/SmartHome3D-Unity/` trong Unity Hub (chi tiết xem `09-mobile-3d-app/README-unity-android.txt`).

---

## Hồ sơ nộp bài (`11-nop-bai/`)

| Hạng mục | Đường dẫn |
| :--- | :--- |
| Báo cáo cuối kỳ (PDF) | `11-nop-bai/1-final-report/report.pdf` |
| Slide thuyết trình (19 trang) | `11-nop-bai/4-slide/slide.pdf` |
| Poster A0 | `11-nop-bai/5-poster/poster.pdf` |
| Gói mã nguồn sạch (đã ẩn token/key) | `11-nop-bai/6-source-code/SmartHome24-source.zip` |
| Video demo hệ thống | `11-nop-bai/7-video/SmartHome24-demo.mp4` |
| Kịch bản thuyết trình | `smarthome-coreiot-latex/kich-ban-thuyet-trinh.md` |
