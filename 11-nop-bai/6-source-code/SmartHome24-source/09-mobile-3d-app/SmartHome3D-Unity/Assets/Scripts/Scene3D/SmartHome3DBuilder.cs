using System.Collections.Generic;
using UnityEngine;
using SmartHome24.Core;

namespace SmartHome24.Scene3D
{
    /// <summary>
    /// Procedurally constructs the exact 9.0m x 10.0m (90 m^2) cutaway 3D SmartHome apartment
    /// matching the functional architectural blueprint:
    ///   - Left Wing (3.5m, x in [-4.5, -1.0]): Living Room (z -5..0), Kitchen-Dining (z 0..3), WC 1 (z 3..5)
    ///   - Central Hallway (1.5m, x in [-1.0, +0.5], z in [-5.0, +5.0]) + Private Vestibule (x +0.5..+2.0, z -1..+1)
    ///   - Right Wing (4.0m, x in [+0.5, +4.5]): Bedroom 1 (z -5..-1), WC 2 (x +2..+4.5, z -1..+1), Bedroom 2 (z +1..+5)
    ///   - Plus decorative Central IoT Hub Cabinet (ESP32 + 2x PCA9685) on outer North-East corner.
    /// </summary>
    public class SmartHome3DBuilder : MonoBehaviour
    {
        public readonly List<Device3DItem> AllDeviceItems = new List<Device3DItem>();
        public bool IsNightMode { get; private set; } = true;

        private Light _sunLight;
        private TextMesh _lblLiving;
        private TextMesh _lblBed1;
        private TextMesh _lblBed2;
        private TextMesh _lblKitchen;
        private TextMesh _lblWc1;
        private TextMesh _lblWc2;

        // Live Rule 3D effect objects
        private GameObject _gasSmokeRoot;
        private Transform[] _gasSmokePuffs;
        private Light _livingHeatGlow;
        private Transform _wc1Radar;
        private Transform _wc2Radar;
        private bool _gasAlertActive;
        private bool _wc1MotionActive;
        private bool _wc2MotionActive;

        private Shader _litShader;
        private Material _baseLitMat;

        public void BuildApartment()
        {
            _baseLitMat = Resources.Load<Material>("SmartHomeLitMat");
            _litShader = _baseLitMat != null ? _baseLitMat.shader : Shader.Find("Standard");
            if (_litShader == null) _litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (_litShader == null) _litShader = Shader.Find("Sprites/Default");

            var root = new GameObject("SmartHome_Apartment_3D").transform;
            root.SetParent(transform, false);

            SetupEnvironmentLight(root);
            BuildFloorsAndWalls(root);
            BuildFurnitureAndHub(root);
            BuildAll18Devices(root);
            BuildRoomBadgesAndEffects(root);
            SetNightMode(true);
        }

        public void SetNightMode(bool night)
        {
            IsNightMode = night;
            if (_sunLight != null)
            {
                _sunLight.intensity = night ? 0.34f : 1.18f;
                _sunLight.color = night ? new Color(0.55f, 0.68f, 0.95f) : new Color(1.0f, 0.97f, 0.90f);
            }
            RenderSettings.ambientLight = night ? new Color(0.15f, 0.20f, 0.30f) : new Color(0.56f, 0.59f, 0.64f);
            if (Camera.main != null)
            {
                Camera.main.backgroundColor = night ? new Color(0.05f, 0.08f, 0.14f) : new Color(0.16f, 0.25f, 0.38f);
            }
        }

        public void SyncWithState(SmartHomeState st)
        {
            if (st == null) return;
            foreach (var item in AllDeviceItems)
            {
                item.ApplyState(st);
            }

            if (_lblLiving != null)
            {
                _lblLiving.text = $"PHÒNG KHÁCH\n{st.LivingTemp:F1}°C • {st.LivingHum:F0}%";
                _lblLiving.color = st.LivingTemp > 30f ? new Color(1f, 0.35f, 0.35f) : new Color(0.75f, 0.93f, 1f);
            }
            if (_lblBed1 != null) _lblBed1.text = $"PHÒNG NGỦ 1\nÁnh sáng {st.Bed1Lux}%";
            if (_lblBed2 != null) _lblBed2.text = $"PHÒNG NGỦ 2\nÁnh sáng {st.Bed2Lux}%";
            if (_lblKitchen != null)
            {
                _lblKitchen.text = $"PHÒNG BẾP - ĂN\nGas {st.KitchenGas}% • Tủ lạnh {st.FridgeTemp}°C";
                _lblKitchen.color = (st.KitchenGas > 60 || st.FridgeTemp > 8) ? new Color(1f, 0.32f, 0.32f) : new Color(1f, 0.88f, 0.65f);
            }
            if (_lblWc1 != null)
            {
                _lblWc1.text = st.Wc1Motion == 1 ? "WC 1\nCÓ NGƯỜI" : "WC 1";
                _lblWc1.color = st.Wc1Motion == 1 ? new Color(0.35f, 1f, 0.6f) : new Color(0.82f, 0.88f, 0.95f);
            }
            if (_lblWc2 != null)
            {
                _lblWc2.text = st.Wc2Motion == 1 ? "WC 2\nCÓ NGƯỜI" : "WC 2";
                _lblWc2.color = st.Wc2Motion == 1 ? new Color(0.35f, 1f, 0.6f) : new Color(0.82f, 0.88f, 0.95f);
            }

            // Live Rule 3D indicators
            _gasAlertActive = st.KitchenGas > 60;
            if (_gasSmokeRoot != null) _gasSmokeRoot.SetActive(_gasAlertActive);

            if (_livingHeatGlow != null)
            {
                bool hot = st.LivingTemp > 30f;
                _livingHeatGlow.enabled = hot;
                _livingHeatGlow.intensity = hot ? 2.2f : 0f;
            }

            _wc1MotionActive = st.Wc1Motion == 1;
            _wc2MotionActive = st.Wc2Motion == 1;
            if (_wc1Radar != null) _wc1Radar.gameObject.SetActive(_wc1MotionActive);
            if (_wc2Radar != null) _wc2Radar.gameObject.SetActive(_wc2MotionActive);
        }

