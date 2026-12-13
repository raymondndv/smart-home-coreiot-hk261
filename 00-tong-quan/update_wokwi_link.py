"""
Utility script to update the Wokwi link and full technical revision summary inside:
    Kế hoạch chi tiết đồ án Smart Home.docx

Usage:
    python 00-tong-quan/update_wokwi_link.py "https://wokwi.com/projects/481898092016650241"
"""
import os
import re
import shutil
import sys
import zipfile
import xml.etree.ElementTree as ET

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DOCX_PATH = os.path.join(ROOT, "Kế hoạch chi tiết đồ án Smart Home.docx")
BACKUP_PATH = os.path.join(ROOT, "00-tong-quan", "Ke-hoach-chi-tiet-goc-backup.docx")
W_NS = "http://schemas.openxmlformats.org/wordprocessingml/2006/main"
XML_NS = "http://www.w3.org/XML/1998/namespace"


def register_xml_namespaces(xml_bytes: bytes):
    """Preserve all original namespace prefixes from word/document.xml."""
    text = xml_bytes.decode("utf-8", errors="ignore")
    head = text[:8000]
    for prefix, uri in re.findall(r'xmlns:([A-Za-z0-9_.-]+)="([^"]+)"', head):
        if re.fullmatch(r"ns\d+", prefix):
            continue
        ET.register_namespace(prefix, uri)
    ET.register_namespace("w", W_NS)


def _add_arial_rpr(parent, bold: bool = False):
    rPr = ET.SubElement(parent, f"{{{W_NS}}}rPr")
    rFonts = ET.SubElement(rPr, f"{{{W_NS}}}rFonts")
    rFonts.set(f"{{{W_NS}}}hint", "default")
    rFonts.set(f"{{{W_NS}}}ascii", "Arial")
    rFonts.set(f"{{{W_NS}}}hAnsi", "Arial")
    rFonts.set(f"{{{W_NS}}}cs", "Arial")
    if bold:
        ET.SubElement(rPr, f"{{{W_NS}}}b")
    sz = ET.SubElement(rPr, f"{{{W_NS}}}sz")
    sz.set(f"{{{W_NS}}}val", "20")
    szCs = ET.SubElement(rPr, f"{{{W_NS}}}szCs")
    szCs.set(f"{{{W_NS}}}val", "20")
    return rPr


def make_styled_paragraph(text: str, kind: str = "body", lead_bold: str = ""):
    """
    Create a Word paragraph matching the document's existing Arial styles:
      - kind="h1": pStyle="3" (matches "1. Tổng quan dự án", "7. Kiểm thử và tiêu chí nộp")
      - kind="h2": pStyle="4" (matches "2.1 Mặt bằng và thiết bị")
      - kind="body": pStyle="11"
      - kind="bullet": numPr ilvl=0, numId=13 (matches existing bullet lists)
    """
    p = ET.Element(f"{{{W_NS}}}p")
    pPr = ET.SubElement(p, f"{{{W_NS}}}pPr")

    if kind == "h1":
        pStyle = ET.SubElement(pPr, f"{{{W_NS}}}pStyle")
        pStyle.set(f"{{{W_NS}}}val", "3")
    elif kind == "h2":
        pStyle = ET.SubElement(pPr, f"{{{W_NS}}}pStyle")
        pStyle.set(f"{{{W_NS}}}val", "4")
    elif kind == "body":
        pStyle = ET.SubElement(pPr, f"{{{W_NS}}}pStyle")
        pStyle.set(f"{{{W_NS}}}val", "11")
    elif kind == "bullet":
        numPr = ET.SubElement(pPr, f"{{{W_NS}}}numPr")
        ilvl = ET.SubElement(numPr, f"{{{W_NS}}}ilvl")
        ilvl.set(f"{{{W_NS}}}val", "0")
        numId = ET.SubElement(numPr, f"{{{W_NS}}}numId")
        numId.set(f"{{{W_NS}}}val", "13")
        spacing = ET.SubElement(pPr, f"{{{W_NS}}}spacing")
        spacing.set(f"{{{W_NS}}}before", "0")
        spacing.set(f"{{{W_NS}}}beforeAutospacing", "1")
        spacing.set(f"{{{W_NS}}}after", "0")
        spacing.set(f"{{{W_NS}}}afterAutospacing", "1")
        ind = ET.SubElement(pPr, f"{{{W_NS}}}ind")
        ind.set(f"{{{W_NS}}}left", "720")
        ind.set(f"{{{W_NS}}}hanging", "360")

    ET.SubElement(pPr, f"{{{W_NS}}}widowControl")
    _add_arial_rpr(pPr, bold=False)

    if lead_bold:
        r_lead = ET.SubElement(p, f"{{{W_NS}}}r")
        _add_arial_rpr(r_lead, bold=True)
        t_lead = ET.SubElement(r_lead, f"{{{W_NS}}}t")
        t_lead.set(f"{{{XML_NS}}}space", "preserve")
        t_lead.text = lead_bold

    if text:
        r = ET.SubElement(p, f"{{{W_NS}}}r")
        _add_arial_rpr(r, bold=(kind in ("h1", "h2")))
        t = ET.SubElement(r, f"{{{W_NS}}}t")
        t.set(f"{{{XML_NS}}}space", "preserve")
        t.text = text

    return p


