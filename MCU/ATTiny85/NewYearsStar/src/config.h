#pragma once

// =============================================================
// FastLED interrupt control
// =============================================================

// 0 = busy-wait timing (recommended for ATtiny85, avoids timer conflicts)
// 1 = interrupt-driven timing (requires available timer, not supported on ATtiny85)
#define FASTLED_ALLOW_INTERRUPTS 0

// =============================================================
// Hardware configuration
// =============================================================

#define PIN_STRIP           1  // PB1
#define NUM_LEDS            21

#define I2C_EEPROM_ADDR     0x50
#define EEPROM_WRITE_DELAY  3

// =============================================================
// Timing
// =============================================================

#define BOOT_TEST_MS        200
#define READ_DELAY_MS       5

// =============================================================
// Binary protocol
// =============================================================

#define EEPROM_END_BYTE     0xFFU
#define MASK_TIME           (0x80U)
#define MASK_MODE           (0x7FU)

// =============================================================
// Display modes
// =============================================================

#define MODE_FILL           0
#define MODE_COUNT          1
#define MODE_RAW            2
#define MODE_FILL_COUNT     3
