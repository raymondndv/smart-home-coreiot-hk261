#include "wokwi-api.h"
#include <stdint.h>
#include <stdbool.h>
#include <stdlib.h>
#include <string.h>
#include <stdio.h>

/*
 * Adafruit_BME280-compatible Wokwi Custom Chip (I2C 0x76).
 * Uses exact identity calibration constants so Adafruit_BME280 reads
 * the interactive slider temperature (-10..60 C) and humidity (0..100 %)
 * with 0.01 precision.
 */

typedef struct {
    uint8_t regs[256];
    uint8_t reg_ptr;
    bool expecting_reg;
    uint32_t temp_attr;
    uint32_t hum_attr;
} bme_state_t;

static void refresh_measurements(bme_state_t *chip) {
    float temp_c = attr_read_float(chip->temp_attr);
    float hum_p  = attr_read_float(chip->hum_attr);

    if (temp_c < -40.0f) temp_c = -40.0f;
    if (temp_c > 85.0f)  temp_c = 85.0f;
    if (hum_p < 0.0f)    hum_p = 0.0f;
    if (hum_p > 100.0f)  hum_p = 100.0f;

    /* Inverse of Bosch formula with dig_T1=16384, dig_T2=16384, dig_T3=0 */
    int32_t t_centi = (int32_t)(temp_c * 100.0f);
    int32_t t_fine  = (t_centi * 256) / 5;
    int32_t adc_T   = t_fine + 262144;
    if (adc_T < 0) adc_T = 0;
    if (adc_T > 1048575) adc_T = 1048575;

    /* Inverse of Bosch humidity with dig_H2=256, others 0 -> adc_H = hum * 256 */
    int32_t adc_H = (int32_t)(hum_p * 256.0f);
    if (adc_H < 0) adc_H = 0;
    if (adc_H > 65535) adc_H = 65535;

    /* Pressure placeholder (0x80000) */
    chip->regs[0xF7] = 0x80;
    chip->regs[0xF8] = 0x00;
    chip->regs[0xF9] = 0x00;

    /* Temperature (20-bit MSB-first in 0xFA..0xFC) */
    chip->regs[0xFA] = (uint8_t)((adc_T >> 12) & 0xFF);
    chip->regs[0xFB] = (uint8_t)((adc_T >> 4)  & 0xFF);
    chip->regs[0xFC] = (uint8_t)((adc_T << 4)  & 0xF0);

    /* Humidity (16-bit MSB-first in 0xFD..0xFE) */
    chip->regs[0xFD] = (uint8_t)((adc_H >> 8) & 0xFF);
    chip->regs[0xFE] = (uint8_t)(adc_H & 0xFF);
}

static bool on_i2c_connect(void *user_data, uint32_t address, bool read) {
    (void)address;
    bme_state_t *chip = (bme_state_t *)user_data;
    if (read) {
        refresh_measurements(chip);
    } else {
        chip->expecting_reg = true;
    }
    return true;
}

static uint8_t on_i2c_read(void *user_data) {
    bme_state_t *chip = (bme_state_t *)user_data;
    uint8_t val = chip->regs[chip->reg_ptr];
    chip->reg_ptr++;
    return val;
}

static bool on_i2c_write(void *user_data, uint8_t data) {
    bme_state_t *chip = (bme_state_t *)user_data;
    if (chip->expecting_reg) {
        chip->reg_ptr = data;
        chip->expecting_reg = false;
        return true;
    }
    if (chip->reg_ptr != 0xD0) {
        chip->regs[chip->reg_ptr] = data;
    }
    chip->reg_ptr++;
    return true;
}

static void on_i2c_disconnect(void *user_data) {
    bme_state_t *chip = (bme_state_t *)user_data;
    chip->expecting_reg = true;
}

void chip_init(void) {
    bme_state_t *chip = (bme_state_t *)calloc(1, sizeof(bme_state_t));
    chip->expecting_reg = true;

    chip->temp_attr = attr_init_float("temperature", 26.5f);
    chip->hum_attr  = attr_init_float("humidity", 62.0f);

    /* Official BME280 Chip ID */
    chip->regs[0xD0] = 0x60;
    chip->regs[0xF3] = 0x00; /* Status ready */

    /* Calibration registers (little-endian):
     * dig_T1 (0x88..0x89) = 16384 (0x4000)
     * dig_T2 (0x8A..0x8B) = 16384 (0x4000)
     * dig_T3 (0x8C..0x8D) = 0
     * dig_P1 (0x8E..0x8F) = 36000 (avoid div0 in readPressure)
     * dig_H1 (0xA1)       = 0
     * dig_H2 (0xE1..0xE2) = 256 (0x0100)
     */
    chip->regs[0x88] = 0x00; chip->regs[0x89] = 0x40;
    chip->regs[0x8A] = 0x00; chip->regs[0x8B] = 0x40;
    chip->regs[0x8E] = 0xA0; chip->regs[0x8F] = 0x8C;
    chip->regs[0xE1] = 0x00; chip->regs[0xE2] = 0x01;

    refresh_measurements(chip);

    i2c_config_t i2c_cfg = {
        .address = 0x76,
        .scl = pin_init("SCL", INPUT),
        .sda = pin_init("SDA", INPUT),
        .connect = on_i2c_connect,
        .read = on_i2c_read,
        .write = on_i2c_write,
        .disconnect = on_i2c_disconnect,
        .user_data = chip
    };
    i2c_init(&i2c_cfg);
    printf("[BME280] Custom chip ready at I2C 0x76\n");
}
