# Phần 1 — Tổng Quan Dự Án, Mục Tiêu & Kiến Trúc Hệ Thống (Slide 1–3)

> **Mục tiêu phần này**: Giới thiệu rõ ràng bối cảnh đề tài, phạm vi mô phỏng so với nhà thật, phân công 4 thành viên, kiến trúc tổng thể 3 tầng và bảng ánh xạ đầy đủ 6 phòng – 18 thiết bị – 7 cảm biến.

---

## Slide 1 — Trang Bìa (Title Slide)

### Nội dung hiển thị trên Slide
- **Tiêu đề chính**: **HỆ THỐNG NHÀ THÔNG MINH IoT TRÊN NỀN TẢNG CoreIoT**
- **Tiêu đề phụ**: Thiết kế, mô phỏng phần cứng ESP32 (Wokwi), truyền thông tin cậy UART + Hamming(7,4) + CRC-8, bảo mật AES-128-CBC, Web App & Ứng dụng Mobile 3D (Unity 6)
- **Trường**: Đại học Bách Khoa — ĐHQG TP. Hồ Chí Minh (HCMUT)
- **Môn học**: Bài Tập Lớn — Hệ Thống Nhúng (Embedded Systems)
- **Giảng viên hướng dẫn**: **Nguyễn Hòa Hưng**
- **Thực hiện**: **Nhóm 24**
  - Nguyễn Võ Anh Quân (`2312847`) — Thành viên
  - Nguyễn Đại Vinh (`2053589`) — Thành viên
  - Trần Lê Minh (`2312121`) — Thành viên
  - Hồ Khánh Hưng (`2111396`) — Thành viên
- **Tài nguyên thực tế**:
  - Mô phỏng Wokwi Public: `https://wokwi.com/projects/481898092016650241`
  - Dashboard CoreIoT: `https://app.coreiot.io/dashboards/all/630adcf0-eae6-11f1-8cb1-23c5ff51d6f6`
  - Mobile 3D Android APK (`20.91 MB`) & iOS CI/CD (`github.com/raymondndv/SmartHome24-iOS`)

### Gợi ý bố cục & hình ảnh
- Nền tối hiện đại (Dark Navy `#0f172a` + điểm nhấn Cyan `#38bdf8`).
- Chèn hình thu nhỏ (mockup/collage) từ `../images/01-wokwi-simulation.png` và `../images/05-webapp-dashboard-top.png` ở nửa phải slide.

### Lời thuyết trình gợi ý (~30 giây)
> *"Kính chào thầy/cô và các bạn. Hôm nay Nhóm 24 xin trình bày đồ án Hệ thống Nhà Thông Minh IoT trên nền tảng CoreIoT. Hệ thống bao phủ trọn vẹn từ tầng phần cứng nhúng ESP32 trên Wokwi với giao thức UART có sửa lỗi Hamming(7,4), mã hóa AES-128-CBC, nền tảng đám mây CoreIoT với 5 luật tự động hóa, cho đến ứng dụng Web App và bản mở rộng Mobile 3D bằng Unity 6."*

---

## Slide 2 — Mục Tiêu, Yêu Cầu & Phân Công Nhóm