        private void Update()
        {
            if (Camera.main != null)
            {
                Quaternion camRot = Camera.main.transform.rotation;
                if (_lblLiving != null) _lblLiving.transform.rotation = camRot;
                if (_lblBed1 != null) _lblBed1.transform.rotation = camRot;
                if (_lblBed2 != null) _lblBed2.transform.rotation = camRot;
                if (_lblKitchen != null) _lblKitchen.transform.rotation = camRot;
                if (_lblWc1 != null) _lblWc1.transform.rotation = camRot;
                if (_lblWc2 != null) _lblWc2.transform.rotation = camRot;
            }

            if (_gasAlertActive && _gasSmokePuffs != null)
            {
                for (int i = 0; i < _gasSmokePuffs.Length; i++)
                {
                    float phase = (Time.time * 0.7f + i * 0.25f) % 1f;
                    _gasSmokePuffs[i].localPosition = new Vector3(
                        Mathf.Sin(Time.time * 2f + i) * 0.22f,
                        0.4f + phase * 1.9f,
                        Mathf.Cos(Time.time * 1.8f + i) * 0.22f
                    );
                    float sc = 0.25f + phase * 0.45f;
                    _gasSmokePuffs[i].localScale = new Vector3(sc, sc, sc);
                }
            }

            AnimateRadar(_wc1Radar, _wc1MotionActive);
            AnimateRadar(_wc2Radar, _wc2MotionActive);
        }

        private void AnimateRadar(Transform radar, bool active)
        {
            if (radar == null || !active) return;
            float p = (Time.time * 1.3f) % 1f;
            float s = 0.35f + p * 1.05f;
            radar.localScale = new Vector3(s, 0.02f, s);
        }

        private void SetupEnvironmentLight(Transform root)
        {
            var sunGo = new GameObject("SunLight");
            sunGo.transform.SetParent(root, false);
            sunGo.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            _sunLight = sunGo.AddComponent<Light>();
            _sunLight.type = LightType.Directional;
            _sunLight.shadows = LightShadows.Soft;
        }

