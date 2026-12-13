# Phần 2 — Thiết Kế Phần Cứng Mô Phỏng Wokwi & Firmware ESP32 (Slide 4)

> **Mục tiêu phần này**: Làm nổi bật độ sâu kỹ thuật phần cứng nhúng (29 linh kiện, 71 dây nối, tự viết 2 Custom Chip C cho Wokwi), kiến trúc Dual-Task FreeRTOS tách module và giải pháp kỹ thuật khắc phục lỗi đồng bộ RPC.

---

## Hình ảnh minh họa cho Slide 4

![Mô phỏng Wokwi chạy thực tế — 29 linh kiện, Serial Monitor MQTT_OK và AES-128](../images/01-wokwi-simulation.png)

*Chú thích ảnh*: `01-wokwi-simulation.png` — Giao diện Wokwi thực tế với 29 linh kiện (ESP32, 2× PCA9685, BME280, DS18B20, 15 LED, 3 Servo, 3 Potentiometer, 2 Nút WC) và cửa sổ Serial Monitor đang hiển thị `[GW] Telemetry MQTT_OK` kèm `[GW] AES-128 enc_payload (128B)`.

---

## 1. Giải quyết thách thức linh kiện trên Wokwi (2 Custom Chips tự viết bằng C)

Wokwi không tích hợp sẵn (native) hai IC quan trọng của đề bài là **PCA9685** và **BME280**. Nhóm đã tự phát triển **2 Wokwi Custom Chips** theo chuẩn Wokwi Chips API (`wokwi-api.h`):

1. **`pca9685.chip.c` / `pca9685.chip.json`** (2 mạch mở rộng PWM 16 kênh I2C):
   - Hỗ trợ cấu hình địa chỉ qua thuộc tính `i2cAddr`: **Board A = `0x40` (64)** cho 16 đầu ra phòng Khách/Ngủ 1/Ngủ 2/Bếp; **Board B = `0x41` (65)** cho 2 đèn WC1/WC2.
   - Cơ chế xung chuẩn xác: 1 bộ định thời master **50 Hz** (`20 ms`) phối hợp 16 bộ định thời one-shot để xuất đúng độ rộng xung cho cả **3 Servo** (góc `0°` tắt / `90°` bật) lẫn **15 LED** và **PWM bếp điện 0–9** (`level × 455`) mà **không cần đổi tần số Board A**.
2. **`bme280.chip.c` / `bme280.chip.json`** (Cảm biến nhiệt độ/độ ẩm I2C `0x76`):
   - Tích hợp thanh trượt điều khiển trực quan `temperature` & `humidity` trên giao diện Wokwi.
   - Tính ngược công thức hiệu chuẩn chính xác của Bosch (compensation registers `0x88..0xA1`, `0xE1..0xE7`) giúp thư viện chuẩn `Adafruit_BME280` đọc ra giá trị `float` chính xác đến từng `0.1°C`.

---

## 2. Sơ đồ phân bổ chân ESP32 (Pinout)

| Bus / Chức năng | Chân ESP32 | Kết nối tới | Ghi chú kỹ thuật |
| :--- | :--- | :--- | :--- |
| **I2C0 (`Wire`)** | `GPIO21` (SDA), `GPIO22` (SCL) | `BME280` (`0x76`) | Thuộc **Gateway Task** (đọc trực tiếp `float`) |
| **I2C1 (`Wire1`)** | `GPIO18` (SDA), `GPIO19` (SCL) | `PCA9685 A` (`0x40`) + `B` (`0x41`) | Thuộc **End Device Task** (cố định `50 Hz`) |
| **UART1 ↔ UART2** | `GPIO25 (TX1) → GPIO16 (RX2)`<br>`GPIO17 (TX2) → GPIO26 (RX1)` | Nối chéo Gateway ↔ End Device | `115200 bps`, 8N1, khung 16 byte Hamming+CRC |
| **ADC1 (3 cảm biến)** | `GPIO34` (Gas), `GPIO35` (Lux 1), `GPIO32` (Lux 2) | 3 Potentiometer (`0..4095 → 0..100%`) | Chỉ dùng ADC1 để không xung đột Wi-Fi |
| **1-Wire** | `GPIO4` (+ điện trở kéo lên `4.7kΩ`) | `DS18B20` (Tủ lạnh) | Mã hóa `round(temp + 50)` thành 1 byte `uint8` |
| **Ngắt GPIO (ISR)** | `GPIO13` (WC 1), `GPIO14` (WC 2) | 2 Nút nhấn (`INPUT_PULLUP`) | Bắt sườn xuống + debounce, gửi **ngay lập tức** |

