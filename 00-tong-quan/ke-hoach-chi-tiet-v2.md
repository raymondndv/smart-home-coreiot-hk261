# Kế Hoạch Chi Tiết Đồ Án Smart Home IoT (Bản Điều Chỉnh v2.0)

> Tài liệu này cập nhật và khắc phục các điểm mâu thuẫn, rủi ro phần cứng Wokwi, giao thức UART, logic Rule Chain và tích hợp AES-128 từ bản kế hoạch ban đầu. Mọi đặc tả kỹ thuật chi tiết tuân theo nguồn sự thật duy nhất tại [`01-contract/contract.md`](../01-contract/contract.md).

---

## 1. Tổng quan dự án

- **Tên đề tài**: Hệ thống nhà thông minh IoT mô phỏng gồm Gateway ESP32, thiết bị đầu cuối (End Device), nền tảng CoreIoT và ứng dụng điều khiển Web App (BTL Hệ thống nhúng — Nhóm 24).
- **Trạng thái hiện tại**: **ĐÃ HOÀN THÀNH TOÀN BỘ & KIỂM THỬ LIVE END-TO-END (28/11/2026)**
  - **Link Wokwi cố định (Public, đã lưu 16 file)**: https://wokwi.com/projects/481898092016650241
  - **CoreIoT Device**: `SmartHome` (`50756140-d1e2-11f1-9298-f795494fee72`, trạng thái `Active`)
  - **CoreIoT Dashboard 6 phòng**: https://app.coreiot.io/dashboards/all/630adcf0-eae6-11f1-8cb1-23c5ff51d6f6
  - **CoreIoT Rule Chain (5 luật R1–R5)**: `SmartHome 24 - 5 Rules (R1-R5)` (`4aee87c0-eae6-11f1-8cb1-23c5ff51d6f6`, đã nối vào `Root Rule Chain`)
  - **CoreIoT Customer & Tài khoản Web App**: Customer `SmartHome Team` (`c4f03410-eae6-11f1-8cb1-23c5ff51d6f6`), tài khoản Customer User `member@smarthome24.vn` / `SmartHome@123` (nhóm `Customer Administrators`, đã kích hoạt & cấp đủ quyền RPC).
  - **Web App cục bộ**: Chạy bằng `python 05-web-app/server.py` → mở `http://127.0.0.1:8080`.
- **Mục tiêu kỹ thuật**:
  1. **Gateway ESP32**: Kết nối Wi-Fi/MQTT (và HTTP dự phòng) tới CoreIoT, đọc cảm biến phòng khách, giao tiếp với End Device qua UART có đóng khung frame + sửa lỗi Hamming(7,4) + CRC-8, và mã hóa dữ liệu AES-128 CBC.
  2. **End Device (task FreeRTOS riêng trên cùng mạch ESP32 trong Wokwi)**: Đọc cảm biến môi trường/nút nhấn và điều khiển **18 đầu ra** (15 LED + 3 Servo) qua 2 mạch mở rộng **PCA9685**.
  3. **CoreIoT (`app.coreiot.io`)**: Quản lý 1 thiết bị `SmartHome`, lưu telemetry & attributes, hiển thị Dashboard theo 6 phòng, chạy **5 Rule cảnh báo & tự động hóa (`R1`–`R5`)**, và gửi lệnh điều khiển qua RPC `setDevice`.
  4. **Client Web App**: Đăng nhập tài khoản Customer, hiển thị trạng thái & cảm biến 6 phòng theo thời gian thực, điều khiển thiết bị qua RPC `setDevice`, hiển thị cảnh báo và xác thực giải mã gói tin AES-128.
- **Công cụ làm việc**:

| Ký hiệu | Nơi làm việc | Nội dung |
| :--- | :--- | :--- |
| `[W]` | Wokwi (`wokwi.com`) | Firmware ESP32 (tách module `.h`/`.cpp`), `diagram.json`, Custom Chips |
| `[C]` | CoreIoT (`app.coreiot.io`) | Device `SmartHome-01`, Customer, Attributes, RPC, Dashboard, Rule Chain |
| `[P]` | PC cá nhân | Unit test thư viện `frame_ecc` và `crypto_aes`, phát triển Web App |
| `[A]` | Web App | Giao diện điều khiển 6 phòng + giải mã kiểm chứng AES-128 |
| `[D]` | Google Drive / Thư mục nhóm | Tài liệu, `contract.md`, bản sao code theo ngày, kết quả test, báo cáo |

