# Bộ Tài Liệu & Hình Ảnh Chuẩn Bị Slide Bảo Vệ — SmartHome IoT (Nhóm 24)

> Thư mục này tổng hợp đầy đủ **hình ảnh chụp trực tiếp từ hệ thống đang chạy thật** (Wokwi, CoreIoT Dashboard & Telemetry, Web App 6 phòng + giải mã AES-128) cùng **7 file Markdown chi tiết nội dung từng phần** để trực tiếp dựng bộ **11 Slide bảo vệ đồ án** (PowerPoint / Google Slides / Canva).

---

## 1. Cấu trúc thư mục `10-tai-lieu-slide/`

```text
10-tai-lieu-slide/
├── README.md                                  ← Mục lục tổng hợp & bảng ánh xạ Slide ↔ Ảnh
├── gop-y-bo-sung-slide-va-mach-esp32.md       ← Bản góp ý hoàn thiện Slide 16 trang, GVHD/Thành viên & Chuyên sâu Mạch ESP32
├── images/                                    ← 7 ảnh chụp màn hình độ phân giải cao (PNG)
│   ├── 01-wokwi-simulation.png                ← Wokwi 29 linh kiện + Serial Monitor MQTT_OK & AES-128
│   ├── 02-coreiot-dashboard-top.png           ← CoreIoT Dashboard: Biểu đồ cảm biến thời gian thực
│   ├── 03-coreiot-dashboard-devices.png       ← CoreIoT Dashboard: Bảng 18 thiết bị (23 Attrs) & Alarms
│   ├── 04-coreiot-device-telemetry.png        ← CoreIoT Device SmartHome: Latest Telemetry + enc_payload
│   ├── 05-webapp-dashboard-top.png            ← Web App 6 phòng: Giao diện điều khiển tổng quan
│   ├── 06-webapp-rooms-full.png               ← Web App 6 phòng: Toàn trang kèm Alarm, AES & RPC Log
│   ├── 07-webapp-aes128-verified.png          ← Cận cảnh khung "AES-128 Verified" + IV + JSON giải mã
│   ├── 08-smarthome-3d-house-clean.png        ← Mô hình 3D cutaway 6 phòng + tủ trung tâm ESP32/PCA9685 (bản sạch)
│   ├── 09-smarthome-3d-setup-annotated.png    ← Sơ đồ 3D có mũi tên chú thích đầy đủ thiết bị, cảm biến, LED, PCA9685 & ESP32 (2400×1440)
│   └── 10-esp32-hardware-block-schematic.png  ← Sơ đồ khối mạch phần cứng ESP32 (Nguồn 3.3V/5V, 2 Bus I2C, UART chéo, Pinout, Dual-Core — 2400×1350)
└── noi-dung-chi-tiet/                         ← 7 file Markdown nội dung chi tiết cho từng cụm Slide
    ├── 01-tong-quan-va-kien-truc.md           ← Slide 1–3: Bìa, Mục tiêu, Phân công, Kiến trúc & Ánh xạ
    ├── 02-phan-cung-wokwi-va-firmware.md      ← Slide 4: Wokwi 29 linh kiện, 2 Custom Chips, FIFO 16 RPC
    ├── 03-giao-thuc-uart-hamming-crc8.md      ← Slide 5: Frame 16B, EOF=0xBB, Hamming(7,4), CRC-8, Test PC
    ├── 04-bao-mat-aes128-cbc.md               ← Slide 6: AES-128-CBC + IV ngẫu nhiên, giải mã chéo 4 chiều
    ├── 05-coreiot-dashboard-va-rulechain.md   ← Slide 7: CoreIoT Dashboard, Customer & 5 Rule R1–R5
    ├── 06-webapp-va-mobile-3d-unity.md        ← Slide 8 & 10: Web App + Mobile App 3D Unity 6 (Android/iOS)
    └── 07-kiem-thu-demo-va-ket-luan.md        ← Slide 9 & 11: Kết quả TC1–TC10, Demo 4 phút, Q&A & Kết luận
```

---

## 2. Bảng ánh xạ nhanh: 11 Slide ↔ File nội dung ↔ Ảnh minh họa

