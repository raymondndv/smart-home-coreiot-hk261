# Phần 5 — Nền Tảng CoreIoT: Dashboard 6 Phòng, Customer & 5 Rule Tự Động Hóa (Slide 7)

> **Mục tiêu phần này**: Trình bày đầy đủ hạ tầng đám mây đã triển khai thật trên `app.coreiot.io`, bao gồm Device, phân quyền Customer, Dashboard 6 phòng trực quan và kiến trúc 5 luật tự động hóa `R1`–`R5` có cơ chế chống spam RPC.

---

## Hình ảnh minh họa cho Slide 7

### 1. CoreIoT Dashboard — Biểu đồ cảm biến thời gian thực
![CoreIoT Dashboard 6 phòng — Biểu đồ nhiệt độ, độ ẩm, gas, tủ lạnh & ánh sáng](../images/02-coreiot-dashboard-top.png)

### 2. CoreIoT Dashboard — Bảng trạng thái 18 thiết bị (23 Attributes) & Bảng Cảnh báo
![CoreIoT Dashboard — Trạng thái 18 thiết bị và Bảng Cảnh báo Alarm](../images/03-coreiot-dashboard-devices.png)

### 3. CoreIoT Device `SmartHome` — Latest Telemetry trực tiếp (kèm `enc_payload`)
![CoreIoT Device SmartHome — Telemetry thời gian thực gồm enc_payload](../images/04-coreiot-device-telemetry.png)

---

## 1. Tài nguyên triển khai thực tế trên CoreIoT (`app.coreiot.io`)

| Thành phần CoreIoT | Tên / Giá trị thực tế | Vai trò & Ghi chú kỹ thuật |
| :--- | :--- | :--- |
| **Device** | `SmartHome` (`50756140-d1e2-11f1-9298-f795494fee72`) | Trạng thái **Active**, nhận MQTT telemetry/attributes & xử lý RPC `setDevice` |
| **Dashboard** | `SmartHome 24 - 6 Rooms Dashboard`<br>(`630adcf0-eae6-11f1-8cb1-23c5ff51d6f6`) | Chuẩn hóa widget biểu đồ `system.charts.basic_timeseries` tương thích ThingsBoard `4.2.0PE` |
| **Rule Chain** | `SmartHome 24 - 5 Rules (R1-R5)`<br>(`4aee87c0-eae6-11f1-8cb1-23c5ff51d6f6`) | Gắn vào `Root Rule Chain` từ nhánh `Success` của nút `Save Timeseries` |
| **Customer** | `SmartHome Team` (`c4f03410-eae6-11f1-8cb1-23c5ff51d6f6`) | Đã Assign thiết bị `SmartHome` & Dashboard cho Customer |
| **Customer User** | `member@smarthome24.vn` / `SmartHome@123` | Thuộc nhóm `Customer Administrators`, đã kích hoạt, đủ quyền đọc telemetry/attribute & gọi RPC |

> **Kinh nghiệm triển khai thực tế (điểm cộng khi bảo vệ)**:
> 1. Tài khoản Tenant Admin đăng nhập qua Google OAuth nên không đăng nhập mật khẩu trực tiếp qua REST `/api/auth/login` → giải pháp chuẩn là tạo **Customer User** (`member@smarthome24.vn`) được gán quyền rõ ràng cho thiết bị `SmartHome`.
> 2. Bản CoreIoT (ThingsBoard `4.2.0PE`) không còn widget `timeseries_line_chart` cũ → đã nâng cấp toàn bộ định nghĩa JSON (`06-coreiot/dashboard_smarthome24.json`) sang `system.charts.basic_timeseries` để biểu đồ chạy mượt không báo 404.

---

## 2. Đặc tả 5 Luật Tự Động Hóa & Cảnh Báo (`R1`–`R5`)

Toàn bộ cấu hình được xuất lưu phiên bản chuẩn tại `06-coreiot/rulechain_smarthome24.json` và triển khai tự động qua `06-coreiot/setup_coreiot.py`:

| Luật | Điều kiện kích hoạt | Kiểm tra chống Spam RPC | Hành động tự động trên CoreIoT |
| :---: | :--- | :--- | :--- |
| **R1** | `kitchen_gas > 60` (%) | Chỉ gửi RPC khi `kitchen_stove == 1` | Tạo Alarm `MAJOR`: **"Gas bếp cao"** + Gửi RPC `{"room":3,"dev":6,"value":0}` **tắt bếp khẩn cấp** |
| **R2** | `living_temp > 30` (°C) | Chỉ gửi RPC khi `living_ac == 0` | Tạo Alarm `WARNING`: **"Nhiệt độ phòng khách cao"** + Gửi RPC `{"room":0,"dev":2,"value":1}` **tự bật máy lạnh khách** |
| **R3** | `fridge_temp > 8` (°C) | Tự động Clear Alarm khi `≤ 8°C` | Tạo Alarm `WARNING`: **"Tủ lạnh nóng"** cảnh báo người dùng kiểm tra cửa tủ lạnh |
| **R4** | `wc1_motion == 1` | Hẹn giờ trễ 30s (`Delay Node`) | Gửi RPC bật đèn WC 1 (`room:4, dev:5, value:1`), sau **30 giây** tự gửi RPC tắt (`value:0`) |
| **R5** | `wc2_motion == 1` | Hẹn giờ trễ 30s (`Delay Node`) | Gửi RPC bật đèn WC 2 (`room:5, dev:5, value:1`), sau **30 giây** tự gửi RPC tắt (`value:0`) |

### Sơ đồ luồng xử lý Rule Chain (Mermaid)

```mermaid
flowchart TD
    ROOT["Root Rule Chain<br/>Save Timeseries (Success)"] --> IN["Rule Chain: SmartHome 24 (R1–R5)<br/>Enrich Server/Client Attributes"]
    IN --> R1{"R1: kitchen_gas > 60?"}
    R1 -->|"Yes"| A1["Create Alarm: Gas bếp cao"]
    R1 -->|"Yes & stove == 1"| RPC1["RPC: Tắt bếp điện (room:3, dev:6, val:0)"]

    IN --> R2{"R2: living_temp > 30?"}
    R2 -->|"Yes"| A2["Create Alarm: Nhiệt độ khách cao"]
    R2 -->|"Yes & ac == 0"| RPC2["RPC: Bật AC khách (room:0, dev:2, val:1)"]

    IN --> R3{"R3: fridge_temp > 8?"}
    R3 -->|"Yes"| A3["Create Alarm: Tủ lạnh nóng"]
    R3 -->|"No"| C3["Clear Alarm"]

    IN --> R4{"R4/R5: wc1/wc2_motion == 1?"}
    R4 -->|"Yes"| ON["RPC: Bật đèn WC (val:1)"] --> D30["Delay 30 giây"] --> OFF["RPC: Tắt đèn WC (val:0)"]
```

### Lời thuyết trình gợi ý (~50 giây)
> *"Trên nền tảng CoreIoT, nhóm đã triển khai trọn vẹn từ Device SmartHome, phân quyền tài khoản Customer cho đến Dashboard 6 phòng hiển thị biểu đồ thời gian thực và trạng thái đủ 18 thiết bị. Đặc biệt, Rule Chain gồm 5 luật tự động R1 đến R5 được liên kết trực tiếp từ Root Rule Chain: tự động tắt bếp khi khí gas vượt 60%, tự bật điều hòa khi phòng khách nóng trên 30°C, cảnh báo tủ lạnh trên 8°C và hẹn tắt đèn nhà vệ sinh sau 30 giây. Nhóm bổ sung bộ lọc kiểm tra trạng thái attribute hiện tại trước khi gửi RPC giúp triệt tiêu hoàn toàn tình trạng spam lệnh mỗi 5 giây."*