---

## 2. Các điều chỉnh kỹ thuật quan trọng trước khi triển khai

1. **Giải quyết rủi ro linh kiện Wokwi (`PCA9685` & `BME280`)**:
   - Wokwi không có linh kiện tích hợp sẵn (native) cho `PCA9685` và `BME280`. Bắt buộc chạy **POC ngay Tuần 1** để tích hợp Custom Chip cộng đồng (`pca9685.chip.json/.c` và `bme280.chip.json/.c`) cùng kết nối loopback UART1 ↔ UART2.
   - **Phương án dự phòng (chốt cuối Tuần 1)**: Nếu Custom Chip `BME280` gặp lỗi, chuyển sang cảm biến `DHT22` (native Wokwi) cho phòng khách — vẫn đủ `living_temp` và `living_hum` kiểu `float`.
   - **Cố định tần số PWM PCA9685 Board A (`0x40`) ở 50 Hz**: Vì Board A dùng chung cho 3 Servo và 13 LED, tuyệt đối không thay đổi tần số PWM của Board A khi điều khiển công suất bếp điện (chỉ thay đổi duty cycle `0..4095`).
2. **Hoàn thiện giao thức UART + ECC (`03-lib-frame`)**:
   - Đổi `EOF` từ `0x55` sang **`0xBB`** (bit 7 = 1) để **không bao giờ trùng** với codeword Hamming(7,4) (`0x00..0x7F`, bit 7 luôn bằng 0).
   - Thêm 1 byte **`SEQ`** (0–255) để ghép chính xác gói lệnh `CMD 0x02` với gói `ACK CMD 0x03`, tránh nhầm ACK khi retry. Tổng độ dài frame trên đường truyền là **16 byte**.
   - Tính `CRC-8` (đa thức `0x07`) phủ toàn bộ từ `LEN` đến `VALUE`.
   - Tách hàng đợi nhận UART tại Gateway: gói cảm biến (`CMD 0x01`) và gói `ACK` (`CMD 0x03`) được phân luồng riêng, không để gói cảm biến xen ngang làm lỗi timeout ACK.
3. **Tách rõ lệnh Bật/Tắt và Cài đặt nhiệt độ**:
   - Máy lạnh (`DEV=2` bật/tắt `0/1`; **`DEV=10`** cài nhiệt độ `16..30°C`).
   - Lò nướng (`DEV=7` bật/tắt `0/1`; **`DEV=11`** cài nhiệt độ `16..250°C`).
   - Bếp điện (`DEV=6` nhận `0..9`: `0` = tắt bếp, `1..9` = bật bếp ở mức công suất tương ứng).
   - BME280 nằm trực tiếp trên Gateway (`GPIO21/22`) nên Gateway đọc thẳng giá trị `float`, không đi qua frame UART.
4. **Thống nhất luồng điều khiển Đèn WC & chống Spam Rule**:
   - **Đèn WC (`R4`, `R5`)**: Chỉ có **1 nơi duy nhất** quản lý hẹn tắt 30 giây. Phương án chính: End Device bắt ngắt nút nhấn WC → gửi **ngay lập tức** `CMD 0x01 (DEV=0x14, VALUE=1)` lên Gateway → CoreIoT Rule `R4`/`R5` gửi RPC bật đèn và hẹn tắt sau 30 giây. *(Dự phòng nếu Rule Chain khó làm resettable timer: chuyển bộ đếm 30 giây về Gateway và cập nhật thẳng attribute lên CoreIoT).*
   - **Chống spam RPC (`R1`, `R2`)**: Chỉ gửi lệnh tắt bếp khi bếp đang bật (`kitchen_stove == 1`) và chỉ gửi lệnh bật máy lạnh khi máy lạnh đang tắt (`living_ac == 0`), tránh gửi RPC lặp mỗi 5 giây.
   - **Đồng bộ khi khởi động**: Gateway tự gửi bộ attribute trạng thái mặc định của toàn bộ 18 thiết bị ngay khi kết nối MQTT thành công.
