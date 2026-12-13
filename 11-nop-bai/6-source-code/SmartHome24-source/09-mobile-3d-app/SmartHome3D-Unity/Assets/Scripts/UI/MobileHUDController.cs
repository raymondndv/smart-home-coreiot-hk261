using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SmartHome24.Core;
using SmartHome24.Scene3D;

namespace SmartHome24.UI
{
    /// <summary>
    /// Landscape Mobile-First HUD (1920x1080) designed for wide-angle 3D house inspection:
    ///   - 2-column centered Landscape Login Card
    ///   - Slim unified Top Bar (Sync + Alarms + 4 Tabs + Day/Night + Logout)
    ///   - Panoramic 3D View with Bottom Floating Room Chips (9m x 10m floor plan)
    ///   - Right-side Quick Control Card when tapping any 3D appliance (never blocks bottom view)
    /// </summary>
    public class MobileHUDController : MonoBehaviour
    {
        private CoreIoTClient _client;
        private SmartHome3DBuilder _builder;
        private TouchCameraController _cam;
        private Font _font;

        private GameObject _loginPanel;
        private GameObject _mainShell;
        private InputField _inpEmail, _inpPass, _inpJwt, _inpDevice, _inpAes;
        private Text _txtLoginErr;
        private Button _btnLogin;

        private Text _txtSync, _txtAlarmPill, _txtDayNight;
        private GameObject _tab3dOverlay, _tabDevices, _tabAlarms, _tabSystem;
        private Button[] _navButtons = new Button[4];
        private int _activeTab = 0;

        // Dynamic lists
        private readonly Dictionary<string, Text> _devBtnLabels = new Dictionary<string, Text>();
        private readonly Dictionary<string, Image> _devBtnBgs = new Dictionary<string, Image>();
        private readonly Dictionary<string, Text> _setpointLabels = new Dictionary<string, Text>();
        private Text _txtStoveLevel;
        private Text _txtSensorsSummary;
        private Transform _alarmListRoot;
        private Text _txtAesBadge, _txtAesRaw, _txtAesIv, _txtAesPlain, _txtRpcLog;

        // 3D Tap Right-Side Quick Control Panel (Landscape)
        private GameObject _sheetRoot;
        private Text _sheetTitle, _sheetSub, _sheetPowerText, _sheetExtraLabel;
        private Image _sheetPowerBg;
        private GameObject _sheetExtraRow;
        private DeviceDescriptor _selectedDevice;

        // Theme colors
        private static readonly Color ColBg = new Color(0.05f, 0.08f, 0.14f, 0.96f);
        private static readonly Color ColCard = new Color(0.09f, 0.13f, 0.21f, 0.95f);
        private static readonly Color ColCard2 = new Color(0.14f, 0.19f, 0.29f, 0.95f);
        private static readonly Color ColAccent = new Color(0.22f, 0.74f, 0.97f, 1f);
        private static readonly Color ColOk = new Color(0.13f, 0.77f, 0.37f, 1f);
        private static readonly Color ColDanger = new Color(0.93f, 0.27f, 0.27f, 1f);
        private static readonly Color ColMuted = new Color(0.62f, 0.69f, 0.79f, 1f);

        public void Initialize(CoreIoTClient client, SmartHome3DBuilder builder, TouchCameraController cam)
        {
            _client = client;
            _builder = builder;
            _cam = cam;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            BuildCanvas();

            _client.OnStateChanged += RefreshUI;
            _cam.OnDeviceTapped += Handle3DDeviceTapped;
        }

        private void OnDestroy()
        {
            if (_client != null) _client.OnStateChanged -= RefreshUI;
            if (_cam != null) _cam.OnDeviceTapped -= Handle3DDeviceTapped;
        }

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("MobileHUD_Canvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            BuildLoginScreen(canvasGo.transform);
            BuildMainShell(canvasGo.transform);

            _loginPanel.SetActive(true);
            _mainShell.SetActive(false);
        }

        private void BuildLoginScreen(Transform root)
        {
            _loginPanel = CreatePanel("LoginScreen", root, ColBg);
            StretchFull(_loginPanel);

            // Centered 2-column landscape card
            var card = CreatePanel("LoginCard", _loginPanel.transform, ColCard);
            var cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.10f, 0.08f);
            cardRt.anchorMax = new Vector2(0.90f, 0.92f);
            cardRt.offsetMin = Vector2.zero;
            cardRt.offsetMax = Vector2.zero;

            var hlg = card.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(44, 44, 38, 38);
            hlg.spacing = 40;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            // Left Column: Branding & Floor Plan Summary
            var leftCol = CreatePanel("LoginLeft", card.transform, new Color(0.07f, 0.11f, 0.18f, 0.95f));
            AddLayoutElem(leftCol, 560, 0, 0.9f);
            var lv = leftCol.AddComponent<VerticalLayoutGroup>();
            lv.padding = new RectOffset(36, 36, 40, 36);
            lv.spacing = 18;
            lv.childControlWidth = true;
            lv.childControlHeight = false;

