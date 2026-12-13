#ifndef FRAME_ECC_H
#define FRAME_ECC_H

#include <stddef.h>
#include <stdint.h>
#include <stdbool.h>

#ifdef __cplusplus
extern "C" {
#endif

/* Protocol constants (Contract v1.0) */
#define FRAME_SOF           0xAAu
#define FRAME_EOF           0xBBu
#define FRAME_DATA_LEN      0x05u  /* SEQ, CMD, ROOM, DEV, VALUE */
#define FRAME_RAW_MIDDLE    7u     /* LEN + 5 data bytes + CRC */
#define FRAME_WIRE_SIZE     16u    /* SOF(1) + 7*2(14) + EOF(1) */

/* Command codes (CMD) */
#define CMD_SENSOR_REPORT   0x01u  /* End Device -> Gateway */
#define CMD_CONTROL_DEVICE  0x02u  /* Gateway -> End Device */
#define CMD_ACK             0x03u  /* End Device -> Gateway */

/* ACK status codes (VALUE when CMD == CMD_ACK) */
#define ACK_OK              0x00u
#define ACK_ERR_UNSUPPORTED 0x01u
#define ACK_ERR_INVALID_VAL 0x02u

/* Decode return codes */
typedef enum {
    FRAME_OK = 0,
    FRAME_ERR_SOF_EOF = -1,
    FRAME_ERR_LEN = -2,
    FRAME_ERR_CRC = -3,
    FRAME_ERR_NULL = -4
} FrameStatus;

/* Decoded logical frame */
typedef struct {
    uint8_t seq;
    uint8_t cmd;
    uint8_t room;
    uint8_t dev;
    uint8_t value;
    uint8_t corrected_bits; /* Total 1-bit errors corrected by Hamming(7,4) */
} SmartFrame;

/* Streaming UART byte-by-byte parser */
typedef struct {
    uint8_t buf[FRAME_WIRE_SIZE];
    uint8_t idx;
    bool in_frame;
    uint32_t rx_ok;
    uint32_t rx_corrected;
    uint32_t rx_crc_err;
    uint32_t rx_framing_err;
} FrameParser;

/* Low-level Hamming(7,4) & CRC-8 API */
uint8_t hamming74_encode_nibble(uint8_t nibble);
uint8_t hamming74_decode_nibble(uint8_t codeword, bool *corrected);
void    hamming74_encode_byte(uint8_t byte_val, uint8_t out2[2]);
uint8_t hamming74_decode_byte(const uint8_t in2[2], uint8_t *corrected_count);
uint8_t crc8_compute(const uint8_t *data, size_t len);

/* Frame encode / decode API */
FrameStatus frame_encode(const SmartFrame *frame, uint8_t wire_out[FRAME_WIRE_SIZE]);
FrameStatus frame_decode(const uint8_t wire_in[FRAME_WIRE_SIZE], SmartFrame *frame_out);

/* Streaming parser API (for UART1 / UART2) */
void frame_parser_init(FrameParser *parser);
/* Returns true when a valid frame has been decoded into frame_out */
bool frame_parser_feed(FrameParser *parser, uint8_t byte_in, SmartFrame *frame_out);

#ifdef __cplusplus
}
#endif

#endif /* FRAME_ECC_H */