5. **Chốt cơ chế AES-128 tương thích 100% với Dashboard, Rule & Web App (Phương án B mở rộng)**:
   - Payload telemetry gửi lên CoreIoT bao gồm các trường cảm biến dạng rõ (để Dashboard vẽ biểu đồ và 5 Rule hoạt động bình thường) **kèm theo trường `enc_payload`** chứa chuỗi `Base64(IV || AES-128-CBC-PKCS7(json_goc))` với IV ngẫu nhiên 16 byte đổi mới mỗi lần gửi.
   - Khi bắt gói MQTT, thấy rõ trường `enc_payload` thay đổi liên tục mỗi chu kỳ; đồng thời **Web App giải mã trực tiếp `enc_payload`** để kiểm chứng dữ liệu khớp 100% giữa ESP32 và Client App.
6. **Tách module code trong Wokwi (không ghi đè khi làm việc nhóm không dùng Git)**:
   - Thay vì A và B sửa chung 1 file `sketch.ino`, project Wokwi được tách thành các tab độc lập:
     - `config.h`: Hằng số chân, mã phòng/thiết bị, timing (D quản lý theo `contract.md`).
     - `frame_ecc.h` / `frame_ecc.cpp`: **C phụ trách**.
     - `crypto_aes.h` / `crypto_aes.cpp`: **C phụ trách**.
     - `gateway.h` / `gateway.cpp`: **A phụ trách**.
     - `end_device.h` / `end_device.cpp`: **B phụ trách**.
     - `sketch.ino`: Chỉ khởi tạo bus, queue và chạy 2 FreeRTOS task (`gateway_task`, `end_device_task`).

---

## 3. Mặt bằng, thiết bị & luồng dữ liệu

### 3.1. Ánh xạ 6 phòng — 18 đầu ra (15 LED + 3 Servo) & 7 đầu vào

| Phòng (`ROOM`) | Thiết bị / Cảm biến | Linh kiện Wokwi | Kênh / Chân | Attribute / Telemetry CoreIoT |
| :--- | :--- | :--- | :--- | :--- |
| **Khách** (`0` - `living`) | TV | LED | PCA A - CH0 | `living_tv` |
| | Máy lạnh | LED xanh | PCA A - CH1 | `living_ac`, `living_ac_set` |
| | Quạt | Servo (50Hz) | PCA A - CH2 | `living_fan` |
| | Đèn LED 1 | LED trắng | PCA A - CH3 | `living_light1` |
| | Đèn LED 2 | LED trắng | PCA A - CH4 | `living_light2` |
| | Nhiệt độ, độ ẩm | BME280 *(hoặc DHT22)* | I2C0 (`GPIO21/22`) | `living_temp`, `living_hum` |
| **Ngủ 1** (`1` - `bed1`) | Máy lạnh | LED xanh | PCA A - CH5 | `bed1_ac`, `bed1_ac_set` |
| | Quạt | Servo (50Hz) | PCA A - CH6 | `bed1_fan` |
| | TV | LED | PCA A - CH7 | `bed1_tv` |
| | Đèn LED | LED trắng | PCA A - CH8 | `bed1_light` |
| | Mức sáng | Potentiometer | ADC1 (`GPIO35`) | `bed1_lux` |
| **Ngủ 2** (`2` - `bed2`) | Máy lạnh | LED xanh | PCA A - CH9 | `bed2_ac`, `bed2_ac_set` |
| | Quạt | Servo (50Hz) | PCA A - CH10 | `bed2_fan` |
| | TV | LED | PCA A - CH11 | `bed2_tv` |
| | Đèn LED | LED trắng | PCA A - CH12 | `bed2_light` |
| | Mức sáng | Potentiometer | ADC1 (`GPIO32`) | `bed2_lux` |
| **Bếp** (`3` - `kitchen`) | Bếp điện | LED đỏ (PWM 0–9) | PCA A - CH13 | `kitchen_stove`, `kitchen_stove_level` |
| | Lò nướng | LED cam | PCA A - CH14 | `kitchen_oven`, `kitchen_oven_set` |
| | Tủ lạnh | LED xanh + DS18B20 | PCA A - CH15, `GPIO4` | `kitchen_fridge`, `fridge_temp` |
| | Khí gas | Potentiometer | ADC1 (`GPIO34`) | `kitchen_gas` |
| **WC 1** (`4` - `wc1`) | Đèn WC + Người | LED trắng + Nút nhấn | PCA B - CH0, `GPIO13` | `wc1_light`, `wc1_motion` |
| **WC 2** (`5` - `wc2`) | Đèn WC + Người | LED trắng + Nút nhấn | PCA B - CH1, `GPIO14` | `wc2_light`, `wc2_motion` |

