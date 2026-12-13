HUONG DAN CAU HINH COREIOT (06-coreiot)
=======================================
1. Tu dong cau hinh bang 1 lenh (khi app.coreiot.io dang hoat dong):
   python 06-coreiot/setup_coreiot.py

   Script se tu dong:
   - Kiem tra Device SmartHome-01 va in ra Access Token dang hoat dong.
   - Tao Customer "SmartHome Team" va gan device SmartHome-01.
   - Import Dashboard "SmartHome 24 - 6 Rooms Dashboard" va chia se cho Customer.
   - Import Rule Chain "SmartHome 24 - 5 Rules (R1-R5)" (gom R1 Gas>60,
     R2 Temp>30, R3 Tu lanh>8, R4 WC1 30s, R5 WC2 30s) va noi vao Root Rule Chain.

2. Hoac import thu cong tren giao dien web app.coreiot.io:
   - Dashboards -> (+) -> Import dashboard -> chon file dashboard_smarthome24.json
   - Rule Chains -> (+) -> Import rule chain -> chon file rulechain_smarthome24.json
     Sau do mo Root Rule Chain, noi dau ra "Success" cua node "Save Timeseries"
     sang node Rule Chain "SmartHome 24 - 5 Rules (R1-R5)".
