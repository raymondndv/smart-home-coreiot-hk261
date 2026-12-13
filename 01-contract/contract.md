# Contract Kỹ Thuật Dự Án Smart Home CoreIoT (v1.0)

> **Nguồn sự thật duy nhất (Single Source of Truth)** cho tên phòng, mã thiết bị, chân GPIO, cấu trúc frame UART, ECC, AES-128, Telemetry, Attribute, RPC và Rule Chain. Mọi thay đổi phải được cả nhóm thống nhất và cập nhật mục Lịch sử thay đổi.

---

## 1. Kiến trúc tổng quan & Phân chia module code

- **Gateway** và **End Device** chạy trên cùng 1 board **ESP32** trong Wokwi dưới dạng 2 FreeRTOS task riêng biệt, giao tiếp qua **UART1 ↔ UART2 nối chéo** dùng frame + Hamming(7,4) + CRC-8 như hai vi điều khiển độc lập.
- **Tổ chức file trên Wokwi** (mỗi thành viên chỉ sửa file mình phụ trách):
  - `config.h`: Toàn bộ hằng số chân, mã `ROOM`, `DEV`, `CMD`, timeout (do D duy trì theo contract).
  - `frame_ecc.h` / `frame_ecc.cpp`: Thư viện Hamming(7,4), CRC-8, đóng gói & giải mã frame 16 byte (**C**).
  - `crypto_aes.h` / `crypto_aes.cpp`: Thư viện AES-128 CBC + PKCS7 + Base64 (**C**).
  - `gateway.h` / `gateway.cpp`: Wi-Fi, MQTT, RPC, BME280, UART1, ACK/retry, đẩy attribute (**A**).
  - `end_device.h` / `end_device.cpp`: 2× PCA9685, 18 thiết bị, ADC, DS18B20, ngắt nút WC, UART2 (**B**).
  - `sketch.ino`: Khởi tạo `Wire`, `Wire1`, `Serial1`, `Serial2`, hàng đợi FreeRTOS và chạy 2 task.

---

## 2. Mã phòng, mã thiết bị & mã cảm biến

### 2.1. Mã phòng (`ROOM`)

| Mã (`ROOM`) | Tên phòng | Tiền tố Attribute / Telemetry |
| :---: | :--- | :--- |
| `0` | Phòng khách | `living` |
| `1` | Phòng ngủ 1 | `bed1` |
| `2` | Phòng ngủ 2 | `bed2` |
| `3` | Phòng bếp | `kitchen` |
| `4` | WC 1 | `wc1` |
| `5` | WC 2 | `wc2` |

### 2.2. Mã thiết bị điều khiển (`DEV` dùng trong `CMD 0x02` & RPC `setDevice`)

| Mã (`DEV`) | Thiết bị / Chức năng | Phòng áp dụng | Phạm vi `VALUE` |
| :---: | :--- | :--- | :--- |
| `1` | TV (bật/tắt) | `living`, `bed1`, `bed2` | `0` = tắt, `1` = bật |
| `2` | Máy lạnh — nguồn (bật/tắt) | `living`, `bed1`, `bed2` | `0` = tắt, `1` = bật |
| `3` | Quạt (bật/tắt — Servo 0°/90°) | `living`, `bed1`, `bed2` | `0` = tắt (0°), `1` = bật (90°) |
| `4` | Đèn LED 1 (hoặc đèn duy nhất của phòng ngủ) | `living`, `bed1`, `bed2` | `0` = tắt, `1` = bật |
| `5` | Đèn LED 2 | `living` | `0` = tắt, `1` = bật |
| `6` | Bếp điện (tắt / chọn mức công suất) | `kitchen` | `0` = tắt, `1..9` = bật mức 1–9 |
| `7` | Lò nướng — nguồn (bật/tắt) | `kitchen` | `0` = tắt, `1` = bật |
| `8` | Tủ lạnh — nguồn (bật/tắt) | `kitchen` | `0` = tắt, `1` = bật |
| `9` | Đèn WC (bật/tắt) | `wc1`, `wc2` | `0` = tắt, `1` = bật |
| `10` (`0x0A`) | Máy lạnh — cài nhiệt độ (`*_ac_set`) | `living`, `bed1`, `bed2` | `16..30` (°C) |
| `11` (`0x0B`) | Lò nướng — cài nhiệt độ (`kitchen_oven_set`) | `kitchen` | `16..250` (°C) |