            CreateText("Badge", leftCol.transform, "NHÓM 24 • UNITY 6 MOBILE 3D (LANDSCAPE)", 20, ColAccent, FontStyle.Bold, 30);
            CreateText("Title", leftCol.transform, "SmartHome 3D\nCoreIoT", 52, Color.white, FontStyle.Bold, 128);
            CreateText("Sub", leftCol.transform, "Mặt bằng công năng 9m × 10m (90 m²)\nKết nối HTTPS trực tiếp app.coreiot.io", 23, ColMuted, FontStyle.Normal, 66);
            CreateText("Features", leftCol.transform,
                "• Cánh trái (3.5m): Khách (5m) • Bếp-Ăn (3m) • WC 1 (2m)\n" +
                "• Hành lang trục giữa (1.5m) tách biệt khu chung & riêng\n" +
                "• Cánh phải (4.0m): Ngủ 1 (4m) • WC 2 (2m) • Ngủ 2 (4m)\n" +
                "• 18 thiết bị 3D tương tác • 7 cảm biến • 5 Rule R1–R5\n" +
                "• Giải mã trực tiếp AES-128-CBC bằng C# Native",
                20, new Color(0.84f, 0.90f, 0.98f), FontStyle.Normal, 250);

            // Right Column: Credentials & Actions
            var rightCol = new GameObject("LoginRight", typeof(RectTransform));
            rightCol.transform.SetParent(card.transform, false);
            AddLayoutElem(rightCol, 680, 0, 1.1f);
            var rv = rightCol.AddComponent<VerticalLayoutGroup>();
            rv.padding = new RectOffset(8, 8, 8, 8);
            rv.spacing = 12;
            rv.childControlWidth = true;
            rv.childControlHeight = false;

            _inpEmail = CreateLabeledInput(rightCol.transform, "Email CoreIoT (Customer User)", "member@smarthome24.vn", false);
            _inpPass = CreateLabeledInput(rightCol.transform, "Mật khẩu", "YOUR_PASSWORD", true);
            _inpJwt = CreateLabeledInput(rightCol.transform, "Hoặc dán JWT Token (tùy chọn)", "", false);

            var devRow = CreateHRow(rightCol.transform, 94);
            var devLeft = new GameObject("DevLeft", typeof(RectTransform));
            devLeft.transform.SetParent(devRow.transform, false);
            AddLayoutElem(devLeft, 300, 94, 1);
            var dlv = devLeft.AddComponent<VerticalLayoutGroup>();
            dlv.spacing = 4; dlv.childControlWidth = true; dlv.childControlHeight = false;
            _inpDevice = CreateLabeledInput(devLeft.transform, "Tên thiết bị (Device)", "SmartHome", false);

            var devRight = new GameObject("DevRight", typeof(RectTransform));
            devRight.transform.SetParent(devRow.transform, false);
            AddLayoutElem(devRight, 300, 94, 1);
            var drv = devRight.AddComponent<VerticalLayoutGroup>();
            drv.spacing = 4; drv.childControlWidth = true; drv.childControlHeight = false;
            _inpAes = CreateLabeledInput(devRight.transform, "Khóa AES-128 (16 ký tự)", "YOUR_AES_KEY_16B", false);

            _txtLoginErr = CreateText("LoginErr", rightCol.transform, "", 20, new Color(1f, 0.55f, 0.55f), FontStyle.Normal, 32);
            _txtLoginErr.gameObject.SetActive(false);

            var btnRow = CreateHRow(rightCol.transform, 74);
            _btnLogin = CreateButton(btnRow.transform, "ĐĂNG NHẬP COREIOT LIVE", ColAccent, new Color(0.03f, 0.15f, 0.25f), 72, () =>
            {
                _txtLoginErr.gameObject.SetActive(false);
                _btnLogin.interactable = false;
                _client.Login(_inpEmail.text, _inpPass.text, _inpJwt.text, _inpDevice.text, _inpAes.text, (ok, msg) =>
                {
                    _btnLogin.interactable = true;
                    if (ok)
                    {
                        _loginPanel.SetActive(false);
                        _mainShell.SetActive(true);
                        SwitchTab(0);
                        RefreshUI();
                    }
                    else
                    {
                        _txtLoginErr.text = "Lỗi: " + msg;
                        _txtLoginErr.gameObject.SetActive(true);
                    }
                });
            });
            AddLayoutElem(_btnLogin.gameObject, 360, 72, 1.2f);

            var btnDemo = CreateButton(btnRow.transform, "DEMO 3D OFFLINE", ColCard2, Color.white, 72, () =>
            {
                _client.StartDemoOffline(_inpAes.text);
                _loginPanel.SetActive(false);
                _mainShell.SetActive(true);
                SwitchTab(0);
                RefreshUI();
            });
            AddLayoutElem(btnDemo.gameObject, 260, 72, 0.8f);
        }