| Slide | Chủ đề chính | File nội dung chi tiết | Ảnh gợi ý chèn trực tiếp vào Slide |
| :---: | :--- | :--- | :--- |
| **1** | Trang bìa & Giới thiệu đề tài | [`01-tong-quan-va-kien-truc.md`](noi-dung-chi-tiet/01-tong-quan-va-kien-truc.md) | `01-wokwi-simulation.png`, `05-webapp-dashboard-top.png` |
| **2** | Mục tiêu, Phạm vi mô phỏng & Phân công 4 thành viên | [`01-tong-quan-va-kien-truc.md`](noi-dung-chi-tiet/01-tong-quan-va-kien-truc.md) | Bảng phân công A–B–C–D |
| **3** | Kiến trúc 3 tầng & Ánh xạ 6 phòng – 18 thiết bị | [`01-tong-quan-va-kien-truc.md`](noi-dung-chi-tiet/01-tong-quan-va-kien-truc.md) | Sơ đồ khối Mermaid trong file |
| **4** | Phần cứng Wokwi (2 Custom Chips) & Firmware Dual-Task + FIFO 16 RPC | [`02-phan-cung-wokwi-va-firmware.md`](noi-dung-chi-tiet/02-phan-cung-wokwi-va-firmware.md) | [`01-wokwi-simulation.png`](images/01-wokwi-simulation.png) |
| **5** | Giao thức UART 16 byte, Hamming(7,4) & CRC-8 | [`03-giao-thuc-uart-hamming-crc8.md`](noi-dung-chi-tiet/03-giao-thuc-uart-hamming-crc8.md) | Bảng cấu trúc Frame 16B & Bảng Unit Test 100% |
| **6** | Bảo mật AES-128-CBC & Kiểm chứng chéo 4 chiều | [`04-bao-mat-aes128-cbc.md`](noi-dung-chi-tiet/04-bao-mat-aes128-cbc.md) | [`07-webapp-aes128-verified.png`](images/07-webapp-aes128-verified.png), [`04-coreiot-device-telemetry.png`](images/04-coreiot-device-telemetry.png) |
| **7** | CoreIoT Dashboard 6 phòng & 5 Rule tự động hóa (`R1`–`R5`) | [`05-coreiot-dashboard-va-rulechain.md`](noi-dung-chi-tiet/05-coreiot-dashboard-va-rulechain.md) | [`02-coreiot-dashboard-top.png`](images/02-coreiot-dashboard-top.png), [`03-coreiot-dashboard-devices.png`](images/03-coreiot-dashboard-devices.png) |
| **8** | Client Web App 6 phòng & Cơ chế đồng bộ chống revert | [`06-webapp-va-mobile-3d-unity.md`](noi-dung-chi-tiet/06-webapp-va-mobile-3d-unity.md) | [`05-webapp-dashboard-top.png`](images/05-webapp-dashboard-top.png), [`06-webapp-rooms-full.png`](images/06-webapp-rooms-full.png) |
| **9** | Kết quả Kiểm thử Toàn hệ thống (**TC1–TC10**) | [`07-kiem-thu-demo-va-ket-luan.md`](noi-dung-chi-tiet/07-kiem-thu-demo-va-ket-luan.md) | Bảng tổng hợp TC1–TC10 + [`07-webapp-aes128-verified.png`](images/07-webapp-aes128-verified.png) |
| **10** | Mở rộng: Ứng dụng Mobile 3D Unity 6 (Android `.apk` & iOS `.ipa` CI) | [`06-webapp-va-mobile-3d-unity.md`](noi-dung-chi-tiet/06-webapp-va-mobile-3d-unity.md) | Sơ đồ pipeline Android/iOS + ảnh chụp điện thoại khi cài `SmartHome24-3D.apk` |
| **11** | Kịch bản Demo 4 phút, Q&A phản biện & Kết luận | [`07-kiem-thu-demo-va-ket-luan.md`](noi-dung-chi-tiet/07-kiem-thu-demo-va-ket-luan.md) | — |

---

## 3. Link Google Slides & Bản xuất sẵn (PDF / PPTX)

- **Google Slides (bản gốc có thể chỉnh sửa trực tiếp)**: https://docs.google.com/presentation/d/1nDcLWV_QBIRZKoa4DPb_CMiV4ivzgjQ6sRQ6iwGu1Hc/edit
- **Bản xuất PDF**: [`SmartHome24-Slide-Bao-Ve.pdf`](SmartHome24-Slide-Bao-Ve.pdf)
- **Bản xuất PowerPoint (.pptx)**: [`SmartHome24-Slide-Bao-Ve.pptx`](SmartHome24-Slide-Bao-Ve.pptx)

---

## 4. Thông tin nhanh cần chuẩn bị trước buổi bảo vệ / quay video

- **Link Wokwi Public**: `https://wokwi.com/projects/481898092016650241`
- **Link CoreIoT Dashboard**: `https://app.coreiot.io/dashboards/all/630adcf0-eae6-11f1-8cb1-23c5ff51d6f6`
- **Khởi động Web App cục bộ**: chạy `python 05-web-app/server.py` → mở `http://127.0.0.1:8080`
- **Tài khoản đăng nhập Web App & Mobile 3D**: `member@smarthome24.vn` / `SmartHome@123`
- **File cài đặt Android 3D**: `09-mobile-3d-app/SmartHome24-3D.apk` (`20.91 MB`)
- **Repo CI/CD đóng gói iOS `.ipa`**: `https://github.com/raymondndv/SmartHome24-iOS`
