#include <Arduino.h>
#include <Wire.h>
#include <Keyboard.h>
#include <GyverIO.h>
#include <FastLED.h>
#include <PinChangeInterrupt.h>

#define DEBUG_INFO

#define MAX_KEY         (16)
#define FUNC_KEYCODE    (0xFFFF)
#define NO_KEYCODE      (0x0000)
#define REPEAT_TIME     (1000)
#define PRESSED_TIME    (500)

#define STRIP_PIN   (4)   // пин ленты
CRGB leds[MAX_KEY];
CRGB colors[] = { CRGB::Red, CRGB::Yellow, CRGB::Green, CRGB::Cyan, CRGB::Blue , CRGB::Magenta };
const size_t colCnt = sizeof(colors)/sizeof(colors[0]);


typedef struct _COLOR_ {
    uint8_t    index;
    uint8_t    R;
    uint8_t    G;
    uint8_t    B;
} COLOR;

typedef struct _KEYDATA_ {
    uint32_t    time;
    uint8_t     mask;
    uint8_t     pressed;  // > 0 - нажали, = 0 - ничего 
    COLOR       color;
    uint16_t    key;
} KEYDATA;

KEYDATA keysLayout[MAX_KEY] = {
    { .time = 0, .mask = B00000001, .pressed = 0, .color = { .index =  0, .R = 0xFF, .G = 0x00, .B = 0x00 }, .key = makeWord(0, '1') },
    { .time = 0, .mask = B00000010, .pressed = 0, .color = { .index =  1, .R = 0x3F, .G = 0x00, .B = 0x00 }, .key = makeWord(0, '2') },
    { .time = 0, .mask = B00000100, .pressed = 0, .color = { .index =  2, .R = 0x1F, .G = 0x00, .B = 0x00 }, .key = makeWord(0, '3') },
    { .time = 0, .mask = B00001000, .pressed = 0, .color = { .index =  3, .R = 0x0F, .G = 0x00, .B = 0x00 }, .key = makeWord(0, '4') },

    { .time = 0, .mask = B10000000, .pressed = 0, .color = { .index =  7, .R = 0x00, .G = 0xFF, .B = 0x00 }, .key = makeWord(0, '5') },
    { .time = 0, .mask = B01000000, .pressed = 0, .color = { .index =  6, .R = 0x00, .G = 0x3F, .B = 0x00 }, .key = makeWord(0, '6') },
    { .time = 0, .mask = B00100000, .pressed = 0, .color = { .index =  5, .R = 0x00, .G = 0x1F, .B = 0x00 }, .key = makeWord(0, '7') },
    { .time = 0, .mask = B00010000, .pressed = 0, .color = { .index =  4, .R = 0x00, .G = 0x0F, .B = 0x00 }, .key = makeWord(0, '8') },

    { .time = 0, .mask = B00000001, .pressed = 0, .color = { .index =  8, .R = 0x00, .G = 0x00, .B = 0xFF }, .key = makeWord(0, 'A') },
    { .time = 0, .mask = B00000010, .pressed = 0, .color = { .index =  9, .R = 0x00, .G = 0x00, .B = 0x3F }, .key = makeWord(0, 'B') },
    { .time = 0, .mask = B00000100, .pressed = 0, .color = { .index = 10, .R = 0x00, .G = 0x00, .B = 0x1F }, .key = makeWord(0, 'C') },
    { .time = 0, .mask = B00001000, .pressed = 0, .color = { .index = 11, .R = 0x00, .G = 0x00, .B = 0x0F }, .key = makeWord(0, 'D') },

    { .time = 0, .mask = B10000000, .pressed = 0, .color = { .index = 15, .R = 0xF0, .G = 0x00, .B = 0x00 }, .key = makeWord(0, 'E') },
    { .time = 0, .mask = B01000000, .pressed = 0, .color = { .index = 14, .R = 0x00, .G = 0xF0, .B = 0x00 }, .key = makeWord(0, 'F') },
    { .time = 0, .mask = B00100000, .pressed = 0, .color = { .index = 13, .R = 0x00, .G = 0x00, .B = 0xF0 }, .key = makeWord(0, 'G') },
    { .time = 0, .mask = B00010000, .pressed = 0, .color = { .index = 12, .R = 0xFF, .G = 0xFF, .B = 0xFF }, .key = makeWord(0, 'H') },
};
KEYDATA* keysLayout0 = &keysLayout[0];
KEYDATA* keysLayout1 = &keysLayout[8];