### 3.2. Luồng dữ liệu chính
- **Luồng báo cáo cảm biến**:
  1. End Device đọc 3 Potentiometer + DS18B20 định kỳ mỗi **5 giây**; nút nhấn WC1/WC2 dùng **ngắt GPIO (latch cờ)** và gửi **ngay lập tức** khi có người bấm.
  2. End Device đóng gói frame `CMD 0x01` (16 byte Hamming(7,4) + CRC-8) gửi qua UART2 (`GPIO17 → GPIO26`).
  3. Gateway giải mã frame trên UART1, đọc thêm `living_temp` & `living_hum` từ BME280, đóng gói JSON telemetry kèm trường `enc_payload` (mã hóa AES-128 CBC + Base64) và publish lên CoreIoT (`v1/devices/me/telemetry`).
- **Luồng điều khiển thiết bị**:
  1. Người dùng thao tác trên Web App hoặc Dashboard CoreIoT → gửi RPC `twoway` tên `setDevice` với `{"room": ..., "dev": ..., "value": ...}`.
  2. Gateway kiểm tra hợp lệ → đóng frame `CMD 0x02` (kèm `SEQ`) gửi xuống UART1 (`GPIO25 → GPIO16`).
  3. End Device thực thi trên PCA9685 (hoặc lưu setpoint với `DEV=10/11`) → gửi trả `ACK` (`CMD 0x03`, đúng `SEQ` + mã trạng thái).
  4. Gateway nhận `ACK` (timeout 1 giây, tối đa 3 lần thử) → cập nhật ngay attribute thật lên CoreIoT (`v1/devices/me/attributes`) và trả kết quả cho RPC.

---

## 4. Phân công chi tiết 4 thành viên

### Thành viên A — Gateway ESP32 `[W] [C]`
- **File sở hữu**: `gateway.h`, `gateway.cpp` (phối hợp `sketch.ino` và BME280 trong `diagram.json`).
- **Công việc chính**:
  1. Phối hợp B chạy POC Tuần 1: test `BME280` (hoặc `DHT22` dự phòng) trên `Wire` (`GPIO21/22`) và loopback `UART1 ↔ UART2`.
  2. Kết nối Wi-Fi `Wokwi-GUEST`, kết nối MQTT tới `app.coreiot.io:1883`, tự động reconnect khi mất kết nối, gửi bộ attribute khởi tạo khi boot.
  3. Subscribe RPC `v1/devices/me/rpc/request/+`, kiểm tra phạm vi `(room, dev, value)`, phản hồi `v1/devices/me/rpc/response/<req_id>`.
  4. Cấu hình UART1 (`TX=25, RX=26, 115200`), xây dựng bộ đệm/hàng đợi tách biệt frame `CMD 0x01` và `CMD 0x03`, cơ chế chờ ACK khớp `SEQ` (timeout 1s, retry tối đa 3 lần).
  5. Tích hợp `frame_ecc` và `crypto_aes` từ C: giải mã telemetry từ End Device, tạo trường `enc_payload` (AES-128 CBC + IV ngẫu nhiên + Base64) trước khi publish telemetry (hỗ trợ thêm 1 hàm gửi HTTP dự phòng nếu cần).
  6. Cập nhật đúng attribute trạng thái lên CoreIoT ngay sau khi nhận ACK thành công.
- **Tiêu chí hoàn thành**: Dữ liệu thật từ cảm biến + `enc_payload` lên CoreIoT ổn định; gửi RPC từ CoreIoT xuống End Device nhận ACK và cập nhật attribute trong < 2 giây.

### Thành viên B — End Device trên ESP32 `[W]`
- **File sở hữu**: `end_device.h`, `end_device.cpp`, `diagram.json`, các file Custom Chip Wokwi.
- **Công việc chính**:
  1. **POC Tuần 1 (ưu tiên cao nhất)**: Tích hợp 2 Custom Chip `PCA9685` (`0x40`, `0x41`) trên `Wire1` (`GPIO18/19`), test bật LED + quay Servo 0°/90° và đổi địa chỉ `0x41`.
  2. Hoàn thiện sơ đồ `diagram.json`: đủ 2 PCA9685, 15 LED đúng màu, 3 Servo, 3 Potentiometer (`GPIO34/35/32`), DS18B20 (`GPIO4` + điện trở kéo lên 4.7kΩ), 2 nút nhấn WC (`GPIO13/14`), nối dây chéo UART1↔UART2.
  3. Viết driver PCA9685: cố định Board A 50 Hz; hàm `applyDevice(room, dev, value)` điều khiển bật/tắt LED, xoay Servo (0° tắt / 90° bật), PWM bếp điện 0–9 (`level * 455`), lưu setpoint AC (`DEV=10`) & lò nướng (`DEV=11`).
  4. Đọc 3 Potentiometer qua ADC1 (quy đổi `0..100%`), đọc DS18B20 bằng `OneWire` + `DallasTemperature` (mã hóa `round(temp + 50)`).
  5. Bắt ngắt GPIO (debounce + latch cờ) cho nút WC1/WC2 để gửi sự kiện `wc1_motion = 1` / `wc2_motion = 1` ngay lập tức (không bị bỏ sót giữa chu kỳ 5 giây).
  6. Cấu hình UART2 (`TX=17, RX=16, 115200`), tích hợp `frame_ecc` từ C: nhận `CMD 0x02` → thực thi → gửi `ACK CMD 0x03` (đúng `SEQ`); gửi định kỳ `CMD 0x01` mỗi 5 giây.
