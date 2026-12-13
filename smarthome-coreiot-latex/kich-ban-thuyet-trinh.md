# Kịch bản thuyết trình — Nhóm 24
**Hệ thống nhà thông minh IoT trên nền tảng CoreIoT** · Bộ slide `main.pdf` (19 trang)

> Số trang trong tài liệu này là số ở góc phải dưới slide (x/19), không phải số mục 01–17 trên tiêu đề.

---

## 1. Phân chia tổng quát (~20 phút + hỏi đáp)

| Thứ tự | Người nói | Trang | Nội dung | Thời lượng |
|:---:|---|:---:|---|:---:|
| 1 | **Nguyễn Võ Anh Quân** (2312847) | 1–8 | Mở đầu, mục tiêu, kiến trúc, căn hộ, phần cứng, chân ESP32, nguồn | ~5 phút |
| 2 | **Trần Lê Minh** (2312121) | 9–12 | PWM + FreeRTOS, UART Hamming/CRC-8, luồng RPC, AES-128 | ~4,5 phút |
| 3 | **Hồ Khánh Hưng** (2111396) | 13–17 | CoreIoT + 5 luật, Web App, kiểm thử, Mobile 3D Unity | ~4,5 phút |
| 4 | **Nguyễn Đại Vinh** (2053589) | Video demo → 18–19 | **Chiếu video demo** (`demo-nhom24-vinh.mp4`) + thuyết minh ngắn gọn, kết luận, cảm ơn | ~4 phút |

**Nguyên tắc chung**
- Mỗi người chỉ nói khối slide của mình, cuối khối có **một câu chuyển giao** gọi tên người kế tiếp (đã soạn sẵn bên dưới).
- Người đang nói tự bấm slide. Người kế tiếp đứng sẵn cạnh máy từ slide áp chót của khối trước.
- Lời thoại dưới đây là **gợi ý để nói tự nhiên**, không cần học thuộc từng chữ; các **con số in đậm** thì nói đúng như slide.
- Video demo quay sẵn; Vinh mở sẵn trình phát video, đồng thời giữ Wokwi + Web App chạy ở tab khác để dự phòng (xem mục 6).

---

## 2. Phần 1 — Nguyễn Võ Anh Quân (trang 1–8, ~5 phút)

### Trang 1 — Bìa (15 giây)
> "Kính chào thầy và các bạn. Nhóm 24 xin trình bày đề tài **Hệ thống nhà thông minh IoT trên nền tảng CoreIoT**, dưới sự hướng dẫn của thầy Nguyễn Hòa Hưng. Nhóm gồm 4 thành viên: Quân, Vinh, Minh và Hưng. Em là Quân, em xin mở đầu phần trình bày."

### Trang 2 — Mục tiêu, phạm vi và phân công (40 giây)
> "Nhóm đặt ra 5 mục tiêu kỹ thuật. Thứ nhất, mô phỏng một căn hộ **6 phòng** với **18 đầu ra** — 15 LED và 3 servo — cùng **7 đầu vào** cảm biến. Thứ hai, xây dựng đường truyền UART tin cậy 16 byte với Hamming(7,4), CRC-8 và cơ chế ACK theo số thứ tự. Thứ ba, mã hóa payload bằng AES-128-CBC và giải mã chéo trên 4 nền tảng. Thứ tư, đưa dữ liệu lên CoreIoT với Dashboard 6 phòng, 23 thuộc tính và Rule Chain 5 luật. Cuối cùng là Web App và ứng dụng Mobile 3D cùng điều khiển hệ thống.
> Bên phải là phân công: em phụ trách Gateway, Wi-Fi/MQTT, RPC; Vinh làm End Device, Wokwi và PCA9685; Minh làm Hamming, CRC-8, AES và kiểm thử; Hưng làm CoreIoT, Web/Mobile App và báo cáo."

