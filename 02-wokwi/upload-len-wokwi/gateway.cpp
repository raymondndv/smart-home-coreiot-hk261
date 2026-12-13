#include "gateway.h"
#include "config.h"
#include "frame_ecc.h"
#include "crypto_aes.h"

#include <WiFi.h>
#include <Wire.h>
#include <PubSubClient.h>
#include <ArduinoJson.h>
#include <Adafruit_BME280.h>
#include <esp_system.h>

static WiFiClient wifiClient;
static PubSubClient mqtt(wifiClient);
static Adafruit_BME280 bme;
static bool bmeReady = false;

static FrameParser gwParser;
static uint8_t gwSeq = 1;
static uint32_t telemetrySeq = 1;

/* Latest sensor cache */
struct SensorState {
    float living_temp = 26.0f;
    float living_hum  = 60.0f;
    int   bed1_lux    = 50;
    int   bed2_lux    = 50;
    int   kitchen_gas = 10;
    int   fridge_temp = 4;
    int   wc1_motion  = 0;
    int   wc2_motion  = 0;
    bool  urgentMotion = false;
};
static SensorState sensors;

/* Latest verified device state (for attribute publishing & anti-spam) */
struct DeviceState {
    uint8_t living_tv = 0, living_ac = 0, living_ac_set = 25, living_fan = 0;
    uint8_t living_light1 = 0, living_light2 = 0;
    uint8_t bed1_ac = 0, bed1_ac_set = 24, bed1_fan = 0, bed1_tv = 0, bed1_light = 0;
    uint8_t bed2_ac = 0, bed2_ac_set = 24, bed2_fan = 0, bed2_tv = 0, bed2_light = 0;
    uint8_t kitchen_stove = 0, kitchen_stove_level = 0;
    uint8_t kitchen_oven = 0, kitchen_oven_set = 180, kitchen_fridge = 1;
    uint8_t wc1_light = 0, wc2_light = 0;
};
static DeviceState devState;

/* Pending ACK matching */
static bool ackWaiting = false;
static uint8_t ackExpectSeq = 0;
static uint8_t ackExpectRoom = 0;
static uint8_t ackExpectDev = 0;
static bool ackReceived = false;
static uint8_t ackResultCode = ACK_OK;

/* Optional error injection flag for TC8 demo via Serial Monitor */
static uint8_t injectErrorMode = 0; /* 0=off, 1=flip 1 bit, 2=flip 2 bits in same nibble */

/* Ring-buffer RPC queue so rapid multi-switch clicks are NEVER dropped */
#define RPC_QUEUE_SIZE 16
struct PendingRpc {
    String reqId;
    int room = -1;
    int dev = -1;
    int value = -1;
};
static PendingRpc rpcQueue[RPC_QUEUE_SIZE];
static int rpcHead = 0;
static int rpcTail = 0;
static int rpcCount = 0;
static bool initialAttrsPublished = false;

#ifndef WIFI_CHANNEL
#define WIFI_CHANNEL 6
#endif
#ifndef WIFI_CONNECT_TIMEOUT_MS
#define WIFI_CONNECT_TIMEOUT_MS 15000
#endif
#ifndef WIFI_RECONNECT_PERIOD_MS
#define WIFI_RECONNECT_PERIOD_MS 10000
#endif

static bool wifiWasConnected = false;
static uint32_t lastWifiAttemptMs = 0;

static bool enqueueRpc(const String &reqId, int room, int dev, int value) {
    if (rpcCount >= RPC_QUEUE_SIZE) return false;
    rpcQueue[rpcTail].reqId = reqId;
    rpcQueue[rpcTail].room  = room;
    rpcQueue[rpcTail].dev   = dev;
    rpcQueue[rpcTail].value = value;
    rpcTail = (rpcTail + 1) % RPC_QUEUE_SIZE;
    rpcCount++;
    return true;
}

static bool dequeueRpc(PendingRpc &out) {
    if (rpcCount <= 0) return false;
    out = rpcQueue[rpcHead];
    rpcHead = (rpcHead + 1) % RPC_QUEUE_SIZE;
    rpcCount--;
    return true;
}