> **Lưu ý**:
> - Phòng ngủ (`bed1`, `bed2`) chỉ dùng `DEV = 4`, không dùng `DEV = 5`.
> - Cài nhiệt độ (`DEV = 10`, `DEV = 11`) chỉ cập nhật giá trị nhiệt độ mục tiêu (`*_ac_set`, `kitchen_oven_set`), không tự ý bật/tắt thiết bị.
> - Với bếp điện (`DEV = 6`): khi `VALUE = 0` → đặt `kitchen_stove = 0` và `kitchen_stove_level = 0`; khi `VALUE = 1..9` → đặt `kitchen_stove = 1` và `kitchen_stove_level = VALUE`.

### 2.3. Mã cảm biến UART (`DEV` dùng trong `CMD 0x01`)

| Mã (`DEV`) | Cảm biến | Phòng | Quy ước `VALUE` (1 byte: `0..255`) |
| :---: | :--- | :--- | :--- |
| `0x11` | Độ sáng (Potentiometer) | `bed1`, `bed2` | `0..100` (%) |
| `0x12` | Khí gas (Potentiometer) | `kitchen` | `0..100` (%) |
| `0x13` | Nhiệt độ tủ lạnh (DS18B20) | `kitchen` | `round(temp_C) + 50` (dải `-50..+205°C`, vd `4°C` → `54`) |
| `0x14` | Cảm biến chuyển động (Nút nhấn) | `wc1`, `wc2` | `0` = không có người, `1` = phát hiện nhấn nút |

> **Lưu ý**: Cảm biến `BME280` (nhiệt độ & độ ẩm phòng khách) gắn trực tiếp trên I2C bus 0 của Gateway nên Gateway đọc trực tiếp dạng số thực `float`, **không truyền qua UART**.

---

## 3. Sơ đồ chân ESP32, Bus & Bảng ánh xạ PCA9685

### 3.1. Chân ESP32

| Chức năng | Chân ESP32 | Ghi chú kỹ thuật |
| :--- | :--- | :--- |
| BME280 SDA / SCL *(dự phòng DHT22: GPIO21)* | `GPIO21` / `GPIO22` | I2C bus 0 (`Wire`), Gateway |
| PCA9685 SDA / SCL (Board A `0x40`, Board B `0x41`) | `GPIO18` / `GPIO19` | I2C bus 1 (`Wire1.begin(18, 19)`), End Device |
| DS18B20 DATA | `GPIO4` | 1-Wire, điện trở kéo lên `4.7 kΩ` |
| Potentiometer khí gas bếp | `GPIO34` | ADC1 (chỉ đọc, an toàn khi bật Wi-Fi) |
| Potentiometer độ sáng phòng ngủ 1 | `GPIO35` | ADC1 (chỉ đọc) |
| Potentiometer độ sáng phòng ngủ 2 | `GPIO32` | ADC1 |
| Nút nhấn WC 1 / WC 2 | `GPIO13` / `GPIO14` | `INPUT_PULLUP`, bắt ngắt cạnh xuống (`FALLING`) |
| UART Gateway TX → End Device RX | `GPIO25` → `GPIO16` | `Serial1` TX → `Serial2` RX, `115200 8N1` |
| UART End Device TX → Gateway RX | `GPIO17` → `GPIO26` | `Serial2` TX → `Serial1` RX, `115200 8N1` |

> Không dùng `GPIO6`–`GPIO11` (flash nội) và không dùng các chân ADC2 cho cảm biến analog.

### 3.2. Bảng ánh xạ 18 đầu ra trên 2 board PCA9685

**Board A (địa chỉ I2C `0x40`, cố định tần số `50 Hz` cho cả 16 kênh)**:

