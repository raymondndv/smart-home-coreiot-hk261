"""
One-click CoreIoT Provisioning Script for SmartHome-01 (Nhom 24)
Run when app.coreiot.io is online:
    python 06-coreiot/setup_coreiot.py

Actions performed:
  1. Logs in as Tenant Admin and retrieves active Access Token of SmartHome-01
  2. Creates Customer "SmartHome Team" (if not present) and assigns SmartHome-01 to it
  3. Imports/updates Dashboard "SmartHome 24 - 6 Rooms Dashboard" & assigns to Customer
  4. Imports/updates Rule Chain "SmartHome 24 - 5 Rules (R1-R5)" and links it from Root Rule Chain
"""
import json
import os
import requests

BASE = "https://app.coreiot.io"
EMAIL = "nhombtlhethongnhung@gmail.com"
PASS  = "sinhvienbachkhoa@123"
DIR   = os.path.dirname(os.path.abspath(__file__))


def main():
    r = requests.post(f"{BASE}/api/auth/login", json={"username": EMAIL, "password": PASS}, timeout=20)
    if r.status_code != 200:
        print(f"[ERROR] CoreIoT unavailable (HTTP {r.status_code}). Try again when app.coreiot.io is up.")
        return
    hdr = {"X-Authorization": f"Bearer {r.json()['token']}", "Content-Type": "application/json"}

    # 1. Device & Active Access Token
    dev = requests.get(f"{BASE}/api/tenant/devices?deviceName=SmartHome", headers=hdr, timeout=15).json()
    dev_id = dev["id"]["id"]
    creds = requests.get(f"{BASE}/api/device/{dev_id}/credentials", headers=hdr, timeout=15).json()
    print(f"[1] Device: SmartHome-01 | ID={dev_id} | AccessToken={creds.get('credentialsId')}")

    # 2. Customer "SmartHome Team" + Assign Device
    custs = requests.get(f"{BASE}/api/customers?pageSize=50&page=0", headers=hdr, timeout=15).json().get("data", [])
    cust = next((c for c in custs if c["title"] == "SmartHome Team"), None)
    if not cust:
        cust = requests.post(f"{BASE}/api/customer", headers=hdr, json={"title": "SmartHome Team"}, timeout=15).json()
        print(f"[2] Created Customer 'SmartHome Team': {cust['id']['id']}")
    else:
        print(f"[2] Found Customer 'SmartHome Team': {cust['id']['id']}")
    cust_id = cust["id"]["id"]
    requests.post(f"{BASE}/api/customer/{cust_id}/device/{dev_id}", headers=hdr, timeout=15)
    print(f"    Assigned SmartHome-01 -> SmartHome Team")

    # 3. Dashboard 6 rooms
    with open(os.path.join(DIR, "dashboard_smarthome24.json"), "r", encoding="utf-8") as f:
        dash_cfg = json.load(f)
    dash_cfg["configuration"]["entityAliases"]["alias_smarthome01"]["filter"]["singleEntity"]["id"] = dev_id
    existing_dash = requests.get(f"{BASE}/api/tenant/dashboards?pageSize=50&page=0", headers=hdr, timeout=15).json().get("data", [])
    found_dash = next((d for d in existing_dash if d["title"] == dash_cfg["title"]), None)
    if found_dash:
        dash_cfg["id"] = found_dash["id"]
    saved_dash = requests.post(f"{BASE}/api/dashboard", headers=hdr, json=dash_cfg, timeout=15).json()
    dash_id = saved_dash["id"]["id"]
    requests.post(f"{BASE}/api/customer/{cust_id}/dashboard/{dash_id}", headers=hdr, timeout=15)
    print(f"[3] Dashboard ready: {saved_dash['title']} (ID={dash_id}) & assigned to SmartHome Team")

    # 4. Rule Chain (R1-R5)
    with open(os.path.join(DIR, "rulechain_smarthome24.json"), "r", encoding="utf-8") as f:
        rc_bundle = json.load(f)
    rcs = requests.get(f"{BASE}/api/ruleChains?pageSize=50&page=0", headers=hdr, timeout=15).json().get("data", [])
    found_rc = next((x for x in rcs if x["name"] == rc_bundle["ruleChain"]["name"]), None)
    rc_payload = rc_bundle["ruleChain"]
    if found_rc:
        rc_payload["id"] = found_rc["id"]
    saved_rc = requests.post(f"{BASE}/api/ruleChain", headers=hdr, json=rc_payload, timeout=15).json()
    rc_id = saved_rc["id"]["id"]

    meta = rc_bundle["metadata"]
    meta["ruleChainId"] = {"entityType": "RULE_CHAIN", "id": rc_id}
    r_meta = requests.post(f"{BASE}/api/ruleChain/metadata", headers=hdr, json=meta, timeout=15)
    print(f"[4] Rule Chain '{saved_rc['name']}' saved (ID={rc_id}, metadata HTTP {r_meta.status_code})")

    # Link Root Rule Chain -> SmartHome 24 Rule Chain on Post telemetry
    root_rc = next((x for x in rcs if x.get("root")), None)
    if root_rc:
        root_meta = requests.get(f"{BASE}/api/ruleChain/{root_rc['id']['id']}/metadata", headers=hdr, timeout=15).json()
        with open(os.path.join(DIR, "root_rulechain_backup.json"), "w", encoding="utf-8") as f:
            json.dump(root_meta, f, indent=2, ensure_ascii=False)
        save_ts_idx = next((i for i, n in enumerate(root_meta["nodes"]) if "Save Timeseries" in n["name"]), None)
        if save_ts_idx is not None:
            rc_conns = root_meta.get("ruleChainConnections") or []
            already = any(c.get("targetRuleChainId", {}).get("id") == rc_id for c in rc_conns)
            if not already:
                rc_conns.append({
                    "fromIndex": save_ts_idx,
                    "targetRuleChainId": {"entityType": "RULE_CHAIN", "id": rc_id},
                    "additionalInfo": {"layoutX": 1100, "layoutY": 200, "ruleChainNodeId": "rule-chain-node-smarthome24"},
                    "type": "Success"
                })
                root_meta["ruleChainConnections"] = rc_conns
                r_root = requests.post(f"{BASE}/api/ruleChain/metadata", headers=hdr, json=root_meta, timeout=15)
                print(f"    Linked Root Rule Chain -> SmartHome 24 Rules (HTTP {r_root.status_code})")
            else:
                print("    Root Rule Chain already linked to SmartHome 24 Rules.")

    print("\n[DONE] CoreIoT provisioning completed successfully!")


if __name__ == "__main__":
    main()
