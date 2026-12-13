#include "end_device.h"
#include "config.h"
#include "frame_ecc.h"

#include <Wire.h>
#include <Adafruit_PWMServoDriver.h>
#include <OneWire.h>
#include <DallasTemperature.h>

static Adafruit_PWMServoDriver pcaA(PCA9685_ADDR_A, Wire1);
static Adafruit_PWMServoDriver pcaB(PCA9685_ADDR_B, Wire1);

static OneWire oneWire(PIN_DS18B20);
static DallasTemperature ds18b20(&oneWire);

static FrameParser edParser;
static uint8_t edSeq = 1;

/* Saved setpoints on End Device */
static uint8_t acSetpoints[3] = { 25, 24, 24 }; /* living, bed1, bed2 */
static uint8_t ovenSetpoint   = 180;

/* WC button ISR latch flags with debounce */
static volatile bool wc1Triggered = false;
static volatile bool wc2Triggered = false;
static volatile uint32_t wc1LastIsrMs = 0;
static volatile uint32_t wc2LastIsrMs = 0;

static void IRAM_ATTR onWc1Button() {
    uint32_t now = millis();
    if (now - wc1LastIsrMs > 250) {
        wc1Triggered = true;
        wc1LastIsrMs = now;
    }
}

static void IRAM_ATTR onWc2Button() {
    uint32_t now = millis();
    if (now - wc2LastIsrMs > 250) {
        wc2Triggered = true;
        wc2LastIsrMs = now;
    }
}

static void setLedChannel(Adafruit_PWMServoDriver &pca, uint8_t ch, bool on) {
    if (on) {
        pca.setPWM(ch, 4096, 0); /* Full ON */
    } else {
        pca.setPWM(ch, 0, 4096); /* Full OFF */
    }
}

static void setPwmLevel(Adafruit_PWMServoDriver &pca, uint8_t ch, uint8_t level0to9) {
    if (level0to9 == 0) {
        pca.setPWM(ch, 0, 4096);
    } else if (level0to9 >= 9) {
        pca.setPWM(ch, 4096, 0);
    } else {
        uint16_t offTick = (uint16_t)level0to9 * 455u;
        pca.setPWM(ch, 0, offTick);
    }
}

static void setServoChannel(Adafruit_PWMServoDriver &pca, uint8_t ch, bool on) {
    pca.setPWM(ch, 0, on ? SERVO_TICKS_ON : SERVO_TICKS_OFF);
}

