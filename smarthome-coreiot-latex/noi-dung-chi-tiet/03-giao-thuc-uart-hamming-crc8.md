# Phần 3 — Giao Thức UART, Mã Sửa Lỗi Hamming(7,4) & CRC-8 (Slide 5)

> **Mục tiêu phần này**: Chứng minh chiều sâu thuật toán nhúng (tự thiết kế khung truyền 16 byte, phát hiện và xử lý lỗi đụng độ byte kết thúc `EOF`, chứng minh bằng số liệu Unit Test 100% trên PC).

---

## 1. Cấu trúc Khung Truyền UART Cố Định 16 Byte

Dữ liệu logic trước khi mã hóa gồm **7 byte payload**: `[LEN=5, SEQ, CMD, ROOM, DEV, VALUE, CRC8]`. Mỗi byte được tách thành 2 nibble (cao `Hi` và thấp `Lo`), mã hóa bằng **Hamming(7,4)** thành 2 byte codeword (`7 × 2 = 14 byte`), kẹp giữa 2 byte đánh dấu khung (`SOF`, `EOF`) tạo thành **khung truyền cố định 16 byte**:

| Vị trí byte | `0` | `1..2` | `3..4` | `5..6` | `7..8` | `9..10` | `11..12` | `13..14` | `15` |
| :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **Trường** | **`SOF`** | `LEN` (H/L) | **`SEQ`** (H/L) | `CMD` (H/L) | `ROOM` (H/L) | `DEV` (H/L) | `VALUE` (H/L) | **`CRC-8`** (H/L) | **`EOF`** |
| **Giá trị** | **`0xAA`** | `0x05` | `0..255` | `0x01/02/03` | `0..5` | `1..11, 0x10..0x14` | `0..255` | Đa thức `0x07` | **`0xBB`** |

### Các mã lệnh & quy ước quan trọng (`contract.md v1.2`)
- **Mã lệnh (`CMD`)**:
  - `0x01`: End Device → Gateway (báo cáo cảm biến định kỳ 5s hoặc sự kiện nút nhấn WC tức thì).
  - `0x02`: Gateway → End Device (lệnh điều khiển thiết bị từ RPC `setDevice`).
  - `0x03`: End Device → Gateway (gói xác nhận `ACK` khớp đúng `SEQ`, `VALUE = 0` là OK).
- **Tách rạch ròi mã điều khiển & cài đặt nhiệt độ**:
  - `DEV = 2`: Bật/tắt Máy lạnh (`0/1`) ↔ **`DEV = 10`**: Cài đặt nhiệt độ Máy lạnh (`16..30°C`).
  - `DEV = 7`: Bật/tắt Lò nướng (`0/1`) ↔ **`DEV = 11`**: Cài đặt nhiệt độ Lò nướng (`16..250°C`).
  - `DEV = 6`: Bếp điện (`0` = tắt, `1..9` = bật + mức công suất PWM).

---

## 2. Điểm nhấn kỹ thuật: Tại sao phải đổi `EOF` từ `0x55` sang `0xBB`?

> **Phát hiện thực tế trong quá trình kiểm thử**: Mọi codeword Hamming(7,4) hợp lệ chỉ dùng 7 bit thấp (`0..6`), nên **bit 7 luôn bằng 0** (giá trị nằm trong dải `0x00 .. 0x7F`).
> - Nếu dùng `EOF = 0x55` (`0101_0101`, bit 7 = `0`) như thiết kế sơ bộ ban đầu, chính codeword của nibble `0x6` (`0b01010101 = 0x55`) đã **xuất hiện ngay tại byte thứ 13** của frame thực tế `(SEQ=42, CMD=0x02, ROOM=1, DEV=10, VALUE=25)`, gây cắt khung sớm!
> - **Giải pháp**: Đổi `EOF` sang **`0xBB`** (`1011_1011`, **bit 7 = 1**), cùng với `SOF = 0xAA` (`1010_1010`, **bit 7 = 1**). Nhờ đó `SOF` và `EOF` **đảm bảo toán học 100% không bao giờ trùng** với bất kỳ byte dữ liệu Hamming(7,4) nào trong payload!

---

## 3. Thuật toán Hamming(7,4) + CRC-8

