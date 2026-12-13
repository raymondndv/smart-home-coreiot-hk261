#include "crypto_aes.h"
#include <string.h>

/* ============================================================================
 * Self-contained FIPS-197 AES-128 (CBC + PKCS7 + Base64)
 * Portable C/C++: compiles cleanly on PC (GCC/Clang/MSVC) and ESP32/Wokwi.
 * ============================================================================ */

static const uint8_t SBOX[256] = {
  0x63,0x7c,0x77,0x7b,0xf2,0x6b,0x6f,0xc5,0x30,0x01,0x67,0x2b,0xfe,0xd7,0xab,0x76,
  0xca,0x82,0xc9,0x7d,0xfa,0x59,0x47,0xf0,0xad,0xd4,0xa2,0xaf,0x9c,0xa4,0x72,0xc0,
  0xb7,0xfd,0x93,0x26,0x36,0x3f,0xf7,0xcc,0x34,0xa5,0xe5,0xf1,0x71,0xd8,0x31,0x15,
  0x04,0xc7,0x23,0xc3,0x18,0x96,0x05,0x9a,0x07,0x12,0x80,0xe2,0xeb,0x27,0xb2,0x75,
  0x09,0x83,0x2c,0x1a,0x1b,0x6e,0x5a,0xa0,0x52,0x3b,0xd6,0xb3,0x29,0xe3,0x2f,0x84,
  0x53,0xd1,0x00,0xed,0x20,0xfc,0xb1,0x5b,0x6a,0xcb,0xbe,0x39,0x4a,0x4c,0x58,0xcf,
  0xd0,0xef,0xaa,0xfb,0x43,0x4d,0x33,0x85,0x45,0xf9,0x02,0x7f,0x50,0x3c,0x9f,0xa8,
  0x51,0xa3,0x40,0x8f,0x92,0x9d,0x38,0xf5,0xbc,0xb6,0xda,0x21,0x10,0xff,0xf3,0xd2,
  0xcd,0x0c,0x13,0xec,0x5f,0x97,0x44,0x17,0xc4,0xa7,0x7e,0x3d,0x64,0x5d,0x19,0x73,
  0x60,0x81,0x4f,0xdc,0x22,0x2a,0x90,0x88,0x46,0xee,0xb8,0x14,0xde,0x5e,0x0b,0xdb,
  0xe0,0x32,0x3a,0x0a,0x49,0x06,0x24,0x5c,0xc2,0xd3,0xac,0x62,0x91,0x95,0xe4,0x79,
  0xe7,0xc8,0x37,0x6d,0x8d,0xd5,0x4e,0xa9,0x6c,0x56,0xf4,0xea,0x65,0x7a,0xae,0x08,
  0xba,0x78,0x25,0x2e,0x1c,0xa6,0xb4,0xc6,0xe8,0xdd,0x74,0x1f,0x4b,0xbd,0x8b,0x8a,
  0x70,0x3e,0xb5,0x66,0x48,0x03,0xf6,0x0e,0x61,0x35,0x57,0xb9,0x86,0xc1,0x1d,0x9e,
  0xe1,0xf8,0x98,0x11,0x69,0xd9,0x8e,0x94,0x9b,0x1e,0x87,0xe9,0xce,0x55,0x28,0xdf,
  0x8c,0xa1,0x89,0x0d,0xbf,0xe6,0x42,0x68,0x41,0x99,0x2d,0x0f,0xb0,0x54,0xbb,0x16
};

