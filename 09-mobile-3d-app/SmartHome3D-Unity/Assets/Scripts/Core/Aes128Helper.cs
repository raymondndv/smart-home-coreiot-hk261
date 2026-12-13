using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace SmartHome24.Core
{
    /// <summary>
    /// AES-128-CBC + PKCS7 decryption matching ESP32 04-lib-crypto (Base64(IV[16] || Ciphertext)).
    /// </summary>
    public static class Aes128Helper
    {
        public struct DecryptResult
        {
            public bool Success;
            public string IvHex;
            public string Plaintext;
            public string Error;
        }

        public static DecryptResult DecryptBase64(string base64Payload, string key16Ascii)
        {
            var res = new DecryptResult { Success = false };
            try
            {
                if (string.IsNullOrEmpty(base64Payload))
                {
                    res.Error = "Empty payload";
                    return res;
                }
                byte[] keyBytes = Encoding.UTF8.GetBytes(key16Ascii ?? "");
                if (keyBytes.Length != 16)
                {
                    res.Error = "AES-128 key must be exactly 16 bytes";
                    return res;
                }

                byte[] raw = Convert.FromBase64String(base64Payload.Trim());
                if (raw.Length < 32 || (raw.Length - 16) % 16 != 0)
                {
                    res.Error = "Invalid ciphertext length";
                    return res;
                }

                byte[] iv = new byte[16];
                byte[] ct = new byte[raw.Length - 16];
                Buffer.BlockCopy(raw, 0, iv, 0, 16);
                Buffer.BlockCopy(raw, 16, ct, 0, ct.Length);

                var sb = new StringBuilder(32);
                for (int i = 0; i < 16; i++) sb.Append(iv[i].ToString("x2"));
                res.IvHex = sb.ToString();

                using (var aes = Aes.Create())
                {
                    aes.KeySize = 128;
                    aes.BlockSize = 128;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;
                    aes.Key = keyBytes;
                    aes.IV = iv;

                    using (var decryptor = aes.CreateDecryptor())
                    using (var ms = new MemoryStream(ct))
                    using (var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                    using (var sr = new StreamReader(cs, Encoding.UTF8))
                    {
                        res.Plaintext = sr.ReadToEnd();
                    }
                }

                res.Success = true;
                return res;
            }
            catch (Exception ex)
            {
                res.Error = ex.Message;
                return res;
            }
        }
    }
}