| Channel | Phòng | Thiết bị | `DEV` | Linh kiện mô phỏng | Cách điều khiển PWM (12-bit: `0..4095`) |
| :---: | :--- | :--- | :---: | :--- | :--- |
| `0` | `living` | TV | `1` | LED | `0` hoặc `4095` |
| `1` | `living` | Máy lạnh | `2` | LED xanh | `0` hoặc `4095` |
| `2` | `living` | Quạt | `3` | Servo | `0°` (~102 ticks) / `90°` (~307 ticks) |
| `3` | `living` | Đèn 1 | `4` | LED trắng | `0` hoặc `4095` |
| `4` | `living` | Đèn 2 | `5` | LED trắng | `0` hoặc `4095` |
| `5` | `bed1` | Máy lạnh | `2` | LED xanh | `0` hoặc `4095` |
| `6` | `bed1` | Quạt | `3` | Servo | `0°` / `90°` |
| `7` | `bed1` | TV | `1` | LED | `0` hoặc `4095` |
| `8` | `bed1` | Đèn | `4` | LED trắng | `0` hoặc `4095` |
| `9` | `bed2` | Máy lạnh | `2` | LED xanh | `0` hoặc `4095` |
| `10` | `bed2` | Quạt | `3` | Servo | `0°` / `90°` |
| `11` | `bed2` | TV | `1` | LED | `0` hoặc `4095` |
| `12` | `bed2` | Đèn | `4` | LED trắng | `0` hoặc `4095` |
| `13` | `kitchen` | Bếp điện | `6` | LED đỏ | `level * 455` (`0` → `0`, `9` → `4095`), giữ 50 Hz |
| `14` | `kitchen` | Lò nướng | `7` | LED cam | `0` hoặc `4095` |
| `15` | `kitchen` | Tủ lạnh | `8` | LED xanh | `0` hoặc `4095` (mặc định bật = `1` lúc boot) |

**Board B (địa chỉ I2C `0x41`, 2 kênh, tần số `50 Hz` hoặc `1000 Hz`)**:

| Channel | Phòng | Thiết bị | `DEV` | Linh kiện mô phỏng | Cách điều khiển |
| :---: | :--- | :--- | :---: | :--- | :--- |
| `0` | `wc1` | Đèn WC 1 | `9` | LED trắng | `0` hoặc `4095` |
| `1` | `wc2` | Đèn WC 2 | `9` | LED trắng | `0` hoặc `4095` |

---

## 4. Giao thức Frame UART & Mã sửa lỗi ECC

### 4.1. Cấu trúc Frame gốc (9 byte)

```text
SOF | LEN | SEQ | CMD | ROOM | DEV | VALUE | CRC | EOF
```

| Trường | Byte gốc | Giá trị | Ý nghĩa |
| :--- | :---: | :--- | :--- |
| `SOF` | 1 | `0xAA` | Byte bắt đầu frame (bit 7 = `1`), **không** mã hóa Hamming |
| `LEN` | 1 | `0x05` | Số byte dữ liệu (`SEQ`, `CMD`, `ROOM`, `DEV`, `VALUE`), cố định `5` |
| `SEQ` | 1 | `0..255` | Số thứ tự tăng dần; `ACK` phải trả lại đúng `SEQ` của lệnh `CMD 0x02` |
| `CMD` | 1 | `0x01..0x03` | Mã lệnh (xem mục 4.2) |
| `ROOM` | 1 | `0..5` | Mã phòng |
| `DEV` | 1 | xem mục 2.2, 2.3 | Mã thiết bị hoặc cảm biến |
| `VALUE` | 1 | `0..255` | Giá trị hoặc mã kết quả ACK |
| `CRC` | 1 | CRC-8 | Đa thức `0x07`, init `0x00`, tính trên **6 byte**: `LEN, SEQ, CMD, ROOM, DEV, VALUE` |
| `EOF` | 1 | `0xBB` | Byte kết thúc frame (bit 7 = `1`), **không** mã hóa Hamming |

### 4.2. Mã lệnh (`CMD`) & Mã kết quả ACK

| `CMD` | Hướng | Ý nghĩa |
| :---: | :--- | :--- |
| `0x01` | End Device → Gateway | Gửi giá trị cảm biến (định kỳ 5s; riêng nút WC gửi ngay khi có ngắt) |
| `0x02` | Gateway → End Device | Lệnh điều khiển / cài đặt thiết bị |
| `0x03` | End Device → Gateway | ACK xác nhận đã thực thi `CMD 0x02` (trả đúng `SEQ`, `ROOM`, `DEV`) |

- Mã kết quả trong `VALUE` của frame `CMD 0x03`:
  - `0x00`: Thành công.
  - `0x01`: `ROOM` hoặc `DEV` không được hỗ trợ.
  - `0x02`: `VALUE` nằm ngoài khoảng hợp lệ.

### 4.3. Quy tắc mã hóa Hamming(7,4) trên đường truyền (16 byte)

