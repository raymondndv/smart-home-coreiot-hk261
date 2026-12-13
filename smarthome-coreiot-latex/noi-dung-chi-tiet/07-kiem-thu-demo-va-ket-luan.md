# Phần 7 — Tổng Hợp Kiểm Thử (TC1–TC10), Kịch Bản Demo, Q&A & Kết Luận (Slide 9 & Slide 11)

> **Mục tiêu phần này**: Cung cấp bằng chứng kiểm thử đầy đủ từ TC1 đến TC10, kịch bản Demo 4 phút mạch lạc không vấp khi thuyết trình, bộ câu hỏi phản biện Q&A hay gặp cùng câu trả lời chuẩn xác, và Slide Kết luận.

---

## A. Slide 9 — Kết Quả Kiểm Thử Toàn Hệ Thống (10 Test Cases — 100% Đạt)

| Mã | Hạng mục kiểm thử | Kết quả thực tế ghi nhận | Trạng thái |
| :---: | :--- | :--- | :---: |
| **TC1** | Bật/tắt đèn phòng khách từ Web App | LED trắng trên Wokwi đổi trạng thái & Web App cập nhật trong **< 2 giây** | **PASS** |
| **TC2** | Cài nhiệt độ AC phòng ngủ 1 = `25°C` (`DEV=10`) | `bed1_ac_set = 25`, bật/tắt AC không làm mất giá trị setpoint | **PASS** |
| **TC3** | Kéo thanh trượt Bếp điện `0 → 5 → 9` (`DEV=6`) | LED đỏ thay đổi độ sáng PWM tương ứng (`level × 455`), attribute khớp | **PASS** |
| **TC4** | Vặn Potentiometer khí gas bếp > 60% khi bếp đang bật | Rule `R1` tạo Alarm `"Gas bếp cao"` & gửi RPC tắt bếp về `0`, không spam lặp | **PASS** |
| **TC5** | Tăng nhiệt độ phòng khách > `30°C` & tủ lạnh > `8°C` | Rule `R2` tự bật AC khách + Alarm; Rule `R3` tạo Alarm `"Tủ lạnh nóng"` | **PASS** |
| **TC6** | Nhấn nút cảm biến hiện diện WC 1 (thả ngay) | ISR gửi tức thì `wc1_motion=1`, đèn WC sáng ngay và tự tắt sau **30 giây** | **PASS** |
| **TC7** | Bắt gói MQTT & kiểm chứng giải mã `enc_payload` | `enc_payload` đổi IV mỗi 5s; giải mã khớp **4 chiều (C++ ↔ Python ↔ JS ↔ Unity C#)** | **PASS** |
| **TC8** | Chèn lỗi 1-bit & 2-bit vào khung UART 16 byte | Sửa **3584/3584** lỗi 1-bit byte & **98/98** lỗi 1-bit frame; CRC-8 chặn **294/294** lỗi 2-bit | **PASS** |
| **TC9** | Bấm **5 lệnh RPC đồng thời** & theo dõi ổn định **17 giây** | 5/5 lệnh trả về `{"ok":true}` qua hàng đợi **FIFO 16 ô**, sau 17s **0 thiết bị bị revert** | **PASS** |
| **TC10** | Build & kiểm chứng **Mobile App 3D Unity 6** (Android & iOS) | Roslyn **0 lỗi/0 cảnh báo**, AES C# khớp 100%, xuất **`SmartHome24-3D.apk` (20.91 MB)** & push Xcode + Git LFS (454/454 objects) lên GitHub Actions `macos-15` | **PASS** |

> *Ghi chú minh bạch cho TC10*: Tệp Android `.apk` đã build thành công trực tiếp trên máy local (`20.91 MB`). Tệp iOS `.ipa` được xuất Xcode Project và đẩy tự động lên GitHub Actions runner `macos-15` tại repo private `raymondndv/SmartHome24-iOS` để tải từ tab Actions.

---

## B. Kịch Bản Demo Trực Tiếp / Quay Video (4 Phút Chuẩn Mực)

| Thời lượng | Thao tác trình diễn | Điểm nhấn thuyết minh cho Hội đồng |
| :---: | :--- | :--- |
| **0:00 – 0:45** | Mở tab **Wokwi** (`481898092016650241`) đang chạy `MQTT_OK` → phóng to 29 linh kiện & Serial Monitor | Chỉ ra 2 Custom Chip `PCA9685` + `BME280`, log `[GW] Telemetry MQTT_OK` và `[GW] AES-128 enc_payload (128B)` đổi IV mỗi 5s |
| **0:45 – 1:45** | Chuyển sang **Web App** (`http://127.0.0.1:8080`) → bấm đồng thời bật **Đèn 1, Đèn 2, Quạt Khách, TV Ngủ 1** & kéo **Bếp điện mức 7** | Cho thấy LED sáng & Servo quay trên Wokwi < 2 giây, bếp sáng PWM theo mức, và giữ ổn định không bị revert (nhờ hàng đợi FIFO 16 RPC) |
| **1:45 – 2:45** | Trên Wokwi: vặn **Potentiometer Gas > 65%** (khi bếp đang bật) và nhấn **nút WC 1** | Chứng kiến Rule **`R1`** tự động tắt bếp + nổ Alarm `"Gas bếp cao"` trên Web App & CoreIoT; đèn WC 1 sáng ngay nhờ ngắt GPIO và tự tắt sau 30s |
| **2:45 – 3:25** | Cuộn xuống khung **`Giải mã AES-128-CBC`** trên Web App & chuyển qua tab **CoreIoT Dashboard** | Chỉ vào badge xanh **`AES-128 Verified`**, IV đổi liên tục sau mỗi 5s và biểu đồ thời gian thực trên CoreIoT |
| **3:25 – 4:00** | Mở **Mobile App 3D Unity 6** trên điện thoại Android (`SmartHome24-3D.apk`) hoặc giới thiệu bản build Android/iOS | Xoay mô hình nhà 3D, bấm bật quạt/đèn thấy cánh quạt 3D quay & LED trên Wokwi sáng đồng bộ thời gian thực |

---

## C. Bộ 6 Câu Hỏi Phản Biện (Q&A) Dự Kiến & Gợi Ý Trả Lời

1. **Hỏi: Tại sao lại chạy Gateway và End Device trên cùng 1 ESP32 thay vì 2 board riêng?**
   - *Đáp*: Wokwi chỉ hỗ trợ 1 MCU chính trong mỗi dự án chuẩn; chạy 2 FreeRTOS task trên Core 0 và Core 1 nối dây vật lý chéo `UART1 (GPIO25/26) ↔ UART2 (GPIO17/16)` vẫn giữ nguyên 100% lớp vật lý UART, đóng khung 16 byte, Hamming(7,4), CRC-8 và ACK/Retry giống hệt hệ thống 2 board thật.
2. **Hỏi: Tại sao đổi `EOF` từ `0x55` sang `0xBB`?**
   - *Đáp*: Codeword Hamming(7,4) chỉ nằm trong `0x00..0x7F` (bit 7 luôn là `0`). Giá trị `0x55` có bit 7 = `0` và thực tế chính là codeword của nibble `0x6`, gây cắt nhầm khung dữ liệu. Đổi sang `0xBB` (bit 7 = `1`) đảm bảo toán học không bao giờ trùng payload.
3. **Hỏi: Nếu mã hóa AES-128 thì làm sao CoreIoT Dashboard và 5 Rule vẫn đọc được giá trị cảm biến?**
   - *Đáp*: Nhóm sử dụng trường `enc_payload = Base64(IV || AES-128-CBC-PKCS7(json_goc))` đi song song với telemetry. Giải pháp này vừa bảo đảm 5 Rule & Dashboard hoạt động nguyên vẹn trên CoreIoT (vốn không hỗ trợ giải mã AES bằng JS trong Rule Chain gói chuẩn), vừa chứng minh trọn vẹn chu trình mã hóa/giải mã AES-128 đầu cuối từ ESP32 tới Web App & Mobile 3D.
4. **Hỏi: Tại sao Board A PCA9685 phải cố định 50 Hz khi điều khiển cả Servo và LED bếp điện PWM?**
   - *Đáp*: IC PCA9685 dùng chung 1 bộ chia tần số (prescaler) cho toàn bộ 16 kênh trên cùng 1 board. Servo bắt buộc chạy chu kỳ `20 ms` (`50 Hz`). Do đó ta giữ cố định `50 Hz` cho Board A và điều chỉnh độ sáng LED bếp điện hoàn toàn bằng **duty cycle (`0..4095`)** nên cả 3 Servo lẫn 13 LED hoạt động mượt mà cùng lúc.
5. **Hỏi: Nhóm đã xử lý lỗi bật tắt nhiều thiết bị cùng lúc bị tự hoàn nguyên như thế nào?**
   - *Đáp*: Nhóm sửa đồng bộ cả hai đầu: phía ESP32 nâng bộ đệm đơn thành **hàng đợi FIFO 16 lệnh RPC (`RPC_QUEUE_SIZE = 16`)**, chỉ gọi `publishAllAttributes()` 1 lần khi boot (`initialAttrsPublished`); phía Web/Mobile App chuyển sang polling tuần tự `2.5s` có mã phiên `pollSeq`, khóa lạc quan `holdUntil = 4s` và `timeout = 12s`. Kết quả kiểm thử TC9 đạt 5/5 lệnh đồng thời ổn định sau 17 giây.
6. **Hỏi: Vì sao Web App cần Python Proxy còn Mobile 3D Unity thì không?**
   - *Đáp*: Trình duyệt web áp đặt chính sách **CORS** chặn trang `127.0.0.1:8080` gọi thẳng API của `app.coreiot.io`, nên cần proxy Python nhỏ chuyển tiếp `/api/*`. Trong khi đó ứng dụng native Unity Android/iOS gọi trực tiếp HTTPS qua `UnityWebRequest` nên không bị giới hạn CORS và kết nối thẳng CoreIoT Cloud.

---

## D. Slide 11 — Kết Luận & Hướng Phát Triển

### Kết luận (Những gì đã đạt được)
- Hoàn thiện **100%** yêu cầu đồ án môn Hệ thống Nhúng từ thiết kế, mô phỏng phần cứng, giao thức tin cậy, bảo mật, đám mây CoreIoT đến ứng dụng người dùng.
- Toàn bộ **10 kịch bản kiểm thử (TC1–TC10)** và kiểm chứng **AES-128 chéo 4 chiều** đều đạt 100%, vận hành live thực tế không mô phỏng giả.
- Mở rộng thành công ứng dụng **Mobile 3D (Unity 6)** kèm bản dựng thực tế **Android `.apk` (20.91 MB)** và pipeline CI/CD **iOS `.ipa`**.

### Hướng phát triển tiếp theo
1. Chuyển triển khai lên **phần cứng thật** (2 board ESP32 độc lập, relay cách ly quang 220V cho thiết bị điện dân dụng, cảm biến MQ-2 thật, BME280/DS18B20 thật).
2. Nâng cấp kênh MQTT lên **MQTTS (TLS 1.2/1.3 cổng 8883)** kết hợp **AES-GCM** để vừa mã hóa vừa xác thực toàn vẹn dữ liệu ở lớp ứng dụng.
3. Bổ sung **điều khiển giọng nói tiếng Việt**, lịch hẹn giờ thông minh và đo công suất tiêu thụ điện năng theo từng phòng trên ứng dụng Mobile 3D.
