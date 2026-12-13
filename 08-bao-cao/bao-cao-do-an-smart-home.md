# BÁO CÁO ĐỒ ÁN MÔN HỌC: HỆ THỐNG NHÚNG
## Đề tài: Hệ Thống Nhà Thông Minh IoT Mô Phỏng Trên Nền Tảng ESP32 – Wokwi – CoreIoT

**Trường**: Đại học Bách Khoa — ĐHQG TP. Hồ Chí Minh (HCMUT)  
**Giảng viên hướng dẫn**: Nguyễn Hòa Hưng  
**Nhóm thực hiện**: Nhóm 24  
**Thành viên**: Nguyễn Võ Anh Quân (`2312847`) • Nguyễn Đại Vinh (`2053589`) • Trần Lê Minh (`2312121`) • Hồ Khánh Hưng (`2111396`)  
**Nền tảng mô phỏng & Cloud**: Wokwi (ESP32 + Custom Chips), CoreIoT (`app.coreiot.io`), Web App Client & Mobile 3D Unity 6

---

## Chương 1. Tổng quan đề tài & Phạm vi mô phỏng

### 1.1. Mục tiêu đề tài
Xây dựng hệ thống nhà thông minh IoT hoàn chỉnh cho ngôi nhà **6 phòng** (`Phòng khách`, `Phòng ngủ 1`, `Phòng ngủ 2`, `Phòng bếp`, `WC 1`, `WC 2`) với **18 thiết bị chấp hành** và **7 cảm biến môi trường**, đáp ứng đầy đủ các yêu cầu kỹ thuật của môn Hệ thống nhúng:
1. **Gateway ESP32** kết nối Wi-Fi/MQTT lên nền tảng **CoreIoT**, đọc cảm biến phòng khách, mã hóa dữ liệu **AES-128-CBC** và giao tiếp xuống tầng thiết bị đầu cuối qua **UART có đóng khung frame, sửa lỗi Hamming(7,4) và kiểm tra toàn vẹn CRC-8**.
2. **Thiết bị đầu cuối (End Device)** đọc cảm biến analog/1-Wire/ngắt nút nhấn và điều khiển 18 đầu ra (15 LED + 3 Servo) qua **2 mạch mở rộng PWM PCA9685** trên bus I2C.
3. **Nền tảng CoreIoT** lưu trữ Telemetry, Attributes, cung cấp Dashboard giám sát 6 phòng, chạy **5 Rule Chain tự động hóa & cảnh báo (`R1`–`R5`)** và định tuyến lệnh điều khiển qua **RPC `setDevice`**.
4. **Ứng dụng người dùng (Web App)** cho phép đăng nhập tài khoản CoreIoT, giám sát thời gian thực, điều khiển thiết bị qua RPC hai chiều (`twoway`), theo dõi Alarm và giải mã trực tiếp gói tin AES-128 ngay trên trình duyệt.

### 1.2. Phạm vi mô phỏng & Ánh xạ thiết bị thật sang linh kiện Wokwi
Do toàn bộ phần cứng chạy trên trình mô phỏng ảo **Wokwi**, các thiết bị gia dụng thực tế (TV, máy lạnh, quạt, bếp điện, lò nướng, tủ lạnh) được đại diện bằng linh kiện điện tử tương đương; trạng thái vận hành thật được đồng bộ thành **23 Client Attributes** trên CoreIoT sau khi End Device xác nhận `ACK`:

| Phòng (`ROOM`) | Thiết bị thật | Linh kiện Wokwi | Kênh / Chân | Attribute / Telemetry |
| :--- | :--- | :--- | :--- | :--- |
| Phòng khách (`0`) | TV | LED vàng | PCA9685 A (`0x40`) CH0 | `living_tv` |
| Phòng khách (`0`) | Máy lạnh | LED xanh | PCA9685 A CH1 | `living_ac`, `living_ac_set` |
| Phòng khách (`0`) | Quạt | Servo (`0°`/`90°`) | PCA9685 A CH2 | `living_fan` |
| Phòng khách (`0`) | Đèn 1, Đèn 2 | 2× LED trắng | PCA9685 A CH3, CH4 | `living_light1`, `living_light2` |
| Phòng khách (`0`) | Nhiệt độ, độ ẩm | BME280 (Custom Chip) | I2C0 (`GPIO21/22`) | `living_temp`, `living_hum` |
| Phòng ngủ 1 (`1`) | AC, Quạt, TV, Đèn | LED xanh, Servo, LED vàng, LED trắng | PCA9685 A CH5–CH8 | `bed1_ac`, `bed1_ac_set`, `bed1_fan`, `bed1_tv`, `bed1_light` |
| Phòng ngủ 1 (`1`) | Độ sáng | Potentiometer | ADC1 (`GPIO35`) | `bed1_lux` |
| Phòng ngủ 2 (`2`) | AC, Quạt, TV, Đèn | LED xanh, Servo, LED vàng, LED trắng | PCA9685 A CH9–CH12 | `bed2_ac`, `bed2_ac_set`, `bed2_fan`, `bed2_tv`, `bed2_light` |
| Phòng ngủ 2 (`2`) | Độ sáng | Potentiometer | ADC1 (`GPIO32`) | `bed2_lux` |
| Phòng bếp (`3`) | Bếp điện | LED đỏ (PWM mức `0–9`) | PCA9685 A CH13 | `kitchen_stove`, `kitchen_stove_level` |
| Phòng bếp (`3`) | Lò nướng | LED cam | PCA9685 A CH14 | `kitchen_oven`, `kitchen_oven_set` |
| Phòng bếp (`3`) | Tủ lạnh | LED xanh + DS18B20 | PCA9685 A CH15, `GPIO4` | `kitchen_fridge`, `fridge_temp` |
| Phòng bếp (`3`) | Khí gas | Potentiometer | ADC1 (`GPIO34`) | `kitchen_gas` |
| WC 1 (`4`) | Đèn WC + Cảm biến người | LED trắng + Nút nhấn | PCA9685 B (`0x41`) CH0, `GPIO13` | `wc1_light`, `wc1_motion` |
| WC 2 (`5`) | Đèn WC + Cảm biến người | LED trắng + Nút nhấn | PCA9685 B (`0x41`) CH1, `GPIO14` | `wc2_light`, `wc2_motion` |

---

## Chương 2. Kiến trúc hệ thống & Thiết kế phần cứng ảo

### 2.1. Kiến trúc Dual-Task FreeRTOS trên ESP32
Trên Wokwi, **Gateway** và **End Device** được triển khai trên cùng một chip ESP32 dưới dạng **2 FreeRTOS task độc lập** gán trên 2 lõi CPU:
- `GatewayTask` (Core 0, stack 8 KB): quản lý Wi-Fi, MQTT (`PubSubClient`, buffer 1024 byte), BME280 (`Wire` I2C0), UART1 (`TX=GPIO25, RX=GPIO26`), mã hóa AES-128 và điều phối RPC/ACK.
- `EndDeviceTask` (Core 1, stack 6 KB): quản lý 2 board PCA9685 (`Wire1` I2C1 `GPIO18/19`), 3 kênh ADC1 (`GPIO34/35/32` không xung đột Wi-Fi), cảm biến 1-Wire DS18B20 (`GPIO4`), ngắt ngoài GPIO cho nút nhấn WC1/WC2 (`GPIO13/14`) và UART2 (`RX=GPIO16, TX=GPIO17`).
- Hai task **không chia sẻ biến toàn cục trực tiếp** mà giao tiếp hoàn toàn qua **dây nối chéo phần cứng UART1 ↔ UART2 (`115200 8N1`)**, đảm bảo giữ nguyên logic đóng gói, mã sửa lỗi và xử lý timeout như trên hai vi điều khiển tách biệt.

### 2.2. Thiết kế Wokwi Custom Chips (`pca9685` & `bme280`)
Do Wokwi không tích hợp sẵn linh kiện native cho `PCA9685` và `BME280`, nhóm tự xây dựng 2 Custom Chip theo chuẩn `wokwi-api.h`:
- **`pca9685.chip.c` / `.json`**: Hỗ trợ địa chỉ I2C cấu hình qua thuộc tính `i2cAddr` (`64 = 0x40` cho Board A, `65 = 0x41` cho Board B), tương thích hoàn toàn với thư viện `Adafruit_PWMServoDriver`. Cố định tần số Board A ở **50 Hz** (chu kỳ 20 ms) bằng 1 master timer + 16 one-shot timer cho từng kênh để điều khiển đồng thời 3 Servo (`120 ticks ≈ 586 µs` góc 0°, `307 ticks ≈ 1500 µs` góc 90°) và 13 LED (PWM bếp điện mức 0–9 ánh xạ `level × 455`) với mức tiêu thụ CPU mô phỏng rất thấp.
- **`bme280.chip.c` / `.json`**: Tương thích `Adafruit_BME280` tại địa chỉ `0x76` (Chip ID `0x60`), trang bị 2 thanh trượt tương tác (`temperature` `-10..60°C`, `humidity` `0..100%`) với bộ hằng số hiệu chuẩn Bosch tuyến tính cho độ chính xác dưới `0.05°C`.

