import json
import requests

BASE = "https://app.coreiot.io"
EMAIL = "nhombtlhethongnhung@gmail.com"
PASS  = "sinhvienbachkhoa@123"

for BASE in ["http://app.coreiot.io", "https://app.coreiot.io"]:
    try:
        r = requests.post(f"{BASE}/api/auth/login", json={"username": EMAIL, "password": PASS}, timeout=15, allow_redirects=False)
        print(BASE, "LOGIN:", r.status_code, r.headers.get("Location"), r.text[:200])
        if r.status_code == 200:
            break
    except Exception as e:
        print(BASE, "ERR:", e)
r.raise_for_status()
token = r.json()["token"]
hdr = {"X-Authorization": f"Bearer {token}", "Content-Type": "application/json"}

dev = requests.get(f"{BASE}/api/tenant/devices?deviceName=SmartHome-01", headers=hdr, timeout=15).json()
dev_id = dev["id"]["id"]
creds = requests.get(f"{BASE}/api/device/{dev_id}/credentials", headers=hdr, timeout=15).json()
print("DEVICE:", dev["name"], "ID:", dev_id, "CUSTOMER:", dev.get("customerId"))
print("ACTIVE ACCESS TOKEN:", creds.get("credentialsId"))

custs = requests.get(f"{BASE}/api/customers?pageSize=20&page=0", headers=hdr, timeout=15).json()
print("CUSTOMERS:", [(c["title"], c["id"]["id"]) for c in custs.get("data", [])])

dashs = requests.get(f"{BASE}/api/tenant/dashboards?pageSize=20&page=0", headers=hdr, timeout=15).json()
print("DASHBOARDS:", [(d["title"], d["id"]["id"]) for d in dashs.get("data", [])])

rcs = requests.get(f"{BASE}/api/ruleChains?pageSize=20&page=0", headers=hdr, timeout=15).json()
for rc in rcs.get("data", []):
    print("RULECHAIN:", rc["name"], "ID:", rc["id"]["id"], "ROOT:", rc.get("root"))
    if rc.get("root"):
        meta = requests.get(f"{BASE}/api/ruleChain/{rc['id']['id']}/metadata", headers=hdr, timeout=15).json()
        with open("06-coreiot/root_rulechain_backup.json", "w", encoding="utf-8") as f:
            json.dump(meta, f, indent=2, ensure_ascii=False)
        print("  Saved backup of Root Rule Chain -> 06-coreiot/root_rulechain_backup.json")
        print("  Nodes:", [(i, n["name"], n["type"]) for i, n in enumerate(meta.get("nodes", []))])
