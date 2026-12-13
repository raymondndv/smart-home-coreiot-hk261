HUONG DAN SU DUNG THU VIEN 04-lib-crypto (AES-128-CBC + PKCS7 + Base64)
=======================================================================
1. Cac file can copy vao Wokwi (khong phu thuoc thu vien ngoai):
   - crypto_aes.h
   - crypto_aes.cpp

2. Dinh dang chuoi dau ra:
   Base64( IV[16 byte ngau nhien] || Ciphertext AES-128-CBC PKCS7 )

3. Cach ma hoa tren ESP32:
   uint8_t iv[16];
   for (int i = 0; i < 16; i += 4) {
       uint32_t r = esp_random();
       memcpy(&iv[i], &r, 4);
   }
   char enc_b64[256];
   aes128_cbc_encrypt_b64(AES_KEY_16B, iv, (const uint8_t*)json, strlen(json), enc_b64, sizeof(enc_b64));

4. Bien dich va chay unit test tren PC:
   g++ -O2 -Wall test_crypto_aes.cpp crypto_aes.cpp -o test_crypto_aes.exe
   ./test_crypto_aes.exe
