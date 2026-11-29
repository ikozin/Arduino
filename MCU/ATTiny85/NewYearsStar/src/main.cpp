#include <Arduino.h>
#include <TinyWireM.h>
#include <FastLED.h>
#include "config.h"

/*
Необходимо установить поддержку ATTiny85 для Arduino IDE https://github.com/damellis/attiny

Параметры для прошивки
Board: "ATtiny25/45/85" 
Clock: "Internal 8 MHz"
Processor: "ATtiny85"
Programmer: "Arduino as ISP"

 ┌───────┬───────┬───────┬───────┬────┬────────┬─────┐    ┌──────────┐    ┌─────┬─────────────────────────────────────────────┐
 │       │ ADC0  │       │ RESET │ A0 │ PCINT5 │ PB5 │   ─┤          ├─   │ +5V │                                             │
 ├───────┼───────┼───────┼───────┼────┼────────┼─────┤    │          │    ├─────┼────────┬────┬──────┬─────┬───────────┬──────┤
 │ XTAL1 │ ADC3  │       │       │ A3 │ PCINT3 │ PB3 │   ─┤ ATTINY85 ├─   │ PB2 │ PCINT2 │ A1 │ SCK  │ SCL │           │ ADC1 │
 ├───────┼───────┼───────┼───────┼────┼────────┼─────┤    │          │    ├─────┼────────┼────┼──────┼─────┼───────────┼──────┤
 │ XTAL2 │ ADC2  │  OC1B │       │ A2 │ PCINT4 │ PB4 │   ─┤          ├─   │ PB1 │ PCINT1 │    │ MISO │     │ OC0B/OC1A │      │
 ├───────┴───────┴───────┴───────┴────┴────────┼─────┤    │          │    ├─────┼────────┼────┼──────┼─────┼───────────┤──────┤
 │                                             │ GND │   ─┤          ├─   │ PB0 │ PCINT0 │    │ MOSI │ SDA │    OC0A   │ AREF │
 └─────────────────────────────────────────────┴─────┘    └──────────┘    └─────┴────────┴────┴──────┴─────┴───────────┴──────┘

Формат бинарных данных (последовательность записей):
  [flag] [time][color]
  [flag] [time][color][count][1..count]
  [flag] [time][color][color][count][1..count]
  [flag] [time][1..21 color]
  Завершается байтом 0xFF
*/


//////////////////////////////////////////////////////////////
typedef struct __attribute__((packed)) {
    uint8_t r;
    uint8_t g;
    uint8_t b;
} LedColor;

typedef struct __attribute__((packed)) {
    LedColor Color;
    uint8_t Count;
} LedColorCount;

typedef struct __attribute__((packed)) {
    LedColor LED[NUM_LEDS];
} LedColorRaw;

typedef struct __attribute__((packed)) {
    LedColor        Back;
    LedColorCount   data;
} LedColorColorCount;

uint8_t  data[sizeof(LedColorRaw)];  // 63 bytes: max for MODE_RAW (21 x 3)
uint32_t address = 0x0000;

CRGB leds[NUM_LEDS];

static inline bool isValidLedIdx(uint8_t idx) {
    return idx < NUM_LEDS;
}

uint8_t readEepromByte(uint32_t& addr) {
    TinyWireM.beginTransmission(I2C_EEPROM_ADDR);
    TinyWireM.write(highByte(addr));
    TinyWireM.write(lowByte(addr));
    TinyWireM.endTransmission();
    delay(EEPROM_WRITE_DELAY);
    addr += sizeof(uint8_t);
    TinyWireM.requestFrom(I2C_EEPROM_ADDR,1);
    return TinyWireM.receive();
}

uint16_t readEepromWord(uint32_t& addr) {
    uint16_t result = 0;
    TinyWireM.beginTransmission(I2C_EEPROM_ADDR);
    TinyWireM.write(highByte(addr));
    TinyWireM.write(lowByte(addr));
    TinyWireM.endTransmission();
    delay(EEPROM_WRITE_DELAY);
    addr += sizeof(uint16_t);
    TinyWireM.requestFrom(I2C_EEPROM_ADDR, 2);
    result = TinyWireM.receive();
    result |= (TinyWireM.receive() << 8);
    return result;
}