1. `SOF` (`0xAA`) và `EOF` (`0xBB`) giữ nguyên, không mã hóa.
2. **7 byte ở giữa** (`LEN`, `SEQ`, `CMD`, `ROOM`, `DEV`, `VALUE`, `CRC`) lần lượt tách thành 2 nibble: **4 bit cao trước, 4 bit thấp sau**.
3. Mỗi nibble 4 bit được mã hóa bằng **Hamming(7,4)** thành codeword 7 bit, đặt vào 1 byte với **bit 7 luôn bằng `0`** (dải giá trị `0x00..0x7F`).
4. Tổng kích thước frame trên đường truyền cố định **16 byte**: `SOF (1) + 7 × 2 (14) + EOF (1)`.
5. Do `SOF = 0xAA` và `EOF = 0xBB` đều có bit 7 = `1`, chúng **không bao giờ trùng** với 14 byte payload hợp lệ.
6. **Quy tắc giải mã**:
   - Đọc tìm `SOF = 0xAA`, nhận đủ 15 byte tiếp theo, kiểm tra byte cuối là `EOF = 0xBB`.
   - Giải mã Hamming(7,4) cho từng byte (tự sửa nếu lỗi 1 bit trong nibble), ghép lại 7 byte gốc.
   - Kiểm tra `LEN == 0x05` và kiểm tra lại `CRC-8`. Nếu sai CRC → **hủy frame** (bỏ qua, chờ retry).

---

## 5. Giao tiếp CoreIoT: Telemetry, Attributes, RPC & Rules

- **Server**: `app.coreiot.io` (ThingsBoard 4.2.0PE, MQTT port `1883`).
- **Device thực tế trên CoreIoT**: Tên `SmartHome`, Device ID `50756140-d1e2-11f1-9298-f795494fee72`, Access Token đang hoạt động: `jruevjdti9puwspe444g`.
- **Link Wokwi chính thức**: `https://wokwi.com/projects/481898092016650241` (`SmartHome CoreIoT - Nhom 24`).
- **Tài nguyên đã triển khai trên CoreIoT**:
  - **Dashboard 6 phòng**: `SmartHome 24 - 6 Rooms Dashboard` (`630adcf0-eae6-11f1-8cb1-23c5ff51d6f6`, dùng widget biểu đồ `system.charts.basic_timeseries` tương thích TB 4.2.0PE).
  - **Rule Chain 5 luật**: `SmartHome 24 - 5 Rules (R1-R5)` (`4aee87c0-eae6-11f1-8cb1-23c5ff51d6f6`), đã liên kết qua `TbRuleChainInputNode` từ nhánh `Success` của `Save Timeseries` trong `Root Rule Chain` (`f5319470-d1e1-11f1-9298-f795494fee72`).
  - **Customer & User Web App**: Customer `SmartHome Team` (`c4f03410-eae6-11f1-8cb1-23c5ff51d6f6`), Customer User `member@smarthome24.vn` / `SmartHome@123` (ID `aebba950-eaf4-11f1-8cb1-23c5ff51d6f6`, thuộc nhóm `Customer Administrators` với đầy đủ quyền đọc thiết bị, telemetry, attributes, alarm và gửi two-way RPC).
- **Quy tắc trạng thái**: Web App và Dashboard chỉ gửi RPC `setDevice` và đọc attributes, **không tự ghi attributes**. Trạng thái thật chỉ do Gateway cập nhật sau khi nhận ACK từ End Device (và đồng bộ bộ giá trị mặc định ngay khi Gateway khởi động).

### 5.1. Telemetry (`v1/devices/me/telemetry`)

| Khóa | Kiểu | Đơn vị | Nguồn |
| :--- | :--- | :---: | :--- |
| `living_temp` | `float` (1 chữ số thập phân) | °C | BME280 (Gateway) |
| `living_hum` | `float` (1 chữ số thập phân) | % | BME280 (Gateway) |
| `bed1_lux` | `int` (`0..100`) | % | Potentiometer (`GPIO35`) |
| `bed2_lux` | `int` (`0..100`) | % | Potentiometer (`GPIO32`) |
| `kitchen_gas` | `int` (`0..100`) | % | Potentiometer (`GPIO34`) |
| `fridge_temp` | `int` | °C | DS18B20 (`GPIO4`, giải mã `value - 50`) |
| `wc1_motion` | `0` hoặc `1` | — | Nút nhấn (`GPIO13`) |
| `wc2_motion` | `0` hoặc `1` | — | Nút nhấn (`GPIO14`) |
| `enc_payload` | `string` (Base64) | — | Bản tin telemetry mã hóa AES-128 CBC (xem mục 6) |

