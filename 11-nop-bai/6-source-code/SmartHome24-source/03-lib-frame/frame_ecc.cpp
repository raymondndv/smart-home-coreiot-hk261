#include "frame_ecc.h"
#include <string.h>

/*
 * Hamming(7,4) bit layout in 7-bit codeword (bit 7 is always 0):
 *   pos 1 (bit 0) = p1 = d0 ^ d1 ^ d3
 *   pos 2 (bit 1) = p2 = d0 ^ d2 ^ d3
 *   pos 3 (bit 2) = d0
 *   pos 4 (bit 3) = p4 = d1 ^ d2 ^ d3
 *   pos 5 (bit 4) = d1
 *   pos 6 (bit 5) = d2
 *   pos 7 (bit 6) = d3
 *   bit 7         = 0 (ensures codeword is in 0x00..0x7F, never matches SOF 0xAA / EOF 0xBB)
 */
uint8_t hamming74_encode_nibble(uint8_t nibble) {
    uint8_t d0 = (nibble >> 0) & 1u;
    uint8_t d1 = (nibble >> 1) & 1u;
    uint8_t d2 = (nibble >> 2) & 1u;
    uint8_t d3 = (nibble >> 3) & 1u;

    uint8_t p1 = d0 ^ d1 ^ d3;
    uint8_t p2 = d0 ^ d2 ^ d3;
    uint8_t p4 = d1 ^ d2 ^ d3;

    uint8_t cw = (uint8_t)((p1 << 0) |
                           (p2 << 1) |
                           (d0 << 2) |
                           (p4 << 3) |
                           (d1 << 4) |
                           (d2 << 5) |
                           (d3 << 6));
    return cw; /* bit 7 is guaranteed 0 */
}

uint8_t hamming74_decode_nibble(uint8_t codeword, bool *corrected) {
    bool bit7_err = (codeword & 0x80u) != 0;
    uint8_t cw = codeword & 0x7Fu;

    uint8_t b0 = (cw >> 0) & 1u;
    uint8_t b1 = (cw >> 1) & 1u;
    uint8_t b2 = (cw >> 2) & 1u;
    uint8_t b3 = (cw >> 3) & 1u;
    uint8_t b4 = (cw >> 4) & 1u;
    uint8_t b5 = (cw >> 5) & 1u;
    uint8_t b6 = (cw >> 6) & 1u;

    uint8_t s1 = b0 ^ b2 ^ b4 ^ b6;
    uint8_t s2 = b1 ^ b2 ^ b5 ^ b6;
    uint8_t s4 = b3 ^ b4 ^ b5 ^ b6;
    uint8_t syndrome = (uint8_t)(s1 | (s2 << 1) | (s4 << 2));

    bool did_correct = bit7_err;
    if (syndrome >= 1u && syndrome <= 7u) {
        cw ^= (uint8_t)(1u << (syndrome - 1u));
        did_correct = true;
    }

    if (corrected != NULL) {
        *corrected = did_correct;
    }

    uint8_t d0 = (cw >> 2) & 1u;
    uint8_t d1 = (cw >> 4) & 1u;
    uint8_t d2 = (cw >> 5) & 1u;
    uint8_t d3 = (cw >> 6) & 1u;

    return (uint8_t)((d0 << 0) | (d1 << 1) | (d2 << 2) | (d3 << 3));
}

void hamming74_encode_byte(uint8_t byte_val, uint8_t out2[2]) {
    out2[0] = hamming74_encode_nibble((uint8_t)((byte_val >> 4) & 0x0Fu));
    out2[1] = hamming74_encode_nibble((uint8_t)(byte_val & 0x0Fu));
}

uint8_t hamming74_decode_byte(const uint8_t in2[2], uint8_t *corrected_count) {
    bool c_hi = false;
    bool c_lo = false;
    uint8_t hi = hamming74_decode_nibble(in2[0], &c_hi);
    uint8_t lo = hamming74_decode_nibble(in2[1], &c_lo);
    if (corrected_count != NULL) {
        *corrected_count = (uint8_t)((c_hi ? 1u : 0u) + (c_lo ? 1u : 0u));
    }
    return (uint8_t)((hi << 4) | lo);
}