### Trang 3 — Kiến trúc tổng thể (50 giây)
> "Hệ thống có 3 tầng. Tầng thiết bị là ESP32 chạy trên Wokwi với **2 task**: End Device điều khiển PCA9685 và đọc cảm biến. Tầng Gateway chạy FreeRTOS, nói chuyện với End Device qua frame UART 16 byte có Hamming, CRC-8, và mã hóa AES trước khi gửi lên. Tầng Cloud là CoreIoT qua MQTT, với 5 luật tự động và hai ứng dụng Web/Mobile.
> Mũi tên hai chiều thể hiện telemetry đi lên và lệnh RPC đi xuống.
> Phía dưới là ánh xạ 6 phòng: phòng khách có BME280 đo nhiệt độ, độ ẩm và dùng kênh CH0 đến CH4 của PCA-A; hai phòng ngủ có cảm biến ánh sáng và 3 LED cộng một servo quạt; bếp có cảm biến gas, DS18B20 cho tủ lạnh và bếp điện điều khiển PWM; hai WC dùng nút nhấn mô phỏng cảm biến hiện diện, đèn nằm trên PCA-B."

### Trang 4 — Sơ đồ bố trí căn hộ 3D (30 giây)
> "Đây là sơ đồ bố trí trên mặt bằng **9 × 10 mét**. Mỗi thiết bị được gắn nhãn đúng kênh PCA9685, chân GPIO và tên thuộc tính trên CoreIoT, ví dụ đèn WC 1 là kênh CH0 của board B địa chỉ 0x41, luật R4 tự tắt sau 30 giây. Tủ điều khiển trung tâm ở góc phải gồm ESP32 và hai board PCA9685."
*(Không đọc chi tiết từng nhãn — slide này để hội đồng nhìn tổng thể.)*

### Trang 5 — Phần cứng mô phỏng và firmware (40 giây)
> "Trên Wokwi, nhóm dùng hai PCA9685 ở địa chỉ **0x40** và **0x41** để mở rộng ra **15 LED và 3 servo**. Wokwi không có sẵn PCA9685 và BME280 đúng như nhóm cần, nên nhóm tự viết **2 Custom Chip**.
> Firmware chia làm hai task: Gateway lo MQTT/RPC, đọc BME280 và mã hóa AES; End Device đọc ADC, DS18B20, nút WC và phát PWM. Điểm cần nói rõ: **hai task chạy trên cùng một ESP32 nhưng vẫn nói chuyện qua UART thật**, nối chéo hai cổng UART, để mô phỏng đúng mô hình 2 vi điều khiển. Gateway có hàng đợi FIFO 16 lệnh để không mất lệnh khi bấm nhanh."

### Trang 6 — Cấu hình mô phỏng và hai Custom Chip (35 giây)
> "Tổng cộng mạch có **29 linh kiện** và **71 dây nối**. PCA-A dùng đủ 16 kênh cho phòng khách, hai phòng ngủ và bếp; PCA-B dùng 2 kênh cho đèn hai WC. PCA9685 chạy cố định 50 Hz để giữ đúng chu kỳ servo 20 ms.
> Chip BME280 tự viết có thanh trượt nhiệt độ, độ ẩm và mô phỏng cả thanh ghi bù của Bosch, nên dùng được thư viện Adafruit nguyên bản. Ba biến trở mô phỏng gas và ánh sáng, hai nút nhấn mô phỏng cảm biến hiện diện ở WC."

### Trang 7 — Kết nối ESP32 và phân chia tác vụ (40 giây)
> "Bảng này là toàn bộ sơ đồ chân. Nhóm tách **hai bus I2C**: I2C0 ở GPIO21/22 cho BME280, I2C1 ở GPIO18/19 cho hai PCA9685. UART nối chéo GPIO25 sang 16 và 17 sang 26, tốc độ 115200. Ba cảm biến analog dùng **ADC1** ở GPIO34, 35, 32 vì ADC2 bị Wi-Fi chiếm. DS18B20 ở GPIO4 với điện trở kéo lên 4,7 kΩ. Hai nút WC ở GPIO13/14, dùng ngắt cạnh xuống và chống dội.
> Bên phải: Gateway chạy ở Core 0 cùng lõi với Wi-Fi; End Device chạy ở Core 1."

