# Phần 6 — Ứng Dụng Điều Khiển: Web App 6 Phòng & Mobile App 3D Unity 6 (Slide 8 & Slide 10)

> **Mục tiêu phần này**: Trình bày rõ cả hai ứng dụng người dùng hoàn chỉnh chạy song song: **Web App 6 phòng** (đáp ứng yêu cầu cốt lõi của đề) và **Ứng dụng Mobile 3D Unity 6** cho **Android & iOS** (điểm sáng mở rộng trực quan của nhóm).

---

## A. Slide 8 — Client Web App 6 Phòng (`05-web-app/`)

### Hình ảnh minh họa cho Slide 8

![Giao diện Web App 6 phòng — Tổng quan cảm biến & công tắc điều khiển](../images/05-webapp-dashboard-top.png)

![Toàn cảnh Web App 6 phòng kèm bảng Cảnh báo, Giải mã AES-128 & Nhật ký RPC](../images/06-webapp-rooms-full.png)

### Tính năng nổi bật của Web App (`index.html`, `styles.css`, `app.js`, `server.py`)
1. **Đăng nhập linh hoạt 3 chế độ**:
   - Đăng nhập bằng tài khoản CoreIoT Customer (`member@smarthome24.vn` / `SmartHome@123`).
   - Dán trực tiếp JWT Token (dự phòng cho tài khoản Google OAuth).
   - Chế độ **Demo Offline** (trình diễn giao diện không cần mạng).
2. **Proxy cục bộ Python không cần cài thư viện (`server.py`, cổng `8080`)**:
   - Tự phục vụ file tĩnh Web App đồng thời chuyển tiếp toàn bộ đường dẫn `/api/*` sang `https://app.coreiot.io`, xử lý triệt để lỗi **CORS** khi chạy trên trình duyệt.
3. **Điều khiển đầy đủ 6 phòng – 18 thiết bị & hiển thị Alarm trực tiếp**:
   - Công tắc bật/tắt 15 LED + 3 Quạt Servo.
   - Thanh trượt công suất **Bếp điện `0..9`** (`DEV=6`).
   - Ô nhập/nút tăng giảm **nhiệt độ Máy lạnh `16..30°C`** (`DEV=10`) & **Lò nướng `16..250°C`** (`DEV=11`).
4. **Cơ chế đồng bộ chống giật/chống lật nút (`app.js` v1.2)**:
   - Chuyển từ `setInterval` chồng chéo sang **polling tuần tự mỗi `2.5s`** kèm số phiên **`pollSeq`** (bỏ qua response cũ về trễ).
   - Khóa lạc quan **`holdUntil = 4 giây`** cho đúng thiết bị người dùng vừa thao tác và tăng **`RPC timeout = 12 giây`** đồng bộ với hàng đợi FIFO 16 ô ở Gateway.
5. **Tích hợp kiểm chứng bảo mật `AES-128 Verified` ngay trên giao diện**:
   - Tự giải mã `enc_payload` bằng `Web Crypto API` và hiển thị rõ IV Hex + JSON bản rõ khớp với số đo cảm biến.

---

## B. Slide 10 — Mở Rộng: Ứng Dụng Mobile 3D (Unity 6 — Android & iOS)

> **Thư mục nguồn**: `09-mobile-3d-app/` (phát triển độc lập, giữ nguyên song song `05-web-app/`).

### 1. Kiến trúc & Trải nghiệm 3D trực quan (`SmartHome3D-Unity`)
- **Nền tảng**: **Unity 6 (`6000.6.7f1`)**, 9 script C# mô-đun hóa (`Api/CoreIoTClient.cs`, `Security/Aes128Helper.cs`, `Scene3D/SmartHome3DBuilder.cs`, `Scene3D/CameraOrbitController.cs`, `UI/SmartHomeHudController.cs`, `Editor/SmartHomeAutoSetup.cs`, ...), vật liệu chuẩn `SmartHomeLitMat.mat` (tránh shader stripping khi build mobile) và scene `SmartHomeMain.unity`.
- **Mô hình căn hộ 3D 6 phòng trực quan**:
  - Dựng hình mặt bằng 6 phòng (**Khách, Ngủ 1, Ngủ 2, Bếp, WC 1, WC 2**) với vách ngăn bán trong suốt, nội thất và **18 đối tượng 3D tương tác trực tiếp**.
  - **Phản hồi thị giác thời gian thực**: 15 thiết bị LED/đèn đổi màu phát sáng **Emissive** theo trạng thái bật/tắt (bếp điện đổi độ sáng theo mức `0..9`); **3 quạt trần xoay cánh thực tế** khi bật.
  - **Điều khiển cảm ứng trên điện thoại**: 1 ngón xoay góc nhìn **Orbit**, 2 ngón phóng to/thu nhỏ **Pinch-to-Zoom** & kéo **Pan**, kèm thanh chọn nhanh 6 phòng bay camera mượt tới từng phòng.
