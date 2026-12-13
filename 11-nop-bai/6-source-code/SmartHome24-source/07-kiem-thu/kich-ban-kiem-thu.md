# Kịch Bản & Kết Quả Kiểm Thử Hệ Thống Smart Home CoreIoT (Nhóm 24)

## 1. Kết quả Unit Test trên PC (Đã chạy thực tế với `g++` & Python)

### 1.1. Thư viện `03-lib-frame` — Hamming(7,4) + CRC-8 + Frame 16 byte
- Nguồn log thực tế: [`ket-qua-test-frame.txt`](ket-qua-test-frame.txt)

| Hạng mục kiểm thử | Số mẫu thử | Kết quả đạt | Tỷ lệ |
| :--- | :---: | :---: | :---: |
| Giải mã sạch 256 giá trị byte (`0x00..0xFF`) | 256 | 256 | **100%** |
| Chèn lỗi **1 bit** tại mọi vị trí (7 bit × 2 nibble × 256 byte) | 3.584 | 3.584 | **100%** |
| Đảm bảo bit 7 luôn bằng `0` (không trùng `SOF=0xAA` / `EOF=0xBB`) | 256 | 256 | **100%** |
| Chèn lỗi **1 bit** trên 14 byte payload của frame 16 byte | 98 | 98 | **100%** |
| Chèn lỗi **2 bit cùng nibble** (lỗi cụm) → CRC-8 / LEN phát hiện & loại bỏ | 294 | 294 | **100%** |
| Streaming `FrameParser` kèm byte rác đầu/giữa + chèn lỗi 1 bit | 2 frame | 2 frame (1 sửa lỗi) | **100%** |

- **Minh chứng thực tế lỗi của `EOF=0x55` cũ**: Frame mã hóa mẫu `(SEQ=42, CMD=0x02, ROOM=1, DEV=10, VAL=25)` tạo ra chuỗi 16 byte:
  `AA 00 2D 19 52 00 19 00 07 00 52 07 4C 55 78 BB`
  Byte thứ 13 mang giá trị **`0x55`** (là codeword Hamming hợp lệ). Việc đổi `EOF` sang **`0xBB`** đã ngăn chặn hoàn toàn lỗi cắt nhầm frame.

### 1.2. Thư viện `04-lib-crypto` — AES-128-CBC + PKCS7 + Base64
- Nguồn log thực tế: [`ket-qua-test-crypto.txt`](ket-qua-test-crypto.txt)

| Hạng mục kiểm thử | Kết quả |
| :--- | :--- |
| Vector chuẩn **FIPS-197 Appendix B** (mã hóa & giải mã khối 128-bit) | **PASS** |
| Hai IV khác nhau cùng 1 plaintext → tạo 2 chuỗi Base64 khác nhau hoàn toàn | **PASS** |
| Giải mã C/C++ khớp 100% chuỗi JSON gốc | **PASS** |
| **Giải mã chéo bằng Python `PyCryptodome`** (`AES.MODE_CBC` + PKCS7) | **PASS (khớp 100%)** |
| **Giải mã chéo bằng JavaScript Web Crypto API** (`05-web-app/app.js`) | **PASS (khớp 100%)** |
| **Giải mã chéo bằng Unity 6 C# `.NET 8`** (`Aes128Helper.cs` + `MiniJson.cs`) trên gói tin thật từ ESP32 Wokwi (`IV=08d8e199fc1ac8fe85027177230a59cd`) | **PASS (khớp 100%)** |

---

## 2. Bộ 10 Kịch Bản Kiểm Thử Hệ Thống (End-to-End Acceptance Tests)

