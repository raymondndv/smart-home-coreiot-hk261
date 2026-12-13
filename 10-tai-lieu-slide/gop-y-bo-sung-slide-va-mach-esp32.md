# Góp Ý Cải Thiện Slide Bảo Vệ & Chuyên Sâu Thiết Kế Mạch ESP32

> **Áp dụng cho**: Bộ slide Beamer 16 trang (mẫu ĐH Bách Khoa TP.HCM) và Báo cáo đồ án môn **Hệ Thống Nhúng** — **Nhóm 24**.  
> **Cập nhật thông tin chính thức**: Giảng viên hướng dẫn & danh sách 4 thành viên kèm MSSV + bộ bổ sung kỹ thuật chuyên sâu phần **Thiết kế mạch ESP32**.

---

## 1. Thông tin chính thức Trang Bìa & Nhóm Thực Hiện (Bổ sung vào Slide 1 & Slide 2)

- **Trường**: Đại học Bách Khoa — Đại học Quốc gia TP. Hồ Chí Minh (HCMUT)
- **Môn học**: Bài Tập Lớn — Hệ Thống Nhúng (Embedded Systems)
- **Đề tài**: Hệ Thống Nhà Thông Minh IoT Trên Nền Tảng CoreIoT
- **Giảng viên hướng dẫn**: **Nguyễn Hòa Hưng**
- **Nhóm thực hiện**: **Nhóm 24**

| STT | Họ và tên | MSSV | Vai trò |
| :---: | :--- | :---: | :---: |
| 1 | **Nguyễn Võ Anh Quân** | `2312847` | Thành viên |
| 2 | **Nguyễn Đại Vinh** | `2053589` | Thành viên |
| 3 | **Trần Lê Minh** | `2312121` | Thành viên |
| 4 | **Hồ Khánh Hưng** | `2111396` | Thành viên |

### Gợi ý chèn nhanh vào LaTeX Beamer (Slide 1 — Trang bìa)
```latex
\author[Nhóm 24]{%
  \textbf{Nhóm 24}\\[4pt]
  \small
  Nguyễn Võ Anh Quân (2312847) \quad\textbullet\quad Nguyễn Đại Vinh (2053589)\\
  Trần Lê Minh (2312121) \quad\textbullet\quad Hồ Khánh Hưng (2111396)\\[6pt]
  \textbf{GVHD:} Thầy Nguyễn Hòa Hưng
}
```

---

## 2. Checklist Chỉnh Sửa Nhanh Trên Bộ Slide 16 Trang Hiện Tại

| Slide | Điểm cần chỉnh sửa | Cách sửa cụ thể |
| :---: | :--- | :--- |
| **Slide 1 (1/16)** | Thiếu tên GVHD và danh sách 4 thành viên + MSSV | Thêm **GVHD: Nguyễn Hòa Hưng** và 4 sinh viên + MSSV theo bảng Mục 1 |
| **Slide 2 (2/16)** | Bảng phân công chỉ ghi `A, B, C, D` chưa gắn tên thật | Gắn tên + MSSV của 4 thành viên vào đúng vai trò phụ trách (A–B–C–D) |
| **Slide 3 (3/16)** | Mũi tên giữa `01 → 02 → 03` mới vẽ **1 chiều**; tiêu đề ô `03` bị xuống dòng làm lệch chiều cao | Đổi mũi tên thành **2 chiều (`\leftrightarrow`)** thể hiện Telemetry lên & RPC xuống; rút gọn tiêu đề ô `03` thành `"03 Cloud & Ứng dụng"` |
| **Slide 5 (5/16)** | Lỗi nháy ngược LaTeX ở `` (‘0x40‘, ‘0x41‘) ``; ảnh Wokwi có 50% là cửa sổ code nên mạch nhìn nhỏ | Sửa thành `\texttt{0x40}, \texttt{0x41}`; cắt riêng vùng **sơ đồ mạch Wokwi phóng to** hoặc thay bằng sơ đồ khối nguồn/bus ESP32 |
| **Slide 8 (8/16)** | Chữ `frame` bị rớt dòng đơn độc ở dòng `1 + 14 + 1 = 16 byte / frame` | Gom vào 1 hộp ngắn `\textbf{1 + 14 + 1 = 16 byte/frame}` hoặc dùng `\mbox{16 byte/frame}` |
| **Slide 12 & 13 (12–13/16)** | Dung lượng APK ghi `20,91 MB` (bản Portrait cũ), chưa nhấn mạnh bản ngang | Cập nhật thành **`20,92 MB`** và bổ sung **"màn hình ngang Landscape (1920×1080), mặt bằng 9m×10m"** cho khớp 4 ảnh chụp ở Slide 14 |