### 5 Mục tiêu kỹ thuật cốt lõi (đã hoàn thành 100%)
1. **Mô phỏng phần cứng đầy đủ 6 phòng**: 18 thiết bị chấp hành (**15 LED + 3 Servo**) điều khiển qua 2 mạch mở rộng I2C **PCA9685**, kết hợp **7 cảm biến/đầu vào** (`BME280`, `DS18B20`, 3 Potentiometer, 2 nút nhấn WC).
2. **Truyền thông nội bộ tin cậy**: Giao tiếp giữa Gateway và End Device qua UART nối chéo sử dụng **Frame cố định 16 byte**, mã hóa sửa lỗi **Hamming(7,4)**, kiểm tra toàn vẹn **CRC-8** và cơ chế **ACK/Retry theo số thứ tự `SEQ`**.
3. **Bảo mật kênh Gateway – Cloud**: Mã hóa payload telemetry bằng **AES-128-CBC + PKCS7 + IV ngẫu nhiên 16 byte + Base64** (`enc_payload`), tương thích hoàn toàn với Dashboard, Rule Chain và kiểm chứng giải mã trực tiếp trên 4 nền tảng.
4. **Tự động hóa & Giám sát trên CoreIoT**: Xây dựng Dashboard 6 phòng, phân quyền Customer User (`SmartHome Team`) và triển khai **5 Rule Chain (`R1`–`R5`)** cảnh báo & điều khiển tự động có chống spam RPC.
5. **Ứng dụng người dùng đa nền tảng**:
   - **Web App 6 phòng** (`05-web-app/`) có proxy local tránh CORS và hộp giải mã trực tiếp AES-128.
   - **Mobile App 3D Unity 6** (`09-mobile-3d-app/`) trực quan hóa căn hộ 3D, đóng gói file cài đặt **Android `.apk`** và pipeline CI/CD **iOS `.ipa`**.

### Bảng phân công 4 thành viên (theo `contract.md v1.2`)

| Thành viên | Vai trò chính | Sản phẩm bàn giao trọng tâm |
| :---: | :--- | :--- |
| **A** | **Gateway ESP32** | `gateway.h/.cpp`, Wi-Fi/MQTT CoreIoT, đọc `BME280`, hàng đợi FIFO 16 RPC, tích hợp AES-128 |
| **B** | **End Device & Phần cứng Wokwi** | `end_device.h/.cpp`, `diagram.json` (29 linh kiện), 2 Custom Chip `PCA9685` & `BME280`, driver 18 đầu ra |
| **C** | **Thư viện ECC, AES & Kiểm thử lỗi** | `frame_ecc.h/.cpp` (Hamming + CRC-8), `crypto_aes.h/.cpp` (AES-128-CBC), Unit Test PC chèn lỗi 1/2-bit |
| **D** | **Trưởng nhóm — Cloud, App & Báo cáo** | `contract.md`, CoreIoT Dashboard + 5 Rule + Customer, Web App, Mobile 3D Unity 6, Báo cáo & Slide |

---

## Slide 3 — Kiến Trúc Tổng Thể & Ánh Xạ 6 Phòng – 18 Thiết Bị

### Sơ đồ kiến trúc 3 tầng (Mermaid — có thể vẽ lại thành sơ đồ khối đẹp trong Slide)

```mermaid
flowchart LR
    subgraph HW["Tầng 1: Mô phỏng Phần cứng ESP32 (Wokwi)"]
        ED["Task End Device<br/>2x PCA9685 (15 LED + 3 Servo)<br/>DS18B20, 3x Pot, 2x Nút WC"]
        GW["Task Gateway<br/>BME280 (I2C0) + FIFO 16 RPC<br/>AES-128-CBC + MQTT"]
        ED <-->|"UART1 ↔ UART2 (115200)<br/>Frame 16B + Hamming(7,4) + CRC-8"| GW
    end

    subgraph CLOUD["Tầng 2: Nền tảng CoreIoT (app.coreiot.io)"]
        MQTT["MQTT Broker / REST API<br/>Device: SmartHome"]
        RC["Rule Chain<br/>5 Luật R1–R5 (chống spam)"]
        DB["Dashboard 6 Phòng<br/>Telemetry + 23 Attributes + Alarms"]
        MQTT --> RC --> DB
    end

    subgraph CLIENT["Tầng 3: Ứng dụng Người dùng"]
        WEB["Web App 6 Phòng<br/>(HTML/JS + Python Proxy :8080)<br/>Giải mã AES-128 (Web Crypto)"]
        MOB["Mobile App 3D (Unity 6)<br/>Android .apk & iOS .ipa CI<br/>Giải mã AES-128 (C# .NET)"]
    end

    GW <-->|"MQTT :1883<br/>Telemetry + enc_payload / RPC setDevice"| MQTT
    CLOUD <-->|"HTTPS REST API + JWT<br/>Polling 2.5s + RPC twoway"| WEB
    CLOUD <-->|"HTTPS trực tiếp + JWT<br/>Polling 2.5s + RPC twoway"| MOB
```