| Mã | Kịch bản kiểm thử | Thao tác thực hiện | Kết quả mong đợi | Trạng thái |
| :---: | :--- | :--- | :--- | :---: |
| **TC1** | Điều khiển Đèn phòng khách từ CoreIoT / Web App | Gửi RPC `{"room":0,"dev":5,"value":1}` (Living Light 2 ON) | HTTP `200 OK` `{"ok":true}`, Wokwi `SEQ=6 ACK=0x00`, Dashboard cập nhật `Khách Đèn 2 = 1.00` | **PASS (Live)** |
| **TC2** | Cài nhiệt độ Máy lạnh Ngủ 1 | Gửi RPC `{"room":1,"dev":10,"value":25}` | HTTP `200 OK` `{"ok":true}`, Wokwi `SEQ=7 ACK=0x00`, Dashboard cập nhật `Ngủ 1 AC °C = 25.00` | **PASS (Live)** |
| **TC3** | Điều chỉnh PWM Bếp điện (0–9) | Gửi RPC `{"room":3,"dev":6,"value":9}` | HTTP `200 OK` `{"ok":true}`, Wokwi `SEQ=8 ACK=0x00`, LED đỏ sáng PWM mức 9, `kitchen_stove=1, level=9` | **PASS (Live)** |
| **TC4** | Rule **R1** — Gas bếp cao (`> 60%`) | Bật bếp mức 5, vặn potentiometer gas > 60 | Tạo Alarm `"Gas bếp cao"`, tự gửi RPC tắt bếp (`value=0`), chống spam RPC | Đã cấu hình trên CoreIoT |
| **TC5** | Rule **R2** (`> 30°C`) & **R3** (`> 8°C`) | Kéo thanh trượt BME280 trên Wokwi từ `26.5°C` → `35.5°C` | CoreIoT tự tạo Alarm `"Nhiệt độ khách cao"` (`Major`) & tự bắn RPC `room=0,dev=2,val=1` bật AC khách (`SEQ=9 ACK=0x00`); các chu kỳ `35.5°C` sau **không spam RPC** | **PASS (Live)** |
| **TC6** | Rule **R4 / R5** — Nút nhấn WC 30 giây | Nhấn nhả nút WC 1 (`GPIO13`) | End Device gửi ngay `wc1_motion=1`, đèn WC1 sáng; sau 30s tự tắt & `wc1_light=0` | Đã cấu hình trên CoreIoT |
| **TC7** | Kiểm chứng AES-128 trên MQTT & Web App | Đọc `enc_payload` (128B Base64) từ Wokwi & giải mã trên Python + Web App (`http://127.0.0.1:8080`) | IV ngẫu nhiên đổi mỗi 5s; giải mã C++ ↔ Python ↔ Web Crypto API (`"AES-128 Verified"`) khớp 100% JSON | **PASS (Live)** |
| **TC8** | Chèn lỗi bit trên UART1 ↔ UART2 | Boot self-test Wokwi (chèn lỗi 1 bit ở `SEQ=1` và 2 bit cùng nibble ở `SEQ=5`) + Unit Test PC | Lỗi 1 bit tự sửa ngay (`Hamming repaired 1 bit(s)`, `ACK=0x00`); lỗi 2 bit bị CRC-8 loại bỏ & retry lần 2 thành công (`ACK=0x00`) | **PASS (Live)** |
| **TC9** | Bấm **5 thiết bị đồng thời** & theo dõi ổn định 17 giây | Bắn 5 RPC song song (`living_tv`, `living_ac`, `living_fan`, `living_light1`, `bed1_light`) qua CoreIoT xuống Wokwi | 5/5 trả `HTTP 200 OK` (`{"ok":true}`) nhờ FIFO 16 ô; sau 2s và **sau 17s** cả 5/5 giữ nguyên `1`, không tự quay lại trạng thái ban đầu | **PASS (Live)** |
| **TC10** | Biên dịch & đóng gói **Mobile App 3D Unity 6** (Android & iOS) | Biên dịch Roslyn Unity 6 (`6000.6.7f1`), build Android IL2CPP ARM64 & xuất iOS Xcode Project + Git LFS CI | Roslyn **0 lỗi, 0 cảnh báo**; xuất `SmartHome24-3D.apk` (**20.91 MB**, `Succeeded`); xuất `Build-iOS-Xcode` (`Succeeded`) & push 454/454 LFS objects (422 MB) lên GitHub Actions `macos-15` | **PASS** |

---

## 3. Nhật ký bằng chứng kiểm thử Live End-to-End (28/11/2026)

### 3.1. Kết nối Live Wokwi → CoreIoT (Device `SmartHome`, `https://wokwi.com/projects/481898092016650241`)
- Custom Chips khởi tạo sạch: `BME280 (0x76)`, `PCA9685 A (0x40)`, `PCA9685 B (0x41)` ở tốc độ ~99–106% real-time.
- Serial Monitor xác nhận:
  ```text
  [GW] Connecting MQTT to CoreIoT... OK
  [GW] Published all 23 initial attributes to CoreIoT
  [GW] Telemetry MQTT_OK | T=26.5 H=62.0 Gas=0 Fridge=4 Lux=0/0 WC=0/0
  ```

### 3.2. Bằng chứng RPC hai chiều (`twoway`) từ CoreIoT & Web App xuống Wokwi
- **Từ CoreIoT API (`POST /api/plugins/rpc/twoway/50756140-d1e2-11f1-9298-f795494fee72`)**:
  - `TC1` (`room=0, dev=5, val=1`): HTTP `200 OK` → `{"ok":true,"room":0,"dev":5,"value":1}` | Wokwi: `[ED] Exec CMD=0x02 SEQ=6 room=0 dev=5 val=1 -> ACK=0x00` → Dashboard `Khách Đèn 2 = 1.00`.
  - `TC2` (`room=1, dev=10, val=25`): HTTP `200 OK` → `{"ok":true,"room":1,"dev":10,"value":25}` | Wokwi: `[ED] Exec CMD=0x02 SEQ=7 room=1 dev=10 val=25 -> ACK=0x00` → Dashboard `Ngủ 1 AC °C = 25.00`.
  - `TC3` (`room=3, dev=6, val=9`): HTTP `200 OK` → `{"ok":true,"room":3,"dev":6,"value":9}` | Wokwi: `[ED] Exec CMD=0x02 SEQ=8 room=3 dev=6 val=9 -> ACK=0x00` → Dashboard `Bếp điện = 1.00`, `Mức bếp = 9.00`.