---

## 3. Nội Dung Chuyên Sâu Bổ Sung Cho Phần Thiết Kế Mạch ESP32 (Báo Cáo & Slide)

> Hiện tại Slide 5–7 mới dừng ở mức **liệt kê chân GPIO và tên linh kiện**. Để đạt điểm cao phần **Thiết kế phần cứng nhúng** (trọng tâm môn Hệ thống nhúng Bách Khoa), nên bổ sung **6 khối kỹ thuật dưới đây** vào Báo cáo và cô đọng thành **2–3 slide bổ sung** ngay sau Slide 7.

### 3.1. Phân tách miền nguồn `3.3V / 5V` & bảo vệ dòng (Power Architecture)
Trong thiết kế mạch ESP32 điều khiển đồng thời cảm biến và 18 đầu ra chấp hành, bắt buộc tách **2 miền nguồn chung Mass (`GND`)**:
- **Miền logic `3.3V`**:
  - Cấp cho `ESP32`, cảm biến `BME280 (0x76)`, `DS18B20` (kèm điện trở kéo lên **`4.7 kΩ`** về `3.3V`), 3 biến trở analog (`0–3.3V` để không vượt ngưỡng chịu áp `3.6V` của chân ADC ESP32), 2 nút nhấn `INPUT_PULLUP` (kéo lên nội `~45 kΩ`, tích cực mức `LOW`) và chân `VCC` logic của 2 IC `PCA9685`.
- **Miền động lực `5V` (cấp vào chân `V+` của PCA9685)**:
  - Cấp riêng cho **3 động cơ Servo** (dòng đỉnh khởi động có thể đạt $3 \times 500\,\text{mA} = 1.5\,\text{A}$) và **15 LED** (mỗi LED nối tiếp điện trở hạn dòng `220 Ω – 330 Ω`, dòng `~10–15 mA/LED`, tổng `~225 mA`).
- **Lý do kỹ thuật**: Nếu lấy nguồn Servo trực tiếp từ chân `3.3V` hoặc `5V` qua cổng USB của ESP32, xung dòng khởi động của 3 quạt Servo sẽ gây sụt áp tức thời dẫn đến **Brownout Reset** (ESP32 tự khởi động lại liên tục). Tách nguồn `V+` độc lập và nối chung `GND` triệt tiêu hoàn toàn hiện tượng này.

### 3.2. Lý do kỹ thuật khi chọn từng nhóm chân GPIO ESP32 (Pinout Rationale)
Bổ sung cột **"Lý do chọn chân"** vào bảng Pinout trong báo cáo (đối chiếu trực tiếp từ `02-wokwi/config.h`):