### 5.2. Attributes (`v1/devices/me/attributes`) — 23 khóa

| Phòng | Danh sách Attribute & Giá trị mặc định lúc boot |
| :--- | :--- |
| `living` | `living_tv` (`0`), `living_ac` (`0`), `living_ac_set` (`25`), `living_fan` (`0`), `living_light1` (`0`), `living_light2` (`0`) |
| `bed1` | `bed1_ac` (`0`), `bed1_ac_set` (`24`), `bed1_fan` (`0`), `bed1_tv` (`0`), `bed1_light` (`0`) |
| `bed2` | `bed2_ac` (`0`), `bed2_ac_set` (`24`), `bed2_fan` (`0`), `bed2_tv` (`0`), `bed2_light` (`0`) |
| `kitchen` | `kitchen_stove` (`0`), `kitchen_stove_level` (`0`), `kitchen_oven` (`0`), `kitchen_oven_set` (`180`), `kitchen_fridge` (`1`) |
| `wc1`, `wc2` | `wc1_light` (`0`), `wc2_light` (`0`) |

### 5.3. RPC duy nhất: `setDevice`

- **Topic nhận**: `v1/devices/me/rpc/request/+`
- **Topic trả lời**: `v1/devices/me/rpc/response/<request_id>`
- **Tham số JSON**: `{"room": 1, "dev": 10, "value": 25}`
- **Phản hồi JSON**:
  - Thành công: `{"ok": true, "room": 1, "dev": 10, "value": 25}`
  - Thất bại: `{"ok": false, "error": "<invalid_param | ack_timeout | device_error | queue_full>"}`
- **Hàng đợi xử lý đồng thời & Đồng bộ Client**:
  - Gateway duy trì **hàng đợi FIFO 16 lệnh (`RPC_QUEUE_SIZE = 16`)** để không làm rơi lệnh khi người dùng bấm liên tiếp nhiều công tắc.
  - Gateway chỉ gọi `publishAllAttributes()` **1 lần duy nhất lúc kết nối MQTT đầu tiên** (không ghi đè lại khi MQTT reconnect) và reset sạch đầu ra sau startup self-test.
  - Client (Web App & Unity 3D App) dùng **polling tuần tự `2.5s`** + `pollSeq` loại bỏ response cũ + khóa giữ trạng thái `holdUntil` (`4s` sau ACK) + `timeout` RPC `12 giây`.

### 5.4. 5 Rule cảnh báo & tự động hóa (`R1`–`R5`)

| Mã | Điều kiện kích hoạt | Hành động | Chống spam / Ghi chú |
| :---: | :--- | :--- | :--- |
| **R1** | `kitchen_gas > 60` | Tạo alarm `"Gas bếp cao"` + gửi RPC `{"room":3,"dev":6,"value":0}` tắt bếp | Chỉ gửi RPC nếu `kitchen_stove == 1` (tránh lặp mỗi 5s) |
| **R2** | `living_temp > 30` | Tạo alarm `"Nhiệt độ khách cao"` + gửi RPC `{"room":0,"dev":2,"value":1}` bật AC | Chỉ gửi RPC nếu `living_ac == 0` (tránh lặp mỗi 5s) |
| **R3** | `fridge_temp > 8` | Tạo alarm `"Tủ lạnh nóng"` | Không gửi RPC |
| **R4** | `wc1_motion == 1` | Gửi RPC `{"room":4,"dev":9,"value":1}`, hẹn **30 giây** gửi `value: 0` | Chỉ quản lý timer ở 1 nơi (Rule Chain; dự phòng ở Gateway) |
| **R5** | `wc2_motion == 1` | Gửi RPC `{"room":5,"dev":9,"value":1}`, hẹn **30 giây** gửi `value: 0` | Giống `R4` |

---

## 6. Mã hóa AES-128 (Phương án B mở rộng — Đã chốt)