- **Kết nối Cloud & Bảo mật tích hợp**:
  - Gọi **trực tiếp HTTPS** tới `https://app.coreiot.io` bằng `UnityWebRequest` (ứng dụng native không bị ràng buộc CORS nên **không cần proxy server**).
  - Dùng chung cơ chế polling tuần tự `2.5s` + `holdUntil = 4s` + `timeout = 12s`.
  - Giải mã trực tiếp `enc_payload` bằng **`Aes128Helper.cs`** (`.NET System.Security.Cryptography.Aes`), đã kiểm chứng khớp 100% bản rõ sinh từ ESP32.

### 2. Kết quả Đóng gói Đa nền tảng (Android `.apk` & iOS `.ipa`)

| Nền tảng | Sản phẩm đầu ra | Thông số & Trạng thái kỹ thuật |
| :--- | :--- | :--- |
| **Android** | **`09-mobile-3d-app/SmartHome24-3D.apk`** | **ĐÃ BUILD THÀNH CÔNG (`20.91 MB`)** — Kiến trúc **IL2CPP ARM64**, Android API 26+, biên dịch Roslyn **0 lỗi / 0 cảnh báo**, sẵn sàng cài trực tiếp lên điện thoại Android |
| **iOS (iPhone)** | **`09-mobile-3d-app/Build-iOS-Xcode/`**<br>+ CI/CD `github.com/raymondndv/SmartHome24-iOS` | **ĐÃ XUẤT XCODE PROJECT & ĐẨY LÊN CI/CD macOS** — Tích hợp **Git LFS (521 file / 422 MB**, bao gồm nhị phân `UnityRuntime` `233.75 MB`) + workflow GitHub Actions **`macos-15`** tự động biên dịch & đóng gói **`SmartHome24-3D.ipa`** (cài lên iPhone bằng Sideloadly / AltStore) |

### Sơ đồ pipeline đa nền tảng Unity 6 (Mermaid)

```mermaid
flowchart LR
    UNITY["Unity 6 Project<br/>SmartHome3D-Unity<br/>9 Script C# (0 Errors)"] --> APK["Android Build (Local Windows)<br/>IL2CPP ARM64 • API 26+<br/>SmartHome24-3D.apk (20.91 MB)"]
    UNITY --> XCODE["iOS Export (Local Windows)<br/>Build-iOS-Xcode + Git LFS (422 MB)"]
    XCODE --> GH["GitHub Actions (macos-15)<br/>raymondndv/SmartHome24-iOS<br/>Xcode Archive → SmartHome24-3D.ipa"]
```

### Lời thuyết trình gợi ý (~1 phút cho cả 2 slide)
> *"Ở tầng ứng dụng người dùng, nhóm cung cấp hai giao diện chạy song song cùng kết nối CoreIoT. Thứ nhất là Web App 6 phòng đi kèm proxy Python tránh CORS, sử dụng cơ chế polling tuần tự 2.5 giây và khóa giữ trạng thái 4 giây giúp thao tác mượt mà không bị lật nút, đồng thời giải mã trực tiếp AES-128 ngay trên trình duyệt. Thứ hai, để tăng tính trực quan, nhóm phát triển thêm ứng dụng Mobile 3D bằng Unity 6 mô phỏng trọn vẹn căn hộ 6 phòng với đèn phát sáng emissive và 3 quạt xoay cánh thật, gọi thẳng HTTPS lên CoreIoT không cần proxy. Nhóm đã build thành công file cài đặt Android APK 20.91 MB và thiết lập hoàn chỉnh quy trình xuất Xcode + Git LFS + GitHub Actions macOS để đóng gói file IPA cho iPhone."*
