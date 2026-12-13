#ifndef CONFIG_H
#define CONFIG_H

#include <stdint.h>

/* ============================================================================
 * SmartHome CoreIoT - Shared Hardware & Protocol Configuration (Contract v1.0)
 * ============================================================================ */

/* Wi-Fi & CoreIoT MQTT Settings */
#define WIFI_SSID           "Wokwi-GUEST"
#define WIFI_PASSWORD       ""
#define COREIOT_HOST        "app.coreiot.io"
#define COREIOT_PORT        1883
#define COREIOT_TOKEN       "jruevjdti9puwspe444g"

/* AES-128 Key (16 bytes, shared with Web App) */
static const uint8_t AES_KEY_16B[16] = {
    'S','m','a','r','t','H','o','m','e','2','4','K','e','y','1','6'
};

/* Room codes (ROOM) */
#define ROOM_LIVING         0
#define ROOM_BED1           1
#define ROOM_BED2           2
#define ROOM_KITCHEN        3
#define ROOM_WC1            4
#define ROOM_WC2            5
#define ROOM_COUNT          6

/* Device control codes (DEV for CMD 0x02 & RPC setDevice) */
#define DEV_TV              1
#define DEV_AC              2
#define DEV_FAN             3
#define DEV_LIGHT1          4
#define DEV_LIGHT2          5
#define DEV_STOVE           6
#define DEV_OVEN            7
#define DEV_FRIDGE          8
#define DEV_WC_LIGHT        9
#define DEV_AC_SET          10
#define DEV_OVEN_SET        11

/* Sensor codes (DEV for CMD 0x01 over UART) */
#define SENSOR_LUX          0x11
#define SENSOR_GAS          0x12
#define SENSOR_FRIDGE_TEMP  0x13
#define SENSOR_MOTION       0x14

/* ESP32 GPIO Pin Assignments */
#define PIN_BME_SDA         21
#define PIN_BME_SCL         22

#define PIN_PCA_SDA         18
#define PIN_PCA_SCL         19
#define PCA9685_ADDR_A      0x40
#define PCA9685_ADDR_B      0x41

#define PIN_DS18B20         4
#define PIN_POT_GAS         34
#define PIN_POT_LUX_BED1    35
#define PIN_POT_LUX_BED2    32
#define PIN_BTN_WC1         13
#define PIN_BTN_WC2         14

/* Cross-wired UART1 (Gateway) <-> UART2 (End Device) */
#define PIN_GW_UART_TX      25
#define PIN_GW_UART_RX      26
#define PIN_ED_UART_RX      16
#define PIN_ED_UART_TX      17
#define UART_BAUD_RATE      115200

/* PCA9685 PWM Configuration (50 Hz fixed on Board A for Servos + LEDs) */
#define PCA9685_PWM_FREQ    50
#define SERVO_TICKS_OFF     120   /* ~586 us -> 0 deg  */
#define SERVO_TICKS_ON      307   /* ~1500 us -> 90 deg */

/* Timing, Timeout & Retry */
#define SENSOR_PERIOD_MS    5000
#define TELEMETRY_PERIOD_MS 5000
#define ACK_TIMEOUT_MS      1000
#define ACK_MAX_RETRIES     3

#endif /* CONFIG_H */