- **Thuật toán**: `AES-128`, chế độ `CBC`, padding `PKCS7`, khóa 16 byte thống nhất trong nhóm.
- **IV**: Ngẫu nhiên **16 byte** (`esp_random()` trên ESP32), tạo mới cho **mỗi lần gửi**.
- **Định dạng chuỗi `enc_payload`**: `Base64( IV[16] || Ciphertext )`.
- **Nội dung được mã hóa**: Chuỗi JSON gọn chứa toàn bộ thông số cảm biến chu kỳ hiện tại (ví dụ: `{"t":26.5,"h":65.0,"g":12,"ft":4,"l1":50,"l2":40,"seq":15}`).
- **Cách kiểm chứng**:
  - CoreIoT vẫn đọc trực tiếp các trường telemetry rõ để vẽ biểu đồ và chạy 5 Rule (`R1`–`R5`).
  - Khi bắt gói MQTT, trường `enc_payload` là chuỗi Base64 mã hóa thay đổi mỗi 5 giây.
  - Web App đọc `enc_payload`, tách 16 byte đầu làm IV, giải mã AES-128 CBC bằng khóa 16 byte và hiển thị dữ liệu đã giải mã để đối chiếu.

---

## 7. Thông số thời gian, timeout & retry

| Thông số | Giá trị |
| :--- | :--- |
| Chu kỳ đọc & gửi cảm biến (End Device → Gateway) | `5 giây` (nút WC gửi **ngay lập tức** khi có ngắt) |
| Chu kỳ gửi telemetry (Gateway → CoreIoT) | `5 giây` (nút WC đẩy ngay khi nhận) |
| Thời gian chờ ACK mỗi lần gửi `CMD 0x02` | `1 giây` |
| Số lần gửi lại tối đa khi không có ACK | `3 lần` |
| Thời gian tự tắt đèn WC | `30 giây` |
| Cập nhật attribute sau khi nhận ACK | Ngay lập tức |
| Baud rate UART1 / UART2 | `115200 bps` (`8N1`) |
| MQTT KeepAlive / Socket Timeout (ESP32) | `30 giây` / `10 giây` |
| Chu kỳ polling Client (Web App & Mobile 3D) | `2.5 giây` tuần tự (`holdUntil = 4s`, RPC `timeout = 12s`) |

### 7.1. Ứng dụng Client Mobile 3D (Unity `6000.6.7f1`)
- **Application / Bundle ID**: `com.nhom24.smarthome3d` (`SmartHome 3D CoreIoT`, hướng dọc Portrait).
- **Android `.apk`**: `09-mobile-3d-app/SmartHome24-3D.apk` (`20.91 MB`, IL2CPP ARM64, Android 8.0+ / API 26+, gọi thẳng `https://app.coreiot.io` không cần proxy).
- **iOS `.ipa` CI/CD**: Xcode Project `09-mobile-3d-app/Build-iOS-Xcode/` (IL2CPP, iOS 14.0+, Git LFS 521 file) đẩy lên `https://github.com/raymondndv/SmartHome24-iOS` để GitHub Actions (`macos-15`) tự động build `SmartHome24-3D.ipa` cài qua Sideloadly/AltStore.

---

## 8. Lịch sử thay đổi

| Phiên bản | Ngày | Người sửa | Nội dung thay đổi |
| :---: | :---: | :---: | :--- |
| `v0.1` | 27/10/2026 | D | Bản nháp ban đầu (`Rules.docx`) |
| `v1.0` | 28/11/2026 | Nhóm 24 | Chuyển sang `contract.md`; đổi `EOF=0xBB`, thêm `SEQ` (frame 16 byte), tính CRC cả `LEN`; tách `DEV=10/11` cho nhiệt độ AC/lò; bỏ mã UART cho BME280; thống nhất 5 Rule chống spam & 1 timer đèn WC; chốt phương án AES `enc_payload`; tách module file trên Wokwi |
| `v1.1` | 28/11/2026 | Nhóm 24 | Cập nhật tên thiết bị thực tế trên CoreIoT (`SmartHome`, ID `50756140-d1e2-11f1-9298-f795494fee72`), link Wokwi chính thức (`481898092016650241`), Dashboard/Rule Chain/Customer IDs, tài khoản Customer User `member@smarthome24.vn` và chuẩn widget `system.charts.basic_timeseries` (TB 4.2.0PE) |
| `v1.2` | 29/11/2026 | Nhóm 24 | Nâng cấp hàng đợi FIFO 16 RPC trên Gateway & cơ chế chống giật/hoàn nguyên trạng thái (`pollSeq`, `holdUntil`, `timeout 12s`, `publishAllAttributes` 1 lần); bổ sung đặc tả ứng dụng Mobile 3D Unity 6 (Android `SmartHome24-3D.apk` & iOS CI `SmartHome24-iOS`) |