        private void BuildMainShell(Transform root)
        {
            _mainShell = new GameObject("MainShell", typeof(RectTransform));
            _mainShell.transform.SetParent(root, false);
            StretchFull(_mainShell);

            // Unified Slim Top Bar (height 84px) — leaves maximum vertical height for 3D house!
            var topBar = CreatePanel("TopBar", _mainShell.transform, new Color(0.05f, 0.08f, 0.14f, 0.92f));
            var topRt = topBar.GetComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0, 1);
            topRt.anchorMax = new Vector2(1, 1);
            topRt.pivot = new Vector2(0.5f, 1);
            topRt.sizeDelta = new Vector2(0, 84);

            var topRow = topBar.AddComponent<HorizontalLayoutGroup>();
            topRow.padding = new RectOffset(20, 20, 12, 12);
            topRow.spacing = 10;
            topRow.childControlHeight = true;
            topRow.childControlWidth = false;

            _txtSync = CreateText("SyncTxt", topBar.transform, "Đồng bộ...", 21, ColOk, FontStyle.Bold, 56);
            AddLayoutElem(_txtSync.gameObject, 340, 56, 1);

            // 4 Navigation Tab Pills integrated right into TopBar for Landscape
            string[] navTitles = { "3D Toàn cảnh", "18 Thiết bị", "Cảnh báo", "AES & RPC" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                _navButtons[i] = CreateButton(topBar.transform, navTitles[i], ColCard2, Color.white, 56, () => SwitchTab(idx));
                _navButtons[i].GetComponentInChildren<Text>().fontSize = 20;
                AddLayoutElem(_navButtons[i].gameObject, 175, 56, 0);
            }

            _txtAlarmPill = CreateText("AlarmPill", topBar.transform, "0 CB", 20, ColMuted, FontStyle.Bold, 56);
            _txtAlarmPill.alignment = TextAnchor.MiddleCenter;
            AddLayoutElem(_txtAlarmPill.gameObject, 95, 56, 0);

            var btnNight = CreateButton(topBar.transform, "Đêm", ColCard2, Color.white, 56, () =>
            {
                bool nextNight = !_builder.IsNightMode;
                _builder.SetNightMode(nextNight);
                _txtDayNight.text = nextNight ? "Đêm" : "Ngày";
            });
            _txtDayNight = btnNight.GetComponentInChildren<Text>();
            _txtDayNight.fontSize = 20;
            AddLayoutElem(btnNight.gameObject, 105, 56, 0);

            var btnOut = CreateButton(topBar.transform, "Thoát", new Color(0.45f, 0.14f, 0.16f), Color.white, 56, () =>
            {
                _client.Logout();
                _sheetRoot.SetActive(false);
                _mainShell.SetActive(false);
                _loginPanel.SetActive(true);
            });
            btnOut.GetComponentInChildren<Text>().fontSize = 20;
            AddLayoutElem(btnOut.gameObject, 105, 56, 0);

            // Content Area below slim TopBar (84px) all the way to bottom edge!
            var content = new GameObject("ContentArea", typeof(RectTransform));
            content.transform.SetParent(_mainShell.transform, false);
            var cRt = content.GetComponent<RectTransform>();
            cRt.anchorMin = Vector2.zero;
            cRt.anchorMax = Vector2.one;
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = new Vector2(0, -84);