### Trang 8 — Phân miền nguồn và lý do chọn chân (40 giây)
> "Nếu làm mạch thật, nhóm chia hai miền nguồn chung GND. Miền **3,3 V** cho logic: ESP32, cảm biến, VCC của PCA9685; 15 LED lấy từ chân PWM mức 3,3 V qua điện trở 220 Ω. Miền **5 V** cấp riêng vào V+ của PCA9685 cho 3 servo, dòng đỉnh ước tính tới 1,5 A, nên khuyến nghị nguồn 5 V/3 A.
> Về chọn chân: GPIO34/35 chỉ nhận input nên dùng cho analog; GPIO13/14 tránh các chân strap lúc boot; giữ UART0 cho Serial Monitor; tách bus I2C để hai task không tranh chấp. Lưu ý các con số dòng điện là ước tính vì Wokwi không mô phỏng tải thật."

**Chuyển giao:**
> "Phần cứng và cách bố trí là như vậy. Tiếp theo, bạn **Minh** sẽ trình bày cách các tín hiệu PWM được tính toán và cách nhóm làm cho đường truyền UART đáng tin cậy."

---

## 3. Phần 2 — Trần Lê Minh (trang 9–12, ~4,5 phút)

### Trang 9 — PWM 12-bit PCA9685 và FreeRTOS (60 giây)
> "PCA9685 có bộ đếm 12 bit, tức 4096 bước mỗi chu kỳ. Với thạch anh 25 MHz và tần số 50 Hz, hệ số chia PRE_SCALE bằng 25 MHz chia cho 4096 nhân 50, làm tròn rồi trừ 1, ra **121**. Mỗi bước kéo dài khoảng **4,883 micro giây**.
> Servo quạt dùng **120 bước**, khoảng 0,59 ms, cho góc 0° là tắt, và **307 bước**, khoảng 1,5 ms, cho góc 90° là bật. LED dùng bit bật/tắt hoàn toàn của PCA9685. Bếp điện có 10 mức, mức L đặt độ rộng xung bằng **455 nhân L**, mức 9 là bật hoàn toàn.
> Bên phải là hai task FreeRTOS: EndDeviceTask ở Core 1, stack 6 KB, ưu tiên 2 — cao hơn để phản hồi I/O nhanh; GatewayTask ở Core 0, stack 8 KB, chạy cùng lõi Wi-Fi/TCP-IP để xử lý MQTT, JSON và AES."

### Trang 10 — UART tin cậy: Hamming(7,4) và CRC-8 (75 giây)
> "Đây là phần em phụ trách chính. Mỗi frame gồm byte bắt đầu **0xAA**, 7 byte dữ liệu logic — độ dài, số thứ tự SEQ, lệnh, phòng, thiết bị, giá trị và CRC-8 — rồi byte kết thúc **0xBB**. Mỗi byte logic được mã Hamming(7,4) thành 2 byte, nên tổng là **1 + 14 + 1 = 16 byte**.
> Cơ chế hai lớp: Hamming **sửa được 1 bit** sai trong mỗi nửa byte; CRC-8 đa thức 0x07 **phát hiện** các lỗi còn lại. Nếu CRC sai, End Device bỏ frame, không gửi ACK; Gateway chờ **1 giây** rồi gửi lại cùng SEQ, **tối đa 3 lần gửi**.
> Một chi tiết nhỏ: ban đầu byte kết thúc là 0x55, nhưng 0x55 trùng với một codeword Hamming hợp lệ, nên nhóm đổi sang 0xBB — nằm ngoài vùng codeword 0x00–0x7F.
> Bên phải là kiểm thử vét cạn trên PC: **256/256** byte mã hóa–giải mã đúng, **3.584/3.584** trường hợp lỗi 1 bit trên từng byte được sửa, **98/98** trên cả frame, và **294/294** trường hợp lỗi 2 bit bị CRC phát hiện."