        private void BuildFloorsAndWalls(Transform root)
        {
            var arch = new GameObject("Architecture_9x10m").transform;
            arch.SetParent(root, false);

            // Outer architectural plinth (9m x 10m house + crisp border)
            CreateBox("BasePlinth", arch, new Vector3(0f, -0.18f, 0f), new Vector3(10.2f, 0.28f, 11.2f), new Color(0.08f, 0.10f, 0.15f));

            // Room floors matching 9m x 10m blueprint:
            // X: [-4.5 .. -1.0] Left Wing (3.5m) | [-1.0 .. +0.5] Hallway (1.5m) | [+0.5 .. +4.5] Right Wing (4.0m)
            // Z: [-5.0 .. +5.0] Front (-5) to Back (+5)
            Color oakWarm   = new Color(0.60f, 0.45f, 0.30f);
            Color oakBed    = new Color(0.54f, 0.41f, 0.28f);
            Color creamTile = new Color(0.76f, 0.74f, 0.68f);
            Color wcTile    = new Color(0.70f, 0.78f, 0.84f);

            // Left Wing + Central Hallway
            CreateBox("Floor_Living",    arch, new Vector3(-2.00f, 0f, -2.50f), new Vector3(5.0f, 0.08f, 5.0f), oakWarm);   // x -4.5..+0.5, z -5..0
            CreateBox("Floor_Kitchen",   arch, new Vector3(-2.75f, 0f,  1.50f), new Vector3(3.5f, 0.08f, 3.0f), creamTile); // x -4.5..-1.0, z 0..3
            CreateBox("Floor_WC1",       arch, new Vector3(-2.75f, 0f,  4.00f), new Vector3(3.5f, 0.08f, 2.0f), wcTile);    // x -4.5..-1.0, z 3..5
            CreateBox("Floor_HallBack",  arch, new Vector3(-0.25f, 0f,  2.50f), new Vector3(1.5f, 0.08f, 5.0f), creamTile); // x -1.0..+0.5, z 0..5

            // Right Wing + Private Vestibule
            CreateBox("Floor_Bed1",      arch, new Vector3( 2.50f, 0f, -3.00f), new Vector3(4.0f, 0.08f, 4.0f), oakBed);    // x +0.5..+4.5, z -5..-1
            CreateBox("Floor_Vestibule", arch, new Vector3( 1.25f, 0f,  0.00f), new Vector3(1.5f, 0.08f, 2.0f), creamTile); // x +0.5..+2.0, z -1..+1
            CreateBox("Floor_WC2",       arch, new Vector3( 3.25f, 0f,  0.00f), new Vector3(2.5f, 0.08f, 2.0f), wcTile);    // x +2.0..+4.5, z -1..+1
            CreateBox("Floor_Bed2",      arch, new Vector3( 2.50f, 0f,  3.00f), new Vector3(4.0f, 0.08f, 4.0f), oakBed);    // x +0.5..+4.5, z +1..+5

            // Cutaway walls (height 1.85m; South front wall lowered to 0.55m with double entrance door cutout)
            Color wallCol = new Color(0.86f, 0.88f, 0.91f);
            Color capCol  = new Color(0.18f, 0.22f, 0.28f);

            // Outer Perimeter Walls (9m x 10m)
            CreateWall("Wall_North", arch, new Vector3( 0.00f, 0.92f,  5.00f), new Vector3(9.16f, 1.85f, 0.16f), wallCol, capCol);
            CreateWall("Wall_West",  arch, new Vector3(-4.50f, 0.92f,  0.00f), new Vector3(0.16f, 1.85f, 10.16f), wallCol, capCol);
            CreateWall("Wall_East",  arch, new Vector3( 4.50f, 0.92f,  0.00f), new Vector3(0.16f, 1.85f, 10.16f), wallCol, capCol);

            // South Front Wall (low cutaway with 1.5m entrance doorway at x in [-3.4, -1.9])
            CreateWall("Wall_South_L", arch, new Vector3(-3.95f, 0.35f, -5.00f), new Vector3(1.18f, 0.70f, 0.16f), wallCol, capCol);
            CreateWall("Wall_South_R", arch, new Vector3( 1.30f, 0.35f, -5.00f), new Vector3(6.48f, 0.70f, 0.16f), wallCol, capCol);

            // Double Front Entrance Doors swinging inward into Living Room (matching blueprint!)
            Color woodDoor = new Color(0.55f, 0.40f, 0.26f);
            var doorL = CreateBox("FrontDoor_Left",  arch, new Vector3(-3.20f, 0.72f, -4.62f), new Vector3(0.72f, 1.44f, 0.06f), woodDoor);
            doorL.transform.rotation = Quaternion.Euler(0f, -52f, 0f);
            var doorR = CreateBox("FrontDoor_Right", arch, new Vector3(-2.10f, 0.72f, -4.62f), new Vector3(0.72f, 1.44f, 0.06f), woodDoor);
            doorR.transform.rotation = Quaternion.Euler(0f,  52f, 0f);

            // Interior Partitions — Left Wing
            // Between Living (z < 0) and Kitchen (z > 0): low/half partition leaving open pass to hallway
            CreateWall("Wall_Liv_Kit", arch, new Vector3(-2.90f, 0.55f, 0.00f), new Vector3(3.20f, 1.10f, 0.14f), wallCol, capCol);
            // Between Kitchen (z < 3) and WC 1 (z > 3)
            CreateWall("Wall_Kit_WC1", arch, new Vector3(-2.75f, 0.92f, 3.00f), new Vector3(3.50f, 1.85f, 0.14f), wallCol, capCol);
            // WC 1 East wall (x = -1.0, z 3..5) with doorway at z in [3.15, 3.95]
            CreateWall("Wall_WC1_E",   arch, new Vector3(-1.00f, 0.92f, 4.48f), new Vector3(0.14f, 1.85f, 1.04f), wallCol, capCol);

            // Interior Partitions — Right Wing (x = +0.5 wall along central hallway)
            CreateWall("Wall_Hall_Bed1", arch, new Vector3(0.50f, 0.92f, -3.00f), new Vector3(0.14f, 1.85f, 4.00f), wallCol, capCol);
            CreateWall("Wall_Hall_Bed2", arch, new Vector3(0.50f, 0.92f,  3.00f), new Vector3(0.14f, 1.85f, 4.00f), wallCol, capCol);

            // Between Bedroom 1 (z < -1) and Vestibule/WC2 (z > -1): doorway at x in [0.75, 1.55]
            CreateWall("Wall_Bed1_N", arch, new Vector3(3.02f, 0.92f, -1.00f), new Vector3(2.96f, 1.85f, 0.14f), wallCol, capCol);
            // Between Bedroom 2 (z > +1) and Vestibule/WC2 (z < +1): doorway at x in [0.75, 1.55]
            CreateWall("Wall_Bed2_S", arch, new Vector3(3.02f, 0.92f,  1.00f), new Vector3(2.96f, 1.85f, 0.14f), wallCol, capCol);
            // WC 2 West wall (x = +2.0, z -1..+1) with doorway at z in [-0.85, -0.05]
            CreateWall("Wall_WC2_W",  arch, new Vector3(2.00f, 0.92f,  0.48f), new Vector3(0.14f, 1.85f, 1.04f), wallCol, capCol);
        }