```mermaid
flowchart LR
    A["7 byte Payload<br/>LEN..CRC8"] --> B["Tách thành 14 nibble<br/>(4 bit / nibble)"]
    B --> C["Mã hóa Hamming(7,4)<br/>3 bit chẵn lẻ p1,p2,p4<br/>→ 14 codeword (bit7=0)"]
    C --> D["Gắn SOF=0xAA & EOF=0xBB<br/>→ Khung 16 byte UART"]
    D --> E["Kênh UART có thể<br/>nhiễu bit"]
    E --> F["Giải mã Hamming(7,4)<br/>Tính Syndrome s = s4 s2 s1<br/>s ≠ 0 → Đảo bit lỗi thứ s"]
    F --> G{"Kiểm tra CRC-8<br/>(poly 0x07)"}
    G -->|"Khớp"| H["Chấp nhận Frame<br/>Thực thi & Gửi ACK"]
    G -->|"Sai (lỗi ≥ 2 bit)"| I["Loại bỏ Frame<br/>Gateway Retry tối đa 3 lần"]
```

- **Quy ước vị trí bit Hamming(7,4)** trên 7 bit thấp `[b6 b5 b4 b3 b2 b1 b0]` tương ứng vị trí `1..7`: `[p1, p2, d1, p4, d2, d3, d4]`:
  - `p1 = d1 ⊕ d2 ⊕ d4`
  - `p2 = d1 ⊕ d3 ⊕ d4`
  - `p4 = d2 ⊕ d3 ⊕ d4`
- **Giải mã & sửa lỗi**: Tính syndrome 3 bit `s = (s4 << 2) | (s2 << 1) | s1`. Nếu `s ∈ [1..7]`, lật đúng bit thứ `s` để khôi phục dữ liệu gốc không mất mát.
- **Lớp bảo vệ kép CRC-8 (đa thức `0x07`, init `0x00`)**: Khi xảy ra lỗi **≥ 2 bit** trên cùng một codeword vượt quá khả năng sửa của Hamming(7,4), CRC-8 lập tức phát hiện sai lệch và từ chối gói tin để kích hoạt cơ chế **Retry theo `SEQ`** (timeout 1 giây, tối đa 3 lần).

---

## 4. Số liệu Unit Test trên PC (`03-lib-frame/test_frame_ecc.cpp`)

Biên dịch độc lập bằng `g++ -O2 -Wall`, chạy kiểm thử vét cạn toàn không gian:

| Hạng mục kiểm thử (`07-kiem-thu/ket-qua-test-frame.txt`) | Số mẫu thử | Kết quả đạt | Tỷ lệ |
| :--- | :---: | :---: | :---: |
| Mã hóa & giải mã sạch toàn bộ dải byte (`0x00 .. 0xFF`) | 256 | **256 / 256** | **100%** |
| Chèn lỗi **1 bit** mọi vị trí trên mức byte (256 × 14 vị trí bit) | 3.584 | **3.584 / 3.584** | **100%** |
| Chèn lỗi **1 bit** mọi vị trí trên toàn khung 16 byte (14 byte × 7 bit) | 98 | **98 / 98** | **100%** |
| Chèn lỗi **2 bit cùng nibble** (vượt Hamming) → CRC-8 phát hiện & loại bỏ | 294 | **294 / 294** | **100%** |
| Kiểm tra không đụng độ `SOF=0xAA` & `EOF=0xBB` trên mọi codeword | 16 nibble | **0 xung đột** | **100%** |

### Lời thuyết trình gợi ý (~50 giây)
> *"Trên kênh UART giữa Gateway và End Device, nhóm thiết kế khung truyền cố định 16 byte có bảo vệ kép Hamming(7,4) và CRC-8. Một điểm kỹ thuật nhóm rất tâm đắc là việc phát hiện sớm lỗi đụng độ EOF: mọi codeword Hamming(7,4) đều có bit 7 bằng 0, nên nếu để EOF bằng 0x55 sẽ trùng ngay dữ liệu thật. Nhóm đã chuyển EOF sang 0xBB có bit 7 bằng 1, loại bỏ hoàn toàn rủi ro cắt khung. Kết quả test vét cạn trên PC đạt 100%: sửa đúng 3.584/3.584 lỗi 1 bit ở mức byte, 98/98 lỗi 1 bit trên frame và CRC-8 chặn sạch 294/294 lỗi 2 bit cùng nibble."*