### Trang 11 — Luồng một lệnh RPC (70 giây)
> "Slide này ghép mọi thứ lại, theo một lệnh bật đèn đi từ đầu đến cuối.
> Bước 1, Web App gọi API RPC của CoreIoT với method setDevice gồm phòng, thiết bị, giá trị. Bước 2, CoreIoT đẩy lệnh xuống Gateway qua MQTT. Bước 3, Gateway kiểm tra tham số rồi đưa vào FIFO 16 ô. Bước 4, Gateway đóng frame 16 byte gửi qua UART. Bước 5 và 6, End Device giải Hamming, kiểm CRC, rồi điều khiển PCA9685 qua I2C. Bước 7, End Device trả frame ACK. Ở giữa là cơ chế chờ ACK và gửi lại em vừa nói. Bước 8, Gateway trả kết quả và cập nhật thuộc tính lên CoreIoT. Bước 9, Web App nhận HTTP 200 và cập nhật giao diện.
> Khi gửi 5 lệnh cùng lúc, thời gian phản hồi đo được từ **3,8 đến 7,9 giây**, vì FIFO xử lý tuần tự từng lệnh và chờ ACK của lệnh trước."

### Trang 12 — Bảo mật payload bằng AES-128-CBC (55 giây)
> "Dữ liệu cảm biến được mã hóa AES-128 chế độ CBC, đệm PKCS#7. Mỗi lần gửi, Gateway sinh một **IV ngẫu nhiên 16 byte** bằng bộ sinh số ngẫu nhiên phần cứng của ESP32, nên cùng một dữ liệu sẽ cho ra bản mã khác nhau. Gói gửi đi là Base64 của IV ghép với bản mã, nằm trong trường enc_payload.
> Bản mã được giải mã khớp 100% trên 4 nền tảng: C++ trên ESP32, Python, JavaScript trên Web App và C# trên Unity — hình bên phải là Web App báo AES-128 Verified.
> Nhóm cũng nói thẳng hạn chế: hiện 8 giá trị dạng rõ vẫn được gửi song song, vì Rule Chain của CoreIoT chưa giải mã được. Vì vậy phần này chứng minh được đường ống mã hóa đầu–cuối, còn bảo mật hoàn chỉnh nằm trong hướng phát triển."

**Chuyển giao:**
> "Dữ liệu đã lên tới cloud. Bạn **Hưng** sẽ trình bày cách CoreIoT xử lý, tự động hóa và các ứng dụng điều khiển."

---

## 4. Phần 3 — Hồ Khánh Hưng (trang 13–17, ~4,5 phút)

### Trang 13 — CoreIoT và 5 luật (65 giây)
> "Trên CoreIoT, nhóm dựng Dashboard 6 phòng với biểu đồ cảm biến thời gian thực và bảng trạng thái **23 thuộc tính** của 18 thiết bị.
> Rule Chain có 5 luật. **R1**: gas vượt 60% thì phát cảnh báo và tắt bếp nếu bếp đang bật. **R2**: nhiệt độ phòng khách trên 30°C thì cảnh báo và bật điều hòa. **R3**: tủ lạnh trên 8°C thì cảnh báo. **R4 và R5**: có người ở WC thì bật đèn, tự tắt 30 giây sau mỗi lần nhấn.
> R1 và R2 có kiểm tra trạng thái hiện tại trước khi gửi lệnh, để không gửi lệnh trùng mỗi 5 giây khi giá trị vẫn vượt ngưỡng."

