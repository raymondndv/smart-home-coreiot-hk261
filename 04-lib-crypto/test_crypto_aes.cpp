#include <stdio.h>
#include <stdint.h>
#include <string.h>
#include "crypto_aes.h"

int main(void) {
    printf("=== UNIT TEST: 04-lib-crypto (AES-128-CBC + PKCS7 + Base64) ===\n\n");
    int fail = 0;

    /* 1. Official FIPS-197 Appendix B Test Vector */
    const uint8_t fips_key[16] = {
        0x2b,0x7e,0x15,0x16,0x28,0xae,0xd2,0xa6,
        0xab,0xf7,0x15,0x88,0x09,0xcf,0x4f,0x3c
    };
    const uint8_t fips_pt[16] = {
        0x32,0x43,0xf6,0xa8,0x88,0x5a,0x30,0x8d,
        0x31,0x31,0x98,0xa2,0xe0,0x37,0x07,0x34
    };
    const uint8_t fips_expected[16] = {
        0x39,0x25,0x84,0x1d,0x02,0xdc,0x09,0xfb,
        0xdc,0x11,0x85,0x97,0x19,0x6a,0x0b,0x32
    };
    uint8_t ct[16], pt[16];
    aes128_encrypt_block(fips_key, fips_pt, ct);
    aes128_decrypt_block(fips_key, ct, pt);

    if (memcmp(ct, fips_expected, 16) == 0 && memcmp(pt, fips_pt, 16) == 0) {
        printf("[PASS] Test 1: FIPS-197 AES-128 single block encrypt/decrypt\n");
    } else {
        printf("[FAIL] Test 1: FIPS-197 vector mismatch!\n");
        fail++;
    }

    /* 2. SmartHome JSON telemetry CBC + PKCS7 + Base64 roundtrip */
    const uint8_t key[16] = {
        'S','m','a','r','t','H','o','m','e','2','4','K','e','y','1','6'
    };
    const uint8_t iv1[16] = {
        0x01,0x02,0x03,0x04,0x05,0x06,0x07,0x08,
        0x09,0x0a,0x0b,0x0c,0x0d,0x0e,0x0f,0x10
    };
    const uint8_t iv2[16] = {
        0x10,0x20,0x30,0x40,0x50,0x60,0x70,0x80,
        0x90,0xa0,0xb0,0xc0,0xd0,0xe0,0xf0,0x00
    };

    const char *msg = "{\"t\":26.5,\"h\":64.0,\"g\":18,\"ft\":4,\"l1\":55,\"l2\":40,\"seq\":7}";
    char b64_1[256], b64_2[256];
    uint8_t dec1[256], dec2[256];

    int l1 = aes128_cbc_encrypt_b64(key, iv1, (const uint8_t*)msg, strlen(msg), b64_1, sizeof(b64_1));
    int l2 = aes128_cbc_encrypt_b64(key, iv2, (const uint8_t*)msg, strlen(msg), b64_2, sizeof(b64_2));
    int d1 = aes128_cbc_decrypt_b64(key, b64_1, dec1, sizeof(dec1));
    int d2 = aes128_cbc_decrypt_b64(key, b64_2, dec2, sizeof(dec2));

    if (l1 > 0 && l2 > 0 && strcmp(b64_1, b64_2) != 0) {
        printf("[PASS] Test 2: Different IVs produce different Base64 ciphertexts\n");
    } else {
        printf("[FAIL] Test 2: IV uniqueness check failed!\n");
        fail++;
    }

    if (d1 == (int)strlen(msg) && strcmp((char*)dec1, msg) == 0 &&
        d2 == (int)strlen(msg) && strcmp((char*)dec2, msg) == 0) {
        printf("[PASS] Test 3: AES-128-CBC PKCS7 decrypt matches original JSON\n");
    } else {
        printf("[FAIL] Test 3: Decrypted text mismatch!\n");
        fail++;
    }

    printf("\nPlaintext : %s\n", msg);
    printf("Cipher IV1: %s\n", b64_1);
    printf("Cipher IV2: %s\n", b64_2);
    printf("\n=== SUMMARY: %s ===\n", fail == 0 ? "ALL PASSED" : "FAILED");
    return fail;
}