        private void BuildFurnitureAndHub(Transform root)
        {
            var furn = new GameObject("Furniture").transform;
            furn.SetParent(root, false);

            // 1. Living Room (Front-Left: x -4.5..0.5, z -5..0): L-Sofa + coffee table facing West TV wall
            CreateBox("Living_Rug",   furn, new Vector3(-2.35f, 0.05f, -2.30f), new Vector3(2.9f, 0.02f, 2.8f), new Color(0.20f, 0.27f, 0.38f));
            CreateBox("Sofa_Main",    furn, new Vector3(-1.80f, 0.28f, -1.15f), new Vector3(2.2f, 0.44f, 0.85f), new Color(0.75f, 0.71f, 0.65f));
            CreateBox("Sofa_Back",    furn, new Vector3(-1.80f, 0.58f, -0.78f), new Vector3(2.2f, 0.48f, 0.18f), new Color(0.68f, 0.64f, 0.58f));
            CreateBox("Sofa_Chaise",  furn, new Vector3(-2.55f, 0.28f, -2.15f), new Vector3(0.82f, 0.44f, 1.45f), new Color(0.75f, 0.71f, 0.65f));
            CreateBox("CoffeeTable",  furn, new Vector3(-1.55f, 0.24f, -2.45f), new Vector3(1.10f, 0.34f, 0.70f), new Color(0.45f, 0.33f, 0.22f));
            // Decorative BME280 sensor box on West wall
            CreateBox("Sensor_BME280", furn, new Vector3(-4.36f, 1.18f, -0.45f), new Vector3(0.08f, 0.24f, 0.20f), new Color(0.92f, 0.96f, 1f));

            // 2. Kitchen & Dining (Mid-Left: x -4.5..-1.0, z 0..3): L-counter + sink + 6-chair dining table
            CreateBox("Kitchen_CounterW", furn, new Vector3(-4.04f, 0.45f, 1.55f), new Vector3(0.76f, 0.84f, 2.65f), new Color(0.86f, 0.87f, 0.89f));
            CreateBox("Kitchen_CounterN", furn, new Vector3(-3.00f, 0.45f, 2.55f), new Vector3(1.85f, 0.84f, 0.72f), new Color(0.86f, 0.87f, 0.89f));
            CreateBox("Kitchen_Sink",     furn, new Vector3(-2.85f, 0.88f, 2.55f), new Vector3(0.72f, 0.04f, 0.48f), new Color(0.14f, 0.17f, 0.20f));
            // 6-chair dining table matching blueprint
            CreateBox("Dining_Table", furn, new Vector3(-2.25f, 0.42f, 1.05f), new Vector3(1.45f, 0.08f, 0.82f), new Color(0.64f, 0.48f, 0.32f));
            CreateBox("Dining_Legs",  furn, new Vector3(-2.25f, 0.20f, 1.05f), new Vector3(1.20f, 0.40f, 0.62f), new Color(0.48f, 0.35f, 0.22f));
            for (int c = -1; c <= 1; c++)
            {
                CreateBox($"Chair_N_{c}", furn, new Vector3(-2.25f + c * 0.48f, 0.28f, 1.62f), new Vector3(0.32f, 0.46f, 0.32f), new Color(0.55f, 0.40f, 0.26f));
                CreateBox($"Chair_S_{c}", furn, new Vector3(-2.25f + c * 0.48f, 0.28f, 0.48f), new Vector3(0.32f, 0.46f, 0.32f), new Color(0.55f, 0.40f, 0.26f));
            }
            // Decorative Gas Sensor box on North kitchen wall
            CreateBox("Sensor_Gas", furn, new Vector3(-3.25f, 1.38f, 2.88f), new Vector3(0.18f, 0.18f, 0.08f), new Color(0.95f, 0.95f, 0.95f));

            // 3. WC 1 (Back-Left: x -4.5..-1.0, z 3..5): 1 Toilet + 1 Vanity Sink + Presence Switch
            CreateBox("WC1_ToiletBase", furn, new Vector3(-3.75f, 0.24f, 4.35f), new Vector3(0.46f, 0.42f, 0.62f), Color.white);
            CreateBox("WC1_ToiletTank", furn, new Vector3(-3.75f, 0.56f, 4.68f), new Vector3(0.44f, 0.48f, 0.20f), Color.white);
            CreateBox("WC1_Vanity",     furn, new Vector3(-2.05f, 0.42f, 4.58f), new Vector3(0.92f, 0.74f, 0.48f), new Color(0.90f, 0.93f, 0.96f));
            CreateBox("WC1_Button",     furn, new Vector3(-1.12f, 1.15f, 4.18f), new Vector3(0.06f, 0.16f, 0.12f), new Color(0.85f, 0.35f, 0.95f));

            // 4. Bedroom 1 (Front-Right: x +0.5..+4.5, z -5..-1): Double bed + 2 nightstands against East wall
            CreateBox("Bed1_Frame",   furn, new Vector3(3.15f, 0.24f, -3.35f), new Vector3(2.15f, 0.36f, 1.90f), new Color(0.32f, 0.24f, 0.18f));
            CreateBox("Bed1_Blanket", furn, new Vector3(2.85f, 0.44f, -3.35f), new Vector3(1.55f, 0.12f, 1.82f), new Color(0.76f, 0.72f, 0.64f));
            CreateBox("Bed1_Pillow1", furn, new Vector3(3.92f, 0.48f, -2.92f), new Vector3(0.38f, 0.16f, 0.64f), Color.white);
            CreateBox("Bed1_Pillow2", furn, new Vector3(3.92f, 0.48f, -3.78f), new Vector3(0.38f, 0.16f, 0.64f), Color.white);
            CreateBox("Bed1_Tab1",    furn, new Vector3(4.05f, 0.28f, -2.05f), new Vector3(0.48f, 0.48f, 0.48f), new Color(0.55f, 0.40f, 0.26f));
            CreateBox("Bed1_Tab2",    furn, new Vector3(4.05f, 0.28f, -4.55f), new Vector3(0.48f, 0.48f, 0.48f), new Color(0.55f, 0.40f, 0.26f));

            // 5. WC 2 (Mid-Right: x +2.0..+4.5, z -1..+1): 1 Toilet + 1 Vanity Sink + Presence Switch
            CreateBox("WC2_Vanity",     furn, new Vector3(2.90f, 0.42f, 0.60f), new Vector3(0.88f, 0.74f, 0.48f), new Color(0.90f, 0.93f, 0.96f));
            CreateBox("WC2_ToiletBase", furn, new Vector3(3.90f, 0.24f, 0.42f), new Vector3(0.46f, 0.42f, 0.62f), Color.white);
            CreateBox("WC2_ToiletTank", furn, new Vector3(3.90f, 0.56f, 0.74f), new Vector3(0.44f, 0.48f, 0.20f), Color.white);
            CreateBox("WC2_Button",     furn, new Vector3(2.12f, 1.15f, 0.25f), new Vector3(0.06f, 0.16f, 0.12f), new Color(0.65f, 0.40f, 0.98f));

            // 6. Bedroom 2 (Back-Right: x +0.5..+4.5, z +1..+5): Bed against East/North wall + Desk on West wall
            CreateBox("Bed2_Frame",   furn, new Vector3(3.15f, 0.24f, 3.65f), new Vector3(2.05f, 0.36f, 1.65f), new Color(0.32f, 0.24f, 0.18f));
            CreateBox("Bed2_Blanket", furn, new Vector3(2.85f, 0.44f, 3.65f), new Vector3(1.48f, 0.12f, 1.56f), new Color(0.20f, 0.46f, 0.45f));
            CreateBox("Bed2_Pillow",  furn, new Vector3(3.88f, 0.48f, 3.65f), new Vector3(0.38f, 0.16f, 0.88f), Color.white);
            CreateBox("Bed2_Desk",    furn, new Vector3(0.94f, 0.42f, 3.10f), new Vector3(0.62f, 0.72f, 1.45f), new Color(0.55f, 0.40f, 0.26f));

            // 7. Decorative Central IoT Control Cabinet (ESP32 + 2x PCA9685) on outer North-East corner
            var hub = new GameObject("Central_IoT_Hub_Cabinet").transform;
            hub.SetParent(furn, false);
            CreateBox("Hub_Enclosure", hub, new Vector3(4.86f, 1.32f, 4.50f), new Vector3(0.34f, 0.92f, 0.95f), new Color(0.84f, 0.87f, 0.92f));
            var esp = CreateBox("Hub_ESP32", hub, new Vector3(5.04f, 1.32f, 4.72f), new Vector3(0.05f, 0.54f, 0.30f), new Color(0.08f, 0.10f, 0.14f));
            ApplyColor(esp.GetComponent<Renderer>(), new Color(0.10f, 0.14f, 0.20f), new Color(0.10f, 0.65f, 0.95f) * 0.8f);
            var pcaA = CreateBox("Hub_PCA9685_A", hub, new Vector3(5.04f, 1.48f, 4.26f), new Vector3(0.05f, 0.22f, 0.36f), new Color(0.08f, 0.45f, 0.82f));
            ApplyColor(pcaA.GetComponent<Renderer>(), new Color(0.12f, 0.55f, 0.95f), new Color(0.08f, 0.55f, 0.95f) * 0.9f);
            var pcaB = CreateBox("Hub_PCA9685_B", hub, new Vector3(5.04f, 1.16f, 4.26f), new Vector3(0.05f, 0.22f, 0.36f), new Color(0.45f, 0.25f, 0.88f));
            ApplyColor(pcaB.GetComponent<Renderer>(), new Color(0.55f, 0.32f, 0.95f), new Color(0.55f, 0.32f, 0.95f) * 0.9f);
        }