static bool isValidCommand(int room, int dev, int val) {
    if (room < 0 || room >= ROOM_COUNT || val < 0 || val > 255) return false;
    switch (room) {
        case ROOM_LIVING:
            if (dev == DEV_TV || dev == DEV_AC || dev == DEV_FAN || dev == DEV_LIGHT1 || dev == DEV_LIGHT2) return (val == 0 || val == 1);
            if (dev == DEV_AC_SET) return (val >= 16 && val <= 30);
            return false;
        case ROOM_BED1:
        case ROOM_BED2:
            if (dev == DEV_TV || dev == DEV_AC || dev == DEV_FAN || dev == DEV_LIGHT1) return (val == 0 || val == 1);
            if (dev == DEV_AC_SET) return (val >= 16 && val <= 30);
            return false;
        case ROOM_KITCHEN:
            if (dev == DEV_STOVE)    return (val >= 0 && val <= 9);
            if (dev == DEV_OVEN || dev == DEV_FRIDGE) return (val == 0 || val == 1);
            if (dev == DEV_OVEN_SET) return (val >= 16 && val <= 250);
            return false;
        case ROOM_WC1:
        case ROOM_WC2:
            if (dev == DEV_WC_LIGHT) return (val == 0 || val == 1);
            return false;
        default:
            return false;
    }
}

static void pumpUart1() {
    while (Serial1.available() > 0) {
        uint8_t b = (uint8_t)Serial1.read();
        SmartFrame rx;
        if (frame_parser_feed(&gwParser, b, &rx)) {
            if (rx.corrected_bits > 0) {
                Serial.printf("[GW] Hamming repaired %u bit(s) on RX SEQ=%u CMD=0x%02X\n",
                              rx.corrected_bits, rx.seq, rx.cmd);
            }
            if (rx.cmd == CMD_SENSOR_REPORT) {
                switch (rx.dev) {
                    case SENSOR_LUX:
                        if (rx.room == ROOM_BED1) sensors.bed1_lux = rx.value;
                        else if (rx.room == ROOM_BED2) sensors.bed2_lux = rx.value;
                        break;
                    case SENSOR_GAS:
                        sensors.kitchen_gas = rx.value;
                        break;
                    case SENSOR_FRIDGE_TEMP:
                        sensors.fridge_temp = (int)rx.value - 50;
                        break;
                    case SENSOR_MOTION:
                        if (rx.room == ROOM_WC1) {
                            sensors.wc1_motion = rx.value;
                            if (rx.value == 1) sensors.urgentMotion = true;
                        } else if (rx.room == ROOM_WC2) {
                            sensors.wc2_motion = rx.value;
                            if (rx.value == 1) sensors.urgentMotion = true;
                        }
                        break;
                }
            } else if (rx.cmd == CMD_ACK) {
                if (ackWaiting && rx.seq == ackExpectSeq &&
                    rx.room == ackExpectRoom && rx.dev == ackExpectDev) {
                    ackReceived = true;
                    ackResultCode = rx.value;
                }
            }
        }
    }
}