### Trang 14 — Web App (55 giây)
> "Web App điều khiển cả **18 đầu ra** theo 6 phòng: bật tắt thiết bị, bếp mức 0–9, điều hòa 16–30°C, lò nướng 16–250°C. Phía dưới có khung cảnh báo từ CoreIoT, nhật ký lệnh RPC và khung giải mã AES trực tiếp.
> Trình duyệt không gọi thẳng CoreIoT được do giới hạn CORS, nên nhóm viết một proxy nhỏ bằng Python chạy cục bộ để chuyển tiếp API. Web App cập nhật mỗi **2,5 giây**, không cho các chu kỳ chồng nhau, và giữ trạng thái nút trong lúc chờ lệnh RPC để giao diện không bị nhảy ngược; timeout RPC là 12 giây. Phần này sẽ xuất hiện trong video demo của Vinh."

### Trang 15 — Kiểm thử tích hợp (60 giây)
> "Nhóm xây dựng **10 kịch bản kiểm thử** TC1 đến TC10. Hiện có **8/10 kịch bản đã chạy live và có log**: điều khiển đèn, setpoint điều hòa, PWM bếp, luật R2, AES, chèn lỗi bit trên UART, 5 RPC đồng thời và build ứng dụng Mobile.
> Với **5 lệnh RPC gửi cùng lúc**, cả 5 đều thành công, độ trễ từ 3,8 đến 7,9 giây, và sau **17 giây** theo dõi cả 5 thiết bị vẫn giữ đúng trạng thái.
> Hai kịch bản còn lại là R1 — gas cao tự tắt bếp — và R4/R5 — đèn WC tự tắt sau 30 giây — đã cấu hình trên CoreIoT; hai kịch bản này có trong video demo Vinh sẽ trình chiếu."

### Trang 16 — Ứng dụng căn hộ 3D với Unity 6 (50 giây)
> "Phần mở rộng là ứng dụng Mobile 3D viết bằng Unity 6, gồm 9 script runtime và 1 script Editor. Ứng dụng dựng đủ 6 phòng với 18 đối tượng: 15 đèn phát sáng, bếp 10 mức và 3 quạt quay. Người dùng xoay, phóng to, kéo bằng cảm ứng và chọn nhanh từng phòng.
> Khác Web App, Unity gọi HTTPS trực tiếp tới CoreIoT nên không cần proxy, và tự giải mã AES bằng C#. Nhóm đã build **APK Android 20,92 MB**, ARM64, Android 8 trở lên, và xuất project iOS đóng gói qua GitHub Actions."

### Trang 17 — Giao diện theo phòng (25 giây)
> "Đây là giao diện thực tế ở bốn khu vực: phòng khách hiển thị nhiệt độ, độ ẩm; phòng ngủ; bếp với mức gas và nhiệt độ tủ lạnh; và WC. Chạm vào thiết bị trong không gian 3D là mở bảng điều khiển của thiết bị đó."

**Chuyển giao:**
> "Đó là toàn bộ phần thiết kế và kết quả. Bây giờ bạn **Vinh** — người dựng mạch Wokwi và End Device — sẽ trình chiếu video demo hệ thống đang chạy."

---

## 5. Phần 4 — Nguyễn Đại Vinh: VIDEO DEMO + kết luận (~4 phút)

### 5.1. Cách trình chiếu
- **Video sử dụng:** `demo-nhom24-vinh.mp4` (**3 phút 04 giây**, đã có sẵn tiêu đề cảnh 1/7 → 7/7, khung phóng to và chữ chú thích kỹ thuật). *(Không cần đọc lại các con số/thuật ngữ khó như `0x40/0x41`, `ACK=0x00`, `455×L`, `Web Crypto API` vì video đã ghi sẵn và 3 bạn trước đã trình bày; Vinh chỉ cần dẫn tự nhiên theo hình ảnh đang chạy.)*
- Mở video bằng **trình phát riêng** (VLC hoặc Media Player), dừng sẵn ở khung hình đầu, cửa sổ đặt cạnh PDF. Chuyển cảnh: PDF trang 17 → **Alt+Tab** sang video toàn màn hình → hết video Alt+Tab về PDF trang 18.
- Phím tắt cần nhớ: **Space** để tạm dừng nếu nói chậm hơn video hoặc khi hội đồng muốn hỏi ngay, **← / →** để tua lại 5 giây.