/* CRC-8, polynomial 0x07, initial value 0x00 */
uint8_t crc8_compute(const uint8_t *data, size_t len) {
    uint8_t crc = 0x00u;
    for (size_t i = 0; i < len; ++i) {
        crc ^= data[i];
        for (int b = 0; b < 8; ++b) {
            if (crc & 0x80u) {
                crc = (uint8_t)((crc << 1) ^ 0x07u);
            } else {
                crc = (uint8_t)(crc << 1);
            }
        }
    }
    return crc;
}

FrameStatus frame_encode(const SmartFrame *frame, uint8_t wire_out[FRAME_WIRE_SIZE]) {
    if (frame == NULL || wire_out == NULL) {
        return FRAME_ERR_NULL;
    }

    uint8_t raw[FRAME_RAW_MIDDLE];
    raw[0] = FRAME_DATA_LEN;
    raw[1] = frame->seq;
    raw[2] = frame->cmd;
    raw[3] = frame->room;
    raw[4] = frame->dev;
    raw[5] = frame->value;
    raw[6] = crc8_compute(raw, 6);

    wire_out[0] = FRAME_SOF;
    for (size_t i = 0; i < FRAME_RAW_MIDDLE; ++i) {
        hamming74_encode_byte(raw[i], &wire_out[1u + i * 2u]);
    }
    wire_out[FRAME_WIRE_SIZE - 1u] = FRAME_EOF;
    return FRAME_OK;
}

FrameStatus frame_decode(const uint8_t wire_in[FRAME_WIRE_SIZE], SmartFrame *frame_out) {
    if (wire_in == NULL || frame_out == NULL) {
        return FRAME_ERR_NULL;
    }

    if (wire_in[0] != FRAME_SOF || wire_in[FRAME_WIRE_SIZE - 1u] != FRAME_EOF) {
        return FRAME_ERR_SOF_EOF;
    }

    uint8_t raw[FRAME_RAW_MIDDLE];
    uint8_t total_corrected = 0;

    for (size_t i = 0; i < FRAME_RAW_MIDDLE; ++i) {
        uint8_t corr = 0;
        raw[i] = hamming74_decode_byte(&wire_in[1u + i * 2u], &corr);
        total_corrected = (uint8_t)(total_corrected + corr);
    }

    if (raw[0] != FRAME_DATA_LEN) {
        return FRAME_ERR_LEN;
    }

    uint8_t expected_crc = crc8_compute(raw, 6);
    if (raw[6] != expected_crc) {
        return FRAME_ERR_CRC;
    }

    frame_out->seq = raw[1];
    frame_out->cmd = raw[2];
    frame_out->room = raw[3];
    frame_out->dev = raw[4];
    frame_out->value = raw[5];
    frame_out->corrected_bits = total_corrected;
    return FRAME_OK;
}

void frame_parser_init(FrameParser *parser) {
    if (parser == NULL) {
        return;
    }
    memset(parser, 0, sizeof(FrameParser));
}

bool frame_parser_feed(FrameParser *parser, uint8_t byte_in, SmartFrame *frame_out) {
    if (parser == NULL || frame_out == NULL) {
        return false;
    }

    if (!parser->in_frame) {
        if (byte_in == FRAME_SOF) {
            parser->buf[0] = byte_in;
            parser->idx = 1;
            parser->in_frame = true;
        }
        return false;
    }

    /* Resync immediately if an unexpected SOF appears before EOF */
    if (byte_in == FRAME_SOF && parser->idx < (FRAME_WIRE_SIZE - 1u)) {
        parser->rx_framing_err++;
        parser->buf[0] = byte_in;
        parser->idx = 1;
        return false;
    }

    parser->buf[parser->idx++] = byte_in;

    if (parser->idx >= FRAME_WIRE_SIZE) {
        parser->in_frame = false;
        parser->idx = 0;

        FrameStatus st = frame_decode(parser->buf, frame_out);
        if (st == FRAME_OK) {
            parser->rx_ok++;
            if (frame_out->corrected_bits > 0) {
                parser->rx_corrected++;
            }
            return true;
        } else if (st == FRAME_ERR_CRC) {
            parser->rx_crc_err++;
        } else {
            parser->rx_framing_err++;
        }
    }
    return false;
}