static bool sendControlWithRetry(uint8_t room, uint8_t dev, uint8_t value, uint8_t &outAckCode) {
    uint8_t seq = gwSeq++;
    SmartFrame f;
    f.seq = seq;
    f.cmd = CMD_CONTROL_DEVICE;
    f.room = room;
    f.dev = dev;
    f.value = value;
    f.corrected_bits = 0;

    uint8_t wire[FRAME_WIRE_SIZE];
    frame_encode(&f, wire);

    for (int attempt = 1; attempt <= ACK_MAX_RETRIES; ++attempt) {
        uint8_t txBuf[FRAME_WIRE_SIZE];
        memcpy(txBuf, wire, FRAME_WIRE_SIZE);

        /* Optional fault injection on attempt 1 for TC8 verification */
        if (attempt == 1 && injectErrorMode == 1) {
            txBuf[5] ^= 0x04; /* Flip 1 bit -> Hamming repairs immediately */
            Serial.println("[GW][TEST] Injected 1-bit error in UART frame byte 5");
            injectErrorMode = 0;
        } else if (attempt == 1 && injectErrorMode == 2) {
            txBuf[5] ^= 0x05; /* Flip 2 bits in same nibble -> CRC rejects, attempt 2 succeeds */
            Serial.println("[GW][TEST] Injected 2-bit error in UART frame byte 5 (expect retry)");
            injectErrorMode = 0;
        }

        ackWaiting = true;
        ackReceived = false;
        ackExpectSeq = seq;
        ackExpectRoom = room;
        ackExpectDev = dev;
        ackResultCode = ACK_ERR_INVALID_VAL;

        Serial1.write(txBuf, FRAME_WIRE_SIZE);

        uint32_t t0 = millis();
        while (millis() - t0 < ACK_TIMEOUT_MS) {
            pumpUart1();
            if (ackReceived) {
                ackWaiting = false;
                outAckCode = ackResultCode;
                return (ackResultCode == ACK_OK);
            }
            vTaskDelay(pdMS_TO_TICKS(5));
        }
        Serial.printf("[GW] ACK timeout (attempt %d/%d) for SEQ=%u\n", attempt, ACK_MAX_RETRIES, seq);
    }

    ackWaiting = false;
    outAckCode = 0xFF;
    return false;
}

static void publishAllAttributes() {
    StaticJsonDocument<1024> doc;
    doc["living_tv"]           = devState.living_tv;
    doc["living_ac"]           = devState.living_ac;
    doc["living_ac_set"]       = devState.living_ac_set;
    doc["living_fan"]          = devState.living_fan;
    doc["living_light1"]       = devState.living_light1;
    doc["living_light2"]       = devState.living_light2;
    doc["bed1_ac"]             = devState.bed1_ac;
    doc["bed1_ac_set"]         = devState.bed1_ac_set;
    doc["bed1_fan"]            = devState.bed1_fan;
    doc["bed1_tv"]             = devState.bed1_tv;
    doc["bed1_light"]          = devState.bed1_light;
    doc["bed2_ac"]             = devState.bed2_ac;
    doc["bed2_ac_set"]         = devState.bed2_ac_set;
    doc["bed2_fan"]            = devState.bed2_fan;
    doc["bed2_tv"]             = devState.bed2_tv;
    doc["bed2_light"]          = devState.bed2_light;
    doc["kitchen_stove"]       = devState.kitchen_stove;
    doc["kitchen_stove_level"] = devState.kitchen_stove_level;
    doc["kitchen_oven"]        = devState.kitchen_oven;
    doc["kitchen_oven_set"]    = devState.kitchen_oven_set;
    doc["kitchen_fridge"]      = devState.kitchen_fridge;
    doc["wc1_light"]           = devState.wc1_light;
    doc["wc2_light"]           = devState.wc2_light;

    char buf[768];
    serializeJson(doc, buf, sizeof(buf));
    mqtt.publish("v1/devices/me/attributes", buf);
    Serial.println("[GW] Published all 23 initial attributes to CoreIoT");
}