### 5.2. Lời mở đầu (trước khi bấm Play, ~10 giây)
> "Em là Vinh, phụ trách phần mạch mô phỏng trên Wokwi. Để tránh phụ thuộc mạng khi trình chiếu, nhóm đã quay sẵn video hệ thống chạy thật, bên trái là mạch Wokwi và bên phải là Web App. Em xin vừa chiếu vừa giới thiệu nhanh từng chức năng ạ."

### 5.3. Lời thuyết minh khớp từng cảnh video (`demo-nhom24-vinh.mp4`)

| Mốc video đã edit *(bản gốc)* | Trên màn hình đang hiện gì | Lời Vinh thuyết minh khi chiếu (ngắn gọn, dễ nhớ) |
|:---:|---|---|
| **0:00–0:15**<br>*(gốc 0:00–0:15)* | **Cảnh 1/7:** Khởi động mạch, highlight ESP32, 2 board PCA9685, BME280, biến trở, nút nhấn | "Đầu tiên là tổng quan mạch trên Wokwi: ở giữa là ESP32 nối với 2 mạch mở rộng để điều khiển đèn và quạt, bên dưới là cảm biến nhiệt độ, các biến trở và 2 nút nhấn cho hai nhà vệ sinh." |
| **0:16–0:33**<br>*(gốc 0:16–0:33)* | **Cảnh 1/7 (tiếp):** Phóng to Serial Monitor — thử lỗi 1 bit rồi lỗi 2 bit | "Lúc mới bật, mạch sẽ tự kiểm tra đường truyền: nhóm cố tình tạo lỗi 1 bit thì mạch tự sửa được ngay; còn khi tạo lỗi 2 bit, mạch phát hiện gói lỗi và tự gửi lại cho đến khi thành công." |
| **0:34–0:48**<br>*(gốc 0:34–0:41)* | **Cảnh 2/7:** Kết nối CoreIoT, gửi trạng thái ban đầu | "Kiểm tra xong, mạch kết nối lên CoreIoT, đồng bộ trạng thái ban đầu của các thiết bị và bắt đầu gửi dữ liệu định kỳ lên Web App." |
| **0:49–1:07**<br>*(gốc 0:42–0:55)* | **Cảnh 3/7:** Bấm bật **Đèn phòng khách 1**, bật **Quạt phòng khách** | "Tiếp theo em thử điều khiển trực tiếp từ Web App ở tốc độ thật. Em bật đèn phòng khách — bên mạch Wokwi đèn sáng ngay. Tiếp tục bật quạt — động cơ quạt quay sang góc 90 độ là trạng thái đang chạy." |
| **1:08–1:24**<br>*(gốc 0:56–1:10)* | **Cảnh 3/7 (tiếp):** Kéo **Bếp điện** mức 5 → mức 9 | "Ở phòng bếp, em kéo công suất bếp điện lên mức 5 thì đèn đỏ sáng vừa, kéo lên mức 9 thì đèn sáng hết cỡ để mô phỏng độ nóng tăng dần." |
| **1:25–1:55**<br>*(gốc 1:11–1:40)* | **Cảnh 4/7:** Kéo nhiệt độ lên **35°C** → cảnh báo + tự bật máy lạnh → mở trang Alarms CoreIoT | "Bây giờ là các luật tự động. Em tăng nhiệt độ phòng khách lên 35 độ, vượt ngưỡng 30 độ. Hệ thống lập tức báo nóng trên Web App và tự bật máy lạnh phòng khách. Em mở nhanh trang CoreIoT để thấy cảnh báo cũng được ghi nhận trực tiếp trên cloud." |
| **1:56–2:16**<br>*(gốc 1:41–2:02)* | **Cảnh 5/7:** Bếp đang mức 5, vặn **khí gas > 60%** (77%) → cảnh báo + tự tắt bếp | "Tương tự với an toàn phòng bếp: khi bếp đang bật, em vặn cảm biến khí gas lên trên 60%. Hệ thống ngay lập tức phát cảnh báo gas cao và tự động tắt bếp về 0, đèn bếp trên mạch tắt luôn." |
| **2:17–2:41**<br>*(gốc 2:03–2:44)* | **Cảnh 6/7:** Nhấn nút **WC 1** → đèn sáng ngay → đếm nhanh 30 giây → tự tắt | "Còn đây là nhà vệ sinh số 1. Khi em bấm nút mô phỏng có người vào, đèn sáng ngay lập tức. Đoạn chờ 30 giây nhóm đã tua nhanh; đúng sau 30 giây không có người nữa thì đèn tự tắt trên cả mạch và Web App." |
| **2:41–3:01**<br>*(gốc 2:45–3:02)* | **Cảnh 7/7:** Phóng to khung **Giải mã AES** trên Web App | "Cuối cùng là phần bảo mật: mỗi 5 giây mạch gửi lên một chuỗi mã hóa mới, Web App tự giải mã ra đúng các chỉ số nhiệt độ, độ ẩm, gas đang đo được và báo xanh đã xác thực." |
| **3:02–3:04** | Màn hình *"HOÀN TẤT DEMO HỆ THỐNG"* | *(Dừng video, bấm `Alt+Tab` quay về Slide 18)* |