| Bus / Nhóm | Chân ESP32 | Linh kiện kết nối | Lý do thiết kế phần cứng (Engineering Rationale) |
| :--- | :--- | :--- | :--- |
| **ADC1** | `GPIO34`, `GPIO35`, `GPIO32` | 3 Biến trở (Gas, Lux 1, Lux 2) | Bắt buộc dùng **`ADC1`** vì toàn bộ **`ADC2`** trên ESP32 bị vô hiệu hóa khi bật **Wi-Fi**. Riêng `GPIO34/35` là chân **Input-only** (không có pull-up/pull-down nội) nên tối ưu nhất để dành riêng cho analog input. |
| **GPIO Ngắt (ISR)** | `GPIO13`, `GPIO14` | 2 Nút nhấn hiện diện WC 1 & WC 2 | Tránh toàn bộ **Strapping Pins** nhạy cảm lúc boot (`GPIO0, 2, 12, 15`) và các chân **SPI Flash** (`GPIO6–11`). Đặc biệt tránh `GPIO12` (MTDI) vì nếu bị kéo `HIGH` lúc boot sẽ đổi sai điện áp Flash `1.8V` gây treo chip. |
| **I2C0 (`Wire`)** | `GPIO21` (SDA), `GPIO22` (SCL) | `BME280` (`0x76`) | Thuộc quyền độc chiếm của **Gateway Task (Core 0)**. Chân I2C mặc định của ESP32. |
| **I2C1 (`Wire1`)** | `GPIO18` (SDA), `GPIO19` (SCL) | 2× `PCA9685` (`0x40`, `0x41`) | Thuộc quyền độc chiếm của **End Device Task (Core 1)**. Tách 2 bus I2C phần cứng giúp 2 lõi CPU **không tranh chấp bus**, không cần Mutex khóa chéo. |
| **UART1 ↔ UART2** | `GPIO25 (TX1) → GPIO16 (RX2)`<br>`GPIO17 (TX2) → GPIO26 (RX1)` | Nối dây chéo vật lý Gateway ↔ End Device | `115200 bps`, 8N1. Giữ nguyên `UART0 (GPIO1/3)` sạch cho debug Serial Monitor; giữ nguyên tính cô lập giao tiếp vật lý như 2 vi điều khiển độc lập. |
| **1-Wire** | `GPIO4` (+ `4.7 kΩ` pull-up) | `DS18B20` (Nhiệt độ tủ lạnh) | Bus 1-Wire dạng cực thu hở (open-drain), bắt buộc có điện trở kéo lên `4.7 kΩ` về `3.3V` để đảm bảo sườn lên sắc nét khi truyền bit thời gian thực. |

- **Cách đánh địa chỉ 2 IC PCA9685 trên cùng `I2C1`**: Địa chỉ I2C 7-bit của PCA9685 có cấu trúc `1 A5 A4 A3 A2 A1 A0` (nền `0x40`).
  - **Board A**: nối `A5..A0 = GND` → địa chỉ **`0x40`** (gánh 16 kênh: Phòng khách, Ngủ 1, Ngủ 2, Bếp).
  - **Board B**: nối `A0 = VCC`, `A5..A1 = GND` → địa chỉ **`0x41`** (gánh 2 đèn WC 1 & WC 2, còn dư 14 kênh mở rộng cho tương lai).

### 3.3. Tính toán định lượng xung PWM 12-bit trên PCA9685 (từ `config.h`)
Giải thích rõ bài toán **điều khiển đồng thời 3 Servo + 13 LED + Bếp PWM 0–9 trên cùng Board A (`0x40`)**:
- PCA9685 dùng **1 bộ chia tần số (Prescaler) chung** cho toàn bộ 16 kênh, dao động nội $f_{\text{osc}} = 25\,\text{MHz}$, độ phân giải **12-bit (`0..4095` ticks)**:
  $$\text{PRE\_SCALE} = \operatorname{round}\!\left(\frac{25\,\text{MHz}}{4096 \times 50\,\text{Hz}}\right) - 1 = 121$$
- **Chu kỳ và độ phân giải mỗi tick**:
  $$T = \frac{1}{50\,\text{Hz}} = 20\,\text{ms}, \qquad \Delta t = \frac{20\,000\,\mu\text{s}}{4096} \approx 4.883\,\mu\text{s/tick}$$