static void updateAndPublishAttribute(uint8_t room, uint8_t dev, uint8_t val) {
    StaticJsonDocument<128> doc;
    if (room == ROOM_LIVING) {
        if (dev == DEV_TV)     { devState.living_tv = val;     doc["living_tv"] = val; }
        if (dev == DEV_AC)     { devState.living_ac = val;     doc["living_ac"] = val; }
        if (dev == DEV_AC_SET) { devState.living_ac_set = val; doc["living_ac_set"] = val; }
        if (dev == DEV_FAN)    { devState.living_fan = val;    doc["living_fan"] = val; }
        if (dev == DEV_LIGHT1) { devState.living_light1 = val; doc["living_light1"] = val; }
        if (dev == DEV_LIGHT2) { devState.living_light2 = val; doc["living_light2"] = val; }
    } else if (room == ROOM_BED1) {
        if (dev == DEV_AC)     { devState.bed1_ac = val;     doc["bed1_ac"] = val; }
        if (dev == DEV_AC_SET) { devState.bed1_ac_set = val; doc["bed1_ac_set"] = val; }
        if (dev == DEV_FAN)    { devState.bed1_fan = val;    doc["bed1_fan"] = val; }
        if (dev == DEV_TV)     { devState.bed1_tv = val;     doc["bed1_tv"] = val; }
        if (dev == DEV_LIGHT1) { devState.bed1_light = val;  doc["bed1_light"] = val; }
    } else if (room == ROOM_BED2) {
        if (dev == DEV_AC)     { devState.bed2_ac = val;     doc["bed2_ac"] = val; }
        if (dev == DEV_AC_SET) { devState.bed2_ac_set = val; doc["bed2_ac_set"] = val; }
        if (dev == DEV_FAN)    { devState.bed2_fan = val;    doc["bed2_fan"] = val; }
        if (dev == DEV_TV)     { devState.bed2_tv = val;     doc["bed2_tv"] = val; }
        if (dev == DEV_LIGHT1) { devState.bed2_light = val;  doc["bed2_light"] = val; }
    } else if (room == ROOM_KITCHEN) {
        if (dev == DEV_STOVE) {
            devState.kitchen_stove = (val > 0) ? 1 : 0;
            devState.kitchen_stove_level = val;
            doc["kitchen_stove"] = devState.kitchen_stove;
            doc["kitchen_stove_level"] = devState.kitchen_stove_level;
        }
        if (dev == DEV_OVEN)     { devState.kitchen_oven = val;     doc["kitchen_oven"] = val; }
        if (dev == DEV_OVEN_SET) { devState.kitchen_oven_set = val; doc["kitchen_oven_set"] = val; }
        if (dev == DEV_FRIDGE)   { devState.kitchen_fridge = val;   doc["kitchen_fridge"] = val; }
    } else if (room == ROOM_WC1 && dev == DEV_WC_LIGHT) {
        devState.wc1_light = val; doc["wc1_light"] = val;
    } else if (room == ROOM_WC2 && dev == DEV_WC_LIGHT) {
        devState.wc2_light = val; doc["wc2_light"] = val;
    }

    char buf[160];
    size_t n = serializeJson(doc, buf, sizeof(buf));
    if (n > 2) {
        mqtt.publish("v1/devices/me/attributes", buf);
        Serial.printf("[GW] Attr updated: %s\n", buf);
    }
}

static void publishTelemetry() {
    if (bmeReady) {
        float t = bme.readTemperature();
        float h = bme.readHumidity();
        if (!isnan(t)) sensors.living_temp = roundf(t * 10.0f) / 10.0f;
        if (!isnan(h)) sensors.living_hum  = roundf(h * 10.0f) / 10.0f;
    }

    /* Build compact plaintext for AES-128-CBC encryption */
    char innerJson[160];
    snprintf(innerJson, sizeof(innerJson),
             "{\"t\":%.1f,\"h\":%.1f,\"g\":%d,\"ft\":%d,\"l1\":%d,\"l2\":%d,\"w1\":%d,\"w2\":%d,\"seq\":%lu}",
             sensors.living_temp, sensors.living_hum, sensors.kitchen_gas, sensors.fridge_temp,
             sensors.bed1_lux, sensors.bed2_lux, sensors.wc1_motion, sensors.wc2_motion,
             (unsigned long)(telemetrySeq++));

    uint8_t iv[16];
    for (int i = 0; i < 16; i += 4) {
        uint32_t r = esp_random();
        memcpy(&iv[i], &r, 4);
    }

    char encB64[320];
    int encLen = aes128_cbc_encrypt_b64(AES_KEY_16B, iv,
                                        (const uint8_t *)innerJson, strlen(innerJson),
                                        encB64, sizeof(encB64));

    StaticJsonDocument<640> doc;
    doc["living_temp"] = sensors.living_temp;
    doc["living_hum"]  = sensors.living_hum;
    doc["bed1_lux"]    = sensors.bed1_lux;
    doc["bed2_lux"]    = sensors.bed2_lux;
    doc["kitchen_gas"] = sensors.kitchen_gas;
    doc["fridge_temp"] = sensors.fridge_temp;
    doc["wc1_motion"]  = sensors.wc1_motion;
    doc["wc2_motion"]  = sensors.wc2_motion;
    if (encLen > 0) {
        doc["enc_payload"] = encB64;
    }

    char outBuf[640];
    serializeJson(doc, outBuf, sizeof(outBuf));
    bool ok = mqtt.connected() ? mqtt.publish("v1/devices/me/telemetry", outBuf) : false;
    Serial.printf("[GW] Telemetry %s | T=%.1f H=%.1f Gas=%d Fridge=%d Lux=%d/%d WC=%d/%d\n",
                  ok ? "MQTT_OK" : "LOCAL_ONLY",
                  sensors.living_temp, sensors.living_hum, sensors.kitchen_gas,
                  sensors.fridge_temp, sensors.bed1_lux, sensors.bed2_lux,
                  sensors.wc1_motion, sensors.wc2_motion);
    if (encLen > 0) {
        Serial.printf("[GW] AES-128 enc_payload (%dB): %s\n", encLen, encB64);
    }
}