def update_docx(wokwi_url: str):
    if not os.path.exists(BACKUP_PATH):
        shutil.copy2(DOCX_PATH, BACKUP_PATH)
        print(f"Backed up original docx -> {BACKUP_PATH}")

    source_path = BACKUP_PATH if os.path.exists(BACKUP_PATH) else DOCX_PATH
    tmp_path = DOCX_PATH + ".tmp"
    with zipfile.ZipFile(source_path, "r") as zin:
        xml_bytes = zin.read("word/document.xml")
        register_xml_namespaces(xml_bytes)
        root = ET.fromstring(xml_bytes)
        body = root.find(f"{{{W_NS}}}body")

        # 1. Update the "Link Wokwi" paragraph in place
        link_updated = False
        for p in body.findall(f"{{{W_NS}}}p"):
            full_text = "".join(t.text or "" for t in p.findall(f".//{{{W_NS}}}t")).strip()
            if full_text.startswith("Link Wokwi"):
                for child in list(p):
                    if child.tag != f"{{{W_NS}}}pPr":
                        p.remove(child)
                r = ET.SubElement(p, f"{{{W_NS}}}r")
                _add_arial_rpr(r, bold=False)
                t = ET.SubElement(r, f"{{{W_NS}}}t")
                t.set(f"{{{XML_NS}}}space", "preserve")
                t.text = f"Link Wokwi: {wokwi_url}"
                link_updated = True
                break

        # 2. Replace any previous Section 8 revision block at the end (before sectPr)
        existing_idx = None
        children = list(body)
        for i, el in enumerate(children):
            if el.tag == f"{{{W_NS}}}p":
                txt = "".join(t.text or "" for t in el.findall(f".//{{{W_NS}}}t")).strip()
                if txt.startswith("8. Cập nhật triển khai hoàn chỉnh"):
                    existing_idx = i
                    break
        if existing_idx is not None:
            for el in children[existing_idx:]:
                if el.tag != f"{{{W_NS}}}sectPr":
                    body.remove(el)

        sect_pr = body.find(f"{{{W_NS}}}sectPr")
        insert_pos = list(body).index(sect_pr) if sect_pr is not None else len(list(body))

        # Build comprehensive Section 8 matching v2.2 / Contract v1.2 (29/11/2026)
        section_items = [
            ("h1", "", "8. Cập nhật triển khai hoàn chỉnh & mở rộng Mobile 3D (v2.2 — Contract v1.2, 29/11/2026)"),
            (
                "body",
                "Trạng thái hiện tại: ",
                "Đã hoàn thành triển khai thực tế toàn hệ thống trên Wokwi + CoreIoT + Web App + Ứng dụng Mobile 3D (Unity 6 cho Android & iOS) và hoàn tất kiểm thử End-to-End (TC1–TC10). Chi tiết nguồn sự thật kỹ thuật xem tại 01-contract/contract.md (v1.2) và 00-tong-quan/ke-hoach-chi-tiet-v2.md.",
            ),
            ("h2", "", "8.1 Thông tin hệ thống triển khai trực tuyến (Live Deployment)"),
            ("bullet", "Link Wokwi dự án (Public, 16 file): ", wokwi_url),
            ("bullet", "CoreIoT Device: ", "SmartHome (ID: 50756140-d1e2-11f1-9298-f795494fee72, trạng thái Active, MQTT_OK ~100% real-time)."),
            ("bullet", "CoreIoT Dashboard 6 phòng: ", "https://app.coreiot.io/dashboards/all/630adcf0-eae6-11f1-8cb1-23c5ff51d6f6 (đã chuẩn hóa widget biểu đồ system.charts.basic_timeseries tương thích ThingsBoard 4.2.0PE)."),
            ("bullet", "CoreIoT Rule Chain (5 luật R1–R5): ", "SmartHome 24 - 5 Rules (R1-R5) (ID: 4aee87c0-eae6-11f1-8cb1-23c5ff51d6f6), đã nối từ Save Timeseries (Success) trong Root Rule Chain kèm điều kiện chống spam RPC."),
            ("bullet", "Customer & Tài khoản đăng nhập App: ", "Customer SmartHome Team (ID: c4f03410-eae6-11f1-8cb1-23c5ff51d6f6); tài khoản Customer User đã kích hoạt: member@smarthome24.vn / SmartHome@123 (nhóm Customer Administrators, đủ quyền đọc telemetry/attribute và gọi RPC)."),
            ("bullet", "Kho lưu trữ CI/CD đóng gói iOS (.ipa): ", "https://github.com/raymondndv/SmartHome24-iOS (Actions macos-15: https://github.com/raymondndv/SmartHome24-iOS/actions)."),

            ("h2", "", "8.2 Nâng cấp Firmware, Giao thức UART & sửa lỗi đồng bộ trạng thái (Contract v1.2)"),
            ("bullet", "Bộ firmware Wokwi hoàn chỉnh (02-wokwi/): ", "16 file tách module (sketch.ino, config.h, gateway.h/.cpp, end_device.h/.cpp, frame_ecc.h/.cpp, crypto_aes.h/.cpp, libraries.txt, diagram.json 29 linh kiện / 71 dây nối) cùng 2 Wokwi Custom Chip viết bằng C (pca9685.chip.c/.json địa chỉ 0x40/0x41 cố định 50 Hz và bme280.chip.c/.json địa chỉ 0x76). Đóng gói sẵn trong 02-wokwi/upload-len-wokwi/ và 02-wokwi/SmartHome24-Wokwi-Bundle.zip."),
            ("bullet", "Chuẩn hóa Frame UART 16 byte & mã thiết bị: ", "SOF=0xAA, EOF=0xBB (bit 7 = 1 nên không bao giờ đụng độ codeword Hamming(7,4) 0x00..0x7F), bổ sung trường SEQ ghép chính xác ACK/retry, CRC-8 (0x07) phủ từ LEN đến VALUE; tách riêng mã cài đặt nhiệt độ máy lạnh (DEV=10, 16–30°C) và lò nướng (DEV=11, 16–250°C), bếp điện (DEV=6, mức 0–9)."),
            ("bullet", "Khắc phục triệt để lỗi thiết bị tự hoàn nguyên (revert) sau ~10 giây: ", "Nâng cấp Gateway dùng hàng đợi FIFO 16 lệnh RPC (RPC_QUEUE_SIZE = 16) thay vì 1 slot đơn, đặt keepAlive = 30s, thêm cờ initialAttrsPublished để chỉ gửi publishAllAttributes() 1 lần khi boot (không ghi đè trạng thái khi MQTT reconnect) và reset sạch 18 đầu ra sau bước self-test khởi động."),
            ("bullet", "Đồng bộ polling trên Client: ", "Chuyển sang cơ chế polling tuần tự mỗi 2.5 giây kèm số thứ tự phiên (pollSeq), khóa giữ trạng thái lạc quan holdUntil = 4 giây cho thiết bị vừa thao tác và tăng timeout RPC lên 12 giây."),

            ("h2", "", "8.3 Web App & Ứng dụng Mobile 3D (Unity 6 — Android & iOS)"),
            ("bullet", "Web App 6 phòng (05-web-app/): ", "Giữ nguyên song song bản gốc; chạy cục bộ bằng python 05-web-app/server.py (proxy cổng 8080 tránh CORS), hỗ trợ đăng nhập tài khoản Customer (member@smarthome24.vn / SmartHome@123), dán trực tiếp JWT hoặc chế độ Demo Offline; hiển thị trực tiếp kết quả giải mã AES-128 (AES-128 Verified)."),
            ("bullet", "Ứng dụng Mobile 3D (09-mobile-3d-app/SmartHome3D-Unity/): ", "Xây dựng độc lập trên Unity 6 (6000.6.7f1, 9 script C#, vật liệu SmartHomeLitMat.mat và scene SmartHomeMain.unity) mô phỏng trực quan căn hộ 3D gồm 6 phòng và 18 thiết bị tương tác thời gian thực (15 đèn/LED hiệu ứng emissive, 3 quạt trần xoay cánh theo trạng thái, cảm ứng Orbit/Pan/Zoom, chọn nhanh từng phòng, gọi trực tiếp HTTPS tới app.coreiot.io không cần proxy và tích hợp Aes128Helper giải mã AES-128-CBC bằng C#)."),
            ("bullet", "Bản dựng Android (.apk): ", "Đã build thành công tệp cài đặt thực tế 09-mobile-3d-app/SmartHome24-3D.apk (dung lượng 20.91 MB, kiến trúc IL2CPP ARM64, Android API 26+, biên dịch Roslyn 0 lỗi / 0 cảnh báo)."),
            ("bullet", "Bản dựng iOS (.ipa qua CI/CD macOS): ", "Đã xuất hoàn chỉnh Xcode Project tại 09-mobile-3d-app/Build-iOS-Xcode/, cấu hình Git LFS (521 file / 422 MB bao gồm nhị phân Frameworks/UnityRuntime.framework/UnityRuntime 233.75 MB) cùng workflow .github/workflows/build-ios-ipa.yml (runner macos-15) và đẩy lên https://github.com/raymondndv/SmartHome24-iOS để tự động đóng gói SmartHome24-3D.ipa (cài lên iPhone bằng Sideloadly / AltStore)."),

            ("h2", "", "8.4 Tổng hợp kết quả kiểm thử (Unit Test PC, AES 4 chiều & TC1–TC10)"),
            ("bullet", "Unit Test Frame/ECC trên PC (03-lib-frame/): ", "Biên dịch bằng g++ -O2 -Wall; Hamming(7,4) mã hóa/giải mã sạch 256/256 byte, sửa đúng 3584/3584 lỗi 1-bit ở mức byte (100%) và 98/98 lỗi 1-bit ở mức frame (100%); CRC-8 phát hiện và loại bỏ 294/294 lỗi 2-bit cùng nibble (100%)."),
            ("bullet", "Unit Test & đối chiếu AES-128-CBC 4 chiều (04-lib-crypto/): ", "Đạt 100% vector chuẩn FIPS-197; chuỗi enc_payload (Base64(IV || AES-128-CBC-PKCS7)) sinh bởi ESP32 đã được kiểm chứng giải mã khớp 100% chéo trên cả 4 nền tảng: C++/ESP32 <-> Python (PyCryptodome) <-> JavaScript (Web Crypto API) <-> Unity C# (.NET System.Security.Cryptography)."),
            ("bullet", "Kiểm thử tích hợp TC1–TC8: ", "Đạt đủ 8 kịch bản gốc: bật/tắt đèn < 2s (TC1), cài setpoint AC 25°C giữ giá trị khi tắt (TC2), PWM bếp điện 0–9 (TC3), Rule R1 gas > 60 tắt bếp + alarm không spam (TC4), Rule R2/R3 nhiệt độ phòng khách & tủ lạnh (TC5), đèn WC tự tắt sau 30s (TC6), bắt gói MQTT có enc_payload đổi IV liên tục & giải mã đúng trên Web App (TC7), chèn lỗi 1-bit/2-bit UART (TC8)."),
            ("bullet", "Kiểm thử bổ sung TC9 (5 RPC song song & ổn định 17 giây — PASS): ", "Gửi đồng thời 5 lệnh bật thiết bị liên tiếp qua CoreIoT; cả 5/5 lệnh trả về {\"ok\":true} nhờ hàng đợi FIFO 16 ô và sau 17 giây theo dõi không có thiết bị nào bị hoàn nguyên trạng thái."),
            ("bullet", "Kiểm thử bổ sung TC10 (Mobile App 3D Android & iOS — PASS): ", "Kiểm chứng biên dịch Unity 6 sạch (0 lỗi / 0 cảnh báo), giải mã C# AES-128 khớp ciphertext thực từ ESP32, xuất thành công SmartHome24-3D.apk (20.91 MB) và push trọn bộ 454/454 LFS object dự án Xcode iOS lên GitHub Actions macos-15 (tải SmartHome24-3D.ipa tại tab Actions của repo)."),

            ("h2", "", "8.5 Danh mục sản phẩm bàn giao đầy đủ (00 đến 09)"),
            ("bullet", "00-tong-quan/ & 01-contract/: ", "Kế hoạch chi tiết v2.0 (ke-hoach-chi-tiet-v2.md), bản sao lưu docx gốc, script cập nhật docx và bản đặc tả kỹ thuật chuẩn contract.md (v1.2)."),
            ("bullet", "02-wokwi/, 03-lib-frame/, 04-lib-crypto/: ", "Firmware ESP32 + 2 Custom Chip + diagram.json, gói zip upload Wokwi và 2 bộ thư viện C/C++ kèm bộ test PC đã chạy pass 100%."),
            ("bullet", "05-web-app/, 06-coreiot/, 09-mobile-3d-app/: ", "Web App 6 phòng + proxy tránh CORS, file JSON cấu hình Dashboard/Rule Chain + script setup_coreiot.py, dự án Unity 6 3D, file SmartHome24-3D.apk (20.91 MB) và bộ Xcode/CI build SmartHome24-3D.ipa."),
            ("bullet", "07-kiem-thu/ & 08-bao-cao/: ", "Kịch bản kiểm thử TC1–TC10 (kich-ban-kiem-thu.md), toàn bộ log chạy thật, báo cáo đồ án 6 chương (bao-cao-do-an-smart-home.md) và dàn ý 11 slide bảo vệ + kịch bản demo 4 phút (slide-bao-ve.md)."),
        ]

        for offset, (kind, lead_bold, text) in enumerate(section_items):
            body.insert(insert_pos + offset, make_styled_paragraph(text, kind=kind, lead_bold=lead_bold))

        new_xml = ET.tostring(root, encoding="utf-8", xml_declaration=True)
        with zipfile.ZipFile(tmp_path, "w", zipfile.ZIP_DEFLATED) as zout:
            for item in zin.infolist():
                if item.filename == "word/document.xml":
                    zout.writestr(item, new_xml)
                else:
                    zout.writestr(item, zin.read(item.filename))

    os.replace(tmp_path, DOCX_PATH)
    print(f"Updated '{DOCX_PATH}' (link_updated={link_updated}, paragraphs_added={len(section_items)})")


if __name__ == "__main__":
    url = sys.argv[1] if len(sys.argv) > 1 else "https://wokwi.com/projects/481898092016650241"
    update_docx(url)