        private void BuildAll18Devices(Transform root)
        {
            var devRoot = new GameObject("InteractiveDevices_18").transform;
            devRoot.SetParent(root, false);

            var descMap = new Dictionary<string, DeviceDescriptor>();
            foreach (var d in SmartHomeState.AllDevices) descMap[d.AttrKey] = d;

            // ROOM 0: LIVING (5 devices — Front-Left x -4.5..0.5, z -5..0)
            CreateTv(devRoot,    descMap["living_tv"],     new Vector3(-4.35f, 1.05f, -2.25f), Quaternion.Euler(0, -90, 0), 1.65f);
            CreateAc(devRoot,    descMap["living_ac"],     new Vector3(-4.26f, 1.60f, -2.25f), Quaternion.Euler(0,  90, 0));
            CreateFan(devRoot,   descMap["living_fan"],    new Vector3(-2.15f, 2.08f, -2.10f));
            CreateLight(devRoot, descMap["living_light1"], new Vector3(-3.35f, 2.12f, -3.55f), new Color(1.0f, 0.96f, 0.85f), 2.8f);
            CreateLight(devRoot, descMap["living_light2"], new Vector3(-3.35f, 2.12f, -0.95f), new Color(0.95f, 0.98f, 1.0f), 2.8f);

            // ROOM 1: BED 1 (4 devices — Front-Right x +0.5..+4.5, z -5..-1)
            CreateTv(devRoot,    descMap["bed1_tv"],       new Vector3( 0.66f, 1.05f, -3.25f), Quaternion.Euler(0, -90, 0), 1.25f);
            CreateAc(devRoot,    descMap["bed1_ac"],       new Vector3( 2.95f, 1.56f, -1.20f), Quaternion.Euler(0, 180, 0));
            CreateFan(devRoot,   descMap["bed1_fan"],      new Vector3( 2.35f, 2.06f, -2.90f));
            CreateLight(devRoot, descMap["bed1_light"],    new Vector3( 2.95f, 2.10f, -2.10f), new Color(1.0f, 0.94f, 0.80f), 2.6f);

            // ROOM 2: BED 2 (4 devices — Back-Right x +0.5..+4.5, z +1..+5)
            CreateTv(devRoot,    descMap["bed2_tv"],       new Vector3( 0.66f, 1.12f,  3.10f), Quaternion.Euler(0, -90, 0), 1.20f);
            CreateAc(devRoot,    descMap["bed2_ac"],       new Vector3( 2.85f, 1.56f,  4.78f), Quaternion.Euler(0, 180, 0));
            CreateFan(devRoot,   descMap["bed2_fan"],      new Vector3( 2.45f, 2.06f,  2.85f));
            CreateLight(devRoot, descMap["bed2_light"],    new Vector3( 2.85f, 2.10f,  3.80f), new Color(1.0f, 0.94f, 0.80f), 2.6f);

            // ROOM 3: KITCHEN & DINING (3 devices — Mid-Left x -4.5..-1.0, z 0..3)
            CreateStove(devRoot,  descMap["kitchen_stove_level"], new Vector3(-4.02f, 0.90f, 1.65f));
            CreateOven(devRoot,   descMap["kitchen_oven"],        new Vector3(-3.98f, 0.45f, 1.65f), Quaternion.Euler(0, 180, 0));
            CreateFridge(devRoot, descMap["kitchen_fridge"],      new Vector3(-1.45f, 0.92f, 2.45f), Quaternion.Euler(0, -90, 0));

            // ROOM 4 & 5: WC 1 (Back-Left) & WC 2 (Mid-Right) (2 devices)
            CreateLight(devRoot, descMap["wc1_light"], new Vector3(-2.75f, 2.08f, 4.00f), Color.white, 2.4f);
            CreateLight(devRoot, descMap["wc2_light"], new Vector3( 3.25f, 2.08f, 0.00f), Color.white, 2.4f);
        }

