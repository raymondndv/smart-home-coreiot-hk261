using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace SmartHome24.Core
{
    /// <summary>
    /// Direct HTTPS client to https://app.coreiot.io (no CORS / no PC proxy needed on Android!).
    /// Implements sequential non-overlapping 2.5s polling + pollSeq + holdUntil anti-revert protection
    /// + 12s two-way RPC setDevice + live AES-128-CBC decryption.
    /// </summary>
    public class CoreIoTClient : MonoBehaviour
    {
        public const string BaseUrl = "https://app.coreiot.io";

        private const string TelemetryKeys =
            "living_temp,living_hum,bed1_lux,bed2_lux,kitchen_gas,fridge_temp,wc1_motion,wc2_motion,enc_payload";

        private const string AttributeKeys =
            "living_tv,living_ac,living_ac_set,living_fan,living_light1,living_light2," +
            "bed1_ac,bed1_ac_set,bed1_fan,bed1_tv,bed1_light," +
            "bed2_ac,bed2_ac_set,bed2_fan,bed2_tv,bed2_light," +
            "kitchen_stove,kitchen_stove_level,kitchen_oven,kitchen_oven_set,kitchen_fridge," +
            "wc1_light,wc2_light";

        public readonly SmartHomeState State = new SmartHomeState();

        public bool IsLoggedIn { get; private set; }
        public bool IsDemoMode { get; private set; }
        public string DeviceName { get; private set; } = "SmartHome";
        public string DeviceId { get; private set; } = "50756140-d1e2-11f1-9298-f795494fee72";
        public string UserAuthority { get; private set; } = "";
        public string AesKey { get; private set; } = "YOUR_AES_KEY_16B";
        public string SyncStatusText { get; private set; } = "Chưa kết nối";
        public bool SyncHealthy { get; private set; } = false;

        public event Action OnStateChanged;

        private string _jwtToken;
        private int _pollSeq = 0;
        private bool _isPolling = false;
        private Coroutine _pollLoop;
        private readonly Dictionary<string, float> _holdUntil = new Dictionary<string, float>();
        private string _lastEncPayload = "";

        public void StartDemoOffline(string aesKey)
        {
            StopPolling();
            IsDemoMode = true;
            IsLoggedIn = true;
            AesKey = string.IsNullOrEmpty(aesKey) ? "YOUR_AES_KEY_16B" : aesKey;
            UserAuthority = "OFFLINE_DEMO";
            SyncStatusText = "Demo Offline 3D Ready";
            SyncHealthy = true;

            State.LivingTemp = 26.5f;
            State.LivingHum = 64.0f;
            State.Bed1Lux = 55;
            State.Bed2Lux = 40;
            State.KitchenGas = 18;
            State.FridgeTemp = 4;
            State.Wc1Motion = 0;
            State.Wc2Motion = 0;
            State.Attrs["living_light1"] = 1;
            State.Attrs["living_fan"] = 1;
            State.Attrs["kitchen_stove"] = 1;
            State.Attrs["kitchen_stove_level"] = 5;
            State.Attrs["kitchen_fridge"] = 1;

            // Real ciphertext from 04-lib-crypto C++ test_crypto_aes.exe
            ProcessEncPayload("AQIDBAUGBwgJCgsMDQ4PEFY0fAOonHbDLvQzB/7OzgFi5ykhvHU4wEu/rtnL91nu32SxhVidFV770BMQ8uwWwqzJxGV8Q7Z1jgeo0EAHY14=");
            AddRpcLog(true, "Offline 3D Demo active — AES-128 C# decrypted");
            OnStateChanged?.Invoke();
        }

        public void Login(string email, string password, string manualJwt, string deviceName, string aesKey, Action<bool, string> onDone)
        {
            StartCoroutine(LoginRoutine(email, password, manualJwt, deviceName, aesKey, onDone));
        }

        public void Logout()
        {
            StopPolling();
            _jwtToken = null;
            IsLoggedIn = false;
            IsDemoMode = false;
            _holdUntil.Clear();
            SyncStatusText = "Đã đăng xuất";
            SyncHealthy = false;
            OnStateChanged?.Invoke();
        }

        public void SendSetDevice(int room, int dev, int value, Action<bool, string> onDone = null)
        {
            StartCoroutine(SendSetDeviceRoutine(room, dev, value, onDone));
        }

        public void ClearAlarm(string alarmId)
        {
            if (IsDemoMode)
            {
                State.Alarms.RemoveAll(a => a.Id == alarmId);
                OnStateChanged?.Invoke();
                return;
            }
            StartCoroutine(ClearAlarmRoutine(alarmId));
        }

        public void TriggerManualRefresh()
        {
            if (IsDemoMode)
            {
                OnStateChanged?.Invoke();
                return;
            }
            if (IsLoggedIn && !_isPolling)
                StartCoroutine(RefreshOnceRoutine());
        }

        private void StopPolling()
        {
            if (_pollLoop != null)
            {
                StopCoroutine(_pollLoop);
                _pollLoop = null;
            }
            _isPolling = false;
        }

        private void HoldAttr(int room, int dev, float seconds)
        {
            string key = SmartHomeState.AttrForRoomDev(room, dev);
            float until = Time.realtimeSinceStartup + seconds;
            if (!string.IsNullOrEmpty(key)) _holdUntil[key] = until;
            if (room == 3 && dev == 6) _holdUntil["kitchen_stove"] = until;
        }

        private bool IsAttrHeld(string key)
        {
            return _holdUntil.TryGetValue(key, out float until) && Time.realtimeSinceStartup < until;
        }

        private IEnumerator LoginRoutine(string email, string password, string manualJwt, string deviceName, string aesKey, Action<bool, string> onDone)
        {
            StopPolling();
            IsDemoMode = false;
            DeviceName = string.IsNullOrWhiteSpace(deviceName) ? "SmartHome" : deviceName.Trim();
            AesKey = string.IsNullOrWhiteSpace(aesKey) ? "YOUR_AES_KEY_16B" : aesKey.Trim();

            if (!string.IsNullOrWhiteSpace(manualJwt))
            {
                _jwtToken = manualJwt.Trim();
                if (_jwtToken.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                    _jwtToken = _jwtToken.Substring(7).Trim();
            }
            else
            {
                var body = MiniJson.Serialize(new Dictionary<string, object>
                {
                    { "username", email.Trim() },
                    { "password", password }
                });
                using (var req = BuildRequest("POST", "/api/auth/login", body, false))
                {
                    yield return req.SendWebRequest();
                    if (req.result != UnityWebRequest.Result.Success)
                    {
                        onDone?.Invoke(false, ExtractError(req));
                        yield break;
                    }
                    var dict = MiniJson.Deserialize(req.downloadHandler.text) as Dictionary<string, object>;
                    _jwtToken = dict != null && dict.TryGetValue("token", out object t) ? t?.ToString() : null;
                    if (string.IsNullOrEmpty(_jwtToken))
                    {
                        onDone?.Invoke(false, "Không nhận được JWT token từ CoreIoT");
                        yield break;
                    }
                }
            }

            // Get user info & resolve SmartHome Device UUID
            string authority = "";
            string customerId = null;
            using (var req = BuildRequest("GET", "/api/auth/user", null, true))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    onDone?.Invoke(false, "Lỗi xác thực user: " + ExtractError(req));
                    yield break;
                }
                var u = MiniJson.Deserialize(req.downloadHandler.text) as Dictionary<string, object>;
                authority = GetStr(u, "authority");
                if (u != null && u.TryGetValue("customerId", out object cidObj) && cidObj is Dictionary<string, object> cidMap)
                    customerId = GetStr(cidMap, "id");
            }

            UserAuthority = authority;
            string resolvedId = null;

            if (authority == "TENANT_ADMIN")
            {
                using (var req = BuildRequest("GET", "/api/tenant/devices?deviceName=" + UnityWebRequest.EscapeURL(DeviceName), null, true))
                {
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success)
                    {
                        var d = MiniJson.Deserialize(req.downloadHandler.text) as Dictionary<string, object>;
                        resolvedId = ExtractEntityId(d);
                    }
                }
            }
            else if (!string.IsNullOrEmpty(customerId))
            {
                string url = $"/api/customer/{customerId}/devices?pageSize=20&page=0&textSearch={UnityWebRequest.EscapeURL(DeviceName)}";
                using (var req = BuildRequest("GET", url, null, true))
                {
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success)
                    {
                        var page = MiniJson.Deserialize(req.downloadHandler.text) as Dictionary<string, object>;
                        if (page != null && page.TryGetValue("data", out object dataObj) && dataObj is List<object> list)
                        {
                            foreach (var item in list)
                            {
                                var d = item as Dictionary<string, object>;
                                if (d == null) continue;
                                string nm = GetStr(d, "name");
                                if (resolvedId == null || string.Equals(nm, DeviceName, StringComparison.OrdinalIgnoreCase))
                                {
                                    resolvedId = ExtractEntityId(d);
                                    if (string.Equals(nm, DeviceName, StringComparison.OrdinalIgnoreCase)) break;
                                }
                            }
                        }
                    }
                }
            }

            if (string.IsNullOrEmpty(resolvedId))
            {
                onDone?.Invoke(false, $"Không tìm thấy thiết bị \"{DeviceName}\" trên tài khoản này.");
                yield break;
            }

            DeviceId = resolvedId;
            IsLoggedIn = true;
            SyncStatusText = "Đang đồng bộ...";
            SyncHealthy = true;
            AddRpcLog(true, $"Đăng nhập OK ({authority}) — Device {DeviceName}");
            onDone?.Invoke(true, "OK");

            yield return RefreshOnceRoutine();
            _pollLoop = StartCoroutine(PollLoopRoutine());
        }

        private IEnumerator PollLoopRoutine()
        {
            while (IsLoggedIn && !IsDemoMode)
            {
                yield return new WaitForSecondsRealtime(2.5f);
                if (!IsLoggedIn || IsDemoMode) yield break;
                if (!_isPolling)
                    yield return RefreshOnceRoutine();
            }
        }

        private IEnumerator RefreshOnceRoutine()
        {
            if (_isPolling || !IsLoggedIn || IsDemoMode) yield break;
            _isPolling = true;
            int mySeq = ++_pollSeq;

            string tsUrl = $"/api/plugins/telemetry/DEVICE/{DeviceId}/values/timeseries?keys={UnityWebRequest.EscapeURL(TelemetryKeys)}";
            string attrUrl = $"/api/plugins/telemetry/DEVICE/{DeviceId}/values/attributes/CLIENT_SCOPE?keys={UnityWebRequest.EscapeURL(AttributeKeys)}";
            string alarmUrl = $"/api/alarm/DEVICE/{DeviceId}?pageSize=10&page=0&searchStatus=ACTIVE";

            var reqTs = BuildRequest("GET", tsUrl, null, true);
            var reqAttr = BuildRequest("GET", attrUrl, null, true);
            var reqAlarm = BuildRequest("GET", alarmUrl, null, true);

            var opTs = reqTs.SendWebRequest();
            var opAttr = reqAttr.SendWebRequest();
            var opAlarm = reqAlarm.SendWebRequest();

            while (!opTs.isDone || !opAttr.isDone || !opAlarm.isDone)
                yield return null;

            bool okAll = reqTs.result == UnityWebRequest.Result.Success &&
                         reqAttr.result == UnityWebRequest.Result.Success &&
                         reqAlarm.result == UnityWebRequest.Result.Success;

            if (okAll && mySeq == _pollSeq)
            {
                ParseTelemetry(reqTs.downloadHandler.text);
                ParseAttributes(reqAttr.downloadHandler.text);
                ParseAlarms(reqAlarm.downloadHandler.text);
                SyncStatusText = "Đồng bộ " + DateTime.Now.ToString("HH:mm:ss");
                SyncHealthy = true;
                OnStateChanged?.Invoke();
            }
            else if (!okAll)
            {
                SyncStatusText = "Lỗi đồng bộ: " + ExtractError(reqTs.result != UnityWebRequest.Result.Success ? reqTs : reqAttr);
                SyncHealthy = false;
                OnStateChanged?.Invoke();
            }

            reqTs.Dispose();
            reqAttr.Dispose();
            reqAlarm.Dispose();
            _isPolling = false;
        }

        private IEnumerator SendSetDeviceRoutine(int room, int dev, int value, Action<bool, string> onDone)
        {
            float t0 = Time.realtimeSinceStartup;

            if (IsDemoMode)
            {
                ApplyLocalOptimistic(room, dev, value);
                int msDemo = Mathf.RoundToInt((Time.realtimeSinceStartup - t0) * 1000f) + 15;
                AddRpcLog(true, $"[DEMO] setDevice(r={room}, d={dev}, v={value}) -> ok ({msDemo}ms)");
                OnStateChanged?.Invoke();
                onDone?.Invoke(true, "OK");
                yield break;
            }

            // Optimistic hold so stale polls cannot flip UI/3D back while RPC & CoreIoT commit
            HoldAttr(room, dev, 15f);
            _pollSeq++;
            ApplyLocalOptimistic(room, dev, value);
            OnStateChanged?.Invoke();

            var body = MiniJson.Serialize(new Dictionary<string, object>
            {
                { "method", "setDevice" },
                { "params", new Dictionary<string, object> { { "room", room }, { "dev", dev }, { "value", value } } },
                { "timeout", 12000 }
            });

            using (var req = BuildRequest("POST", $"/api/plugins/rpc/twoway/{DeviceId}", body, true, 15))
            {
                yield return req.SendWebRequest();
                int ms = Mathf.RoundToInt((Time.realtimeSinceStartup - t0) * 1000f);

                if (req.result == UnityWebRequest.Result.Success)
                {
                    var resp = MiniJson.Deserialize(req.downloadHandler.text) as Dictionary<string, object>;
                    bool ok = resp != null && (!resp.TryGetValue("ok", out object okObj) || !(okObj is bool b) || b);
                    AddRpcLog(ok, $"setDevice(r={room}, d={dev}, v={value}) -> {req.downloadHandler.text} ({ms}ms)");
                    HoldAttr(room, dev, ok ? 4.0f : 0f);
                    if (!ok) TriggerManualRefresh();
                    OnStateChanged?.Invoke();
                    onDone?.Invoke(ok, req.downloadHandler.text);
                }
                else
                {
                    string err = ExtractError(req);
                    HoldAttr(room, dev, 0f);
                    AddRpcLog(false, $"setDevice(r={room}, d={dev}, v={value}) FAIL: {err} ({ms}ms)");
                    TriggerManualRefresh();
                    OnStateChanged?.Invoke();
                    onDone?.Invoke(false, err);
                }
            }
        }

        private IEnumerator ClearAlarmRoutine(string alarmId)
        {
            using (var req = BuildRequest("POST", $"/api/alarm/{alarmId}/clear", "{}", true))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    AddRpcLog(true, "Đã xác nhận xóa cảnh báo");
                    yield return RefreshOnceRoutine();
                }
                else
                {
                    AddRpcLog(false, "Clear alarm error: " + ExtractError(req));
                    OnStateChanged?.Invoke();
                }
            }
        }

        private void ApplyLocalOptimistic(int room, int dev, int value)
        {
            string key = SmartHomeState.AttrForRoomDev(room, dev);
            if (room == 3 && dev == 6)
            {
                State.Attrs["kitchen_stove"] = value > 0 ? 1 : 0;
                State.Attrs["kitchen_stove_level"] = value;
            }
            else if (!string.IsNullOrEmpty(key))
            {
                State.Attrs[key] = value;
            }
        }

        private void ParseTelemetry(string json)
        {
            var dict = MiniJson.Deserialize(json) as Dictionary<string, object>;
            if (dict == null) return;

            State.LivingTemp = ReadTsFloat(dict, "living_temp", State.LivingTemp);
            State.LivingHum = ReadTsFloat(dict, "living_hum", State.LivingHum);
            State.Bed1Lux = Mathf.RoundToInt(ReadTsFloat(dict, "bed1_lux", State.Bed1Lux));
            State.Bed2Lux = Mathf.RoundToInt(ReadTsFloat(dict, "bed2_lux", State.Bed2Lux));
            State.KitchenGas = Mathf.RoundToInt(ReadTsFloat(dict, "kitchen_gas", State.KitchenGas));
            State.FridgeTemp = Mathf.RoundToInt(ReadTsFloat(dict, "fridge_temp", State.FridgeTemp));
            State.Wc1Motion = Mathf.RoundToInt(ReadTsFloat(dict, "wc1_motion", State.Wc1Motion));
            State.Wc2Motion = Mathf.RoundToInt(ReadTsFloat(dict, "wc2_motion", State.Wc2Motion));

            string enc = ReadTsString(dict, "enc_payload");
            if (!string.IsNullOrEmpty(enc) && enc != _lastEncPayload)
            {
                ProcessEncPayload(enc);
            }
        }

        private void ProcessEncPayload(string enc)
        {
            _lastEncPayload = enc;
            State.EncPayload = enc;
            var res = Aes128Helper.DecryptBase64(enc, AesKey);
            State.AesVerified = res.Success;
            State.AesIvHex = res.Success ? res.IvHex : "--";
            State.AesPlaintext = res.Success ? res.Plaintext : ("Giải mã lỗi: " + res.Error);
            State.AesError = res.Success ? "" : res.Error;
        }

        private void ParseAttributes(string json)
        {
            var list = MiniJson.Deserialize(json) as List<object>;
            if (list == null) return;

            foreach (var item in list)
            {
                var d = item as Dictionary<string, object>;
                if (d == null) continue;
                string key = GetStr(d, "key");
                if (string.IsNullOrEmpty(key) || IsAttrHeld(key)) continue;
                if (d.TryGetValue("value", out object valObj) && valObj != null)
                {
                    if (double.TryParse(Convert.ToString(valObj, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out double dv))
                    {
                        State.Attrs[key] = Mathf.RoundToInt((float)dv);
                    }
                    else if (valObj is bool bv)
                    {
                        State.Attrs[key] = bv ? 1 : 0;
                    }
                }
            }
        }

        private void ParseAlarms(string json)
        {
            State.Alarms.Clear();
            var root = MiniJson.Deserialize(json) as Dictionary<string, object>;
            if (root == null || !root.TryGetValue("data", out object dataObj) || !(dataObj is List<object> list)) return;

            foreach (var item in list)
            {
                var d = item as Dictionary<string, object>;
                if (d == null) continue;
                long ts = 0;
                if (d.TryGetValue("createdTime", out object ctObj) && ctObj != null)
                    long.TryParse(Convert.ToString(ctObj, CultureInfo.InvariantCulture), out ts);

                State.Alarms.Add(new AlarmItem
                {
                    Id = ExtractEntityId(d),
                    Type = GetStr(d, "type"),
                    Severity = GetStr(d, "severity"),
                    Status = GetStr(d, "status"),
                    CreatedTimeMs = ts
                });
            }
        }

        private void AddRpcLog(bool ok, string msg)
        {
            State.RpcLogs.Insert(0, new RpcLogEntry
            {
                Ok = ok,
                Timestamp = DateTime.Now.ToString("HH:mm:ss"),
                Message = msg
            });
            if (State.RpcLogs.Count > 30) State.RpcLogs.RemoveAt(State.RpcLogs.Count - 1);
        }

        private UnityWebRequest BuildRequest(string method, string path, string jsonBody, bool useAuth, int timeoutSec = 10)
        {
            var req = new UnityWebRequest(BaseUrl + path, method);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.timeout = timeoutSec;
            req.SetRequestHeader("Accept", "application/json");
            if (jsonBody != null)
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
                req.SetRequestHeader("Content-Type", "application/json");
            }
            if (useAuth && !string.IsNullOrEmpty(_jwtToken))
            {
                req.SetRequestHeader("X-Authorization", "Bearer " + _jwtToken);
            }
            return req;
        }

        private static string ExtractEntityId(Dictionary<string, object> dict)
        {
            if (dict != null && dict.TryGetValue("id", out object idObj) && idObj is Dictionary<string, object> idMap)
                return GetStr(idMap, "id");
            return null;
        }

        private static string GetStr(Dictionary<string, object> dict, string key)
        {
            return (dict != null && dict.TryGetValue(key, out object v) && v != null) ? v.ToString() : "";
        }

        private static string ReadTsString(Dictionary<string, object> ts, string key)
        {
            if (ts != null && ts.TryGetValue(key, out object arrObj) && arrObj is List<object> arr && arr.Count > 0)
            {
                var first = arr[0] as Dictionary<string, object>;
                return GetStr(first, "value");
            }
            return null;
        }

        private static float ReadTsFloat(Dictionary<string, object> ts, string key, float fallback)
        {
            string s = ReadTsString(ts, key);
            if (!string.IsNullOrEmpty(s) && float.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out float v))
                return v;
            return fallback;
        }

        private static string ExtractError(UnityWebRequest req)
        {
            try
            {
                var d = MiniJson.Deserialize(req.downloadHandler?.text) as Dictionary<string, object>;
                if (d != null && d.TryGetValue("message", out object m) && m != null) return m.ToString();
            }
            catch { }
            return !string.IsNullOrEmpty(req.error) ? req.error : $"HTTP {req.responseCode}";
        }
    }
}