---

## Chương 3. Đặc tả giao thức UART, Mã sửa lỗi ECC & Bảo mật AES-128

### 3.1. Cấu trúc Frame UART 16 byte & Hamming(7,4) + CRC-8
Mỗi gói tin truyền qua UART gồm 9 byte logic gốc:
`SOF (0xAA) | LEN (0x05) | SEQ | CMD | ROOM | DEV | VALUE | CRC-8 | EOF (0xBB)`

- **Cải tiến kỹ thuật quan trọng**:
  1. **Đổi `EOF` từ `0x55` sang `0xBB`**: Vì mỗi codeword Hamming(7,4) có bit 7 luôn bằng `0` (nằm trong dải `0x00..0x7F`), giá trị `0x55` (`01010101`) hoàn toàn có thể xuất hiện hợp lệ ngay giữa payload (thực tế đã xảy ra ngay trong bài test frame lệnh cài AC `SEQ=42, ROOM=1, DEV=10, VAL=25`). Việc dùng `SOF = 0xAA` và `EOF = 0xBB` (đều có bit 7 = `1`) đảm bảo toán học 100% không bao giờ xảy ra đụng độ ký tự khung.
  2. **Bổ sung byte `SEQ` (`0..255`)**: Giúp Gateway khớp chính xác gói `ACK` (`CMD 0x03`) với từng lệnh `CMD 0x02`, tránh nhận nhầm ACK cũ khi xảy ra retry.
  3. **Tách rõ mã điều khiển nguồn & nhiệt độ**: `DEV=2/7` chỉ bật/tắt máy lạnh/lò nướng (`0/1`), `DEV=10/11` chỉ cài nhiệt độ mục tiêu (`16..30°C` và `16..250°C`).
  4. **Cơ chế chống lỗi 2 lớp**:
     - Lớp 1 (**Hamming(7,4)** trên từng nibble của 7 byte giữa → 14 byte mã hóa): tự động **sửa mọi lỗi 1 bit** trên từng nibble.
     - Lớp 2 (**CRC-8**, đa thức `0x07`, init `0x00` trên 6 byte `LEN..VALUE`): phát hiện **lỗi nhiều bit** (kể cả lỗi 2 bit cùng nibble làm Hamming sửa nhầm) để loại bỏ frame và kích hoạt cơ chế **retry tối đa 3 lần** (timeout `1 giây/lần`).

### 3.2. Mã hóa AES-128-CBC trên kênh Gateway – CoreIoT – Web App
- **Thuật toán**: Cài đặt chuẩn **FIPS-197 AES-128 chế độ CBC**, đệm **PKCS7**, khóa 16 byte thống nhất (`SmartHome24Key16`), sinh **IV ngẫu nhiên 16 byte mới** bằng `esp_random()` cho mỗi chu kỳ telemetry.
- **Định dạng**: `enc_payload = Base64( IV[16] || Ciphertext )`.
- **Thiết kế tương thích Dashboard & Rule Chain (Phương án B mở rộng)**: Do CoreIoT Rule Engine không hỗ trợ giải mã AES gốc trên server, Gateway gửi các trường cảm biến dạng rõ phục vụ trực tiếp biểu đồ và 5 Rule (`R1`–`R5`), **đồng thời đính kèm trường `enc_payload`** mã hóa toàn bộ bản tin cảm biến + số thứ tự. Khi bắt gói MQTT, `enc_payload` thay đổi hoàn toàn ở mỗi chu kỳ nhờ IV mới; phía **Web App sử dụng Web Crypto API (`AES-CBC`)** giải mã trực tiếp `enc_payload` để đối chiếu toàn vẹn dữ liệu giữa ESP32 và Client.

---

## Chương 4. Cấu hình CoreIoT & Ứng dụng Web App 6 phòng