        private void BuildRoomBadgesAndEffects(Transform root)
        {
            var fx = new GameObject("RoomBadgesAndEffects").transform;
            fx.SetParent(root, false);

            _lblLiving  = CreateFloatingLabel("Lbl_Living",  fx, new Vector3(-2.10f, 2.65f, -4.25f), "PHÒNG KHÁCH",    0.075f, new Color(0.75f, 0.93f, 1f));
            _lblKitchen = CreateFloatingLabel("Lbl_Kitchen", fx, new Vector3(-2.75f, 2.65f,  1.50f), "PHÒNG BẾP - ĂN", 0.072f, new Color(1f, 0.88f, 0.65f));
            _lblWc1     = CreateFloatingLabel("Lbl_WC1",     fx, new Vector3(-2.75f, 2.60f,  4.45f), "WC 1",           0.070f, new Color(0.82f, 0.88f, 0.95f));
            _lblBed1    = CreateFloatingLabel("Lbl_Bed1",    fx, new Vector3( 2.55f, 2.65f, -4.35f), "PHÒNG NGỦ 1",    0.072f, new Color(0.82f, 0.95f, 0.85f));
            _lblWc2     = CreateFloatingLabel("Lbl_WC2",     fx, new Vector3( 3.25f, 2.60f,  0.00f), "WC 2",           0.070f, new Color(0.85f, 0.82f, 0.98f));
            _lblBed2    = CreateFloatingLabel("Lbl_Bed2",    fx, new Vector3( 2.55f, 2.65f,  4.35f), "PHÒNG NGỦ 2",    0.072f, new Color(0.75f, 0.95f, 0.92f));

            // Rule R1: Gas alert smoke rising above induction stove
            _gasSmokeRoot = new GameObject("FX_GasAlertSmoke");
            _gasSmokeRoot.transform.SetParent(fx, false);
            _gasSmokeRoot.transform.position = new Vector3(-4.02f, 0.95f, 1.65f);
            _gasSmokePuffs = new Transform[5];
            for (int i = 0; i < 5; i++)
            {
                var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(puff.GetComponent<Collider>());
                puff.transform.SetParent(_gasSmokeRoot.transform, false);
                ApplyColor(puff.GetComponent<Renderer>(), new Color(1f, 0.30f, 0.12f), new Color(1f, 0.25f, 0.05f) * 1.4f);
                _gasSmokePuffs[i] = puff.transform;
            }
            _gasSmokeRoot.SetActive(false);

            // Rule R2: Living room warm red alert glow
            var heatGo = new GameObject("FX_LivingHeatGlow");
            heatGo.transform.SetParent(fx, false);
            heatGo.transform.position = new Vector3(-2.15f, 1.5f, -2.2f);
            _livingHeatGlow = heatGo.AddComponent<Light>();
            _livingHeatGlow.type = LightType.Point;
            _livingHeatGlow.color = new Color(1f, 0.22f, 0.15f);
            _livingHeatGlow.range = 8f;
            _livingHeatGlow.enabled = false;

            // Rule R4/R5: WC1 & WC2 motion radar rings
            _wc1Radar = CreateRadarRing("FX_WC1Radar", fx, new Vector3(-2.65f, 0.12f, 3.85f));
            _wc2Radar = CreateRadarRing("FX_WC2Radar", fx, new Vector3( 3.20f, 0.12f, -0.05f));
        }

        private Transform CreateRadarRing(string name, Transform parent, Vector3 pos)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = name;
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(parent, false);
            ring.transform.position = pos;
            ring.transform.localScale = new Vector3(0.5f, 0.02f, 0.5f);
            ApplyColor(ring.GetComponent<Renderer>(), new Color(0.15f, 0.95f, 0.70f), new Color(0.15f, 0.95f, 0.70f) * 1.5f);
            ring.SetActive(false);
            return ring.transform;
        }

        private void CreateLight(Transform parent, DeviceDescriptor desc, Vector3 pos, Color lightColor, float intensity)
        {
            var go = new GameObject("Dev_" + desc.AttrKey);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var bulb = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(bulb.GetComponent<Collider>());
            bulb.transform.SetParent(go.transform, false);
            bulb.transform.localScale = new Vector3(0.75f, 0.07f, 0.18f);

            var ptGo = new GameObject("PointLight");
            ptGo.transform.SetParent(go.transform, false);
            ptGo.transform.localPosition = new Vector3(0, -0.25f, 0);
            var lt = ptGo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = lightColor;
            lt.range = 6.2f;
            lt.intensity = 0f;

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.95f, 0.45f, 0.65f);