---

## 3. Kiến trúc Firmware Dual-Task FreeRTOS & Tổ chức 16 File

- **Tổ chức mã nguồn sạch sẽ (16 file trong `02-wokwi/`)**:
  - `sketch.ino`: Khởi tạo 2 task FreeRTOS độc lập (`gateway_task` chạy trên Core 0, `end_device_task` chạy trên Core 1).
  - `config.h`: Nguồn hằng số duy nhất khớp `contract.md v1.2`.
  - `gateway.h/.cpp`: Kết nối Wi-Fi/MQTT, xử lý RPC, đọc BME280, đóng gói AES-128.
  - `end_device.h/.cpp`: Điều khiển 18 đầu ra PCA9685, đọc cảm biến 5s/lần, ISR nút WC.
  - `frame_ecc.h/.cpp` & `crypto_aes.h/.cpp`: Thư viện ECC & AES dùng chung giữa PC và ESP32.
  - `diagram.json` (29 linh kiện, 71 dây nối), `libraries.txt`, 4 file Custom Chip.

---

## 4. Điểm nhấn kỹ thuật (Contract v1.2): Khắc phục lỗi tự hoàn nguyên trạng thái

Trong quá trình kiểm thử thực tế, nhóm phát hiện khi người dùng bấm nhanh nhiều công tắc liên tiếp, một số thiết bị bị **hoàn nguyên (revert) sau ~10 giây**. Nguyên nhân gốc và giải pháp đã áp dụng:

1. **Nguyên nhân**: Bộ đệm cũ `pendingRpc` tại Gateway chỉ giữ **1 lệnh duy nhất** → lệnh đến sau bị rơi → CoreIoT timeout sau 5–10s → UI hoàn nguyên nút bấm; đồng thời mỗi lần MQTT reconnect, Gateway lại gọi `publishAllAttributes()` ghi đè trạng thái mặc định.
2. **Giải pháp triệt để (`gateway.cpp` v1.2)**:
   - Nâng cấp sang **hàng đợi vòng FIFO 16 lệnh (`RPC_QUEUE_SIZE = 16`)**, xử lý tuần tự với `SEQ` riêng biệt và `ACK/Retry` (timeout 1s, tối đa 3 lần).
   - Đặt `keepAlive = 30s` giữ phiên MQTT ổn định trong mô phỏng Wokwi.
   - Bổ sung cờ `initialAttrsPublished` chỉ publish 23 attribute khởi tạo **1 lần duy nhất** lúc boot, đồng thời **reset sạch 18 đầu ra về trạng thái mặc định** sau chuỗi tự kiểm tra (`SELFTEST`).

### Lời thuyết trình gợi ý (~1 phút)
> *"Ở tầng phần cứng Wokwi, thách thức lớn nhất là Wokwi không hỗ trợ sẵn IC PCA9685 và BME280. Nhóm đã tự viết 2 Custom Chip bằng ngôn ngữ C theo chuẩn Wokwi API để chạy thực tế ở tốc độ ~100% thời gian thực. Toàn bộ firmware được tách thành 16 file module chạy 2 tác vụ FreeRTOS giao tiếp qua dây nối chéo UART1–UART2. Đặc biệt, ở bản v1.2 nhóm đã nâng cấp Gateway dùng hàng đợi FIFO 16 lệnh RPC để xử lý mượt các thao tác bật tắt đồng thời mà không bị timeout hay hoàn nguyên trạng thái."*
