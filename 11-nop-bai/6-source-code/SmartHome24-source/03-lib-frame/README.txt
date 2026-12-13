HUONG DAN SU DUNG THU VIEN 03-lib-frame (Contract v1.0)
========================================================
1. Cac file can copy vao Wokwi (hoac project ESP32):
   - frame_ecc.h
   - frame_ecc.cpp

2. Cau truc frame (16 byte tren duong truyen):
   SOF(0xAA) | Hamming(LEN=0x05, SEQ, CMD, ROOM, DEV, VALUE, CRC-8) [14 byte] | EOF(0xBB)

3. Cach dong goi (Gateway hoac End Device):
   SmartFrame f = { seq++, CMD_CONTROL_DEVICE, ROOM_BED1, DEV_AC_SET, 25, 0 };
   uint8_t wire[FRAME_WIRE_SIZE];
   frame_encode(&f, wire);
   Serial1.write(wire, FRAME_WIRE_SIZE);

4. Cach nhan va giai ma tung byte tu UART:
   FrameParser parser;
   frame_parser_init(&parser);
   // Trong vong lap:
   while (Serial2.available()) {
       SmartFrame rx;
       if (frame_parser_feed(&parser, (uint8_t)Serial2.read(), &rx)) {
           // Xu ly rx.cmd, rx.room, rx.dev, rx.value, rx.seq
       }
   }

5. Bien dich va chay unit test tren PC:
   g++ -O2 -Wall test_frame_ecc.cpp frame_ecc.cpp -o test_frame_ecc.exe
   ./test_frame_ecc.exe
