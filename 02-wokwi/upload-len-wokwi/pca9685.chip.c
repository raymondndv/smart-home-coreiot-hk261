#include "wokwi-api.h"
#include <stdint.h>
#include <stdbool.h>
#include <stdlib.h>
#include <string.h>
#include <stdio.h>

/*
 * Lightweight, Adafruit_PWMServoDriver-compatible PCA9685 Wokwi Custom Chip.
 * Supports configurable I2C address via diagram.json attr "i2cAddr" (64=0x40, 65=0x41)
 * and low-CPU 50Hz PWM generation for both LEDs and Servos.
 */

typedef struct {
    uint8_t regs[256];
    uint8_t reg_ptr;
    bool expecting_reg;
    uint32_t period_us;
    pin_t led_pins[16];
    timer_t master_timer;
    timer_t ch_timers[16];
    uint8_t ch_index[16];
} pca_state_t;

typedef struct {
    pca_state_t *chip;
    uint8_t ch;
} ch_ctx_t;

static ch_ctx_t g_ch_ctx[4][16];
static int g_instance_count = 0;

static void update_period_from_prescale(pca_state_t *chip) {
    uint8_t ps = chip->regs[0xFE];
    if (ps < 3) ps = 3;
    /* f_pwm = 25MHz / (4096 * (ps + 1)) -> T_us = 4096 * (ps + 1) / 25 */
    uint32_t period = (uint32_t)((4096ULL * ((uint64_t)ps + 1ULL)) / 25ULL);
    if (period < 1000) period = 1000;
    if (period > 40000) period = 40000;
    chip->period_us = period;
    timer_start(chip->master_timer, chip->period_us, true);
}

static void on_ch_off_timer(void *user_data) {
    ch_ctx_t *ctx = (ch_ctx_t *)user_data;
    pin_write(ctx->chip->led_pins[ctx->ch], LOW);
}

static void on_master_pwm_tick(void *user_data) {
    pca_state_t *chip = (pca_state_t *)user_data;
    /* If SLEEP bit (0x10) in MODE1 is set, keep outputs low */
    if (chip->regs[0x00] & 0x10) {
        for (int i = 0; i < 16; ++i) pin_write(chip->led_pins[i], LOW);
        return;
    }

    for (int i = 0; i < 16; ++i) {
        uint8_t base = (uint8_t)(0x06 + i * 4);
        uint16_t on_val  = (uint16_t)chip->regs[base]     | ((uint16_t)(chip->regs[base + 1] & 0x0F) << 8);
        uint16_t off_val = (uint16_t)chip->regs[base + 2] | ((uint16_t)(chip->regs[base + 3] & 0x0F) << 8);
        bool full_on  = (chip->regs[base + 1] & 0x10) != 0;
        bool full_off = (chip->regs[base + 3] & 0x10) != 0;

        timer_stop(chip->ch_timers[i]);

        if (full_off) {
            pin_write(chip->led_pins[i], LOW);
        } else if (full_on) {
            pin_write(chip->led_pins[i], HIGH);
        } else {
            uint16_t duty = (off_val >= on_val) ? (off_val - on_val) : (4096 - on_val + off_val);
            if (duty == 0) {
                pin_write(chip->led_pins[i], LOW);
            } else if (duty >= 4095) {
                pin_write(chip->led_pins[i], HIGH);
            } else {
                uint32_t high_us = (uint32_t)(((uint64_t)duty * (uint64_t)chip->period_us) / 4096ULL);
                if (high_us < 10) high_us = 10;
                if (high_us >= chip->period_us) high_us = chip->period_us - 10;
                pin_write(chip->led_pins[i], HIGH);
                timer_start(chip->ch_timers[i], high_us, false);
            }
        }
    }
}

static bool on_i2c_connect(void *user_data, uint32_t address, bool read) {
    (void)address;
    pca_state_t *chip = (pca_state_t *)user_data;
    if (!read) {
        chip->expecting_reg = true;
    }
    return true;
}

static uint8_t on_i2c_read(void *user_data) {
    pca_state_t *chip = (pca_state_t *)user_data;
    uint8_t val = chip->regs[chip->reg_ptr];
    if (chip->regs[0x00] & 0x20) { /* Auto-increment */
        chip->reg_ptr++;
    }
    return val;
}

static bool on_i2c_write(void *user_data, uint8_t data) {
    pca_state_t *chip = (pca_state_t *)user_data;
    if (chip->expecting_reg) {
        chip->reg_ptr = data;
        chip->expecting_reg = false;
        return true;
    }

    uint8_t reg = chip->reg_ptr;
    if (reg == 0x00) {
        /* Handle software restart bit */
        chip->regs[0x00] = data & ~0x80;
    } else if (reg == 0xFE) {
        chip->regs[0xFE] = data;
        update_period_from_prescale(chip);
    } else {
        chip->regs[reg] = data;
    }

    if (chip->regs[0x00] & 0x20) { /* Auto-increment */
        chip->reg_ptr++;
    }
    return true;
}

static void on_i2c_disconnect(void *user_data) {
    pca_state_t *chip = (pca_state_t *)user_data;
    chip->expecting_reg = true;
}

void chip_init(void) {
    pca_state_t *chip = (pca_state_t *)calloc(1, sizeof(pca_state_t));
    int inst = g_instance_count++;
    if (inst >= 4) inst = 3;

    /* Default PCA9685 register state */
    chip->regs[0x00] = 0x11; /* SLEEP + ALLCALL */
    chip->regs[0x01] = 0x04; /* OUTDRV */
    chip->regs[0xFE] = 121;  /* ~50Hz prescale */
    chip->period_us  = 20000;
    chip->expecting_reg = true;

    /* Read configurable I2C address (default 0x40 = 64; Board B uses 65 = 0x41) */
    uint32_t addr_attr = attr_init("i2cAddr", 64);
    uint32_t i2c_addr  = attr_read(addr_attr);

    const char *names[16] = {
        "LED0","LED1","LED2","LED3","LED4","LED5","LED6","LED7",
        "LED8","LED9","LED10","LED11","LED12","LED13","LED14","LED15"
    };
    for (int i = 0; i < 16; ++i) {
        chip->led_pins[i] = pin_init(names[i], OUTPUT_LOW);
        chip->regs[0x06 + i * 4 + 3] = 0x10; /* Full OFF initially */
        g_ch_ctx[inst][i].chip = chip;
        g_ch_ctx[inst][i].ch = (uint8_t)i;
        timer_config_t tc = {
            .callback = on_ch_off_timer,
            .user_data = &g_ch_ctx[inst][i]
        };
        chip->ch_timers[i] = timer_init(&tc);
    }

    timer_config_t master_tc = {
        .callback = on_master_pwm_tick,
        .user_data = chip
    };
    chip->master_timer = timer_init(&master_tc);
    timer_start(chip->master_timer, chip->period_us, true);

    i2c_config_t i2c_cfg = {
        .address = i2c_addr,
        .scl = pin_init("SCL", INPUT),
        .sda = pin_init("SDA", INPUT),
        .connect = on_i2c_connect,
        .read = on_i2c_read,
        .write = on_i2c_write,
        .disconnect = on_i2c_disconnect,
        .user_data = chip
    };
    i2c_init(&i2c_cfg);
    printf("[PCA9685] Custom chip ready at I2C 0x%02X\n", (unsigned)i2c_addr);
}
