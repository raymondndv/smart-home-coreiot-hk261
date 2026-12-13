using System;
using System.Collections.Generic;

namespace SmartHome24.Core
{
    public enum DeviceKind
    {
        Toggle,      // 0 or 1
        AcPower,     // 0 or 1 (+ companion AcSet 16..30)
        StoveLevel,  // 0..9 PWM
        OvenPower    // 0 or 1 (+ companion OvenSet 16..250)
    }

    [Serializable]
    public class DeviceDescriptor
    {
        public string AttrKey;
        public string DisplayName;
        public string RoomName;
        public int Room;
        public int Dev;
        public DeviceKind Kind;
        public int SetpointDev;      // 10 for AC, 11 for Oven, 0 if none
        public string SetpointAttr;  // e.g. living_ac_set
        public int MinVal;
        public int MaxVal;
    }

    public class AlarmItem
    {
        public string Id;
        public string Type;
        public string Severity;
        public string Status;
        public long CreatedTimeMs;
    }

    public class RpcLogEntry
    {
        public bool Ok;
        public string Timestamp;
        public string Message;
    }

    public class SmartHomeState
    {
        // Live Telemetry (9 keys)
        public float LivingTemp = 26.5f;
        public float LivingHum = 62.0f;
        public int Bed1Lux = 50;
        public int Bed2Lux = 50;
        public int KitchenGas = 0;
        public int FridgeTemp = 4;
        public int Wc1Motion = 0;
        public int Wc2Motion = 0;
        public string EncPayload = "";

        // AES Decryption Status
        public bool AesVerified = false;
        public string AesIvHex = "--";
        public string AesPlaintext = "--";
        public string AesError = "";

        // 23 Device Attributes (key -> int value)
        public readonly Dictionary<string, int> Attrs = new Dictionary<string, int>
        {
            { "living_tv", 0 }, { "living_ac", 0 }, { "living_ac_set", 25 },
            { "living_fan", 0 }, { "living_light1", 0 }, { "living_light2", 0 },
            { "bed1_ac", 0 }, { "bed1_ac_set", 24 }, { "bed1_fan", 0 }, { "bed1_tv", 0 }, { "bed1_light", 0 },
            { "bed2_ac", 0 }, { "bed2_ac_set", 24 }, { "bed2_fan", 0 }, { "bed2_tv", 0 }, { "bed2_light", 0 },
            { "kitchen_stove", 0 }, { "kitchen_stove_level", 0 },
            { "kitchen_oven", 0 }, { "kitchen_oven_set", 180 }, { "kitchen_fridge", 1 },
            { "wc1_light", 0 }, { "wc2_light", 0 }
        };

        public readonly List<AlarmItem> Alarms = new List<AlarmItem>();
        public readonly List<RpcLogEntry> RpcLogs = new List<RpcLogEntry>();

        public int GetAttr(string key, int fallback = 0)
        {
            return Attrs.TryGetValue(key, out int v) ? v : fallback;
        }