static void onMqttMessage(char *topic, byte *payload, unsigned int length) {
    String topicStr(topic);
    const String prefix = "v1/devices/me/rpc/request/";
    if (!topicStr.startsWith(prefix)) return;

    String reqId = topicStr.substring(prefix.length());
    StaticJsonDocument<256> doc;
    DeserializationError err = deserializeJson(doc, payload, length);
    if (err) {
        Serial.printf("[GW] RPC JSON parse error: %s\n", err.c_str());
        return;
    }

    const char *method = doc["method"] | "";
    if (strcmp(method, "setDevice") != 0) {
        String respTopic = "v1/devices/me/rpc/response/" + reqId;
        mqtt.publish(respTopic.c_str(), "{\"ok\":false,\"error\":\"unknown_method\"}");
        return;
    }

    JsonObject params = doc["params"];
    int room  = params["room"]  | -1;
    int dev   = params["dev"]   | -1;
    int value = params["value"] | -1;

    if (enqueueRpc(reqId, room, dev, value)) {
        Serial.printf("[GW] RPC queued #%s (q=%d): room=%d dev=%d val=%d\n",
                      reqId.c_str(), rpcCount, room, dev, value);
    } else {
        String respTopic = "v1/devices/me/rpc/response/" + reqId;
        mqtt.publish(respTopic.c_str(), "{\"ok\":false,\"error\":\"queue_full\"}");
        Serial.println("[GW] RPC queue full, rejected request");
    }
}

static bool ensureWifiConnected() {
    if (WiFi.status() == WL_CONNECTED) {
        if (!wifiWasConnected) {
            wifiWasConnected = true;
            Serial.printf("[GW] Wi-Fi connected (%s)\n", WiFi.localIP().toString().c_str());
        }
        return true;
    }

    if (wifiWasConnected) {
        wifiWasConnected = false;
        Serial.println("[GW] Wi-Fi disconnected! Will retry automatically...");
    }

    uint32_t now = millis();
    if (now - lastWifiAttemptMs >= WIFI_RECONNECT_PERIOD_MS) {
        lastWifiAttemptMs = now;
        Serial.printf("[GW] Retrying Wi-Fi (%s, ch=%d)...\n", WIFI_SSID, WIFI_CHANNEL);
        WiFi.disconnect(false, false);
        WiFi.begin(WIFI_SSID, WIFI_PASSWORD, WIFI_CHANNEL);
    }
    return false;
}

static void ensureMqttConnected() {
    if (WiFi.status() != WL_CONNECTED) return;
    if (mqtt.connected()) return;
    Serial.print("[GW] Connecting MQTT to CoreIoT... ");
    String clientId = "SmartHome24-" + String((uint32_t)esp_random(), HEX);
    if (mqtt.connect(clientId.c_str(), COREIOT_TOKEN, NULL)) {
        Serial.println("OK");
        mqtt.subscribe("v1/devices/me/rpc/request/+");
        if (!initialAttrsPublished) {
            publishAllAttributes();
            initialAttrsPublished = true;
        }
    } else {
        Serial.printf("FAIL (rc=%d)\n", mqtt.state());
    }
}