static const uint8_t INV_SBOX[256] = {
  0x52,0x09,0x6a,0xd5,0x30,0x36,0xa5,0x38,0xbf,0x40,0xa3,0x9e,0x81,0xf3,0xd7,0xfb,
  0x7c,0xe3,0x39,0x82,0x9b,0x2f,0xff,0x87,0x34,0x8e,0x43,0x44,0xc4,0xde,0xe9,0xcb,
  0x54,0x7b,0x94,0x32,0xa6,0xc2,0x23,0x3d,0xee,0x4c,0x95,0x0b,0x42,0xfa,0xc3,0x4e,
  0x08,0x2e,0xa1,0x66,0x28,0xd9,0x24,0xb2,0x76,0x5b,0xa2,0x49,0x6d,0x8b,0xd1,0x25,
  0x72,0xf8,0xf6,0x64,0x86,0x68,0x98,0x16,0xd4,0xa4,0x5c,0xcc,0x5d,0x65,0xb6,0x92,
  0x6c,0x70,0x48,0x50,0xfd,0xed,0xb9,0xda,0x5e,0x15,0x46,0x57,0xa7,0x8d,0x9d,0x84,
  0x90,0xd8,0xab,0x00,0x8c,0xbc,0xd3,0x0a,0xf7,0xe4,0x58,0x05,0xb8,0xb3,0x45,0x06,
  0xd0,0x2c,0x1e,0x8f,0xca,0x3f,0x0f,0x02,0xc1,0xaf,0xbd,0x03,0x01,0x13,0x8a,0x6b,
  0x3a,0x91,0x11,0x41,0x4f,0x67,0xdc,0xea,0x97,0xf2,0xcf,0xce,0xf0,0xb4,0xe6,0x73,
  0x96,0xac,0x74,0x22,0xe7,0xad,0x35,0x85,0xe2,0xf9,0x37,0xe8,0x1c,0x75,0xdf,0x6e,
  0x47,0xf1,0x1a,0x71,0x1d,0x29,0xc5,0x89,0x6f,0xb7,0x62,0x0e,0xaa,0x18,0xbe,0x1b,
  0xfc,0x56,0x3e,0x4b,0xc6,0xd2,0x79,0x20,0x9a,0xdb,0xc0,0xfe,0x78,0xcd,0x5a,0xf4,
  0x1f,0xdd,0xa8,0x33,0x88,0x07,0xc7,0x31,0xb1,0x12,0x10,0x59,0x27,0x80,0xec,0x5f,
  0x60,0x51,0x7f,0xa9,0x19,0xb5,0x4a,0x0d,0x2d,0xe5,0x7a,0x9f,0x93,0xc9,0x9c,0xef,
  0xa0,0xe0,0x3b,0x4d,0xae,0x2a,0xf5,0xb0,0xc8,0xeb,0xbb,0x3c,0x83,0x53,0x99,0x61,
  0x17,0x2b,0x04,0x7e,0xba,0x77,0xd6,0x26,0xe1,0x69,0x14,0x63,0x55,0x21,0x0c,0x7d
};

static const uint8_t RCON[11] = {
  0x00, 0x01, 0x02, 0x04, 0x08, 0x10, 0x20, 0x40, 0x80, 0x1b, 0x36
};

static uint8_t xtime(uint8_t x) {
    return (uint8_t)((x << 1) ^ (((x >> 7) & 1u) * 0x1bu));
}

static uint8_t gmul(uint8_t a, uint8_t b) {
    uint8_t p = 0;
    for (int i = 0; i < 8; ++i) {
        if (b & 1u) p ^= a;
        uint8_t hi = (uint8_t)(a & 0x80u);
        a <<= 1;
        if (hi) a ^= 0x1bu;
        b >>= 1;
    }
    return p;
}

static void key_expansion(const uint8_t key[16], uint8_t rk[176]) {
    memcpy(rk, key, 16);
    for (int i = 4; i < 44; ++i) {
        uint8_t temp[4];
        memcpy(temp, &rk[(i - 1) * 4], 4);
        if (i % 4 == 0) {
            uint8_t t = temp[0];
            temp[0] = SBOX[temp[1]] ^ RCON[i / 4];
            temp[1] = SBOX[temp[2]];
            temp[2] = SBOX[temp[3]];
            temp[3] = SBOX[t];
        }
        for (int j = 0; j < 4; ++j) {
            rk[i * 4 + j] = rk[(i - 4) * 4 + j] ^ temp[j];
        }
    }
}

static void add_round_key(uint8_t s[16], const uint8_t *rk) {
    for (int i = 0; i < 16; ++i) s[i] ^= rk[i];
}

static void sub_bytes(uint8_t s[16]) {
    for (int i = 0; i < 16; ++i) s[i] = SBOX[s[i]];
}

static void inv_sub_bytes(uint8_t s[16]) {
    for (int i = 0; i < 16; ++i) s[i] = INV_SBOX[s[i]];
}

static void shift_rows(uint8_t s[16]) {
    uint8_t t;
    /* Row 1: shift left 1 */
    t = s[1]; s[1] = s[5]; s[5] = s[9]; s[9] = s[13]; s[13] = t;
    /* Row 2: shift left 2 */
    t = s[2]; s[2] = s[10]; s[10] = t;
    t = s[6]; s[6] = s[14]; s[14] = t;
    /* Row 3: shift left 3 (= right 1) */
    t = s[15]; s[15] = s[11]; s[11] = s[7]; s[7] = s[3]; s[3] = t;
}

static void inv_shift_rows(uint8_t s[16]) {
    uint8_t t;
    /* Row 1: shift right 1 */
    t = s[13]; s[13] = s[9]; s[9] = s[5]; s[5] = s[1]; s[1] = t;
    /* Row 2: shift right 2 */
    t = s[2]; s[2] = s[10]; s[10] = t;
    t = s[6]; s[6] = s[14]; s[14] = t;
    /* Row 3: shift right 3 (= left 1) */
    t = s[3]; s[3] = s[7]; s[7] = s[11]; s[11] = s[15]; s[15] = t;
}