- **Tiêu chí hoàn thành**: Chạy bài test tự động bật/tắt đủ 18 đầu ra không lỗi; các cảm biến và nút WC gửi đúng frame lên Gateway.

### Thành viên C — Thư viện Frame/ECC, AES-128 & Kiểm thử lỗi `[P]`
- **File sở hữu**: `03-lib-frame/` (`frame_ecc.h`, `frame_ecc.cpp`), `04-lib-crypto/` (`crypto_aes.h`, `crypto_aes.cpp`), bộ test PC + kết quả trong `07-kiem-thu/`.
- **Công việc chính**:
  1. **Cuối Tuần 1**: Ban hành sớm header API (`frame_ecc.h`, `crypto_aes.h`) để A và B code song song.
  2. **Tuần 2**: Hoàn thiện thư viện `frame_ecc` (chuẩn C/C++ tương thích cả GCC trên PC và Arduino/ESP32 trên Wokwi):
     - Hamming(7,4) encode/decode cho từng nibble (bit 7 luôn bằng 0), có hàm trả về số bit đã sửa.
     - CRC-8 (đa thức `0x07`, init `0x00`) tính trên `LEN, SEQ, CMD, ROOM, DEV, VALUE`.
     - Đóng gói/tách frame cố định **16 byte** (`SOF=0xAA`, `EOF=0xBB`).
  3. Viết bộ unit test PC: test toàn bộ 256 giá trị byte, **chèn lỗi 1 bit** ở mọi vị trí trong 12/14 byte payload (xác nhận sửa đúng 100%), **chèn lỗi 2–3 bit** (xác nhận CRC phát hiện và loại bỏ frame), lưu bảng số liệu vào `07-kiem-thu/`.
  4. **Tuần 3**: Hoàn thiện thư viện `crypto_aes` (AES-128 CBC + PKCS7 + IV ngẫu nhiên 16 byte + Base64, dùng `mbedTLS` cho ESP32 hoặc `tiny-AES-c` dùng chung cả PC & ESP32).
  5. Test tương thích chéo: chuỗi mã hóa sinh ra bởi C/ESP32 phải được **giải mã khớp 100% bởi JavaScript** trên Web App của D.
  6. Viết hướng dẫn ngắn (`README.txt`) và hỗ trợ A, B, D khi tích hợp.
- **Tiêu chí hoàn thành**: 100% unit test pass trên PC; A và B copy vào Wokwi biên dịch sạch không cảnh báo; Web App giải mã khớp bản tin từ ESP32.