- **Điều khiển 3 quạt Servo (`CH2, CH6, CH10`)**:
  - Trạng thái **Tắt (`0°`)**: `SERVO_TICKS_OFF = 120` $\Rightarrow t_{\text{on}} \approx 120 \times 4.883 \approx 586\,\mu\text{s}$.
  - Trạng thái **Bật (`90°`)**: `SERVO_TICKS_ON = 307` $\Rightarrow t_{\text{on}} \approx 307 \times 4.883 \approx 1500\,\mu\text{s}$.
- **Điều khiển LED thường & Bếp điện PWM 0–9 (`CH13`)**:
  - LED bật/tắt: `0` ticks (0%) hoặc `4095` ticks (100%).
  - Bếp điện mức $L \in \{0, 1, \dots, 9\}$: $\text{ticks} = L \times 455$ (mức 9 đạt $4095/4095 = 100\%$).
  - **Kết luận thiết kế**: Tuyệt đối **cố định tần số `50 Hz`** trên Board A, chỉ thay đổi **duty cycle** cho bếp điện để không bao giờ làm sai lệch góc quay 3 Servo dùng chung IC.

### 3.4. Phân bổ tài nguyên FreeRTOS Dual-Core, Ngắt ngoài (ISR) & FIFO 16 RPC
Số liệu thực tế trích từ `02-wokwi/sketch.ino` và `02-wokwi/gateway.cpp`:

| Tác vụ FreeRTOS | Lõi CPU | Stack Size | Độ ưu tiên (Priority) | Nhiệm vụ & Lý do phân bổ |
| :--- | :---: | :---: | :---: | :--- |
| **`EndDeviceTask`** | **Core 1** | `6144 B` | **2 (Cao hơn)** | Điều khiển phần cứng 18 đầu ra (`PCA9685`), đọc cảm biến, phản hồi `UART ACK` và xử lý ngắt nút WC tức thì — không bị trễ bởi tác vụ mạng |
| **`GatewayTask`** | **Core 0** | `8192 B` | **1** | Chạy cùng lõi với Wi-Fi/TCP-IP stack của ESP32; cấp stack lớn hơn cho bộ đệm JSON, `PubSubClient` MQTT và khối mã hóa `AES-128-CBC` |

- **Ngắt ngoài (ISR) + chống dội phím (Debounce) trên `GPIO13/14`**: Cảm biến analog đọc chu kỳ `5000 ms`, nhưng nút nhấn hiện diện WC dùng ngắt cạnh xuống (`FALLING`) + chốt cờ để gửi khung `CMD 0x01 (DEV=0x14)` **ngay lập tức**, đảm bảo không bỏ sót thao tác bấm thả nhanh `< 300 ms`.
- **Hàng đợi vòng FIFO 16 lệnh RPC (`RPC_QUEUE_SIZE = 16`) & cờ `initialAttrsPublished`**:
  - Khắc phục triệt để bài toán thực tế khi bấm nhanh nhiều công tắc đồng thời (bộ đệm 1 slot ban đầu làm rơi lệnh và gây hoàn nguyên nút sau ~10 giây).
  - Cờ `initialAttrsPublished` đảm bảo chỉ gửi bộ 23 attribute khởi tạo **1 lần duy nhất lúc boot**, tránh ghi đè trạng thái thiết bị đang bật khi MQTT reconnect.

### 3.5. Cơ chế hoạt động mức thanh ghi của 2 Wokwi Custom Chips tự phát triển
- **`pca9685.chip.c` / `.json`**:
  - Mô phỏng giao tiếp slave I2C qua `i2c_config_t` (địa chỉ tùy biến qua thuộc tính `i2cAddr`: `64` / `65`), giải mã các thanh ghi `MODE1 (0x00)`, `PRE_SCALE (0xFE)`, và bộ 4 thanh ghi mỗi kênh `LEDn_ON_L/H`, `LEDn_OFF_L/H (0x06..0x45)`.
  - Dùng 1 timer chủ `20 ms` kích hoạt song song 16 timer one-shot xuất xung `HIGH/LOW` chính xác từng micro-giây, chạy ổn định ~100% thời gian thực.
