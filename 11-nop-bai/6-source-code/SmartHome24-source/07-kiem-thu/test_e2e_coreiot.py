"""
End-to-End CoreIoT Verification Script (TC1, TC2, TC3, TC7)
Run while Wokwi simulation is running and app.coreiot.io is online:
    python 07-kiem-thu/test_e2e_coreiot.py
"""
import base64
import json
import time
import requests
from Crypto.Cipher import AES
from Crypto.Util.Padding import unpad

BASE = "https://app.coreiot.io"
EMAIL = "member@smarthome24.vn"
PASS  = "YOUR_PASSWORD"
AES_KEY = b"YOUR_AES_KEY_16B"


def decrypt_aes_b64(b64_str: str) -> str:
    raw = base64.b64decode(b64_str)
    iv, ct = raw[:16], raw[16:]
    pt = unpad(AES.new(AES_KEY, AES.MODE_CBC, iv).decrypt(ct), 16)
    return pt.decode("utf-8")


def main():
    r = requests.post(f"{BASE}/api/auth/login", json={"username": EMAIL, "password": PASS}, timeout=15)
    if r.status_code != 200:
        print(f"[SKIP/FAIL] CoreIoT HTTP {r.status_code} (server unavailable)")
        return
    hdr = {"X-Authorization": f"Bearer {r.json()['token']}", "Content-Type": "application/json"}
    dev = requests.get(f"{BASE}/api/tenant/devices?deviceName=SmartHome", headers=hdr, timeout=15).json()
    dev_id = dev["id"]["id"]
    print(f"Connected to SmartHome-01 ({dev_id})")

    # TC7: Check latest telemetry + decrypt AES-128 enc_payload
    ts = requests.get(
        f"{BASE}/api/plugins/telemetry/DEVICE/{dev_id}/values/timeseries?keys=living_temp,living_hum,kitchen_gas,fridge_temp,enc_payload",
        headers=hdr, timeout=15
    ).json()
    enc_list = ts.get("enc_payload", [])
    if enc_list:
        b64_val = enc_list[0]["value"]
        plain = decrypt_aes_b64(b64_val)
        print(f"[TC7 PASS] AES-128 enc_payload decrypted: {plain}")
    else:
        print("[TC7 WARN] No enc_payload telemetry yet (start Wokwi simulation first)")

    # TC1, TC2, TC3: Send live two-way RPC setDevice and measure latency
    tests = [
        ("TC1 Living Light1 ON",  {"room": 0, "dev": 4,  "value": 1}),
        ("TC2 Bed1 AC Temp=25C",  {"room": 1, "dev": 10, "value": 25}),
        ("TC3 Kitchen Stove L5",  {"room": 3, "dev": 6,  "value": 5}),
    ]
    for name, params in tests:
        t0 = time.perf_counter()
        resp = requests.post(
            f"{BASE}/api/plugins/rpc/twoway/{dev_id}",
            headers=hdr,
            json={"method": "setDevice", "params": params, "timeout": 5000},
            timeout=10,
        )
        ms = int((time.perf_counter() - t0) * 1000)
        print(f"[{name}] HTTP {resp.status_code} ({ms} ms): {resp.text}")


if __name__ == "__main__":
    main()