            BuildTab3DOverlay(content.transform);
            BuildTabDevices(content.transform);
            BuildTabAlarms(content.transform);
            BuildTabSystem(content.transform);
        }

        private void BuildTab3DOverlay(Transform parent)
        {
            _tab3dOverlay = new GameObject("Tab3DOverlay", typeof(RectTransform));
            _tab3dOverlay.transform.SetParent(parent, false);
            StretchFull(_tab3dOverlay);

            // Bottom Floating Room Fly-To Bar (centered bottom, leaves full panoramic 3D viewport open!)
            var chipBar = CreatePanel("RoomChips", _tab3dOverlay.transform, new Color(0.05f, 0.08f, 0.14f, 0.80f));
            var rt = chipBar.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.03f, 0.02f);
            rt.anchorMax = new Vector2(0.72f, 0.095f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var row = chipBar.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(10, 10, 8, 8);
            row.spacing = 8;
            row.childControlWidth = true;
            row.childControlHeight = true;

            string[] labels = { "Toàn nhà 9×10m", "Khách", "Bếp - Ăn", "WC 1", "Ngủ 1", "Ngủ 2", "WC 2" };
            int[] rooms = { -1, 0, 3, 4, 1, 2, 5 };
            for (int i = 0; i < labels.Length; i++)
            {
                int rm = rooms[i];
                var b = CreateButton(chipBar.transform, labels[i], ColCard2, Color.white, 54, () => _cam.FocusRoom(rm));
                b.GetComponentInChildren<Text>().fontSize = 19;
            }

            // Compact Hint Pill at Bottom-Right
            var hint = CreateText("Hint3D", _tab3dOverlay.transform, "1 ngón xoay 360° • 2 ngón zoom • Chạm thiết bị 3D", 18, new Color(0.80f, 0.88f, 0.98f, 0.85f), FontStyle.Normal, 36);
            hint.alignment = TextAnchor.MiddleRight;
            var hRt = hint.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.73f, 0.03f);
            hRt.anchorMax = new Vector2(0.98f, 0.085f);
            hRt.offsetMin = Vector2.zero;
            hRt.offsetMax = Vector2.zero;

            // Right-Side Floating Quick Control Card when user taps a 3D appliance (Landscape friendly!)
            _sheetRoot = CreatePanel("QuickSheet", _tab3dOverlay.transform, new Color(0.07f, 0.11f, 0.19f, 0.96f));
            var sRt = _sheetRoot.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.73f, 0.14f);
            sRt.anchorMax = new Vector2(0.985f, 0.62f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;

            var sv = _sheetRoot.AddComponent<VerticalLayoutGroup>();
            sv.padding = new RectOffset(22, 22, 20, 20);
            sv.spacing = 14;
            sv.childControlWidth = true;
            sv.childControlHeight = false;

            var hdr = CreateHRow(_sheetRoot.transform, 46);
            _sheetTitle = CreateText("SheetTitle", hdr.transform, "Thiết bị 3D", 26, Color.white, FontStyle.Bold, 44);
            AddLayoutElem(_sheetTitle.gameObject, 300, 44, 1);
            var closeBtn = CreateButton(hdr.transform, "Đóng", ColCard2, Color.white, 44, () => _sheetRoot.SetActive(false));
            closeBtn.GetComponentInChildren<Text>().fontSize = 19;
            AddLayoutElem(closeBtn.gameObject, 95, 44, 0);

            _sheetSub = CreateText("SheetSub", _sheetRoot.transform, "Phòng", 20, ColMuted, FontStyle.Normal, 32);

            var powerBtn = CreateButton(_sheetRoot.transform, "BẬT / TẮT", ColOk, Color.white, 74, () =>
            {
                if (_selectedDevice == null) return;
                if (_selectedDevice.Kind == DeviceKind.StoveLevel)
                {
                    int cur = _client.State.GetAttr("kitchen_stove_level", 0);
                    _client.SendSetDevice(3, 6, cur > 0 ? 0 : 5);
                }
                else
                {
                    int cur = _client.State.GetAttr(_selectedDevice.AttrKey, 0);
                    _client.SendSetDevice(_selectedDevice.Room, _selectedDevice.Dev, cur == 1 ? 0 : 1);
                }
            });
            _sheetPowerBg = powerBtn.GetComponent<Image>();
            _sheetPowerText = powerBtn.GetComponentInChildren<Text>();
            _sheetPowerText.fontSize = 21;

            _sheetExtraRow = CreateHRow(_sheetRoot.transform, 68);
            var btnMinus = CreateButton(_sheetExtraRow.transform, "−", ColCard2, Color.white, 64, () => AdjustSelectedExtra(-1));
            AddLayoutElem(btnMinus.gameObject, 95, 64, 0);
            _sheetExtraLabel = CreateText("SheetExtra", _sheetExtraRow.transform, "Giá trị", 22, ColAccent, FontStyle.Bold, 64);
            _sheetExtraLabel.alignment = TextAnchor.MiddleCenter;
            AddLayoutElem(_sheetExtraLabel.gameObject, 180, 64, 1);
            var btnPlus = CreateButton(_sheetExtraRow.transform, "+", ColCard2, Color.white, 64, () => AdjustSelectedExtra(+1));
            AddLayoutElem(btnPlus.gameObject, 95, 64, 0);

            _sheetRoot.SetActive(false);
        }

        private void AdjustSelectedExtra(int delta)
        {
            if (_selectedDevice == null) return;
            if (_selectedDevice.Kind == DeviceKind.StoveLevel)
            {
                int next = Mathf.Clamp(_client.State.GetAttr("kitchen_stove_level", 0) + delta, 0, 9);
                _client.SendSetDevice(3, 6, next);
            }
            else if (_selectedDevice.SetpointDev > 0)
            {
                int step = _selectedDevice.Kind == DeviceKind.OvenPower ? 10 : 1;
                int cur = _client.State.GetAttr(_selectedDevice.SetpointAttr, _selectedDevice.MinVal);
                int next = Mathf.Clamp(cur + delta * step, _selectedDevice.MinVal, _selectedDevice.MaxVal);
                _client.SendSetDevice(_selectedDevice.Room, _selectedDevice.SetpointDev, next);
            }
        }

        private void BuildTabDevices(Transform parent)
        {
            _tabDevices = CreateScrollTab("TabDevices", parent, out Transform content);

            string currentRoom = "";
            foreach (var d in SmartHomeState.AllDevices)
            {
                if (d.RoomName != currentRoom)
                {
                    currentRoom = d.RoomName;
                    CreateText("Hdr_" + currentRoom, content, currentRoom.ToUpper(), 24, ColAccent, FontStyle.Bold, 38);
                }

                var card = CreatePanel("Row_" + d.AttrKey, content, ColCard);
                AddLayoutElem(card, 0, 74, 0);
                var h = card.AddComponent<HorizontalLayoutGroup>();
                h.padding = new RectOffset(22, 22, 10, 10);
                h.spacing = 14;
                h.childControlWidth = false;
                h.childControlHeight = true;

                var nameTxt = CreateText("Lbl_" + d.AttrKey, card.transform, d.DisplayName, 23, Color.white, FontStyle.Normal, 54);
                AddLayoutElem(nameTxt.gameObject, 420, 54, 1);

                var captured = d;
                // Inline numeric controls right on the same wide row in Landscape!
                if (d.Kind == DeviceKind.StoveLevel)
                {
                    var bM = CreateButton(card.transform, "− Mức", ColCard2, Color.white, 54, () =>
                    {
                        int next = Mathf.Clamp(_client.State.GetAttr("kitchen_stove_level", 0) - 1, 0, 9);
                        _client.SendSetDevice(3, 6, next);
                    });
                    bM.GetComponentInChildren<Text>().fontSize = 19;
                    AddLayoutElem(bM.gameObject, 120, 54, 0);
                    _txtStoveLevel = CreateText("StoveLvl", card.transform, "PWM: 0 / 9", 21, new Color(1f, 0.55f, 0.35f), FontStyle.Bold, 54);
                    _txtStoveLevel.alignment = TextAnchor.MiddleCenter;
                    AddLayoutElem(_txtStoveLevel.gameObject, 175, 54, 0);
                    var bP = CreateButton(card.transform, "+ Mức", ColCard2, Color.white, 54, () =>
                    {
                        int next = Mathf.Clamp(_client.State.GetAttr("kitchen_stove_level", 0) + 1, 0, 9);
                        _client.SendSetDevice(3, 6, next);
                    });
                    bP.GetComponentInChildren<Text>().fontSize = 19;
                    AddLayoutElem(bP.gameObject, 120, 54, 0);
                }
                else if (d.SetpointDev > 0)
                {
                    int step = d.Kind == DeviceKind.OvenPower ? 10 : 1;
                    var bM = CreateButton(card.transform, $"−{step}°C", ColCard2, Color.white, 54, () =>
                    {
                        int next = Mathf.Clamp(_client.State.GetAttr(captured.SetpointAttr, captured.MinVal) - step, captured.MinVal, captured.MaxVal);
                        _client.SendSetDevice(captured.Room, captured.SetpointDev, next);
                    });
                    bM.GetComponentInChildren<Text>().fontSize = 19;
                    AddLayoutElem(bM.gameObject, 115, 54, 0);
                    var spTxt = CreateText("Sp_" + d.SetpointAttr, card.transform, "-- °C", 21, ColAccent, FontStyle.Bold, 54);
                    spTxt.alignment = TextAnchor.MiddleCenter;
                    AddLayoutElem(spTxt.gameObject, 175, 54, 0);
                    _setpointLabels[d.SetpointAttr] = spTxt;
                    var bP = CreateButton(card.transform, $"+{step}°C", ColCard2, Color.white, 54, () =>
                    {
                        int next = Mathf.Clamp(_client.State.GetAttr(captured.SetpointAttr, captured.MinVal) + step, captured.MinVal, captured.MaxVal);
                        _client.SendSetDevice(captured.Room, captured.SetpointDev, next);
                    });
                    bP.GetComponentInChildren<Text>().fontSize = 19;
                    AddLayoutElem(bP.gameObject, 115, 54, 0);
                }

                var btn = CreateButton(card.transform, "TẮT", ColCard2, Color.white, 54, () =>
                {
                    if (captured.Kind == DeviceKind.StoveLevel)
                    {
                        int cur = _client.State.GetAttr("kitchen_stove_level", 0);
                        _client.SendSetDevice(3, 6, cur > 0 ? 0 : 5);
                    }
                    else
                    {
                        int cur = _client.State.GetAttr(captured.AttrKey, 0);
                        _client.SendSetDevice(captured.Room, captured.Dev, cur == 1 ? 0 : 1);
                    }
                });
                btn.GetComponentInChildren<Text>().fontSize = 20;
                AddLayoutElem(btn.gameObject, 170, 54, 0);
                _devBtnBgs[d.AttrKey] = btn.GetComponent<Image>();
                _devBtnLabels[d.AttrKey] = btn.GetComponentInChildren<Text>();
            }
        }

        private void BuildTabAlarms(Transform parent)
        {
            _tabAlarms = CreateScrollTab("TabAlarms", parent, out Transform content);
            CreateText("SensHdr", content, "CẢM BIẾN THỜI GIAN THỰC (7 CẢM BIẾN — MẶT BẰNG 9m × 10m)", 24, ColAccent, FontStyle.Bold, 38);
            var sensCard = CreatePanel("SensCard", content, ColCard);
            AddLayoutElem(sensCard, 0, 220, 0);
            var sv = sensCard.AddComponent<VerticalLayoutGroup>();
            sv.padding = new RectOffset(24, 24, 16, 16);
            _txtSensorsSummary = CreateText("SensTxt", sensCard.transform, "Đang đọc cảm biến...", 23, Color.white, FontStyle.Normal, 185);

            CreateText("AlmHdr", content, "CẢNH BÁO COREIOT (R1 GAS > 60 • R2 TEMP > 30 • R3 TỦ LẠNH > 8)", 23, new Color(1f, 0.55f, 0.55f), FontStyle.Bold, 38);
            var listGo = new GameObject("AlarmListRoot", typeof(RectTransform));
            listGo.transform.SetParent(content, false);
            var vlg = listGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            listGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _alarmListRoot = listGo.transform;
        }

        private void BuildTabSystem(Transform parent)
        {
            _tabSystem = CreateScrollTab("TabSystem", parent, out Transform content);
            CreateText("AesHdr", content, "GIẢI MÃ AES-128-CBC TRỰC TIẾP (C# NATIVE) & NHẬT KÝ RPC", 24, ColAccent, FontStyle.Bold, 38);

            var splitRow = CreateHRow(content, 560);

            // Left: AES-128 Card
            var aesCard = CreatePanel("AesCard", splitRow.transform, ColCard);
            AddLayoutElem(aesCard, 860, 560, 1);
            var av = aesCard.AddComponent<VerticalLayoutGroup>();
            av.padding = new RectOffset(24, 24, 20, 20);
            av.spacing = 12;
            av.childControlWidth = true;
            av.childControlHeight = false;

            _txtAesBadge = CreateText("AesBadge", aesCard.transform, "Trạng thái: Chờ gói tin...", 24, ColMuted, FontStyle.Bold, 36);
            _txtAesRaw = CreateText("AesRaw", aesCard.transform, "Base64: --", 19, ColMuted, FontStyle.Normal, 140);
            _txtAesIv = CreateText("AesIv", aesCard.transform, "IV (16B Hex): --", 20, new Color(0.85f, 0.9f, 1f), FontStyle.Normal, 44);
            _txtAesPlain = CreateText("AesPlain", aesCard.transform, "Plaintext: --", 22, ColAccent, FontStyle.Bold, 190);

            // Right: RPC Log Card
            var rpcCard = CreatePanel("RpcCard", splitRow.transform, ColCard);
            AddLayoutElem(rpcCard, 860, 560, 1);
            var rv = rpcCard.AddComponent<VerticalLayoutGroup>();
            rv.padding = new RectOffset(24, 24, 20, 20);
            rv.spacing = 10;
            rv.childControlWidth = true;
            rv.childControlHeight = false;
            CreateText("RpcHdr", rpcCard.transform, "NHẬT KÝ RPC setDevice (FIFO 16)", 22, ColAccent, FontStyle.Bold, 34);
            _txtRpcLog = CreateText("RpcLog", rpcCard.transform, "Chưa có lệnh RPC.", 19, Color.white, FontStyle.Normal, 460);
        }

        private void SwitchTab(int idx)
        {
            _activeTab = idx;
            _tab3dOverlay.SetActive(idx == 0);
            _tabDevices.SetActive(idx == 1);
            _tabAlarms.SetActive(idx == 2);
            _tabSystem.SetActive(idx == 3);
            for (int i = 0; i < 4; i++)
            {
                _navButtons[i].GetComponent<Image>().color = (i == idx) ? ColAccent : ColCard2;
                _navButtons[i].GetComponentInChildren<Text>().color = (i == idx) ? new Color(0.03f, 0.14f, 0.24f) : Color.white;
            }
        }

        private void Handle3DDeviceTapped(Device3DItem item)
        {
            if (!_client.IsLoggedIn || _activeTab != 0 || item == null || item.Descriptor == null) return;
            _selectedDevice = item.Descriptor;
            if (_selectedDevice.Kind == DeviceKind.Toggle)
            {
                int cur = _client.State.GetAttr(_selectedDevice.AttrKey, 0);
                _client.SendSetDevice(_selectedDevice.Room, _selectedDevice.Dev, cur == 1 ? 0 : 1);
            }
            _sheetRoot.SetActive(true);
            RefreshQuickSheet();
        }

        private void RefreshUI()
        {
            if (_client == null) return;
            var st = _client.State;
            if (_builder != null) _builder.SyncWithState(st);

            _txtSync.text = _client.SyncStatusText;
            _txtSync.color = _client.SyncHealthy ? ColOk : ColDanger;
            _txtAlarmPill.text = $"{st.Alarms.Count} CB";
            _txtAlarmPill.color = st.Alarms.Count > 0 ? ColDanger : ColMuted;

            foreach (var d in SmartHomeState.AllDevices)
            {
                bool on = d.Kind == DeviceKind.StoveLevel
                    ? st.GetAttr("kitchen_stove_level", 0) > 0
                    : st.GetAttr(d.AttrKey, 0) == 1;
                if (_devBtnBgs.TryGetValue(d.AttrKey, out Image bg)) bg.color = on ? ColOk : ColCard2;
                if (_devBtnLabels.TryGetValue(d.AttrKey, out Text lbl)) lbl.text = on ? "ĐANG BẬT" : "ĐANG TẮT";
            }

            if (_txtStoveLevel != null) _txtStoveLevel.text = $"PWM: {st.GetAttr("kitchen_stove_level", 0)} / 9";
            foreach (var kv in _setpointLabels)
            {
                kv.Value.text = $"{st.GetAttr(kv.Key, 25)} °C";
            }

            if (_txtSensorsSummary != null)
            {
                _txtSensorsSummary.text =
                    $"• Phòng khách: {st.LivingTemp:F1}°C  |  Độ ẩm: {st.LivingHum:F1}%    •    Khí gas bếp: {st.KitchenGas}% {(st.KitchenGas > 60 ? "[CẢNH BÁO R1!]" : "")}\n" +
                    $"• Tủ lạnh: {st.FridgeTemp}°C {(st.FridgeTemp > 8 ? "[NÓNG R3!]" : "")}    •    Ánh sáng Ngủ 1: {st.Bed1Lux}%  |  Ngủ 2: {st.Bed2Lux}%\n" +
                    $"• Hiện diện WC 1: {(st.Wc1Motion == 1 ? "CÓ NGƯỜI" : "Không")}  |  WC 2: {(st.Wc2Motion == 1 ? "CÓ NGƯỜI" : "Không")}";
            }

            RebuildAlarmList(st.Alarms);

            if (_txtAesBadge != null)
            {
                _txtAesBadge.text = st.AesVerified ? "Trạng thái: AES-128 Verified" : "Trạng thái: Chờ gói tin AES...";
                _txtAesBadge.color = st.AesVerified ? ColOk : ColMuted;
                _txtAesRaw.text = "Base64: " + (string.IsNullOrEmpty(st.EncPayload) ? "--" : st.EncPayload);
                _txtAesIv.text = "IV (16B Hex): " + st.AesIvHex;
                _txtAesPlain.text = "Plaintext: " + st.AesPlaintext;
            }
            if (_txtRpcLog != null)
            {
                if (st.RpcLogs.Count == 0) _txtRpcLog.text = "Chưa có lệnh RPC.";
                else
                {
                    var lines = new List<string>();
                    for (int i = 0; i < Mathf.Min(14, st.RpcLogs.Count); i++)
                    {
                        var e = st.RpcLogs[i];
                        lines.Add($"[{e.Timestamp}] {(e.Ok ? "OK" : "ERR")} {e.Message}");
                    }
                    _txtRpcLog.text = string.Join("\n", lines);
                }
            }

            if (_sheetRoot != null && _sheetRoot.activeSelf) RefreshQuickSheet();
        }

        private void RefreshQuickSheet()
        {
            if (_selectedDevice == null) return;
            var st = _client.State;
            _sheetTitle.text = _selectedDevice.DisplayName;
            _sheetSub.text = $"{_selectedDevice.RoomName} • ROOM={_selectedDevice.Room}, DEV={_selectedDevice.Dev}";

            if (_selectedDevice.Kind == DeviceKind.StoveLevel)
            {
                int lvl = st.GetAttr("kitchen_stove_level", 0);
                _sheetPowerBg.color = lvl > 0 ? ColOk : ColCard2;
                _sheetPowerText.text = lvl > 0 ? $"BẾP BẬT (Mức {lvl}) — Bấm TẮT" : "BẾP TẮT — Bấm BẬT (Mức 5)";
                _sheetExtraRow.SetActive(true);
                _sheetExtraLabel.text = $"Mức PWM: {lvl} / 9";
            }
            else
            {
                bool on = st.GetAttr(_selectedDevice.AttrKey, 0) == 1;
                _sheetPowerBg.color = on ? ColOk : ColCard2;
                _sheetPowerText.text = on ? "ĐANG BẬT — Bấm để TẮT" : "ĐANG TẮT — Bấm để BẬT";
                bool hasSp = _selectedDevice.SetpointDev > 0;
                _sheetExtraRow.SetActive(hasSp);
                if (hasSp) _sheetExtraLabel.text = $"Nhiệt độ: {st.GetAttr(_selectedDevice.SetpointAttr, 25)} °C";
            }
        }

        private void RebuildAlarmList(List<AlarmItem> alarms)
        {
            if (_alarmListRoot == null) return;
            for (int i = _alarmListRoot.childCount - 1; i >= 0; i--) Destroy(_alarmListRoot.GetChild(i).gameObject);

            if (alarms == null || alarms.Count == 0)
            {
                CreateText("NoAlarm", _alarmListRoot, "Không có cảnh báo đang hoạt động.", 22, ColMuted, FontStyle.Normal, 50);
                return;
            }
            foreach (var a in alarms)
            {
                var row = CreatePanel("Alm_" + a.Id, _alarmListRoot, new Color(0.32f, 0.11f, 0.14f, 0.95f));
                AddLayoutElem(row, 0, 82, 0);
                var h = row.AddComponent<HorizontalLayoutGroup>();
                h.padding = new RectOffset(22, 22, 12, 12);
                h.spacing = 14;
                h.childControlWidth = false;
                h.childControlHeight = true;

                var txt = CreateText("AlmTxt", row.transform, $"{a.Type}  •  {a.Severity} ({a.Status})", 22, Color.white, FontStyle.Bold, 58);
                AddLayoutElem(txt.gameObject, 900, 58, 1);

                string idCopy = a.Id;
                var b = CreateButton(row.transform, "Xác nhận", ColAccent, new Color(0.03f, 0.14f, 0.24f), 58, () => _client.ClearAlarm(idCopy));
                b.GetComponentInChildren<Text>().fontSize = 20;
                AddLayoutElem(b.gameObject, 175, 58, 0);
            }
        }

        /* ==================== UI Factory Helpers ==================== */
        private GameObject CreateScrollTab(string name, Transform parent, out Transform contentRoot)
        {
            var tab = CreatePanel(name, parent, ColBg);
            StretchFull(tab);

            var scroll = tab.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 35f;

            var vp = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            vp.transform.SetParent(tab.transform, false);
            StretchFull(vp);
            vp.GetComponent<Image>().color = new Color(1, 1, 1, 0.01f);
            vp.GetComponent<Mask>().showMaskGraphic = false;

            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(vp.transform, false);
            var crt = content.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0, 1);
            crt.anchorMax = new Vector2(1, 1);
            crt.pivot = new Vector2(0.5f, 1);
            crt.sizeDelta = Vector2.zero;

            var vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(36, 36, 20, 36);
            vlg.spacing = 12;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = vp.GetComponent<RectTransform>();
            scroll.content = crt;
            contentRoot = content.transform;
            return tab;
        }

        private GameObject CreatePanel(string name, Transform parent, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = col;
            return go;
        }

        private GameObject CreateHRow(Transform parent, float height)
        {
            var go = new GameObject("Row", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            AddLayoutElem(go, 0, height, 0);
            var h = go.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 14;
            h.childControlWidth = false;
            h.childControlHeight = true;
            return go;
        }

        private Text CreateText(string name, Transform parent, string text, int size, Color col, FontStyle style, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.color = col;
            t.fontStyle = style;
            t.alignment = TextAnchor.MiddleLeft;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            AddLayoutElem(go, 0, height, 0);
            return t;
        }

        private Button CreateButton(Transform parent, string label, Color bg, Color fg, float height, Action onClick)
        {
            var go = CreatePanel("Btn_" + label, parent, bg);
            AddLayoutElem(go, 0, height, 0);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            var txt = CreateText("Label", go.transform, label, 22, fg, FontStyle.Bold, height);
            txt.alignment = TextAnchor.MiddleCenter;
            StretchFull(txt.gameObject);
            return btn;
        }

        private InputField CreateLabeledInput(Transform parent, string label, string defaultVal, bool isPassword)
        {
            CreateText("L_" + label, parent, label, 19, ColMuted, FontStyle.Normal, 26);
            var box = CreatePanel("I_" + label, parent, new Color(0.04f, 0.06f, 0.11f, 1f));
            AddLayoutElem(box, 0, 58, 0);

            var txtGo = new GameObject("Text", typeof(RectTransform));
            txtGo.transform.SetParent(box.transform, false);
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(16, 4); trt.offsetMax = new Vector2(-16, -4);

            var txt = txtGo.AddComponent<Text>();
            txt.font = _font;
            txt.fontSize = 23;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.supportRichText = false;

            var inp = box.AddComponent<InputField>();
            inp.textComponent = txt;
            inp.text = defaultVal;
            if (isPassword) inp.contentType = InputField.ContentType.Password;
            return inp;
        }

        private static void StretchFull(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void AddLayoutElem(GameObject go, float minW, float prefH, float flexW)
        {
            var le = go.AddComponent<LayoutElement>();
            if (minW > 0) { le.minWidth = minW; le.preferredWidth = minW; }
            if (prefH > 0) { le.minHeight = prefH; le.preferredHeight = prefH; }
            if (flexW > 0) le.flexibleWidth = flexW;
        }
    }
}