- **`bme280.chip.c` / `.json`**:
  - Nạp sẵn bảng hệ số hiệu chuẩn Bosch (`dig_T1..T3` tại `0x88..0x8D`, `dig_H1..H6` tại `0xA1`, `0xE1..0xE7`).
  - Tính ngược giá trị ADC thô 20-bit/16-bit (`adc_T`, `adc_H`) từ thanh trượt nhiệt độ/độ ẩm trên giao diện Wokwi sao cho thư viện chuẩn **`Adafruit_BME280`** đọc ra đúng từng `0.1°C` như cảm biến thật.

### 3.6. Bảng chuyển đổi từ Mạch mô phỏng Wokwi → Mạch phần cứng thực tế
Bổ sung bảng này vào cuối chương thiết kế phần cứng giúp giảng viên đánh giá cao khả năng hiện thực hóa sản phẩm:

| Thành phần trên Wokwi | Linh kiện thay thế trên mạch thật | Thiết kế bảo vệ & lưu ý phần cứng |
| :--- | :--- | :--- |
| 15 LED mô phỏng tải 220V | Module **Relay cách ly quang (PC817)** hoặc **SSR** | Cách ly quang tuyệt đối giữa mạch điều khiển `5V` và lưới `AC 220V`; có diode dập xung ngược `1N4007` cho cuộn hút relay |
| LED đỏ PWM bếp điện (`0–9`) | Mạch điều khiển góc pha **Triac (BT136/BTA16) + MOC3021 + Zero-Cross Detector** | Điều chỉnh công suất tải trở AC an toàn theo mức `0–9` |
| Biến trở khí Gas (`GPIO34`) | Cảm biến khí cháy **MQ-2** | Ngõ ra analog `0–5V` phải qua **cầu phân áp `10kΩ / 20kΩ`** về `0–3.3V` trước khi vào `GPIO34` |
| 2 Biến trở ánh sáng (`GPIO35/32`) | **BH1750 (I2C)** hoặc **Quang trở LDR + cầu phân áp** | Bổ sung tụ lọc `0.1 µF` song song chân ADC giảm nhiễu đọc |
| 2 Nút nhấn WC (`GPIO13/14`) | Cảm biến hiện diện **PIR HC-SR501** hoặc **Radar HLK-LD2410** | Ngõ ra logic `3.3V` nối trực tiếp vào chân ngắt `GPIO13/14` |
| Nguồn mô phỏng lý tưởng | Bộ nguồn tổ ong **`5V / 3A`** + mạch hạ áp **`3.3V` (AMS1117 / Buck)** | Lắp tụ lọc `100 µF + 0.1 µF` gần chân `V+` PCA9685 và điện trở kéo lên ngoài `4.7 kΩ` cho 2 bus `I2C0` & `I2C1` |

---

## 4. Gợi Ý 2 Slide Bổ Sung Vào Bộ Beamer (Đặt Ngay Sau Slide 7)

1. **Slide 7a — Phân tách nguồn & Lý do chọn chân ESP32**:
   - Bên trái: Sơ đồ khối 2 miền nguồn (`3.3V Logic` vs `5V V+ Servo/LED`, chung `GND`, tránh Brownout) + tách `I2C0` (`Core 0`) và `I2C1` (`Core 1`).
   - Bên phải: 4 gạch đầu dòng lý do kỹ thuật (`ADC1` tránh xung đột Wi-Fi; `GPIO34/35` Input-only; tránh Strapping Pin `GPIO0/2/12/15`; địa chỉ `PCA9685` `0x40`/`0x41`).