### Thành viên D — Trưởng nhóm: Contract, CoreIoT, Web App & Báo cáo `[C] [A] [D]`
- **File sở hữu**: `01-contract/contract.md`, `config.h`, `05-web-app/`, `06-coreiot/`, `08-bao-cao/`.
- **Công việc chính**:
  1. **Tuần 1**:
     - Thống nhất và khóa bản `01-contract/contract.md` v1.0.
     - Tạo Customer `SmartHome Team`, tạo tài khoản user cho A, B, C, **gán (Assign) device `SmartHome-01` cho Customer** để Customer gọi được RPC không bị lỗi `403`.
     - **Test CORS từ trình duyệt** gọi API login, đọc attribute và gửi RPC `twoway` lên `app.coreiot.io` → chốt Web App chạy thuần frontend hay kèm proxy local nhỏ (Node/Vite).
  2. **Tuần 3–4**:
     - Tạo đủ 23 attribute trạng thái và cấu hình **Dashboard 6 phòng** trên CoreIoT (công tắc, slider bếp 0–9, ô nhập nhiệt độ AC/lò, biểu đồ cảm biến, bảng Alarm).
     - Cấu hình **5 Rule (`R1`–`R5`)** trên Rule Chain kèm bộ lọc chống spam RPC (`R1`, `R2`) và hẹn tắt đèn WC 30 giây (`R4`, `R5`).
  3. **Tuần 5–6**:
     - Phát triển **Web App (`05-web-app/`)**: trang đăng nhập Customer, giao diện tổng quan 6 phòng, bật/tắt & điều chỉnh thiết bị qua RPC `twoway` (độ trễ < 2 giây), cập nhật cảm biến & alarm theo thời gian thực (WebSocket hoặc poll 1.5s), và khung hiển thị **giải mã AES-128** từ `enc_payload`.
  4. **Tuần 7–8**: Điều phối kiểm thử tổng thể, quay video demo 3–5 phút, tổng hợp báo cáo & slide trong `08-bao-cao/`.
- **Tiêu chí hoàn thành**: Điều khiển từ Web App làm đổi trạng thái LED/Servo trên Wokwi trong vòng 2 giây; 5 Rule chạy đúng không spam; Web App giải mã thành công `enc_payload`.

---

## 5. Lịch triển khai 8 tuần (Điều chỉnh theo nguyên tắc triệt tiêu rủi ro sớm)

| Tuần | Mục tiêu & Việc chính | Phụ trách | Mốc bàn giao (Milestone) |
| :---: | :--- | :---: | :--- |
| **1** | Chốt `contract.md` v1.0; Customer + gán device + **test CORS**; **POC Wokwi** (2× PCA9685 + BME280/DHT22 + UART loopback); C ban hành header API | **Cả nhóm** | Xác nhận Wokwi & CORS chạy thông suốt; khóa `contract.md` |
| **2** | A: BME280 thật + RPC parse + initial attributes; B: `diagram.json` đầy đủ + driver 18 đầu ra; C: xong `frame_ecc` + unit test lỗi 1-bit/2-bit | **A, B, C** | 18 đầu ra test độc lập OK; dữ liệu BME280 lên CoreIoT; `frame_ecc` pass 100% |
| **3** | C: xong `crypto_aes` + test chéo với JS; A & B: ghép `frame_ecc` và nối hoàn chỉnh UART1 ↔ UART2 (queue tách biệt + ACK/retry + ngắt WC); D: tạo Dashboard 6 phòng | **Cả nhóm** | 6 phòng gửi cảm biến & nhận lệnh qua UART có ACK chính xác |
| **4** | Khép kín luồng **Dashboard CoreIoT ↔ Gateway ↔ End Device**; D: dựng xong 5 Rule (`R1`–`R5`) có chống spam RPC | **A, B, D** | **Mốc giữa kỳ**: Điều khiển đủ 18 thiết bị từ CoreIoT; 5 Rule tự động chạy |
| **5** | A & C: tích hợp `crypto_aes` gửi `enc_payload` lên MQTT; D: dựng khung Web App (đăng nhập, đọc trạng thái, gửi RPC `setDevice`, giải mã AES) | **A, C, D** | Bắt gói MQTT thấy `enc_payload` đổi IV mỗi lần; Web App bật/tắt được thiết bị |
| **6** | Hoàn thiện UI Web App (6 phòng, alarm, real-time); chạy thử nghiệm **chèn lỗi 1 bit & nhiều bit** trên UART lưu log/bảng số liệu | **Cả nhóm** | Toàn bộ tính năng hoàn chỉnh; có bộ số liệu kiểm thử ECC & AES |
| **7** | **Đóng băng tính năng (Feature Freeze)** & Kiểm thử tích hợp toàn hệ thống theo đủ 8 kịch bản test; sửa lỗi phát sinh | **Cả nhóm** | 8/8 kịch bản test đạt tiêu chí (< 2 giây, không lỗi đồng bộ) |
| **8** | Quay video demo 3–5 phút, hoàn thiện báo cáo & slide bảo vệ trong `08-bao-cao/` | **Cả nhóm** | Hoàn tất hồ sơ nộp đồ án |