static void handleSerialDebugCommands() {
    if (!Serial.available()) return;
    String cmd = Serial.readStringUntil('\n');
    cmd.trim();
    if (cmd == "ERR1") {
        injectErrorMode = 1;
        Serial.println("[GW][TEST] Next UART command will inject 1-bit error");
    } else if (cmd == "ERR2") {
        injectErrorMode = 2;
        Serial.println("[GW][TEST] Next UART command will inject 2-bit error (same nibble)");
    } else if (cmd == "DEMO_ERR") {
        uint8_t ackCode = 0;
        injectErrorMode = 1;
        bool ok1 = sendControlWithRetry(ROOM_LIVING, DEV_LIGHT1, 1, ackCode);
        Serial.printf("[GW][TEST] 1-bit error injection result: %s (ack=0x%02X)\n", ok1 ? "PASS" : "FAIL", ackCode);
        injectErrorMode = 2;
        bool ok2 = sendControlWithRetry(ROOM_LIVING, DEV_LIGHT1, 0, ackCode);
        Serial.printf("[GW][TEST] 2-bit error injection + retry result: %s (ack=0x%02X)\n", ok2 ? "PASS" : "FAIL", ackCode);
    }
}

void gateway_init() {
    Wire.begin(PIN_BME_SDA, PIN_BME_SCL);
    bmeReady = bme.begin(0x76, &Wire);
    Serial.printf("[GW] BME280 init: %s\n", bmeReady ? "OK (0x76)" : "NOT FOUND (fallback)");

    Serial1.begin(UART_BAUD_RATE, SERIAL_8N1, PIN_GW_UART_RX, PIN_GW_UART_TX);
    frame_parser_init(&gwParser);

    WiFi.mode(WIFI_STA);
    WiFi.setAutoReconnect(true);
    WiFi.begin(WIFI_SSID, WIFI_PASSWORD, WIFI_CHANNEL);
    Serial.printf("[GW] Connecting Wi-Fi (%s, ch=%d)", WIFI_SSID, WIFI_CHANNEL);
    uint32_t t0 = millis();
    while (WiFi.status() != WL_CONNECTED && (millis() - t0 < WIFI_CONNECT_TIMEOUT_MS)) {
        delay(250);
        Serial.print(".");
    }
    if (WiFi.status() == WL_CONNECTED) {
        wifiWasConnected = true;
        Serial.printf(" OK (%s)\n", WiFi.localIP().toString().c_str());
    } else {
        wifiWasConnected = false;
        lastWifiAttemptMs = millis();
        Serial.printf(" TIMEOUT (%ds) -> running local mode, will auto-retry Wi-Fi\n",
                      WIFI_CONNECT_TIMEOUT_MS / 1000);
    }

    mqtt.setServer(COREIOT_HOST, COREIOT_PORT);
    mqtt.setBufferSize(1024);
    mqtt.setKeepAlive(30);
    mqtt.setSocketTimeout(10);
    mqtt.setCallback(onMqttMessage);
}