### 4.1. Cấu hình CoreIoT (`06-coreiot/` — Đã triển khai Live trên `app.coreiot.io`)
- **Link Wokwi mô phỏng**: `https://wokwi.com/projects/481898092016650241` (`SmartHome CoreIoT - Nhom 24`).
- **Thiết bị & phân quyền**: Quản lý tập trung thiết bị **`SmartHome`** (`50756140-d1e2-11f1-9298-f795494fee72`), gán cho Customer **`SmartHome Team`** (`c4f03410-eae6-11f1-8cb1-23c5ff51d6f6`). Đã tạo và kích hoạt tài khoản Customer User `member@smarthome24.vn` (nhóm `Customer Administrators`) có đầy đủ quyền đọc Dashboard, Telemetry, Attributes, Alarm và gọi RPC `setDevice`.
- **Dashboard 6 phòng** (`dashboard_smarthome24.json`, ID `630adcf0-eae6-11f1-8cb1-23c5ff51d6f6`): Sử dụng widget biểu đồ `system.charts.basic_timeseries` tương thích ThingsBoard 4.2.0PE cho nhiệt độ/độ ẩm/gas/tủ lạnh và độ sáng ngủ 1–2, bảng trạng thái 23 Attributes thật và bảng Alarm thời gian thực.
- **5 Rule Chain tự động hóa (`rulechain_smarthome24.json`, ID `4aee87c0-eae6-11f1-8cb1-23c5ff51d6f6`)**: Đã nối từ nhánh `Success` của `Save Timeseries` trong `Root Rule Chain` qua `TbRuleChainInputNode`:
  - **R1**: `kitchen_gas > 60` → tạo Alarm CRITICAL `"Gas bếp cao"` + kiểm tra chống spam (`kitchen_stove == 1`) → gửi RPC tắt bếp (`room=3, dev=6, value=0`).
  - **R2**: `living_temp > 30` → tạo Alarm MAJOR `"Nhiệt độ khách cao"` + kiểm tra chống spam (`living_ac == 0`) → gửi RPC bật máy lạnh khách (`room=0, dev=2, value=1`).
  - **R3**: `fridge_temp > 8` → tạo Alarm WARNING `"Tủ lạnh nóng"`.
  - **R4 / R5**: `wc1_motion == 1` / `wc2_motion == 1` → gửi RPC bật đèn WC tương ứng, qua node `Delay 30s` tự động gửi RPC tắt đèn.