/* Map (room, dev, value) -> PCA9685 channel per Contract v1.0 */
static uint8_t applyDevice(uint8_t room, uint8_t dev, uint8_t value) {
    switch (room) {
        case ROOM_LIVING:
            if (dev == DEV_TV)     { if (value > 1) return ACK_ERR_INVALID_VAL; setLedChannel(pcaA, 0, value == 1); return ACK_OK; }
            if (dev == DEV_AC)     { if (value > 1) return ACK_ERR_INVALID_VAL; setLedChannel(pcaA, 1, value == 1); return ACK_OK; }
            if (dev == DEV_FAN)    { if (value > 1) return ACK_ERR_INVALID_VAL; setServoChannel(pcaA, 2, value == 1); return ACK_OK; }
            if (dev == DEV_LIGHT1) { if (value > 1) return ACK_ERR_INVALID_VAL; setLedChannel(pcaA, 3, value == 1); return ACK_OK; }
            if (dev == DEV_LIGHT2) { if (value > 1) return ACK_ERR_INVALID_VAL; setLedChannel(pcaA, 4, value == 1); return ACK_OK; }
            if (dev == DEV_AC_SET) { if (value < 16 || value > 30) return ACK_ERR_INVALID_VAL; acSetpoints[0] = value; return ACK_OK; }
            return ACK_ERR_UNSUPPORTED;

        case ROOM_BED1:
            if (dev == DEV_AC)     { if (value > 1) return ACK_ERR_INVALID_VAL; setLedChannel(pcaA, 5, value == 1); return ACK_OK; }
            if (dev == DEV_FAN)    { if (value > 1) return ACK_ERR_INVALID_VAL; setServoChannel(pcaA, 6, value == 1); return ACK_OK; }
            if (dev == DEV_TV)     { if (value > 1) return ACK_ERR_INVALID_VAL; setLedChannel(pcaA, 7, value == 1); return ACK_OK; }
            if (dev == DEV_LIGHT1) { if (value > 1) return ACK_ERR_INVALID_VAL; setLedChannel(pcaA, 8, value == 1); return ACK_OK; }
            if (dev == DEV_AC_SET) { if (value < 16 || value > 30) return ACK_ERR_INVALID_VAL; acSetpoints[1] = value; return ACK_OK; }
            return ACK_ERR_UNSUPPORTED;

        case ROOM_BED2:
            if (dev == DEV_AC)     { if (value > 1) return ACK_ERR_INVALID_VAL; setLedChannel(pcaA, 9, value == 1); return ACK_OK; }
            if (dev == DEV_FAN)    { if (value > 1) return ACK_ERR_INVALID_VAL; setServoChannel(pcaA, 10, value == 1); return ACK_OK; }
            if (dev == DEV_TV)     { if (value > 1) return ACK_ERR_INVALID_VAL; setLedChannel(pcaA, 11, value == 1); return ACK_OK; }
            if (dev == DEV_LIGHT1) { if (value > 1) return ACK_ERR_INVALID_VAL; setLedChannel(pcaA, 12, value == 1); return ACK_OK; }
            if (dev == DEV_AC_SET) { if (value < 16 || value > 30) return ACK_ERR_INVALID_VAL; acSetpoints[2] = value; return ACK_OK; }
            return ACK_ERR_UNSUPPORTED;

        case ROOM_KITCHEN:
            if (dev == DEV_STOVE)    { if (value > 9) return ACK_ERR_INVALID_VAL; setPwmLevel(pcaA, 13, value); return ACK_OK; }
            if (dev == DEV_OVEN)     { if (value > 1) return ACK_ERR_INVALID_VAL; setLedChannel(pcaA, 14, value == 1); return ACK_OK; }
            if (dev == DEV_FRIDGE)   { if (value > 1) return ACK_ERR_INVALID_VAL; setLedChannel(pcaA, 15, value == 1); return ACK_OK; }
            if (dev == DEV_OVEN_SET) { if (value < 16 || value > 250) return ACK_ERR_INVALID_VAL; ovenSetpoint = value; return ACK_OK; }
            return ACK_ERR_UNSUPPORTED;

        case ROOM_WC1:
            if (dev == DEV_WC_LIGHT) { if (value > 1) return ACK_ERR_INVALID_VAL; setLedChannel(pcaB, 0, value == 1); return ACK_OK; }
            return ACK_ERR_UNSUPPORTED;

        case ROOM_WC2:
            if (dev == DEV_WC_LIGHT) { if (value > 1) return ACK_ERR_INVALID_VAL; setLedChannel(pcaB, 1, value == 1); return ACK_OK; }
            return ACK_ERR_UNSUPPORTED;

        default:
            return ACK_ERR_UNSUPPORTED;
    }
}

static void sendUartFrame(const SmartFrame &f) {
    uint8_t wire[FRAME_WIRE_SIZE];
    if (frame_encode(&f, wire) == FRAME_OK) {
        Serial2.write(wire, FRAME_WIRE_SIZE);
    }
}

static void sendSensorFrame(uint8_t room, uint8_t sensorDev, uint8_t val) {
    SmartFrame f;
    f.seq = edSeq++;
    f.cmd = CMD_SENSOR_REPORT;
    f.room = room;
    f.dev = sensorDev;
    f.value = val;
    f.corrected_bits = 0;
    sendUartFrame(f);
}

static uint8_t readAdcPercent(uint8_t pin) {
    int raw = analogRead(pin); /* 0..4095 on ESP32 */
    int pct = (raw * 100 + 2047) / 4095;
    if (pct < 0) pct = 0;
    if (pct > 100) pct = 100;
    return (uint8_t)pct;
}

static uint8_t readFridgeTempEncoded() {
    ds18b20.requestTemperatures();
    float t = ds18b20.getTempCByIndex(0);
    if (t == DEVICE_DISCONNECTED_C || t < -50.0f || t > 125.0f) {
        t = 4.0f; /* Fallback safe value if sensor not ready */
    }
    int enc = (int)roundf(t) + 50;
    if (enc < 0) enc = 0;
    if (enc > 255) enc = 255;
    return (uint8_t)enc;
}