void gateway_task(void *pvParameters) {
    (void)pvParameters;
    uint32_t lastTelemetryMs = 0;
    uint32_t lastReconnectMs = 0;

    /* One-time UART ECC + PCA9685 startup self-test (returns all test outputs cleanly to OFF afterwards) */
    vTaskDelay(pdMS_TO_TICKS(1000));
    {
        uint8_t ackCode = 0;
        Serial.println("[GW][SELFTEST] Testing UART1<->UART2 + Hamming 1-bit repair + PCA9685...");
        injectErrorMode = 1;
        bool ok1 = sendControlWithRetry(ROOM_LIVING, DEV_LIGHT1, 1, ackCode);
        Serial.printf("[GW][SELFTEST] Living Light1 ON (1-bit fault injected): %s (ack=0x%02X)\n", ok1 ? "PASS" : "FAIL", ackCode);
        bool ok2 = sendControlWithRetry(ROOM_LIVING, DEV_FAN, 1, ackCode);
        Serial.printf("[GW][SELFTEST] Living Fan Servo 90 deg: %s (ack=0x%02X)\n", ok2 ? "PASS" : "FAIL", ackCode);
        bool ok3 = sendControlWithRetry(ROOM_KITCHEN, DEV_STOVE, 5, ackCode);
        Serial.printf("[GW][SELFTEST] Kitchen Stove PWM level 5: %s (ack=0x%02X)\n", ok3 ? "PASS" : "FAIL", ackCode);
        bool ok4 = sendControlWithRetry(ROOM_WC1, DEV_WC_LIGHT, 1, ackCode);
        Serial.printf("[GW][SELFTEST] WC1 Light (PCA9685 Board B 0x41): %s (ack=0x%02X)\n", ok4 ? "PASS" : "FAIL", ackCode);
        injectErrorMode = 2;
        bool ok5 = sendControlWithRetry(ROOM_WC1, DEV_WC_LIGHT, 0, ackCode);
        Serial.printf("[GW][SELFTEST] WC1 Light OFF (2-bit fault + CRC reject + retry): %s (ack=0x%02X)\n", ok5 ? "PASS" : "FAIL", ackCode);
        /* Reset self-test outputs to OFF so physical state matches devState 100% */
        sendControlWithRetry(ROOM_LIVING, DEV_LIGHT1, 0, ackCode);
        sendControlWithRetry(ROOM_LIVING, DEV_FAN, 0, ackCode);
        sendControlWithRetry(ROOM_KITCHEN, DEV_STOVE, 0, ackCode);
    }

    for (;;) {
        pumpUart1();
        handleSerialDebugCommands();

        if (ensureWifiConnected()) {
            if (!mqtt.connected()) {
                uint32_t now = millis();
                if (now - lastReconnectMs >= 5000) {
                    lastReconnectMs = now;
                    ensureMqttConnected();
                }
            } else {
                mqtt.loop();
            }
        }

        /* Process ALL queued RPCs in FIFO order so rapid clicks never drop */
        PendingRpc rpc;
        while (dequeueRpc(rpc)) {
            String respTopic = "v1/devices/me/rpc/response/" + rpc.reqId;
            if (!isValidCommand(rpc.room, rpc.dev, rpc.value)) {
                mqtt.publish(respTopic.c_str(), "{\"ok\":false,\"error\":\"invalid_param\"}");
                Serial.println("[GW] Rejected invalid RPC parameters");
            } else {
                uint8_t ackCode = 0;
                bool ok = sendControlWithRetry((uint8_t)rpc.room, (uint8_t)rpc.dev, (uint8_t)rpc.value, ackCode);
                if (ok) {
                    updateAndPublishAttribute((uint8_t)rpc.room, (uint8_t)rpc.dev, (uint8_t)rpc.value);
                    char resp[96];
                    snprintf(resp, sizeof(resp), "{\"ok\":true,\"room\":%d,\"dev\":%d,\"value\":%d}",
                             rpc.room, rpc.dev, rpc.value);
                    mqtt.publish(respTopic.c_str(), resp);
                } else {
                    char resp[96];
                    snprintf(resp, sizeof(resp), "{\"ok\":false,\"error\":\"%s\"}",
                             (ackCode == 0xFF) ? "ack_timeout" : "device_error");
                    mqtt.publish(respTopic.c_str(), resp);
                }
            }
            if (mqtt.connected()) mqtt.loop();
        }

        /* Publish telemetry every 5s OR immediately on WC motion button press */
        uint32_t now = millis();
        if (sensors.urgentMotion || (now - lastTelemetryMs >= TELEMETRY_PERIOD_MS)) {
            bool wasUrgent = sensors.urgentMotion;
            sensors.urgentMotion = false;
            lastTelemetryMs = now;
            publishTelemetry();
            if (wasUrgent) {
                /* Reset motion flag after sending pulse so next periodic cycle reports 0 */
                sensors.wc1_motion = 0;
                sensors.wc2_motion = 0;
            }
        }

        vTaskDelay(pdMS_TO_TICKS(10));
    }
}