- **Trực tiếp từ Web App (`http://127.0.0.1:8080`, đăng nhập Customer User `member@smarthome24.vn`)**:
  - Bật TV phòng khách: `[13:35:20] setDevice(r=0, d=1, v=1) -> {"ok":true,"room":0,"dev":1,"value":1}`
  - Đặt AC phòng khách 25°C: `[13:35:00] setDevice(r=0, d=10, v=25) -> {"ok":true,"room":0,"dev":10,"value":25}`

### 3.3. Bằng chứng Rule R2 (`living_temp > 30°C`) & Bộ lọc chống spam RPC
- Kéo thanh trượt `Living Temp (C)` của `chip-bme280` trên Wokwi từ `26.5°C` → `35.5°C`.
- **Alarm tự động trên CoreIoT**: `2026-11-28 12:08:06 | SmartHome | Nhiệt độ khách cao | Major | Active Unacknowledged` (hiển thị đồng bộ cả trên CoreIoT `/alarms` và panel Alarm của Web App).
- **RPC tự động gửi xuống Wokwi**:
  ```text
  [GW] Telemetry MQTT_OK | T=35.5 H=62.0 Gas=0 Fridge=4 Lux=0/0 WC=0/0
  [GW] RPC setDevice #3: room=0 dev=2 val=1
  [ED] Exec CMD=0x02 SEQ=9 room=0 dev=2 val=1 -> ACK=0x00
  [GW] Attr updated: {"living_ac":1}
  ```
- **Chống spam**: Các gói telemetry `T=35.5°C` tiếp theo mỗi 5 giây **không** gửi lại RPC trùng do `cs_living_ac == 1`.

### 3.4. Bằng chứng giải mã Live AES-128-CBC trên Web App (`Web Crypto API`)
- Panel **Giải mã AES-128-CBC (Trực tiếp)** hiển thị trạng thái **`AES-128 Verified`** trên các gói tin thật liên tục gửi từ Wokwi (`seq: 149 → 151` với IV 16 byte ngẫu nhiên mới ở mỗi chu kỳ):
  - `IV trích xuất`: `5a549cf6e09214b4cf7d3e04e5b2cc77`
  - `Plaintext JSON`: `{"t":35.5,"h":62.0,"g":0,"ft":4,"l1":0,"l2":0,"w1":0,"w2":0,"seq":151}`

### 3.5. Bằng chứng TC9 — Kiểm thử 5 lệnh RPC đồng thời & ổn định 17 giây (Sửa lỗi hoàn nguyên trạng thái)
Sau khi nâng cấp hàng đợi `RPC_QUEUE_SIZE = 16` trong `02-wokwi/gateway.cpp` (đã Save trên Wokwi `481898092016650241`) và polling tuần tự + `holdUntil` trong `05-web-app/app.js`:
```text
=== FIRING 5 CONCURRENT RPCs IN PARALLEL ===
  living_tv      : HTTP 200 (6896ms) -> {"ok":true,"room":0,"dev":1,"value":1}
  living_ac      : HTTP 200 (3856ms) -> {"ok":true,"room":0,"dev":2,"value":1}
  living_fan     : HTTP 200 (7887ms) -> {"ok":true,"room":0,"dev":3,"value":1}
  living_light1  : HTTP 200 (5854ms) -> {"ok":true,"room":0,"dev":4,"value":1}
  bed1_light     : HTTP 200 (4844ms) -> {"ok":true,"room":1,"dev":4,"value":1}
=== AFTER 2s ===  {'living_light1': 1, 'bed1_light': 1, 'living_tv': 1, 'living_ac': 1, 'living_fan': 1}
=== AFTER 17s === {'living_light1': 1, 'bed1_light': 1, 'living_tv': 1, 'living_ac': 1, 'living_fan': 1}
RESULT: 100% PASS — ALL 5 STAYED ON AFTER 17s!
```

### 3.6. Bằng chứng TC10 — Biên dịch Unity 6 Mobile 3D (Android `.apk` & iOS Xcode CI)
- **Roslyn Unity `6000.6.7f1` compile**: `FINAL UNITY 6 ROSLYN COMPILE EXIT: 0` (0 lỗi, 0 cảnh báo).
- **C# AES-128 & MiniJson runtime test** (trên gói tin thật từ ESP32 Wokwi):
  ```text
  C# AES-128 Verified: True | IV=08d8e199fc1ac8fe85027177230a59cd
  C# Plaintext JSON  : {"t":26.5,"h":62.0,"g":0,"ft":4,"l1":0,"l2":0,"w1":0,"w2":0,"seq":1}
  ```
- **Android APK Build**: `09-mobile-3d-app/SmartHome24-3D.apk` (**20.91 MB**, IL2CPP ARM64, `Succeeded`, exit `0`).
- **iOS Xcode Export & GitHub Actions Push**: `09-mobile-3d-app/Build-iOS-Xcode` (`Succeeded`, exit `0`), Git LFS `454/454` objects (**422 MB**) pushed thành công lên `https://github.com/raymondndv/SmartHome24-iOS` kích hoạt workflow `macos-15` đóng gói `SmartHome24-3D.ipa`.