### Trang 18 — Kết luận và hướng phát triển (~30 giây)
*Thao tác:* thoát video, quay lại PDF trang 18.
> "Qua phần demo vừa rồi, nhóm đã hoàn thiện trọn vẹn mô hình nhà thông minh từ mạch mô phỏng Wokwi, truyền dữ liệu có kiểm tra lỗi và mã hóa, kết nối lên CoreIoT chạy 5 luật tự động, cho đến điều khiển trực tiếp qua Web App và ứng dụng Mobile 3D.
> Trong tương lai, nhóm muốn triển khai ra mạch ESP32 và cảm biến thật; nâng cấp bảo mật toàn diện để không còn gửi kèm dữ liệu rõ; và bổ sung thêm điều khiển giọng nói, hẹn giờ cũng như đo điện năng tiêu thụ."

### Trang 19 — Lời cảm ơn (~5 giây)
> "Phần trình bày của nhóm 24 đến đây là kết thúc. Em xin cảm ơn thầy và các bạn đã lắng nghe, rất mong nhận được góp ý từ thầy ạ."

---

## 6. Checklist quay video và trình chiếu (Vinh chủ trì)

### 6.1. Trước khi quay
- [ ] **Chạy thử R1 (gas → tắt bếp) và R4 (WC 30 s) trên CoreIoT** trước. Hai luật này chưa có log, nên phải chạy được rồi mới quay.
- [ ] Đưa mọi thiết bị về **tắt**, nhiệt độ ~26°C, gas = 0, bếp = 0. Acknowledge/xóa alarm cũ trên CoreIoT để alarm mới hiện rõ.
- [ ] Wokwi chạy ổn định, thấy `MQTT_OK`; `python server.py` đã chạy, Web App đăng nhập và có dữ liệu.
- [ ] **Che thông tin nhạy cảm** khi quay: token thiết bị, email/mật khẩu đăng nhập, khóa AES nếu hiện trên màn hình. Cách làm: đăng nhập trước rồi mới bấm quay, hoặc làm mờ khi dựng.
- [ ] Tắt thông báo Windows, đóng tab không liên quan, ẩn bookmark bar.

### 6.2. Khi quay và dựng
- [ ] Công cụ quay: OBS Studio hoặc Xbox Game Bar (Win + G), 1920×1080, 30 fps.
- [ ] Quay **từng cảnh riêng** theo bảng 5.3, cảnh nào lỗi thì quay lại cảnh đó, không cần quay lại từ đầu.
- [ ] Dựng bằng Clipchamp (có sẵn trên Windows 11) hoặc CapCut: cắt đoạn chờ, thêm chữ chú thích, **giữ thời gian thật ở các cảnh điều khiển** để hội đồng thấy độ trễ thật.
- [ ] Không chèn nhạc nền. Xuất MP4 H.264, dưới 200 MB.

