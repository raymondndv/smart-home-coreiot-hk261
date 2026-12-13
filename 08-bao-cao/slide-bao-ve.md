# DÀN Ý SLIDE BẢO VỆ & KỊCH BẢN DEMO (3–5 PHÚT)
## Đồ án Smart Home CoreIoT — Nhóm 24 (ĐH Bách Khoa TP.HCM)

- **Giảng viên hướng dẫn**: Nguyễn Hòa Hưng
- **Thành viên nhóm**: Nguyễn Võ Anh Quân (`2312847`), Nguyễn Đại Vinh (`2053589`), Trần Lê Minh (`2312121`), Hồ Khánh Hưng (`2111396`)

---

### Phần A. Cấu trúc 11 Slide thuyết trình

1. **Slide 1 — Trang bìa**: Tên đề tài, Nhóm 24, danh sách thành viên (A, B, C, D), môn Hệ thống nhúng.
2. **Slide 2 — Bài toán & Phạm vi mô phỏng**: Mặt bằng 6 phòng, bảng ánh xạ 18 thiết bị thật sang 15 LED + 3 Servo + 7 cảm biến trên Wokwi.
3. **Slide 3 — Kiến trúc tổng thể hệ thống**: Sơ đồ khối `Web App & Mobile App 3D (Unity 6 Android/iOS) ↔ CoreIoT (MQTT/RPC/5 Rules) ↔ GatewayTask (ESP32 Core 0, FIFO 16 RPC) ↔ UART1/2 (Hamming+CRC8) ↔ EndDeviceTask (ESP32 Core 1) ↔ 2× PCA9685 + Cảm biến`.
4. **Slide 4 — Thiết kế phần cứng ảo & Custom Chips**: Ảnh mạch Wokwi (29 linh kiện, 71 dây nối), giải pháp 2 Custom Chip `PCA9685` (`0x40`, `0x41`, cố định 50 Hz cho Servo + LED) và `BME280` (`0x76`), chọn chân ADC1 tránh xung đột Wi-Fi.
5. **Slide 5 — Giao thức UART Frame 16 byte & Hamming(7,4) + CRC-8**: Cấu trúc `SOF(0xAA) | LEN | SEQ | CMD | ROOM | DEV | VALUE | CRC | EOF(0xBB)`, lý do đổi `EOF` sang `0xBB` (minh chứng byte `0x55` xuất hiện trong payload thực tế), hàng đợi FIFO 16 RPC và luồng `ACK/Retry`.
6. **Slide 6 — Kết quả kiểm thử ECC trên PC & Live Wokwi**: Bảng số liệu thực tế (`3584/3584` sửa lỗi 1 bit = 100%, `98/98` sửa lỗi frame = 100%, `294/294` lỗi 2 bit cùng nibble bị CRC-8 loại bỏ = 100%, test 5 RPC song song giữ nguyên trạng thái 100% sau 17s).
7. **Slide 7 — Bảo mật AES-128-CBC & Tương thích CoreIoT**: Kiến trúc `Base64(IV || Ciphertext)` trong trường `enc_payload`, lý do chọn Phương án B mở rộng để vẫn chạy đủ Dashboard + 5 Rule, kiểm chứng giải mã chéo **4 nền tảng (C++ ↔ Python ↔ JS Web Crypto ↔ Unity C#)**.
8. **Slide 8 — Cấu hình CoreIoT (Dashboard & 5 Rule Chain)**: Mô tả 5 Rule (`R1`–`R5`) đã triển khai trên `app.coreiot.io`, cơ chế lọc chống spam RPC (`R1`, `R2`), timer 30 giây đèn WC (`R4`, `R5`), phân quyền Customer `SmartHome Team` (`member@smarthome24.vn`) và Dashboard `https://app.coreiot.io/dashboards/all/630adcf0-eae6-11f1-8cb1-23c5ff51d6f6`.
9. **Slide 9 — Web App 6 phòng & Kiểm thử thực tế (`05-web-app`)**: Ảnh chụp Web App (`http://127.0.0.1:8080`, đăng nhập `CUSTOMER_USER`), cơ chế chống nhảy công tắc (`pollSeq` + `holdUntil`), kết quả thực tế TC1–TC3, Rule R2 (`35.5°C` → Alarm `Nhiệt độ khách cao` + tự bật AC không spam), TC9 (5 lệnh song song) và khung **`AES-128 Verified`**.
10. **Slide 10 — Ứng dụng Mobile SmartHome 3D trên Unity 6 (`09-mobile-3d-app`)**: Mô hình căn hộ 3D cắt mái 6 phòng tương tác trực tiếp 18 thiết bị (Ngày/Đêm, quạt xoay 60fps, đèn `PointLight`, bếp PWM 0–9, khói Gas R1, radar WC), gọi thẳng HTTPS `app.coreiot.io` không cần proxy; đóng gói **`SmartHome24-3D.apk` (20.91 MB)** cho Android và CI/CD GitHub Actions `macos-15` xuất **`SmartHome24-3D.ipa`** cho iPhone (`https://github.com/raymondndv/SmartHome24-iOS`).
11. **Slide 11 — Tổng kết & Hướng phát triển**: Những điểm đã đạt được (10/10 Test Cases đạt), hạn chế của môi trường mô phỏng, hướng mở rộng (MQTT-TLS, AES-GCM, OTA, DMA, tách Gateway ESP32 + End Device STM32).

---

### Phần B. Kịch bản quay Video Demo (4–5 phút — Wokwi + Web App + Mobile 3D)

> **Chuẩn bị trước khi quay**:
> 1. Mở Wokwi: `https://wokwi.com/projects/481898092016650241`
> 2. Chạy Web App: `python 05-web-app/server.py` → mở `http://127.0.0.1:8080` → đăng nhập sẵn `member@smarthome24.vn` / `SmartHome@123` (Device `SmartHome`).
> 3. Mở sẵn tab CoreIoT Dashboard: `https://app.coreiot.io/dashboards/all/630adcf0-eae6-11f1-8cb1-23c5ff51d6f6`.
> 4. Cài sẵn **`SmartHome24-3D.apk`** trên điện thoại Android (hoặc **`SmartHome24-3D.ipa`** trên iPhone qua Sideloadly) đăng nhập sẵn `member@smarthome24.vn` / `SmartHome@123`.

- **0:00 – 0:30 (Khởi động & Self-test)**: Bấm Play trên Wokwi → chỉ Serial Monitor in kết quả `BME280 OK`, `SELFTEST` 5 bước PASS (gồm chèn lỗi 1 bit tự sửa & 2 bit retry thành công), kết nối MQTT CoreIoT và đẩy 23 initial attributes.
- **0:30 – 1:15 (Điều khiển từ Web App — TC1, TC2, TC3)**:
  - Bật `Đèn LED 1` và `Quạt` phòng khách → LED sáng, Servo quay 90° trong < 2 giây (chỉ số đo `ms` trong Nhật ký RPC).
  - Cài nhiệt độ AC Ngủ 1 = `25°C` → attribute cập nhật.
  - Kéo thanh trượt Bếp điện lên mức `5` → `9` → LED đỏ sáng dần theo PWM.
- **1:15 – 2:15 (Tự động hóa 5 Rule — TC4, TC5, TC6)**:
  - Vặn biến trở `Kitchen Gas` > 60% → Alarm `"Gas bếp cao"` xuất hiện, bếp tự động tắt về mức `0` (R1).
  - Kéo thanh trượt `BME280 Temp` > 30°C → Alarm `"Nhiệt độ khách cao"` & máy lạnh phòng khách tự bật (R2); tăng `DS18B20` > 8°C → Alarm `"Tủ lạnh nóng"` (R3).
  - Nhấn nút `WC1 Motion` → Đèn WC 1 bật ngay lập tức, tua nhanh/chờ 30 giây thấy đèn tự tắt và Web App cập nhật về tắt (R4).
- **2:15 – 3:15 (Kiểm chứng AES-128 & Chèn lỗi UART — TC7, TC8)**:
  - Mở MQTT Explorer / khung AES trên Web App → chỉ rõ `enc_payload` Base64 đổi IV mới mỗi 5 giây và khung giải mã Web Crypto hiển thị đúng JSON cảm biến.
  - Gõ `DEMO_ERR` trên Serial Monitor Wokwi → chỉ log `[ED] Hamming repaired 1 bit` và `[GW] ACK timeout ... attempt 2 PASS`.
- **3:15 – 4:00 (Tổng kết)**: Chuyển qua CoreIoT Dashboard xem biểu đồ lịch sử cảm biến & bảng Alarm, kết thúc video.