void end_device_init() {
    /* I2C Bus 1 for PCA9685 Board A & B */
    Wire1.begin(PIN_PCA_SDA, PIN_PCA_SCL);
    pcaA.begin();
    pcaA.setPWMFreq(PCA9685_PWM_FREQ);
    pcaB.begin();
    pcaB.setPWMFreq(PCA9685_PWM_FREQ);

    /* Initialize all 18 outputs: all OFF except kitchen fridge ON */
    for (uint8_t ch = 0; ch < 16; ++ch) {
        if (ch == 2 || ch == 6 || ch == 10) {
            setServoChannel(pcaA, ch, false);
        } else {
            setLedChannel(pcaA, ch, false);
        }
    }
    setLedChannel(pcaA, 15, true); /* Kitchen fridge ON by default */
    setLedChannel(pcaB, 0, false);
    setLedChannel(pcaB, 1, false);

    /* Sensors & Buttons */
    analogReadResolution(12);
    pinMode(PIN_POT_GAS, INPUT);
    pinMode(PIN_POT_LUX_BED1, INPUT);
    pinMode(PIN_POT_LUX_BED2, INPUT);
    pinMode(PIN_BTN_WC1, INPUT_PULLUP);
    pinMode(PIN_BTN_WC2, INPUT_PULLUP);
    attachInterrupt(digitalPinToInterrupt(PIN_BTN_WC1), onWc1Button, FALLING);
    attachInterrupt(digitalPinToInterrupt(PIN_BTN_WC2), onWc2Button, FALLING);

    ds18b20.begin();
    ds18b20.setResolution(10);

    /* UART2 connected to Gateway UART1 */
    Serial2.begin(UART_BAUD_RATE, SERIAL_8N1, PIN_ED_UART_RX, PIN_ED_UART_TX);
    frame_parser_init(&edParser);

    Serial.println("[ED] End Device initialized (2x PCA9685, DS18B20, 3x ADC, 2x WC, UART2)");
}

void end_device_task(void *pvParameters) {
    (void)pvParameters;
    uint32_t lastSensorMs = 0;

    for (;;) {
        /* 1. Process incoming control frames from Gateway */
        while (Serial2.available() > 0) {
            uint8_t b = (uint8_t)Serial2.read();
            SmartFrame rx;
            if (frame_parser_feed(&edParser, b, &rx)) {
                if (rx.corrected_bits > 0) {
                    Serial.printf("[ED] Hamming repaired %u bit(s) on SEQ=%u\n", rx.corrected_bits, rx.seq);
                }
                if (rx.cmd == CMD_CONTROL_DEVICE) {
                    uint8_t status = applyDevice(rx.room, rx.dev, rx.value);
                    Serial.printf("[ED] Exec CMD=0x02 SEQ=%u room=%u dev=%u val=%u -> ACK=0x%02X\n",
                                  rx.seq, rx.room, rx.dev, rx.value, status);
                    SmartFrame ack;
                    ack.seq = rx.seq;
                    ack.cmd = CMD_ACK;
                    ack.room = rx.room;
                    ack.dev = rx.dev;
                    ack.value = status;
                    ack.corrected_bits = 0;
                    sendUartFrame(ack);
                }
            }
        }

        /* 2. Immediate WC button events (no 5s delay!) */
        if (wc1Triggered) {
            wc1Triggered = false;
            Serial.println("[ED] WC1 button pressed -> sending immediate motion=1");
            sendSensorFrame(ROOM_WC1, SENSOR_MOTION, 1);
        }
        if (wc2Triggered) {
            wc2Triggered = false;
            Serial.println("[ED] WC2 button pressed -> sending immediate motion=1");
            sendSensorFrame(ROOM_WC2, SENSOR_MOTION, 1);
        }

        /* 3. Periodic sensor report every 5 seconds */
        uint32_t now = millis();
        if (now - lastSensorMs >= SENSOR_PERIOD_MS) {
            lastSensorMs = now;
            uint8_t lux1   = readAdcPercent(PIN_POT_LUX_BED1);
            uint8_t lux2   = readAdcPercent(PIN_POT_LUX_BED2);
            uint8_t gas    = readAdcPercent(PIN_POT_GAS);
            uint8_t ftemp  = readFridgeTempEncoded();
            uint8_t wc1Now = (digitalRead(PIN_BTN_WC1) == LOW) ? 1 : 0;
            uint8_t wc2Now = (digitalRead(PIN_BTN_WC2) == LOW) ? 1 : 0;

            sendSensorFrame(ROOM_BED1,    SENSOR_LUX,         lux1);
            sendSensorFrame(ROOM_BED2,    SENSOR_LUX,         lux2);
            sendSensorFrame(ROOM_KITCHEN, SENSOR_GAS,         gas);
            sendSensorFrame(ROOM_KITCHEN, SENSOR_FRIDGE_TEMP, ftemp);
            sendSensorFrame(ROOM_WC1,     SENSOR_MOTION,      wc1Now);
            sendSensorFrame(ROOM_WC2,     SENSOR_MOTION,      wc2Now);
        }

        vTaskDelay(pdMS_TO_TICKS(10));
    }
}