void readEepromData(uint32_t& addr, uint8_t* buffer, uint8_t size) { 
    TinyWireM.beginTransmission(I2C_EEPROM_ADDR);
    TinyWireM.write(highByte(addr));
    TinyWireM.write(lowByte(addr));
    TinyWireM.endTransmission();
    delay(EEPROM_WRITE_DELAY);
    addr += size;
    TinyWireM.requestFrom(I2C_EEPROM_ADDR, size);
    delay(READ_DELAY_MS);
    for (uint8_t i = 0; i < size; i++ ) {
        if (TinyWireM.available()) buffer[i] = TinyWireM.receive();
        else buffer[i] = 0;
    }
}

void setup() {
    TinyWireM.begin();
    FastLED.addLeds<WS2812, PIN_STRIP, GRB>(leds, NUM_LEDS);

    fill_solid(leds, NUM_LEDS, CRGB::Red);
    FastLED.show();
    delay(BOOT_TEST_MS);

    fill_solid(leds, NUM_LEDS, CRGB::Green);
    FastLED.show();
    delay(BOOT_TEST_MS);

    fill_solid(leds, NUM_LEDS, CRGB::Blue);
    FastLED.show();
    delay(BOOT_TEST_MS);
}

void loop() {
    uint16_t pause = 0;
    uint8_t flag = readEepromByte(address);
    if (flag == EEPROM_END_BYTE) {
        address = 0;
        return;
    }
    if (flag & MASK_TIME) {
        pause = readEepromWord(address);
    }
    switch (flag & MASK_MODE)
    {
        case MODE_FILL: {
            readEepromData(address, data, sizeof(LedColor));
            LedColor* ptr = reinterpret_cast<LedColor*>(data);
            fill_solid(leds, NUM_LEDS, CRGB(ptr->r, ptr->g, ptr->b));
            break;
        }
        case MODE_COUNT: {
            readEepromData(address, data, sizeof(LedColorCount));
            LedColorCount* ptr = reinterpret_cast<LedColorCount*>(data);
            CRGB color = CRGB(ptr->Color.r, ptr->Color.g, ptr->Color.b);
            uint8_t count = ptr->Count;
            if (count) {
                readEepromData(address, data, count);
            }
            for (uint8_t i = 0; i < count; i++) {
                if (isValidLedIdx(data[i])) {
                    leds[data[i]] = color;
                }
            }
            break;
        }
        case MODE_RAW: {
            readEepromData(address, data, sizeof(LedColorRaw));
            LedColor* ptr = reinterpret_cast<LedColor*>(data);
            for (uint8_t i = 0; i < NUM_LEDS; i++) {
                leds[i] = CRGB(ptr[i].r, ptr[i].g, ptr[i].b);
            }
            break;
        }
        case MODE_FILL_COUNT: {
            readEepromData(address, data, sizeof(LedColorColorCount));
            LedColorColorCount* ptr = reinterpret_cast<LedColorColorCount*>(data);
            CRGB back = CRGB(ptr->Back.r, ptr->Back.g, ptr->Back.b);
            CRGB color = CRGB(ptr->data.Color.r, ptr->data.Color.g, ptr->data.Color.b);
            uint8_t count = ptr->data.Count;
            if (count) {
                readEepromData(address, data, count);
            }
            fill_solid(leds, NUM_LEDS, back);
            for (uint8_t i = 0; i < count; i++) {
                if (isValidLedIdx(data[i])) {
                    leds[data[i]] = color;
                }
            }
            break;
        }
        default:
            address = 0;
            return;
    }
 
    FastLED.show();
    if (pause) {
        delay(pause);
    }
    if (address >= 0xFFFFU) {
        address = 0;
        return;
    }
}