static void mix_columns(uint8_t s[16]) {
    for (int c = 0; c < 4; ++c) {
        int i = c * 4;
        uint8_t a0 = s[i], a1 = s[i+1], a2 = s[i+2], a3 = s[i+3];
        uint8_t t = a0 ^ a1 ^ a2 ^ a3;
        s[i]   ^= t ^ xtime(a0 ^ a1);
        s[i+1] ^= t ^ xtime(a1 ^ a2);
        s[i+2] ^= t ^ xtime(a2 ^ a3);
        s[i+3] ^= t ^ xtime(a3 ^ a0);
    }
}

static void inv_mix_columns(uint8_t s[16]) {
    for (int c = 0; c < 4; ++c) {
        int i = c * 4;
        uint8_t a0 = s[i], a1 = s[i+1], a2 = s[i+2], a3 = s[i+3];
        s[i]   = gmul(a0, 14) ^ gmul(a1, 11) ^ gmul(a2, 13) ^ gmul(a3, 9);
        s[i+1] = gmul(a0, 9)  ^ gmul(a1, 14) ^ gmul(a2, 11) ^ gmul(a3, 13);
        s[i+2] = gmul(a0, 13) ^ gmul(a1, 9)  ^ gmul(a2, 14) ^ gmul(a3, 11);
        s[i+3] = gmul(a0, 11) ^ gmul(a1, 13) ^ gmul(a2, 9)  ^ gmul(a3, 14);
    }
}

void aes128_encrypt_block(const uint8_t key16[16], const uint8_t in[16], uint8_t out[16]) {
    uint8_t rk[176];
    key_expansion(key16, rk);
    memcpy(out, in, 16);

    add_round_key(out, rk);
    for (int r = 1; r <= 9; ++r) {
        sub_bytes(out);
        shift_rows(out);
        mix_columns(out);
        add_round_key(out, &rk[r * 16]);
    }
    sub_bytes(out);
    shift_rows(out);
    add_round_key(out, &rk[160]);
}

void aes128_decrypt_block(const uint8_t key16[16], const uint8_t in[16], uint8_t out[16]) {
    uint8_t rk[176];
    key_expansion(key16, rk);
    memcpy(out, in, 16);

    add_round_key(out, &rk[160]);
    for (int r = 9; r >= 1; --r) {
        inv_shift_rows(out);
        inv_sub_bytes(out);
        add_round_key(out, &rk[r * 16]);
        inv_mix_columns(out);
    }
    inv_shift_rows(out);
    inv_sub_bytes(out);
    add_round_key(out, rk);
}

/* ============================================================================
 * Base64 Encode / Decode
 * ============================================================================ */

static const char B64_TAB[] =
    "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";

int base64_encode(const uint8_t *in, size_t in_len, char *out, size_t out_cap) {
    size_t needed = ((in_len + 2u) / 3u) * 4u + 1u;
    if (out_cap < needed) return -1;

    size_t o = 0;
    for (size_t i = 0; i < in_len; i += 3) {
        uint32_t v = ((uint32_t)in[i]) << 16;
        if (i + 1 < in_len) v |= ((uint32_t)in[i + 1]) << 8;
        if (i + 2 < in_len) v |= ((uint32_t)in[i + 2]);

        out[o++] = B64_TAB[(v >> 18) & 0x3Fu];
        out[o++] = B64_TAB[(v >> 12) & 0x3Fu];
        out[o++] = (i + 1 < in_len) ? B64_TAB[(v >> 6) & 0x3Fu] : '=';
        out[o++] = (i + 2 < in_len) ? B64_TAB[v & 0x3Fu] : '=';
    }
    out[o] = '\0';
    return (int)o;
}

static int b64_val(char c) {
    if (c >= 'A' && c <= 'Z') return c - 'A';
    if (c >= 'a' && c <= 'z') return c - 'a' + 26;
    if (c >= '0' && c <= '9') return c - '0' + 52;
    if (c == '+') return 62;
    if (c == '/') return 63;
    return -1;
}

