# Kịch bản thuyết minh Demo (Bản đơn giản — Nguyễn Đại Vinh)

> **Video khuyên dùng:** `demo-nhom24-vinh.mp4` (**3 phút 04 giây** — đã có sẵn tiêu đề cảnh, khung phóng to và chữ chú thích kỹ thuật).
> **Nguyên tắc nói nhẹ đầu:** Mọi con số khó (`0x40/0x41`, `ACK=0x00`, `455×L`, `room/dev`) **đã có sẵn chữ trên video** và 3 bạn trước cũng đã trình bày kỹ rồi. Bạn **không cần đọc lại**, chỉ cần nói tự nhiên: **mình đang bấm gì → trên mạch xảy ra cái gì**.

---

## 1. Mở đầu trước khi bấm Play (~10 giây)

> "Em là Vinh, phụ trách phần mạch mô phỏng trên Wokwi. Để tránh phụ thuộc mạng khi trình chiếu, nhóm đã quay sẵn video hệ thống chạy thật, bên trái là mạch Wokwi và bên phải là Web App. Em xin vừa chiếu vừa giới thiệu nhanh từng chức năng ạ."

---

## 2. Lời thuyết minh khớp từng giây video (`demo-nhom24-vinh.mp4`)

| Mốc video đã edit *(bản gốc)* | Trên màn hình đang hiện gì | Lời Vinh nói (ngắn gọn, dễ nhớ) |
|:---:|---|---|
| **0:00 – 0:15**<br>*(gốc 0:00 – 0:15)* | **Cảnh 1/7:** Khởi động mạch, highlight ESP32, 2 board mở rộng, cảm biến, biến trở, nút nhấn | *"Đầu tiên là tổng quan mạch trên Wokwi: ở giữa là ESP32 nối với 2 mạch mở rộng để điều khiển đèn và quạt, bên dưới là cảm biến nhiệt độ, các biến trở và 2 nút nhấn cho hai nhà vệ sinh."* |
| **0:16 – 0:33**<br>*(gốc 0:16 – 0:33)* | **Cảnh 1/7 (tiếp):** Phóng to Serial Monitor — thử lỗi 1 bit rồi thử lỗi 2 bit | *"Lúc mới bật, mạch sẽ tự kiểm tra đường truyền: nhóm cố tình tạo lỗi 1 bit thì mạch tự sửa được ngay; còn khi tạo lỗi 2 bit, mạch phát hiện gói lỗi và tự gửi lại cho đến khi thành công."* |
| **0:34 – 0:48**<br>*(gốc 0:34 – 0:41)* | **Cảnh 2/7:** Kết nối CoreIoT, gửi trạng thái ban đầu | *"Kiểm tra xong, mạch kết nối lên CoreIoT, đồng bộ trạng thái ban đầu của các thiết bị và bắt đầu gửi dữ liệu định kỳ lên Web App."* |
| **0:49 – 1:07**<br>*(gốc 0:42 – 0:55)* | **Cảnh 3/7:** Bấm bật **Đèn phòng khách 1**, bật **Quạt phòng khách** | *"Tiếp theo em thử điều khiển trực tiếp từ Web App ở tốc độ thật. Em bật đèn phòng khách — bên mạch Wokwi đèn sáng ngay. Tiếp tục bật quạt — động cơ quạt quay sang góc 90 độ là trạng thái đang chạy."* |
| **1:08 – 1:24**<br>*(gốc 0:56 – 1:10)* | **Cảnh 3/7 (tiếp):** Kéo **Bếp điện** mức 5 → mức 9 | *"Ở phòng bếp, em kéo công suất bếp điện lên mức 5 thì đèn đỏ sáng vừa, kéo lên mức 9 thì đèn sáng hết cỡ để mô phỏng độ nóng tăng dần."* |
| **1:25 – 1:55**<br>*(gốc 1:11 – 1:40)* | **Cảnh 4/7:** Kéo nhiệt độ lên **35°C** → cảnh báo + tự bật máy lạnh → mở trang Alarms CoreIoT | *"Bây giờ là các luật tự động. Em tăng nhiệt độ phòng khách lên 35 độ, vượt ngưỡng 30 độ. Hệ thống lập tức báo nóng trên Web App và tự bật máy lạnh phòng khách. Em mở nhanh trang CoreIoT để thấy cảnh báo cũng được ghi nhận trực tiếp trên cloud."* |
| **1:56 – 2:16**<br>*(gốc 1:41 – 2:02)* | **Cảnh 5/7:** Bếp đang mức 5, vặn **khí gas > 60%** (77%) → cảnh báo + tự tắt bếp | *"Tương tự với an toàn phòng bếp: khi bếp đang bật, em vặn cảm biến khí gas lên trên 60%. Hệ thống ngay lập tức phát cảnh báo gas cao và tự động tắt bếp về 0, đèn bếp trên mạch tắt luôn."* |
| **2:17 – 2:41**<br>*(gốc 2:03 – 2:44)* | **Cảnh 6/7:** Nhấn nút **WC 1** → đèn sáng ngay → đếm nhanh 30 giây → tự tắt | *"Còn đây là nhà vệ sinh số 1. Khi em bấm nút mô phỏng có người vào, đèn sáng ngay lập tức. Đoạn chờ 30 giây nhóm đã tua nhanh; đúng sau 30 giây không có người nữa thì đèn tự tắt trên cả mạch và Web App."* |
| **2:41 – 3:01**<br>*(gốc 2:45 – 3:02)* | **Cảnh 7/7:** Phóng to khung **Giải mã AES** trên Web App | *"Cuối cùng là phần bảo mật: mỗi 5 giây mạch gửi lên một chuỗi mã hóa mới, Web App tự giải mã ra đúng các chỉ số nhiệt độ, độ ẩm, gas đang đo được và báo xanh đã xác thực."* |
| **3:02 – 3:04** | Màn hình *"HOÀN TẤT DEMO HỆ THỐNG"* | *(Dừng video, bấm `Alt+Tab` quay về Slide 18)* |