> **Phương án giảm tải nếu trễ tiến độ**: Ưu tiên tuyệt đối đường xương sống `Cảm biến → UART(Hamming) → Gateway → CoreIoT → Dashboard/Web App → RPC → 18 đầu ra`. Nếu Rule hẹn tắt 30s trên CoreIoT phức tạp, chuyển bộ đếm 30s đèn WC về Gateway. Nếu Custom Chip `BME280` lỗi, thay bằng `DHT22` native.

---

## 6. Kịch bản kiểm thử chấp nhận (10 Test Cases)

| STT | Kịch bản kiểm thử | Kết quả mong đợi |
| :---: | :--- | :--- |
| **TC1** | Bật/tắt đèn phòng khách (`living_light1`) từ Web App | LED trắng tương ứng trên Wokwi đổi trạng thái và Web App cập nhật trong **≤ 2 giây** |
| **TC2** | Đặt nhiệt độ máy lạnh ngủ 1 = `25°C` (`DEV=10`) và bật AC (`DEV=2`) | Attribute `bed1_ac_set = 25`, `bed1_ac = 1`, LED xanh sáng; tắt AC vẫn giữ `bed1_ac_set = 25` |
| **TC3** | Kéo thanh trượt bếp điện mức `0 → 5 → 9` trên Web App | LED đỏ thay đổi độ sáng PWM tương ứng; `kitchen_stove = 1`, `kitchen_stove_level` khớp |
| **TC4** | Vặn potentiometer khí gas bếp > 60 khi bếp đang bật | Rule `R1` tạo alarm `"Gas bếp cao"`, gửi RPC tắt bếp (`level=0`), không spam RPC lặp lại |
| **TC5** | Tăng nhiệt độ phòng khách > 30°C (khi AC đang tắt) & tủ lạnh > 8°C | Rule `R2` bật AC khách + alarm `"Nhiệt độ khách cao"`; Rule `R3` tạo alarm `"Tủ lạnh nóng"` |
| **TC6** | Nhấn nút WC 1 (thả ngay) | Đèn WC 1 sáng ngay; sau **30 giây** không bấm thêm thì tự tắt và `wc1_light` về `0` trên Web App |
| **TC7** | Bắt gói MQTT bằng `mosquitto_sub` / MQTT Explorer & xem Web App | Thấy `enc_payload` dạng Base64 thay đổi mỗi 5s (IV mới); Web App giải mã khớp 100% với telemetry gốc |
| **TC8** | Chèn lỗi **1 bit** và **2–3 bit** vào frame UART 16 byte | Lỗi 1 bit được Hamming(7,4) tự sửa đúng; lỗi nhiều bit bị CRC-8 loại bỏ và cơ chế retry gửi lại thành công |
| **TC9** | Bấm bật/tắt **5 thiết bị đồng thời** & theo dõi ổn định 17 giây | Cả 5/5 lệnh RPC đều nhận `{"ok":true}` qua hàng đợi FIFO 16 ô; sau 17s không thiết bị nào tự hoàn nguyên |
| **TC10** | Build & kiểm chứng **Mobile App 3D Unity 6** (Android `.apk` & iOS `.ipa`) | Biên dịch Roslyn 0 lỗi/0 cảnh báo, giải mã AES-128 C# khớp 100%, xuất `SmartHome24-3D.apk` (20.91 MB) & đẩy `Build-iOS-Xcode` lên GitHub Actions `macos-15` |

---

## 7. Tổng kết chi tiết các hạng mục đã hoàn thành (Cập nhật 29/11/2026)