### Bảng ánh xạ thiết bị thật ↔ Linh kiện mô phỏng Wokwi ↔ CoreIoT

| Phòng (`ROOM`) | Thiết bị / Cảm biến thật | Linh kiện mô phỏng Wokwi | Kênh / Chân | Key CoreIoT (Telemetry / Attribute) |
| :--- | :--- | :--- | :--- | :--- |
| **Khách (`0`)** | TV, Máy lạnh, Quạt, 2 Đèn LED | 4 LED + 1 Servo (50 Hz) | PCA A: `CH0–CH4` | `living_tv`, `living_ac`, `living_ac_set`, `living_fan`, `living_light1`, `living_light2` |
| | Nhiệt độ & Độ ẩm | Custom Chip `BME280` | I2C0 (`GPIO21/22`) | `living_temp`, `living_hum` |
| **Ngủ 1 (`1`)** | Máy lạnh, Quạt, TV, Đèn LED | 3 LED + 1 Servo (50 Hz) | PCA A: `CH5–CH8` | `bed1_ac`, `bed1_ac_set`, `bed1_fan`, `bed1_tv`, `bed1_light` |
| | Cảm biến ánh sáng | Potentiometer | ADC1 (`GPIO35`) | `bed1_lux` (`0–100%`) |
| **Ngủ 2 (`2`)** | Máy lạnh, Quạt, TV, Đèn LED | 3 LED + 1 Servo (50 Hz) | PCA A: `CH9–CH12` | `bed2_ac`, `bed2_ac_set`, `bed2_fan`, `bed2_tv`, `bed2_light` |
| | Cảm biến ánh sáng | Potentiometer | ADC1 (`GPIO32`) | `bed2_lux` (`0–100%`) |
| **Bếp (`3`)** | Bếp điện (0–9), Lò nướng, Tủ lạnh | 3 LED (Bếp PWM `0..4095`) | PCA A: `CH13–CH15` | `kitchen_stove`, `kitchen_stove_level`, `kitchen_oven`, `kitchen_oven_set`, `kitchen_fridge` |
| | Khí gas & Nhiệt độ tủ lạnh | Potentiometer + `DS18B20` | `GPIO34`, `GPIO4` | `kitchen_gas` (`0–100%`), `fridge_temp` (`°C`) |
| **WC 1 (`4`)** | Đèn WC + Cảm biến hiện diện | LED trắng + Nút nhấn | PCA B `CH0`, `GPIO13` | `wc1_light`, `wc1_motion` |
| **WC 2 (`5`)** | Đèn WC + Cảm biến hiện diện | LED trắng + Nút nhấn | PCA B `CH1`, `GPIO14` | `wc2_light`, `wc2_motion` |

### Điểm nhấn khi trình bày Slide 3
- Nhấn mạnh rõ **ranh giới mô phỏng**: các thiết bị công suất lớn (TV, máy lạnh, lò nướng, tủ lạnh) không có mô hình vật lý trên Wokwi nên được ánh xạ sang **15 LED màu + 3 Servo**, nhưng toàn bộ giao thức UART, ECC, AES-128, MQTT, Rule Chain và Web/Mobile App đều chạy **thật 100%**.
- Giải thích lý do chạy **Dual-Task FreeRTOS trên 1 mạch ESP32 có nối dây chéo UART1 ↔ UART2**: tối ưu chi phí/tốc độ mô phỏng Wokwi nhưng vẫn giữ nguyên 100% tính độc lập của giao thức vật lý UART giữa Gateway và End Device.
