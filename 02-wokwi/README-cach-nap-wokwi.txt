HUONG DAN NAP PROJECT LEN WOKWI (02-wokwi)
==========================================
Toan bo 16 file Wokwi da duoc chuan bi san trong thu muc 02-wokwi/ (va dong goi
trong SmartHome24-Wokwi-Bundle.zip):

1. Mo https://wokwi.com/projects/new/esp32
2. O thanh tab code (canh diagram.json), bam nut mui ten xuong -> "Upload File(s)..."
3. Chon tat ca 16 file trong thu muc 02-wokwi/:
   - sketch.ino, diagram.json, libraries.txt
   - config.h, frame_ecc.h, frame_ecc.cpp, crypto_aes.h, crypto_aes.cpp
   - gateway.h, gateway.cpp, end_device.h, end_device.cpp
   - pca9685.chip.json, pca9685.chip.c
   - bme280.chip.json, bme280.chip.c
4. Kiem tra COREIOT_TOKEN trong config.h (khop Access Token tren CoreIoT).
5. Bam Save -> dat ten "SmartHome CoreIoT - Nhom 24" de lay link cong khai.
6. Bam nut Play (Start Simulation) de chay mo phong:
   - Tu dong chay self-test UART1 <-> UART2 + Hamming 1-bit repair + 2-bit retry
   - In du lieu BME280, DS18B20, 3 Potentiometer, 2 nut WC va chuoi ma hoa AES-128
   - Ket noi MQTT toi app.coreiot.io:1883, day 23 attribute va nhan RPC setDevice.
   - Co the go lenh "DEMO_ERR" vao Serial Monitor bat ky luc nao de chen loi 1-bit & 2-bit!