### 4.2. Web App điều khiển 6 phòng (`05-web-app/`) & Ứng dụng Mobile 3D Unity 6 (`09-mobile-3d-app/`)
- **Web App (`05-web-app/`)**: Giao diện HTML5/CSS3/JS kết hợp server proxy Python (`server.py`, cổng `8080`) chuyển tiếp `/api/*` sang `https://app.coreiot.io/api/*` (tránh CORS), hỗ trợ đăng nhập Customer (`member@smarthome24.vn` / `SmartHome@123`), dán JWT trực tiếp, Demo Offline, polling tuần tự chống xung đột (`pollSeq` + `holdUntil`), quản lý Alarm và giải mã **AES-128-CBC** bằng Web Crypto API.
- **Mobile App SmartHome 3D trên Unity 6 (`09-mobile-3d-app/SmartHome3D-Unity/`)**:
  - Xây dựng bằng **Unity `6000.6.7f1` (C#)**, gọi trực tiếp HTTPS tới `https://app.coreiot.io/api/...` không cần server proxy trung gian, nhúng sẵn vật liệu `Assets/Resources/SmartHomeLitMat.mat` (tránh lược bỏ shader trên thiết bị di động).
  - **Bản Android (`.apk`)**: Đã build thành công file **`09-mobile-3d-app/SmartHome24-3D.apk` (20.91 MB)** kiến trúc **IL2CPP ARM64** (Android 8.0+ / API 26+, cấp sẵn quyền `INTERNET`), cài đặt và chạy độc lập qua Wi-Fi/4G/5G.
  - **Bản iOS (`.ipa` qua GitHub Actions macOS)**: Đã xuất thành công **Xcode Project** (`09-mobile-3d-app/Build-iOS-Xcode/`, `com.nhom24.smarthome3d`, IL2CPP, iOS 14.0+), đóng gói **Git LFS** (521 file binary gồm `Frameworks/UnityRuntime.framework/UnityRuntime` 233,75 MB) cùng workflow `build-ios-ipa.yml` chạy `xcodebuild` trên runner `macos-15`, và đẩy hoàn chỉnh lên `https://github.com/raymondndv/SmartHome24-iOS` để đóng gói file `SmartHome24-3D.ipa` (cài qua Sideloadly/AltStore).
  - **Mô hình căn hộ 3D cắt mái 6 phòng** (`12m × 9m`): dựng đầy đủ nội thất và **18 thiết bị 3D tương tác trực tiếp** (`Device3DItem.cs`, `SmartHome3DBuilder.cs`) — 6 đèn `PointLight` + chế độ Ngày/Đêm, 3 quạt trần xoay 60fps, 3 TV phát sáng, 3 máy lạnh có luồng gió lạnh & nhãn nhiệt độ, bếp điện phát sáng đỏ tăng theo mức PWM `0–9`, lò nướng sáng cam, tủ lạnh cảnh báo nóng (`> 8°C`), khói cảnh báo khí gas (`R1 > 60%`), viền báo nóng phòng khách (`R2 > 30°C`) và vòng sóng radar chuyển động WC (`R4/R5`).
  - **Điều khiển cảm ứng & Mobile HUD 4 tab** (`TouchCameraController.cs`, `MobileHUDController.cs`): xoay 360° 1 ngón, pinch-zoom 2 ngón, bay camera mượt theo từng phòng, chạm thẳng vào đồ vật 3D bật/tắt hoặc mở Bottom Sheet chỉnh nhiệt độ/PWM, giải mã AES-128-CBC trực tiếp bằng C# `System.Security.Cryptography.Aes` (đã biên dịch kiểm chứng **0 lỗi, 0 cảnh báo** với Roslyn Unity `6000.6.7f1` và giải mã khớp 100% gói tin thật từ ESP32 Wokwi).

---

## Chương 5. Kết quả kiểm thử

### 5.1. Kiểm thử Unit Test trên PC (Thư viện `03-lib-frame` & `04-lib-crypto`)
Biên dịch bằng `g++ -O2 -Wall` và chạy thực tế trên PC (chi tiết tại `07-kiem-thu/ket-qua-test-frame.txt` và `ket-qua-test-crypto.txt`):

| Bài kiểm thử | Số mẫu | Kết quả | Đánh giá |
| :--- | :---: | :---: | :---: |
| Hamming(7,4) giải mã sạch 256 byte | 256 | 256 / 256 | **Đạt 100%** |
| Hamming(7,4) chèn lỗi 1 bit ở mọi vị trí | 3.584 | 3.584 / 3.584 | **Đạt 100%** |
| Kiểm tra bit 7 luôn bằng `0` (tránh trùng `SOF`/`EOF`) | 256 | 256 / 256 | **Đạt 100%** |
| Chèn lỗi 1 bit vào 14 byte payload frame 16 byte | 98 | 98 / 98 | **Đạt 100%** |
| Chèn lỗi 2 bit cùng nibble → CRC-8/LEN phát hiện & loại bỏ | 294 | 294 / 294 | **Đạt 100%** |
| Streaming `FrameParser` kèm byte rác + chèn lỗi 1 bit | 2 frame | 2 / 2 | **Đạt 100%** |
| AES-128 chuẩn FIPS-197 Appendix B | 1 vector | Khớp tuyệt đối | **Đạt** |
| Giải mã chéo AES-128-CBC + PKCS7: **C++ ↔ Python ↔ JS Web Crypto ↔ Unity C#** | Nhiều IV ngẫu nhiên | Khớp 100% JSON | **Đạt** |

### 5.2. Kết quả kiểm thử tích hợp Live End-to-End (Wokwi ↔ CoreIoT ↔ Web App ↔ Mobile 3D)
Chi tiết đầy đủ log nằm tại [`07-kiem-thu/kich-ban-kiem-thu.md`](../07-kiem-thu/kich-ban-kiem-thu.md) và [`07-kiem-thu/log-wokwi-simulation.txt`](../07-kiem-thu/log-wokwi-simulation.txt):
- **Mô phỏng Wokwi & MQTT Live**: Biên dịch 0 lỗi, chạy ổn định 99–106% real-time; kết nối `MQTT_OK` lên `app.coreiot.io:1883`, đẩy đủ 23 initial attributes và telemetry 9 trường mỗi 5 giây.
- **Điều khiển RPC hai chiều (`TC1`–`TC3` + Web App Live)**: Các lệnh bật đèn khách 2 (`room=0, dev=5, val=1`), cài AC ngủ 1 `25°C` (`room=1, dev=10, val=25`), đặt bếp điện PWM mức 9 (`room=3, dev=6, val=9`), bật TV khách và cài AC khách `25°C` trực tiếp từ Web App đều trả về `HTTP 200 OK` (`{"ok":true}`), cập nhật tức thời lên Dashboard và bật đúng LED/Servo trên Wokwi.
- **Tự động hóa Rule R2 & chống spam (`TC5`)**: Khi tăng thanh trượt `BME280` từ `26.5°C` lên `35.5°C`, CoreIoT tự tạo Alarm `"Nhiệt độ khách cao"` (`Major`) và tự gửi RPC bật máy lạnh khách (`living_ac=1`); các gói `35.5°C` sau không bắn lặp RPC.
- **Giải mã AES-128 trực tiếp (`TC7`)**: Web App (`CUSTOMER_USER`) hiển thị **`AES-128 Verified`**, giải mã khớp bản tin thật từ ESP32 (vd: `IV=5a549cf6e09214b4cf7d3e04e5b2cc77` → `{"t":35.5,"h":62.0,"g":0,"ft":4,"l1":0,"l2":0,"w1":0,"w2":0,"seq":151}`); kiểm thử chéo C# Unity (`Aes128Helper.cs`) đạt 100%.
- **Chèn lỗi bit UART thực tế (`TC8`)**: Lỗi 1 bit trên `SEQ=1` được Hamming(7,4) tự sửa thành công (`ACK=0x00`); lỗi 2 bit cùng nibble trên `SEQ=5` bị CRC-8 từ chối và retry lần 2 thành công (`ACK=0x00`).
- **Xử lý đồng thời & ổn định trạng thái (`TC9`)**: Sau khi nâng cấp hàng đợi FIFO 16 RPC trên ESP32 và cơ chế chống polling cũ (`pollSeq` + `holdUntil`) trên client, gửi đồng thời **5 lệnh bật thiết bị song song** đạt 5/5 `HTTP 200 OK` và **giữ nguyên trạng thái 100% sau 17 giây** (không còn tình trạng tự quay lại trạng thái cũ).
- **Đóng gói Mobile 3D đa nền tảng (`TC10`)**: Unity `6000.6.7f1` biên dịch 0 lỗi/0 cảnh báo, build thành công `SmartHome24-3D.apk` (**20.91 MB**) cho Android và xuất `Build-iOS-Xcode` đẩy Git LFS (**454/454** file, 422 MB) lên GitHub Actions `macos-15` để đóng gói `SmartHome24-3D.ipa` cho iPhone.

---

## Chương 6. Kết luận & Hướng phát triển

### 6.1. Kết luận
Đồ án đã hoàn thiện đầy đủ toàn bộ các tầng của một hệ thống IoT nhúng hiện đại: từ phần cứng ảo (2× PCA9685, BME280, DS18B20, 18 thiết bị, 7 cảm biến), truyền thông nối tiếp tin cậy (UART + Frame 16 byte + Hamming(7,4) + CRC-8 + hàng đợi FIFO 16 RPC + ACK/Retry), bảo mật tầng ứng dụng (AES-128-CBC + IV ngẫu nhiên kiểm chứng chéo 4 nền tảng), nền tảng Cloud CoreIoT (Dashboard + 5 Rule chống spam + Customer User) đến **Web App 6 phòng** và **ứng dụng Mobile SmartHome 3D trên Unity 6 (Android `.apk` & iOS `.ipa` CI/CD)**.

### 6.2. Hướng phát triển (Tùy chọn mở rộng)
1. **Bảo mật nâng cao**: Chuyển sang MQTT over TLS (cổng `8883`) kết hợp **AES-128-GCM** để bảo vệ đồng thời cả Access Token và tính toàn vẹn gói tin.
2. **Cập nhật firmware từ xa (OTA)** và **truyền UART dùng DMA** giúp giảm tải CPU khi mở rộng thêm nhiều phòng/cảm biến tốc độ cao.
3. **Chuyển đổi lên phần cứng thật**: Tách `GatewayTask` sang ESP32 và `EndDeviceTask` sang STM32 dùng chung 100% thư viện `frame_ecc` đã kiểm thử.