---

## 3. Slide 18 — Kết luận & Hướng phát triển (~30 giây)

> **Kết luận:**
> *"Qua phần demo vừa rồi, nhóm đã hoàn thiện trọn vẹn mô hình nhà thông minh từ mạch mô phỏng Wokwi, truyền dữ liệu có kiểm tra lỗi và mã hóa, kết nối lên CoreIoT chạy 5 luật tự động, cho đến điều khiển trực tiếp qua Web App và ứng dụng Mobile 3D."*
>
> **Hướng phát triển:**
> *"Trong tương lai, nhóm muốn triển khai ra mạch ESP32 và cảm biến thật; nâng cấp bảo mật toàn diện để không còn gửi kèm dữ liệu rõ; và bổ sung thêm điều khiển giọng nói, hẹn giờ cũng như đo điện năng tiêu thụ."*

---

## 4. Slide 19 — Lời cảm ơn (~5 giây)

> *"Phần trình bày của nhóm 24 đến đây là kết thúc. Em xin cảm ơn thầy và các bạn đã lắng nghe, rất mong nhận được góp ý từ thầy ạ."*

---

## 5. Ghi nhớ nhanh (chỉ cần đọc 1 lần trước khi lên nói)

1. **Nên dùng file nào?** Dùng **`demo-nhom24-vinh.mp4`** (bản đã edit). Không cần dùng bản gốc vì bản đã edit đã cắt bớt đoạn chờ 30 giây và phóng to sẵn từng đèn/log giúp bạn đỡ phải giải thích nhiều.
2. **Nếu lỡ nói chậm hơn video:** Cứ bấm **Space** tạm dừng 1–2 giây, nói hết câu rồi bấm **Space** chạy tiếp — hoàn toàn tự nhiên.
3. **Nếu thầy hỏi sâu về phần mạch của Vinh (3 ý tủ):**
   - *Mạch có gì?* 1 ESP32 + 2 mạch mở rộng PCA9685 để điều khiển đủ 18 thiết bị (15 đèn LED + 3 quạt servo) + các cảm biến nhiệt độ, gas, ánh sáng và 2 nút WC.
   - *Vì sao phải viết thêm Custom Chip?* Vì Wokwi không có sẵn linh kiện PCA9685 và BME280, nên nhóm tự viết thêm để mạch mô phỏng đúng thực tế.
   - *Làm mạch thật khác gì?* Tách nguồn 3,3 V cho ESP32/đèn LED và nguồn 5 V riêng cho 3 servo để không bị sụt áp.
   - *Nếu câu hỏi rơi vào toán Hamming / AES / Rule Chain / Unity:* *"Phần này thuộc mảng bạn Minh / bạn Hưng, em xin phép nhờ bạn bổ sung chi tiết hơn ạ."*
