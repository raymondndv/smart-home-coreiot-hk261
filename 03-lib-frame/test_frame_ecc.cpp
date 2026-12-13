#include <stdio.h>
#include <stdint.h>
#include <stdbool.h>
#include <string.h>
#include "frame_ecc.h"

static int g_pass = 0;
static int g_fail = 0;

#define CHECK(cond, msg) do { \
    if (cond) { g_pass++; } \
    else { g_fail++; printf("[FAIL] %s\n", msg); } \
} while (0)

int main(void) {
    printf("=== UNIT TEST: 03-lib-frame (Hamming(7,4) + CRC-8 + 16-byte Frame) ===\n\n");

    /* 1. Test all 256 byte values: 0-bit and every 1-bit flip */
    int byte_ok_0bit = 0;
    int byte_ok_1bit = 0;
    int byte_total_1bit = 0;
    bool bit7_always_zero = true;

    for (int val = 0; val < 256; ++val) {
        uint8_t enc[2];
        hamming74_encode_byte((uint8_t)val, enc);

        if ((enc[0] & 0x80u) || (enc[1] & 0x80u)) {
            bit7_always_zero = false;
        }

        uint8_t corr = 0;
        uint8_t dec = hamming74_decode_byte(enc, &corr);
        if (dec == (uint8_t)val && corr == 0) {
            byte_ok_0bit++;
        }

        /* Flip each of 7 bits in each codeword (14 single-bit positions per byte) */
        for (int b = 0; b < 2; ++b) {
            for (int bit = 0; bit < 7; ++bit) {
                uint8_t noisy[2] = { enc[0], enc[1] };
                noisy[b] ^= (uint8_t)(1u << bit);
                uint8_t c = 0;
                uint8_t d = hamming74_decode_byte(noisy, &c);
                byte_total_1bit++;
                if (d == (uint8_t)val && c == 1) {
                    byte_ok_1bit++;
                }
            }
        }
    }

    printf("[Test 1] 256 bytes clean decode:       %d / 256\n", byte_ok_0bit);
    printf("[Test 2] 256 bytes 1-bit flip repair:  %d / %d\n", byte_ok_1bit, byte_total_1bit);
    printf("[Test 3] Bit-7 always 0 (no SOF/EOF):  %s\n", bit7_always_zero ? "YES" : "NO");
    CHECK(byte_ok_0bit == 256, "All 256 bytes clean decode");
    CHECK(byte_ok_1bit == byte_total_1bit, "All 3584 single-bit flips repaired");
    CHECK(bit7_always_zero, "Codeword bit 7 always 0");

    /* 2. Test 16-byte frame encode/decode & 1-bit injection at EVERY payload bit */
    SmartFrame tx = { 42, CMD_CONTROL_DEVICE, 1, 10, 25, 0 };
    uint8_t wire[FRAME_WIRE_SIZE];
    FrameStatus st = frame_encode(&tx, wire);
    CHECK(st == FRAME_OK, "frame_encode returns FRAME_OK");
    CHECK(wire[0] == FRAME_SOF && wire[15] == FRAME_EOF, "SOF=0xAA, EOF=0xBB");

    printf("\nSample encoded 16-byte frame (SEQ=42, CMD=0x02, ROOM=1, DEV=10, VAL=25):\n  ");
    for (int i = 0; i < FRAME_WIRE_SIZE; ++i) {
        printf("%02X ", wire[i]);
    }
    printf("\n");

    int frame_1bit_ok = 0;
    int frame_1bit_total = 0;
    for (int idx = 1; idx <= 14; ++idx) {
        for (int bit = 0; bit < 7; ++bit) {
            uint8_t noisy[FRAME_WIRE_SIZE];
            memcpy(noisy, wire, FRAME_WIRE_SIZE);
            noisy[idx] ^= (uint8_t)(1u << bit);

            SmartFrame rx;
            FrameStatus dst = frame_decode(noisy, &rx);
            frame_1bit_total++;
            if (dst == FRAME_OK &&
                rx.seq == tx.seq && rx.cmd == tx.cmd &&
                rx.room == tx.room && rx.dev == tx.dev &&
                rx.value == tx.value && rx.corrected_bits == 1) {
                frame_1bit_ok++;
            }
        }
    }
    printf("[Test 4] Frame 1-bit error repair:     %d / %d (100%%)\n", frame_1bit_ok, frame_1bit_total);
    CHECK(frame_1bit_ok == frame_1bit_total, "All 98 payload 1-bit flips repaired");

    /* 3. Test 2-bit error in same codeword (burst error -> CRC-8 must detect!) */
    int multi_detected = 0;
    int multi_total = 0;
    for (int idx = 1; idx <= 14; ++idx) {
        for (int b1 = 0; b1 < 7; ++b1) {
            for (int b2 = b1 + 1; b2 < 7; ++b2) {
                uint8_t noisy[FRAME_WIRE_SIZE];
                memcpy(noisy, wire, FRAME_WIRE_SIZE);
                noisy[idx] ^= (uint8_t)((1u << b1) | (1u << b2));

                SmartFrame rx;
                FrameStatus dst = frame_decode(noisy, &rx);
                multi_total++;
                if (dst != FRAME_OK) {
                    multi_detected++;
                }
            }
        }
    }
    printf("[Test 5] Same-nibble 2-bit detection:  %d / %d (%.2f%% rejected by CRC/LEN)\n",
           multi_detected, multi_total, 100.0 * multi_detected / multi_total);
    CHECK(multi_detected == multi_total, "All 2-bit errors in same nibble detected by CRC-8/LEN");

    /* 4. Test streaming FrameParser with garbage bytes before and between frames */
    FrameParser parser;
    frame_parser_init(&parser);
    uint8_t stream[40];
    stream[0] = 0x12; stream[1] = 0x55; stream[2] = 0xFF; /* garbage */
    memcpy(&stream[3], wire, FRAME_WIRE_SIZE);
    stream[3 + 5] ^= 0x04u; /* inject 1-bit error in stream */
    stream[19] = 0x00;
    memcpy(&stream[20], wire, FRAME_WIRE_SIZE);

    int decoded_count = 0;
    SmartFrame out;
    for (int i = 0; i < 36; ++i) {
        if (frame_parser_feed(&parser, stream[i], &out)) {
            decoded_count++;
        }
    }
    printf("[Test 6] Streaming parser w/ noise:    decoded=%d, corrected=%u, crc_err=%u\n",
           decoded_count, parser.rx_corrected, parser.rx_crc_err);
    CHECK(decoded_count == 2 && parser.rx_corrected == 1, "Streaming parser decoded 2 frames");

    printf("\n=== SUMMARY: %d passed, %d failed ===\n", g_pass, g_fail);
    return (g_fail == 0) ? 0 : 1;
}