2. **Slide 7b — Tính toán PWM 12-bit PCA9685 & FreeRTOS Dual-Core**:
   - Trên: Công thức `PRE_SCALE = 121 (50 Hz)`, $\Delta t = 4.883\,\mu\text{s/tick}$, Servo `120 / 307 ticks` (`0° / 90°`), Bếp PWM `L × 455 ticks`.
   - Dưới: Bảng cấu hình `EndDeviceTask` (Core 1, 6144 B, Prio 2) vs `GatewayTask` (Core 0, 8192 B, Prio 1) + tóm tắt nâng cấp lên mạch thực tế (Relay cách ly quang PC817, MQ-2 phân áp `5V→3.3V`).

---

## 5. 5 Câu Hỏi Phản Biện Trọng Tâm Về Mạch ESP32 (GVHD hay hỏi)

1. **Tại sao không nối chung `BME280` và 2 `PCA9685` trên cùng 1 bus I2C để tiết kiệm 2 chân GPIO?**
   - *Trả lời*: Vì Gateway chạy trên Core 0 (đọc BME280) và End Device chạy trên Core 1 (điều khiển 18 kênh PCA9685). Tách riêng `I2C0 (21/22)` và `I2C1 (18/19)` giúp hai task vận hành song song tuyệt đối không tranh chấp bus, không cần Mutex và giữ đúng ranh giới 2 khối phần cứng độc lập.
2. **Tại sao cảm biến analog lại chọn `GPIO34, 35, 32` mà không dùng `GPIO25, 26, 27`?**
   - *Trả lời*: `GPIO25/26/27` thuộc bộ **`ADC2`**, bị vô hiệu hóa phần cứng khi ESP32 bật Wi-Fi. `GPIO34/35/32` thuộc **`ADC1`** nên hoạt động song song ổn định với Wi-Fi/MQTT; đồng thời `GPIO34/35` là chân Input-only nên dùng cho biến trở là tối ưu tài nguyên chân nhất.
3. **Khi điều khiển bếp điện PWM mức `0–9` trên cùng Board A với 3 Servo, tại sao không tăng tần số PWM lên `1 kHz` cho LED đỡ nhấp nháy?**
   - *Trả lời*: PCA9685 dùng chung 1 thanh ghi `PRE_SCALE` cho tất cả 16 kênh trên cùng 1 chip. Servo bắt buộc chu kỳ `20 ms (50 Hz)`. Vì vậy Board A phải giữ cứng `50 Hz` và điều chỉnh độ sáng LED bếp bằng **duty cycle (`L × 455` ticks)** — mắt người vẫn thấy sáng mượt ở 50 Hz và 3 Servo hoạt động đúng góc `0°/90°`.
4. **Tại sao `EndDeviceTask` lại được đặt Priority = `2` cao hơn `GatewayTask` (Priority = `1`)?**
   - *Trả lời*: `EndDeviceTask` xử lý thao tác phần cứng thời gian thực (bắt cờ ngắt WC, nhận khung UART và trả `ACK` trong giới hạn timeout `1000 ms`, cập nhật PCA9685). Đặt ưu tiên cao hơn và ghim trên Core 1 đảm bảo phản hồi tức thì, không bao giờ bị chặn bởi tác vụ mạng/SSL/MQTT ở Core 0.
5. **Nếu lắp mạch thật ngoài đời, phần nào trên sơ đồ Wokwi cần chỉnh đầu tiên để không cháy ESP32?**
   - *Trả lời*: Ba điểm bắt buộc: (1) Tách riêng nguồn `5V/3A` cho chân `V+` PCA9685 nuôi Servo & Relay, chỉ nối chung `GND`; (2) Dùng cầu phân áp `5V → 3.3V` cho cảm biến MQ-2 trước khi đưa vào `GPIO34`; (3) Dùng module Relay cách ly quang PC817 / Triac cách ly hoàn toàn lưới điện AC `220V`.
