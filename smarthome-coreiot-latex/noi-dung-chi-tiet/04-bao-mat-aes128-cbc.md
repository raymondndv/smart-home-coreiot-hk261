# Phần 4 — Bảo Mật Kênh Gateway–Cloud Bằng AES-128-CBC (Slide 6)

> **Mục tiêu phần này**: Trình bày giải pháp mã hóa dữ liệu cảm biến đạt chuẩn FIPS-197 vừa bảo vệ bí mật payload vừa giữ nguyên khả năng vẽ biểu đồ và chạy 5 Rule Chain trên CoreIoT, chứng minh bằng kết quả giải mã chéo trên **4 nền tảng độc lập**.

---

## Hình ảnh minh họa cho Slide 6

![Web App giải mã trực tiếp AES-128-CBC từ CoreIoT — AES-128 Verified](../images/07-webapp-aes128-verified.png)

*Chú thích ảnh*: `07-webapp-aes128-verified.png` — Khung kiểm chứng bảo mật trên Web App hiển thị trạng thái **`AES-128 Verified`** màu xanh, chuỗi Base64 `enc_payload`, vector khởi tạo **IV 16 byte (Hex)** và bản rõ JSON sau khi giải mã trực tiếp bằng Web Crypto API.

*(Có thể kết hợp thêm ảnh `../images/04-coreiot-device-telemetry.png` cho thấy trường `enc_payload` lưu trên CoreIoT Server).*

---

## 1. Thiết kế Mã hóa Kênh Truyền (`enc_payload` — Phương án B mở rộng)

Nếu mã hóa toàn bộ gói MQTT thành 1 chuỗi mờ duy nhất, Dashboard CoreIoT và 5 Rule Chain (`R1`–`R5`) sẽ không đọc trực tiếp được các ngưỡng cảm biến (`kitchen_gas > 60`, `living_temp > 30`, `fridge_temp > 8`). Nhóm áp dụng thiết kế chuẩn hóa trong `contract.md v1.2`:

- **Thuật toán**: **AES-128-CBC** (khóa đối xứng 128 bit = 16 byte, chuẩn **FIPS-197**), đệm **PKCS#7** (block size = 16 byte).
- **Chống lặp bản mã (Semantic Security)**: Mỗi chu kỳ gửi telemetry (5 giây), ESP32 sinh mới một **IV ngẫu nhiên 16 byte** (`esp_fill_random()`). Do đó ngay cả khi nhiệt độ/độ ẩm không đổi, chuỗi mã hóa `enc_payload` gửi lên MQTT vẫn **hoàn toàn khác nhau ở mỗi gói tin**.
- **Định dạng truyền tải trên MQTT**:
  ```
  enc_payload = Base64( IV[16 byte] || AES-128-CBC-PKCS7( Key[16B], IV[16B], plaintext_json ) )
  ```
- **JSON bản rõ bên trong `enc_payload`** (đóng gói gọn toàn bộ 8 cảm biến + số thứ tự gói `seq`):
  ```json
  {"t":26.5,"h":62.0,"g":0,"ft":4,"l1":0,"l2":0,"w1":0,"w2":0,"seq":6}
  ```

---

## 2. Luồng Mã hóa & Giải mã Đầu Cuối (End-to-End Verification)

```mermaid
sequenceDiagram
    participant ESP as Gateway ESP32 (C++)
    participant CLOUD as CoreIoT MQTT/REST
    participant WEB as Web App (JS Web Crypto)
    participant MOB as Mobile 3D (Unity C#)

    ESP->>ESP: Tạo JSON bản rõ + Sinh IV ngẫu nhiên 16B
    ESP->>ESP: Mã hóa AES-128-CBC + PKCS7 → Base64(IV || CT)
    ESP->>CLOUD: Publish telemetry kèm trường enc_payload (128B Base64)
    CLOUD-->>WEB: Polling GET telemetry (chứa enc_payload)
    WEB->>WEB: Base64 decode → Tách IV[0..15] & CT[16..] → crypto.subtle.decrypt()
    WEB->>WEB: So khớp JSON giải mã ↔ Telemetry → Hiển thị "AES-128 Verified"
    CLOUD-->>MOB: Polling HTTPS trực tiếp (chứa enc_payload)
    MOB->>MOB: Aes128Helper.Decrypt() (.NET System.Security.Cryptography) → Verified
```

---

## 3. Bằng chứng Kiểm chứng Giải mã Chéo 4 Chiều (100% Khớp)

Nhóm đã lấy đúng chuỗi `enc_payload` sinh ra trực tiếp từ **ESP32 chạy live trên Wokwi** và thực hiện giải mã độc lập trên cả 4 ngôn ngữ/môi trường:

| Nền tảng / Ngôn ngữ | Thư viện sử dụng | Vai trò trong hệ thống | Kết quả kiểm chứng |
| :--- | :--- | :--- | :---: |
| **1. C++ / ESP32 (`04-lib-crypto`)** | Tự cài đặt FIPS-197 chuẩn C/C++ | Sinh `enc_payload` trên Gateway & Unit Test PC | **PASS 100%** (Khớp vector FIPS-197) |
| **2. Python (`07-kiem-thu/test_e2e_coreiot.py`)** | `PyCryptodome` (`Crypto.Cipher.AES`) | Script kiểm thử tự động đầu cuối qua CoreIoT API | **PASS 100%** |
| **3. JavaScript (`05-web-app/app.js`)** | `Web Crypto API` (`crypto.subtle`) | Giải mã trực tiếp trên trình duyệt Web App | **PASS 100%** (`AES-128 Verified`) |
| **4. Unity C# (`09-mobile-3d-app`)** | `.NET System.Security.Cryptography.Aes` | Giải mã trực tiếp trên Mobile App 3D (Android & iOS) | **PASS 100%** |

### Mẫu dữ liệu thực tế ghi nhận trực tiếp từ hệ thống live
- **IV giải tách từ Base64 (16 byte Hex)**: `1dcf0f00a2da09f99c649e8b935803b6` *(đổi mới mỗi 5 giây)*
- **Bản rõ JSON giải mã khớp 100%**:
  `{"t":26.5,"h":62.0,"g":0,"ft":4,"l1":0,"l2":0,"w1":0,"w2":0,"seq":91}`

### Lời thuyết trình gợi ý (~45 giây)
> *"Về bảo mật kênh Gateway–Cloud, nhóm triển khai thuật toán AES-128-CBC kèm đệm PKCS7 và vector khởi tạo IV ngẫu nhiên 16 byte đổi mới ở mỗi chu kỳ 5 giây. Nhờ đóng gói thành trường `enc_payload` dạng Base64 đi song hành với telemetry, hệ thống vừa đảm bảo Dashboard và 5 Rule Chain trên CoreIoT vận hành bình thường, vừa ngăn chặn phân tích lặp bản mã khi bắt gói MQTT. Quan trọng hơn, dữ liệu mã hóa từ ESP32 đã được kiểm chứng giải mã chéo khớp 100% trên cả 4 nền tảng: C++, Python, JavaScript Web Crypto và Unity C#."*