        public static readonly DeviceDescriptor[] AllDevices = new DeviceDescriptor[]
        {
            // Room 0 - Living
            new DeviceDescriptor { AttrKey = "living_tv",     DisplayName = "TV Phòng Khách",  RoomName = "Phòng Khách", Room = 0, Dev = 1, Kind = DeviceKind.Toggle },
            new DeviceDescriptor { AttrKey = "living_ac",     DisplayName = "Máy lạnh Khách",  RoomName = "Phòng Khách", Room = 0, Dev = 2, Kind = DeviceKind.AcPower, SetpointDev = 10, SetpointAttr = "living_ac_set", MinVal = 16, MaxVal = 30 },
            new DeviceDescriptor { AttrKey = "living_fan",    DisplayName = "Quạt Phòng Khách",RoomName = "Phòng Khách", Room = 0, Dev = 3, Kind = DeviceKind.Toggle },
            new DeviceDescriptor { AttrKey = "living_light1", DisplayName = "Đèn LED 1 Khách", RoomName = "Phòng Khách", Room = 0, Dev = 4, Kind = DeviceKind.Toggle },
            new DeviceDescriptor { AttrKey = "living_light2", DisplayName = "Đèn LED 2 Khách", RoomName = "Phòng Khách", Room = 0, Dev = 5, Kind = DeviceKind.Toggle },

            // Room 1 - Bed 1
            new DeviceDescriptor { AttrKey = "bed1_ac",       DisplayName = "Máy lạnh Ngủ 1",  RoomName = "Phòng Ngủ 1", Room = 1, Dev = 2, Kind = DeviceKind.AcPower, SetpointDev = 10, SetpointAttr = "bed1_ac_set", MinVal = 16, MaxVal = 30 },
            new DeviceDescriptor { AttrKey = "bed1_fan",      DisplayName = "Quạt Ngủ 1",      RoomName = "Phòng Ngủ 1", Room = 1, Dev = 3, Kind = DeviceKind.Toggle },
            new DeviceDescriptor { AttrKey = "bed1_tv",       DisplayName = "TV Ngủ 1",        RoomName = "Phòng Ngủ 1", Room = 1, Dev = 1, Kind = DeviceKind.Toggle },
            new DeviceDescriptor { AttrKey = "bed1_light",    DisplayName = "Đèn Ngủ 1",       RoomName = "Phòng Ngủ 1", Room = 1, Dev = 4, Kind = DeviceKind.Toggle },

            // Room 2 - Bed 2
            new DeviceDescriptor { AttrKey = "bed2_ac",       DisplayName = "Máy lạnh Ngủ 2",  RoomName = "Phòng Ngủ 2", Room = 2, Dev = 2, Kind = DeviceKind.AcPower, SetpointDev = 10, SetpointAttr = "bed2_ac_set", MinVal = 16, MaxVal = 30 },
            new DeviceDescriptor { AttrKey = "bed2_fan",      DisplayName = "Quạt Ngủ 2",      RoomName = "Phòng Ngủ 2", Room = 2, Dev = 3, Kind = DeviceKind.Toggle },
            new DeviceDescriptor { AttrKey = "bed2_tv",       DisplayName = "TV Ngủ 2",        RoomName = "Phòng Ngủ 2", Room = 2, Dev = 1, Kind = DeviceKind.Toggle },
            new DeviceDescriptor { AttrKey = "bed2_light",    DisplayName = "Đèn Ngủ 2",       RoomName = "Phòng Ngủ 2", Room = 2, Dev = 4, Kind = DeviceKind.Toggle },

            // Room 3 - Kitchen
            new DeviceDescriptor { AttrKey = "kitchen_stove_level", DisplayName = "Bếp điện (0–9)", RoomName = "Phòng Bếp", Room = 3, Dev = 6, Kind = DeviceKind.StoveLevel, MinVal = 0, MaxVal = 9 },
            new DeviceDescriptor { AttrKey = "kitchen_oven",        DisplayName = "Lò nướng",       RoomName = "Phòng Bếp", Room = 3, Dev = 7, Kind = DeviceKind.OvenPower, SetpointDev = 11, SetpointAttr = "kitchen_oven_set", MinVal = 16, MaxVal = 250 },
            new DeviceDescriptor { AttrKey = "kitchen_fridge",      DisplayName = "Tủ lạnh",        RoomName = "Phòng Bếp", Room = 3, Dev = 8, Kind = DeviceKind.Toggle },

            // Room 4 & 5 - WC 1 & WC 2
            new DeviceDescriptor { AttrKey = "wc1_light",     DisplayName = "Đèn WC 1 (30s)",  RoomName = "WC 1",        Room = 4, Dev = 9, Kind = DeviceKind.Toggle },
            new DeviceDescriptor { AttrKey = "wc2_light",     DisplayName = "Đèn WC 2 (30s)",  RoomName = "WC 2",        Room = 5, Dev = 9, Kind = DeviceKind.Toggle }
        };

        public static string AttrForRoomDev(int room, int dev)
        {
            if (room == 0) { if (dev == 1) return "living_tv"; if (dev == 2) return "living_ac"; if (dev == 3) return "living_fan"; if (dev == 4) return "living_light1"; if (dev == 5) return "living_light2"; if (dev == 10) return "living_ac_set"; }
            if (room == 1) { if (dev == 1) return "bed1_tv"; if (dev == 2) return "bed1_ac"; if (dev == 3) return "bed1_fan"; if (dev == 4) return "bed1_light"; if (dev == 10) return "bed1_ac_set"; }
            if (room == 2) { if (dev == 1) return "bed2_tv"; if (dev == 2) return "bed2_ac"; if (dev == 3) return "bed2_fan"; if (dev == 4) return "bed2_light"; if (dev == 10) return "bed2_ac_set"; }
            if (room == 3) { if (dev == 6) return "kitchen_stove_level"; if (dev == 7) return "kitchen_oven"; if (dev == 8) return "kitchen_fridge"; if (dev == 11) return "kitchen_oven_set"; }
            if (room == 4 && dev == 9) return "wc1_light";
            if (room == 5 && dev == 9) return "wc2_light";
            return null;
        }
    }
}