### 6.3. Trước giờ bảo vệ
- [ ] Chép video vào **laptop trình chiếu và một USB dự phòng**; mở thử bằng trình phát trên đúng máy đó, kiểm tra âm lượng = 0 (video không tiếng).
- [ ] Tập thuyết minh khớp mốc thời gian ít nhất 2 lần.
- [ ] **Giữ Wokwi và Web App chạy sẵn ở tab khác.** Nếu hội đồng yêu cầu thao tác trực tiếp, Vinh bấm 1–2 lệnh (bật đèn, chỉnh bếp) để chứng minh hệ thống chạy thật.

---

## 7. Phân công trả lời câu hỏi

Ai được hỏi trực tiếp thì trả lời; nếu câu hỏi thuộc mảng người khác, người đó **xin phép bổ sung** ngắn gọn.

| Chủ đề câu hỏi | Người trả lời chính | Ý chính cần nói |
|---|---|---|
| Vì sao 2 task trên 1 ESP32 lại dùng UART thay vì queue? | Quân | Mô phỏng đúng mô hình 2 MCU (bản thật là 2 ESP32); kiểm thử được Hamming/CRC trên đường truyền thật |
| Gateway, MQTT, FIFO, độ trễ 3,8–7,9 s | Quân | FIFO tuần tự + chờ ACK; chặng CoreIoT ↔ MQTT chiếm phần lớn |
| Hamming 2 bit sai thì sao? CRC bắt được gì? Hiệu suất 50% có đáng không? | Minh | Hamming sửa nhầm khi 2 bit cùng nibble → CRC-8 phát hiện → retry; đổi băng thông lấy độ tin cậy, frame chỉ 16 byte ở 115200 bps nên không đáng kể |
| Gửi cả bản rõ thì AES để làm gì? IV có thật ngẫu nhiên? CBC có xác thực không? | Minh | Đã nêu là hạn chế; `esp_random()` là TRNG phần cứng khi bật Wi-Fi; CBC không xác thực → hướng AES-GCM |
| PRE_SCALE 121, servo 586 µs, ưu tiên task | Minh | Công thức trên slide 9; SG90 nhận 0,5–2,5 ms; End Device ưu tiên cao để phản hồi I/O |
| Rule Chain, chống gửi lệnh lặp, 23 thuộc tính | Hưng | R1/R2 đọc trạng thái trước RPC; R4/R5 dùng node delay 30 s |
| Proxy CORS, polling, Unity, APK | Hưng | Proxy Python chuyển tiếp `/api/*`; Unity dùng HTTPS trực tiếp nên không cần proxy |
| Custom Chip, PCA9685, sơ đồ chân, nguồn, mạch thật | Vinh | Viết chip bằng Wokwi Chip API (C); tách I2C; LED 3,3 V, servo 5 V riêng; MQ-2 cần chia áp 10k/20k |
| Vì sao chỉ 8/10 test có log? | Hưng (Vinh bổ sung) | TC4, TC6 đã quay trong video demo; sẽ bổ sung log/ảnh vào báo cáo |

---

## 8. Mẹo trình bày chung
- Nói với hội đồng, không đọc slide quay lưng lại; chỉ dùng chuột/laser vào đúng chỗ đang nói.
- Mỗi slide một ý chính — nếu bị hụt giờ, bỏ bớt trang 4, 6 và 17 (chỉ cần một câu).
- Tổng thời gian tập: chạy thử **ít nhất 2 lần cả nhóm**, bấm giờ từng phần; mục tiêu tổng ≤ 20 phút.
- Khi không chắc câu trả lời: *"Câu này em xin ghi nhận, nhóm sẽ kiểm tra lại và bổ sung trong báo cáo"* — tốt hơn trả lời sai.