volatile uint8_t oldValue[2] = { 0, 0 };
volatile uint8_t& oldValue0 = oldValue[0];
volatile uint8_t& oldValue1 = oldValue[1];

volatile uint8_t currentValue[2] = { 0, 0 };
volatile uint8_t& currentValue0 = currentValue[0];
volatile uint8_t& currentValue1 = currentValue[1];


uint32_t  ticks = 0;
volatile byte keyCnt0 = 0;
volatile byte keyCnt1 = 0;

void keyboard0(void) {
    keyCnt0++;
}

void keyboard1(void) {
    keyCnt1++;
}

void setup() {
#ifdef DEBUG_INFO
    // Для мониторинга скорость ДОЛЖНА быть 9600, после заливки порт меняется,
    // специфика работы micro, по скрости порта определяется режим
    Serial.begin(9600);
    while (!Serial);
    Serial.println(F("Start"));
#endif
    FastLED.addLeds<WS2812, STRIP_PIN, GRB>(leds, MAX_KEY);  // GRB ordering is typical
    fill_solid(leds, MAX_KEY, CRGB::White);
    FastLED.show();
    delay(500);
    fill_solid(leds, MAX_KEY, CRGB::Black);
    FastLED.show();
    delay(500);

    Wire.begin();
    Wire.setClock(400000);
    
    Wire.beginTransmission(0x20);
    Wire.write(B11111111);    //Конфигурация, все порты PCF8574P как вход
    Wire.endTransmission();

    Wire.beginTransmission(0x21);
    Wire.write(B11111111);    //Конфигурация, все порты PCF8574P как вход
    Wire.endTransmission();
    
    Keyboard.begin();

    attachPCINT(digitalPinToPCINT(16), keyboard0, CHANGE);
    attachPCINT(digitalPinToPCINT(14), keyboard1, CHANGE);
    delay(100);
    keyCnt0 = 0;
    keyCnt1 = 0;

    fill_solid(leds, MAX_KEY, CRGB::Black);
    for (uint8_t i = 0; i < MAX_KEY; i++) {
        auto data = keysLayout[i].color;
        leds[data.index] = CRGB(data.R, data.G, data.B);
    };
    FastLED.show();
}

inline void readValue(int addr, volatile uint8_t& value) {
    Wire.requestFrom(addr, 1);
    while (!Wire.available());
    value = ~Wire.read();
}

void process(volatile uint8_t& curValue, volatile uint8_t& oldValue, KEYDATA* layout) {
    for (int i = 0; i < MAX_KEY / 2; i++) {
        layout[i].pressed = (layout[i].mask & curValue) > 0; 
    }
    oldValue = curValue;
}

void loop() {
    if (keyCnt0) readValue(0x20, currentValue0);
    if (keyCnt1) readValue(0x21, currentValue1);
    if (currentValue0 != oldValue0) process(currentValue0, oldValue0, keysLayout0);
    if (currentValue1 != oldValue1) process(currentValue1, oldValue1, keysLayout1);

    Serial.println();
    keyCnt0 = 0;
    keyCnt1 = 0;
    delay(100);
}
/*
void loop() {
    uint32_t time = millis();
    for (int i = 0; i < MAX_KEY; i++) {
        uint8_t value = !gio::read(keys[i].pin);
        if (value != keys[i].pressed) {
            if (time - keys[i].time > 50) {
                keys[i].pressed = value;
                if (keys[i].keyCode.word) {
                    if (keys[i].keyCode.word == FUNC_KEYCODE) {
                        if (!value) {
                            Keyboard.releaseAll();
                            valueKeyCode = 0;
                        }
                    }
                    else {
                        if (value) {
                            if (keys[indexFuncKey].pressed) {
                                proccessFunkKeyPress(keys[i].keyCode.ext.lo);
                            }
                            else {
                                if (keys[i].keyCode.ext.hi) Keyboard.press(keys[i].keyCode.ext.hi);
                                if (keys[i].keyCode.ext.lo) Keyboard.press(keys[i].keyCode.ext.lo);
                            }
                        }
                        else {
                            if (keys[indexFuncKey].pressed) {
                                proccessFunkKeyRelease(keys[i].keyCode.ext.lo);
                            }
                            else {
                                // Keyboard.releaseAll();
                                if (keys[i].keyCode.ext.lo) Keyboard.release(keys[i].keyCode.ext.lo);
                                if (keys[i].keyCode.ext.hi) Keyboard.release(keys[i].keyCode.ext.hi);
                            }
                        }
                    }
                }
            }
            keys[i].time = time;
        }
    }
}

*/