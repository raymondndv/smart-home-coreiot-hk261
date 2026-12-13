#ifndef CRYPTO_AES_H
#define CRYPTO_AES_H

#include <stddef.h>
#include <stdint.h>
#include <stdbool.h>

#ifdef __cplusplus
extern "C" {
#endif

#define AES128_KEY_SIZE   16u
#define AES128_BLOCK_SIZE 16u

/*
 * Encrypt plaintext using AES-128-CBC with PKCS7 padding.
 * Output buffer format: Base64( IV[16] || Ciphertext[...] ), null-terminated.
 *
 * Parameters:
 *   key16       : 16-byte AES-128 key
 *   iv16        : 16-byte random IV (caller provides fresh random IV per message)
 *   plaintext   : Input bytes
 *   pt_len      : Length of plaintext in bytes
 *   b64_out     : Output buffer for null-terminated Base64 string
 *   b64_out_cap : Capacity of b64_out (recommended >= ((16 + pt_len + 16) * 4 / 3) + 8)
 *
 * Returns length of Base64 string (> 0) on success, or -1 on error.
 */
int aes128_cbc_encrypt_b64(const uint8_t key16[AES128_KEY_SIZE],
                           const uint8_t iv16[AES128_BLOCK_SIZE],
                           const uint8_t *plaintext,
                           size_t pt_len,
                           char *b64_out,
                           size_t b64_out_cap);

/*
 * Decrypt Base64( IV[16] || Ciphertext[...] ) using AES-128-CBC + PKCS7 unpadding.
 *
 * Returns decrypted plaintext length (>= 0) on success, or -1 on error.
 * Null-terminates pt_out if pt_out_cap > decrypted_len.
 */
int aes128_cbc_decrypt_b64(const uint8_t key16[AES128_KEY_SIZE],
                           const char *b64_in,
                           uint8_t *pt_out,
                           size_t pt_out_cap);

/* Base64 helpers */
int base64_encode(const uint8_t *in, size_t in_len, char *out, size_t out_cap);
int base64_decode(const char *in, uint8_t *out, size_t out_cap);

/* Low-level single-block AES-128 (for FIPS-197 test vector verification) */
void aes128_encrypt_block(const uint8_t key16[16], const uint8_t in[16], uint8_t out[16]);
void aes128_decrypt_block(const uint8_t key16[16], const uint8_t in[16], uint8_t out[16]);

#ifdef __cplusplus
}
#endif

#endif /* CRYPTO_AES_H */
