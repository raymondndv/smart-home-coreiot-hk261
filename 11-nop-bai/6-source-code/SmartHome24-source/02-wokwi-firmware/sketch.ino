#include <Arduino.h>
#include "config.h"
#include "gateway.h"
#include "end_device.h"

void setup() {
    Serial.begin(115200);
    delay(200);
    Serial.println("\n==========================================");
    Serial.println("  SmartHome CoreIoT - Nhom 24 (Contract v1.0)");
    Serial.println("  ESP32 Dual-Task: Gateway + End Device");
    Serial.println("==========================================");

    end_device_init();
    gateway_init();

    xTaskCreatePinnedToCore(
        end_device_task,
        "EndDeviceTask",
        6144,
        NULL,
        2,
        NULL,
        1
    );

    xTaskCreatePinnedToCore(
        gateway_task,
        "GatewayTask",
        8192,
        NULL,
        1,
        NULL,
        0
    );
}

void loop() {
    vTaskDelay(pdMS_TO_TICKS(1000));
}