| Thư mục / Hạng mục | Sản phẩm đã bàn giao | Trạng thái & Minh chứng thực tế |
| :--- | :--- | :--- |
| **`00-tong-quan/`** | `ke-hoach-chi-tiet-v2.md`, `update_wokwi_link.py`, `Ke-hoach-chi-tiet-goc-backup.docx` + cập nhật file Word gốc | **HOÀN THÀNH** — Đã gắn link Wokwi `https://wokwi.com/projects/481898092016650241` vào `Kế hoạch chi tiết đồ án Smart Home.docx` |
| **`01-contract/`** | `contract.md` (v1.2) | **HOÀN THÀNH** — Khóa toàn bộ mã phòng/thiết bị (`DEV 1..11`), cảm biến, chân ESP32, PCA9685, Frame 16 byte (`EOF=0xBB`, `SEQ`), hàng đợi FIFO 16 RPC, AES `enc_payload`, 5 Rule & thông số Mobile App 3D |
| **`02-wokwi/`** | 16 file firmware + 2 Custom Chips (`pca9685.chip.c/.json`, `bme280.chip.c/.json`) + `diagram.json` (29 linh kiện, 71 dây nối) + `upload-len-wokwi/` + `SmartHome24-Wokwi-Bundle.zip` | **HOÀN THÀNH & CHẠY LIVE** — Biên dịch 0 lỗi trên Wokwi (~100% real-time), `MQTT_OK`, đã nâng cấp **hàng đợi FIFO 16 RPC (`RPC_QUEUE_SIZE = 16`)**, reset sạch đầu ra sau self-test & chỉ đẩy `publishAllAttributes()` 1 lần lúc boot |
| **`03-lib-frame/`** | `frame_ecc.h`, `frame_ecc.cpp`, `test_frame_ecc.cpp`, `test_frame_ecc.exe`, `README.txt` | **HOÀN THÀNH & PASS 100%** — Sửa 3584/3584 lỗi 1-bit byte, 98/98 lỗi 1-bit frame, CRC-8 chặn 294/294 lỗi 2-bit cùng nibble |
| **`04-lib-crypto/`** | `crypto_aes.h`, `crypto_aes.cpp`, `test_crypto_aes.cpp`, `test_crypto_aes.exe`, `README.txt` | **HOÀN THÀNH & PASS 100%** — Đạt chuẩn FIPS-197; kiểm chứng giải mã chéo **4 chiều: C++/ESP32 ↔ Python ↔ JS Web Crypto ↔ Unity C# (.NET)** khớp 100% |
| **`05-web-app/`** | `index.html`, `styles.css`, `app.js`, `server.py` (proxy tránh CORS), `README.txt` | **HOÀN THÀNH & VERIFIED LIVE** — Đăng nhập `member@smarthome24.vn` / `SmartHome@123` (kèm dán JWT & Demo Offline), polling tuần tự `2.5s` + `pollSeq` + `holdUntil` chống lật công tắc, RPC `timeout 12s`, giải mã AES live (`AES-128 Verified`) |
| **`06-coreiot/`** | `dashboard_smarthome24.json`, `rulechain_smarthome24.json`, `setup_coreiot.py`, `inspect_coreiot.py`, `README.txt` | **HOÀN THÀNH & ĐÃ DEPLOY LIVE** — Dashboard 6 phòng (`system.charts.basic_timeseries`), 5 Rule nối vào Root Rule Chain, Customer `SmartHome Team` + user `member@smarthome24.vn` |
| **`07-kiem-thu/`** | `kich-ban-kiem-thu.md`, `ket-qua-test-frame.txt`, `ket-qua-test-crypto.txt`, `log-wokwi-simulation.txt`, `test_e2e_coreiot.py` | **HOÀN THÀNH** — Ghi nhận đầy đủ Unit Test PC, log Wokwi Live, TC1–TC8, **TC9** (5 RPC song song giữ nguyên trạng thái sau 17s) & **TC10** (Unity 6 Android/iOS build & C# AES) |
| **`08-bao-cao/`** | `bao-cao-do-an-smart-home.md`, `slide-bao-ve.md` | **HOÀN THÀNH** — Báo cáo 6 chương + dàn ý 11 slide + kịch bản quay video demo 4 phút (gồm cả bản 3D Mobile) |
| **`09-mobile-3d-app/`** | `SmartHome3D-Unity/` (Unity `6000.6.7f1`, 9 script C#, `SmartHomeLitMat.mat`, `SmartHomeMain.unity`), **`SmartHome24-3D.apk` (20.91 MB)**, **`Build-iOS-Xcode/`**, `ios-ipa-ci/` (`build-ios-ipa.yml`, `prepare_ios_repo.ps1`) | **HOÀN THÀNH ANDROID & iOS CI** — Build thành công Android APK (IL2CPP ARM64, API 26+, gọi HTTPS trực tiếp không cần proxy); xuất xong Xcode Project iOS kèm Git LFS (521 file, 422 MB) và đã push lên `https://github.com/raymondndv/SmartHome24-iOS` để GitHub Actions `macos-15` đóng gói `SmartHome24-3D.ipa` |

> **Việc duy nhất còn lại cho thành viên nhóm trước khi nộp**: Tải file `SmartHome24-3D.ipa` từ tab Actions của `https://github.com/raymondndv/SmartHome24-iOS/actions` (nếu cài lên iPhone bằng Sideloadly) và quay video demo 3–5 phút theo kịch bản trong `08-bao-cao/slide-bao-ve.md`.