            var item = go.AddComponent<Device3DItem>();
            item.Descriptor = desc;
            item.GlowRenderers = new[] { bulb.GetComponent<Renderer>() };
            item.DeviceLight = lt;
            item.OnEmissionColor = lightColor;
            item.OnBaseColor = lightColor;
            item.OffBaseColor = new Color(0.28f, 0.30f, 0.34f);
            item.MaxLightIntensity = intensity;
            AllDeviceItems.Add(item);
        }

        private void CreateFan(Transform parent, DeviceDescriptor desc, Vector3 pos)
        {
            var go = new GameObject("Dev_" + desc.AttrKey);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var hub = new GameObject("BladesHub").transform;
            hub.SetParent(go.transform, false);

            var center = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(center.GetComponent<Collider>());
            center.transform.SetParent(hub, false);
            center.transform.localScale = new Vector3(0.24f, 0.08f, 0.24f);
            ApplyColor(center.GetComponent<Renderer>(), new Color(0.2f, 0.25f, 0.32f), Color.black);

            var rends = new List<Renderer>();
            for (int i = 0; i < 4; i++)
            {
                var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(blade.GetComponent<Collider>());
                blade.transform.SetParent(hub, false);
                blade.transform.localRotation = Quaternion.Euler(0, i * 90f, 0);
                blade.transform.localPosition = blade.transform.localRotation * new Vector3(0.40f, 0f, 0f);
                blade.transform.localScale = new Vector3(0.68f, 0.03f, 0.13f);
                rends.Add(blade.GetComponent<Renderer>());
            }

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(1.25f, 0.35f, 1.25f);

            var item = go.AddComponent<Device3DItem>();
            item.Descriptor = desc;
            item.FanSpinner = hub;
            item.GlowRenderers = rends.ToArray();
            item.OnEmissionColor = new Color(0.25f, 0.85f, 1f);
            item.OnBaseColor = new Color(0.60f, 0.90f, 1f);
            item.OffBaseColor = new Color(0.35f, 0.40f, 0.48f);
            AllDeviceItems.Add(item);
        }

        private void CreateTv(Transform parent, DeviceDescriptor desc, Vector3 pos, Quaternion rot, float width)
        {
            var go = new GameObject("Dev_" + desc.AttrKey);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;

            var frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(frame.GetComponent<Collider>());
            frame.transform.SetParent(go.transform, false);
            frame.transform.localScale = new Vector3(width, width * 0.56f, 0.07f);
            ApplyColor(frame.GetComponent<Renderer>(), new Color(0.08f, 0.09f, 0.11f), Color.black);

            var screen = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(screen.GetComponent<Collider>());
            screen.transform.SetParent(go.transform, false);
            screen.transform.localPosition = new Vector3(0f, 0f, -0.04f);
            screen.transform.localScale = new Vector3(width * 0.92f, width * 0.49f, 0.02f);

            var ltGo = new GameObject("TvGlow");
            ltGo.transform.SetParent(go.transform, false);
            ltGo.transform.localPosition = new Vector3(0f, 0f, -0.45f);
            var lt = ltGo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = new Color(0.35f, 0.72f, 1f);
            lt.range = 3.2f;
            lt.intensity = 0f;

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(width + 0.15f, width * 0.65f, 0.35f);

            var item = go.AddComponent<Device3DItem>();
            item.Descriptor = desc;
            item.GlowRenderers = new[] { screen.GetComponent<Renderer>() };
            item.DeviceLight = lt;
            item.OnEmissionColor = new Color(0.28f, 0.68f, 1f);
            item.OnBaseColor = new Color(0.45f, 0.82f, 1f);
            item.OffBaseColor = new Color(0.04f, 0.05f, 0.07f);
            item.MaxLightIntensity = 1.6f;
            AllDeviceItems.Add(item);
        }

        private void CreateAc(Transform parent, DeviceDescriptor desc, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject("Dev_" + desc.AttrKey);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(go.transform, false);
            body.transform.localScale = new Vector3(1.12f, 0.32f, 0.26f);
            ApplyColor(body.GetComponent<Renderer>(), new Color(0.92f, 0.95f, 0.98f), Color.black);

            var led = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(led.GetComponent<Collider>());
            led.transform.SetParent(go.transform, false);
            led.transform.localPosition = new Vector3(0f, -0.08f, 0.14f);
            led.transform.localScale = new Vector3(0.82f, 0.06f, 0.04f);

            var ribbons = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                var rib = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(rib.GetComponent<Collider>());
                rib.transform.SetParent(go.transform, false);
                rib.transform.localPosition = new Vector3(-0.30f + i * 0.30f, -0.45f, 0.22f);
                rib.transform.localScale = new Vector3(0.07f, 0.30f, 0.04f);
                ApplyColor(rib.GetComponent<Renderer>(), new Color(0.35f, 0.85f, 1f), new Color(0.25f, 0.80f, 1f) * 1.2f);
                rib.SetActive(false);
                ribbons[i] = rib.transform;
            }

            var badge = CreateFloatingLabel("Badge_" + desc.AttrKey, go.transform, new Vector3(0f, 0.35f, 0f), "AC OFF", 0.052f, new Color(0.75f, 0.9f, 1f));

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(1.25f, 0.55f, 0.55f);

            var item = go.AddComponent<Device3DItem>();
            item.Descriptor = desc;
            item.GlowRenderers = new[] { led.GetComponent<Renderer>() };
            item.AcAirRibbons = ribbons;
            item.FloatingBadge = badge;
            item.OnEmissionColor = new Color(0.15f, 0.80f, 1f);
            item.OnBaseColor = new Color(0.30f, 0.88f, 1f);
            item.OffBaseColor = new Color(0.20f, 0.24f, 0.28f);
            AllDeviceItems.Add(item);
        }

        private void CreateStove(Transform parent, DeviceDescriptor desc, Vector3 pos)
        {
            var go = new GameObject("Dev_" + desc.AttrKey);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var glass = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(glass.GetComponent<Collider>());
            glass.transform.SetParent(go.transform, false);
            glass.transform.localScale = new Vector3(0.68f, 0.05f, 0.95f);
            ApplyColor(glass.GetComponent<Renderer>(), new Color(0.07f, 0.07f, 0.09f), Color.black);

            var r1 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(r1.GetComponent<Collider>());
            r1.transform.SetParent(go.transform, false);
            r1.transform.localPosition = new Vector3(0f, 0.03f, -0.22f);
            r1.transform.localScale = new Vector3(0.34f, 0.015f, 0.34f);

            var r2 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(r2.GetComponent<Collider>());
            r2.transform.SetParent(go.transform, false);
            r2.transform.localPosition = new Vector3(0f, 0.03f, 0.22f);
            r2.transform.localScale = new Vector3(0.28f, 0.015f, 0.28f);

            var ltGo = new GameObject("StoveLight");
            ltGo.transform.SetParent(go.transform, false);
            ltGo.transform.localPosition = new Vector3(0, 0.45f, 0);
            var lt = ltGo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = new Color(1f, 0.28f, 0.08f);
            lt.range = 3.5f;
            lt.intensity = 0f;

            var badge = CreateFloatingLabel("Badge_Stove", go.transform, new Vector3(0f, 0.65f, 0f), "BẾP TẮT", 0.055f, new Color(1f, 0.7f, 0.4f));

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.88f, 0.35f, 1.05f);

            var item = go.AddComponent<Device3DItem>();
            item.Descriptor = desc;
            item.GlowRenderers = new[] { r1.GetComponent<Renderer>(), r2.GetComponent<Renderer>() };
            item.DeviceLight = lt;
            item.FloatingBadge = badge;
            item.MaxLightIntensity = 2.6f;
            AllDeviceItems.Add(item);
        }

        private void CreateOven(Transform parent, DeviceDescriptor desc, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject("Dev_" + desc.AttrKey);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(go.transform, false);
            body.transform.localScale = new Vector3(0.76f, 0.64f, 0.78f);
            ApplyColor(body.GetComponent<Renderer>(), new Color(0.18f, 0.20f, 0.24f), Color.black);

            var win = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(win.GetComponent<Collider>());
            win.transform.SetParent(go.transform, false);
            win.transform.localPosition = new Vector3(-0.39f, 0.02f, 0f);
            win.transform.localScale = new Vector3(0.04f, 0.40f, 0.54f);

            var ltGo = new GameObject("OvenLight");
            ltGo.transform.SetParent(go.transform, false);
            ltGo.transform.localPosition = new Vector3(-0.6f, 0.1f, 0f);
            var lt = ltGo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = new Color(1f, 0.52f, 0.12f);
            lt.range = 2.8f;
            lt.intensity = 0f;

            var badge = CreateFloatingLabel("Badge_Oven", go.transform, new Vector3(-0.6f, 0.38f, 0f), "LÒ OFF", 0.052f, new Color(1f, 0.75f, 0.4f));

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.95f, 0.72f, 0.88f);

            var item = go.AddComponent<Device3DItem>();
            item.Descriptor = desc;
            item.GlowRenderers = new[] { win.GetComponent<Renderer>() };
            item.DeviceLight = lt;
            item.FloatingBadge = badge;
            item.OnEmissionColor = new Color(1f, 0.50f, 0.08f);
            item.OnBaseColor = new Color(1f, 0.65f, 0.20f);
            item.OffBaseColor = new Color(0.08f, 0.09f, 0.11f);
            item.MaxLightIntensity = 1.9f;
            AllDeviceItems.Add(item);
        }

        private void CreateFridge(Transform parent, DeviceDescriptor desc, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject("Dev_" + desc.AttrKey);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(go.transform, false);
            body.transform.localScale = new Vector3(0.78f, 1.72f, 0.84f);
            ApplyColor(body.GetComponent<Renderer>(), new Color(0.76f, 0.80f, 0.85f), Color.black);

            var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(strip.GetComponent<Collider>());
            strip.transform.SetParent(go.transform, false);
            strip.transform.localPosition = new Vector3(-0.40f, 0.32f, 0f);
            strip.transform.localScale = new Vector3(0.04f, 0.52f, 0.12f);

            var badge = CreateFloatingLabel("Badge_Fridge", go.transform, new Vector3(0f, 1.20f, 0f), "TỦ LẠNH 4°C", 0.052f, new Color(0.45f, 0.95f, 0.65f));

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.95f, 1.85f, 0.98f);

            var item = go.AddComponent<Device3DItem>();
            item.Descriptor = desc;
            item.GlowRenderers = new[] { strip.GetComponent<Renderer>() };
            item.FloatingBadge = badge;
            item.OnEmissionColor = new Color(0.15f, 0.95f, 0.50f);
            item.OnBaseColor = new Color(0.25f, 0.95f, 0.55f);
            item.OffBaseColor = new Color(0.25f, 0.28f, 0.32f);
            AllDeviceItems.Add(item);
        }

        private void CreateWall(string name, Transform parent, Vector3 pos, Vector3 scale, Color wallCol, Color capCol)
        {
            CreateBox(name, parent, pos, scale, wallCol);
            CreateBox(name + "_Cap", parent, pos + new Vector3(0, scale.y * 0.5f + 0.025f, 0), new Vector3(scale.x + 0.02f, 0.05f, scale.z + 0.02f), capCol);
        }

        private GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Color col)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            ApplyColor(go.GetComponent<Renderer>(), col, Color.black);
            return go;
        }

        private void ApplyColor(Renderer r, Color baseCol, Color emitCol)
        {
            if (r == null) return;
            var mat = _baseLitMat != null ? new Material(_baseLitMat) : new Material(_litShader);
            if (mat.HasProperty("_Color")) mat.color = baseCol;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
            if (mat.HasProperty("_EmissionColor"))
            {
                if (emitCol.maxColorComponent > 0.01f) mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emitCol);
            }
            r.material = mat;
        }

        private TextMesh CreateFloatingLabel(string name, Transform parent, Vector3 localPos, string text, float charSize, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.characterSize = charSize;
            tm.fontSize = 42;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = col;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null)
            {
                tm.font = font;
                var mr = go.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = font.material;
            }
            return tm;
        }
    }
}