int base64_decode(const char *in, uint8_t *out, size_t out_cap) {
    size_t len = strlen(in);
    if (len == 0 || (len % 4u) != 0) return -1;

    size_t o = 0;
    for (size_t i = 0; i < len; i += 4) {
        int v0 = b64_val(in[i]);
        int v1 = b64_val(in[i + 1]);
        int v2 = (in[i + 2] == '=') ? 0 : b64_val(in[i + 2]);
        int v3 = (in[i + 3] == '=') ? 0 : b64_val(in[i + 3]);
        if (v0 < 0 || v1 < 0 || v2 < 0 || v3 < 0) return -1;

        uint32_t triple = ((uint32_t)v0 << 18) | ((uint32_t)v1 << 12) |
                          ((uint32_t)v2 << 6)  | (uint32_t)v3;
        if (o >= out_cap) return -1;
        out[o++] = (uint8_t)((triple >> 16) & 0xFFu);
        if (in[i + 2] != '=') {
            if (o >= out_cap) return -1;
            out[o++] = (uint8_t)((triple >> 8) & 0xFFu);
        }
        if (in[i + 3] != '=') {
            if (o >= out_cap) return -1;
            out[o++] = (uint8_t)(triple & 0xFFu);
        }
    }
    return (int)o;
}

/* ============================================================================
 * AES-128-CBC + PKCS7 + Base64(IV || Ciphertext)
 * ============================================================================ */

#define AES_MAX_RAW_BUF 512u

int aes128_cbc_encrypt_b64(const uint8_t key16[AES128_KEY_SIZE],
                           const uint8_t iv16[AES128_BLOCK_SIZE],
                           const uint8_t *plaintext,
                           size_t pt_len,
                           char *b64_out,
                           size_t b64_out_cap) {
    if (!key16 || !iv16 || !plaintext || !b64_out) return -1;

    uint8_t pad_len = (uint8_t)(AES128_BLOCK_SIZE - (pt_len % AES128_BLOCK_SIZE));
    size_t ct_len = pt_len + pad_len;
    size_t total_len = AES128_BLOCK_SIZE + ct_len;
    if (total_len > AES_MAX_RAW_BUF) return -1;

    uint8_t raw[AES_MAX_RAW_BUF];
    memcpy(raw, iv16, AES128_BLOCK_SIZE);

    uint8_t prev[AES128_BLOCK_SIZE];
    memcpy(prev, iv16, AES128_BLOCK_SIZE);

    for (size_t off = 0; off < ct_len; off += AES128_BLOCK_SIZE) {
        uint8_t blk[AES128_BLOCK_SIZE];
        for (size_t j = 0; j < AES128_BLOCK_SIZE; ++j) {
            size_t idx = off + j;
            uint8_t p = (idx < pt_len) ? plaintext[idx] : pad_len;
            blk[j] = p ^ prev[j];
        }
        aes128_encrypt_block(key16, blk, &raw[AES128_BLOCK_SIZE + off]);
        memcpy(prev, &raw[AES128_BLOCK_SIZE + off], AES128_BLOCK_SIZE);
    }

    return base64_encode(raw, total_len, b64_out, b64_out_cap);
}

int aes128_cbc_decrypt_b64(const uint8_t key16[AES128_KEY_SIZE],
                           const char *b64_in,
                           uint8_t *pt_out,
                           size_t pt_out_cap) {
    if (!key16 || !b64_in || !pt_out) return -1;

    uint8_t raw[AES_MAX_RAW_BUF];
    int raw_len = base64_decode(b64_in, raw, sizeof(raw));
    if (raw_len < (int)(2 * AES128_BLOCK_SIZE)) return -1;

    size_t ct_len = (size_t)raw_len - AES128_BLOCK_SIZE;
    if ((ct_len % AES128_BLOCK_SIZE) != 0) return -1;

    uint8_t plain[AES_MAX_RAW_BUF];
    const uint8_t *prev = raw; /* IV is first 16 bytes */

    for (size_t off = 0; off < ct_len; off += AES128_BLOCK_SIZE) {
        const uint8_t *ct_blk = &raw[AES128_BLOCK_SIZE + off];
        uint8_t dec_blk[AES128_BLOCK_SIZE];
        aes128_decrypt_block(key16, ct_blk, dec_blk);
        for (size_t j = 0; j < AES128_BLOCK_SIZE; ++j) {
            plain[off + j] = dec_blk[j] ^ prev[j];
        }
        prev = ct_blk;
    }

    /* Validate PKCS7 padding */
    uint8_t pad = plain[ct_len - 1u];
    if (pad == 0 || pad > AES128_BLOCK_SIZE) return -1;
    for (size_t i = ct_len - pad; i < ct_len; ++i) {
        if (plain[i] != pad) return -1;
    }

    size_t pt_len = ct_len - pad;
    if (pt_len > pt_out_cap) return -1;
    memcpy(pt_out, plain, pt_len);
    if (pt_len < pt_out_cap) pt_out[pt_len] = '\0';
    return (int)pt_len;
}
