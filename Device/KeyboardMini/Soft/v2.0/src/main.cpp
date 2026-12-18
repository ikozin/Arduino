#include <Arduino.h>
#include <Wire.h>
#include <Keyboard.h>
#include <FastLED.h>
#include <avr/pgmspace.h>

#define DEBUG_INFO

#define MAX_KEY         (16)
#define FUNC_KEYCODE    (0xFFFF)
#define NO_KEYCODE      (0x0000)
// #define REPEAT_TIME     (1000)
// #define PRESSED_TIME    (500)

#define STRIP_PIN   (4)   // пин ленты
CRGB leds[MAX_KEY];
// CRGB colors[] = { CRGB::Red, CRGB::Yellow, CRGB::Green, CRGB::Cyan, CRGB::Blue , CRGB::Magenta };
// const size_t colCnt = sizeof(colors)/sizeof(colors[0]);

char   valueKeyCode    = 0;
int8_t  indexFuncKey    = -1;

typedef struct _KEYCODE_EXT_ {
    uint8_t     lo;
    uint8_t     hi;
} KEYCODE_EXT;

typedef union _KEYCODE_ {
    KEYCODE_EXT ext;
    uint16_t    word;
} KEYCODE; 

typedef struct _COLOR_ {
    uint8_t    index;
    uint8_t    R;
    uint8_t    G;
    uint8_t    B;
} COLOR;

typedef struct _KEYDATA_ {
    uint32_t    time;
    uint8_t     mask;
    bool        pressed;  // > 0 - нажали, = 0 - ничего 
    KEYCODE     keyCode; 
    COLOR       color;
} KEYDATA;

/*
┏━━━━┳━━━━┳━━━━┳━━━━┓
┃ 00 ┃ 07 ┃ 08 ┃ 15 ┃
┣━━━━╋━━━━╋━━━━╋━━━━┫
┃ 01 ┃ 06 ┃ 09 ┃ 14 ┃
┣━━━━╋━━━━╋━━━━╋━━━━┫
┃ 02 ┃ 05 ┃ 10 ┃ 13 ┃
┣━━━━╋━━━━╋━━━━╋━━━━┫
┃ 03 ┃ 04 ┃ 11 ┃ 12 ┃
┗━━━━┻━━━━┻━━━━┻━━━━┛
*/

typedef struct _KEYDATADEF_ {
    COLOR   color;
    uint16_t key;
} KEYDATADEF;

#define MAKECOLORDEF(i, r, g, b)  { .index = (i), .R = (r), .G = (g), .B = (b) }
#define MAKE_KEYDATADEF(i, r, g, b, k, e)   { .color = MAKECOLORDEF(i, r, g, b), .key = (uint16_t)(((e) << 8) | (k)) }

const KEYDATADEF layout[MAX_KEY] PROGMEM {
    MAKE_KEYDATADEF(0, 0x0F, 0x0F, 0x00, KEY_ESC, 0),
        MAKE_KEYDATADEF(7, 0x0F, 0x0F, 0x00, KEY_BACKSPACE, 0),
            MAKE_KEYDATADEF(8, 0x0F, 0x0F, 0x00, KEY_TAB, 0),
                MAKE_KEYDATADEF(15, 0x0F, 0x0F, 0x00, KEY_RETURN, 0),

    MAKE_KEYDATADEF(1, 0x00, 0x0F, 0x00, 'c', KEY_LEFT_CTRL),
        MAKE_KEYDATADEF(6, 0x00, 0x0F, 0x00, 'v', KEY_LEFT_CTRL),
            MAKE_KEYDATADEF(9, 0x00, 0x0F, 0x00, 'a', KEY_LEFT_CTRL),
                MAKE_KEYDATADEF(14, 0x00, 0x0F, 0x00, KEY_DELETE, 0),

    MAKE_KEYDATADEF(2, 0x00, 0x00, 0x00, ' ', 0),
        MAKE_KEYDATADEF(5, 0x0F, 0x0F, 0x0F, 'q', 0),
            MAKE_KEYDATADEF(10, 0x0F, 0x00, 0x0F, KEY_UP_ARROW, 0),
                MAKE_KEYDATADEF(13, 0x0F, 0x0F, 0x0F, 'e', 0),

    MAKE_KEYDATADEF(3, 0x0F, 0x00, 0x00, 0xFF, 0xFF),
        MAKE_KEYDATADEF(4, 0x0F, 0x00, 0x0F, KEY_LEFT_ARROW, 0),
            MAKE_KEYDATADEF(11, 0x0F, 0x00, 0x0F, KEY_DOWN_ARROW, 0),
                MAKE_KEYDATADEF(12, 0x0F, 0x00, 0x0F, KEY_RIGHT_ARROW, 0),
};

KEYDATA keysLayout[MAX_KEY];
KEYDATA* keysLayout0 = &keysLayout[0];
KEYDATA* keysLayout1 = &keysLayout[8];

uint8_t currentValue[2] = { 0, 0 };
uint8_t& currentValue0 = currentValue[0];
uint8_t& currentValue1 = currentValue[1];

// uint32_t  ticks = 0;
// volatile byte keyCnt0 = 0;
// volatile byte keyCnt1 = 0;

// void keyboard0(void) {
//     keyCnt0++;
// }

// void keyboard1(void) {
//     keyCnt1++;
// }

void setLayout(const KEYDATADEF defs[]) {
    for (int16_t i = 0; i < MAX_KEY; i++) {
        uint8_t idx = pgm_read_byte(&defs[i].color.index);
        uint8_t r = pgm_read_byte(&defs[i].color.R);
        uint8_t g = pgm_read_byte(&defs[i].color.G);
        uint8_t b = pgm_read_byte(&defs[i].color.B);
        uint16_t key = pgm_read_word(&defs[i].key);

        keysLayout[idx].time = 0;
        keysLayout[idx].mask = (1 << (idx % 8));
        keysLayout[idx].pressed = false;
        keysLayout[idx].keyCode.word = key;
        keysLayout[idx].color.index = idx;
        keysLayout[idx].color.R = r;
        keysLayout[idx].color.G = g;
        keysLayout[idx].color.B = b;

        if (key == FUNC_KEYCODE) {
            indexFuncKey = idx;
#ifdef DEBUG_INFO
            Serial.println(indexFuncKey);
#endif
        }
    }
}

bool processFuncKeyRelease(uint8_t code) {
    switch (code) {
        case KEY_UP_ARROW:
        case KEY_DOWN_ARROW:
        case KEY_LEFT_ARROW:
        case KEY_RIGHT_ARROW:
            return true;
    }
    return false;
}

bool processFuncKeyPress(uint8_t code) {
    switch (code) {
        case KEY_UP_ARROW:
            if (valueKeyCode > 0) {
                Keyboard.write(KEY_BACKSPACE);
            }
            if (valueKeyCode == 0) {
                valueKeyCode = 'a' - 1;
            }
            valueKeyCode += 1;
            if (valueKeyCode > 'z') {
                valueKeyCode = 'a';
            }
            Keyboard.write(valueKeyCode);
            return true;

        case KEY_DOWN_ARROW:
            if (valueKeyCode > 0) {
                Keyboard.write(KEY_BACKSPACE);
            }
            if (valueKeyCode == 0) {
                valueKeyCode = 'z' + 1;
            }
            valueKeyCode --;
            if (valueKeyCode < 'a') {
                valueKeyCode = 'z';
            }
            Keyboard.write(valueKeyCode);
            return true;

        case KEY_LEFT_ARROW:
            if (valueKeyCode > 0) {
                Keyboard.write(KEY_BACKSPACE);
            }
            if (valueKeyCode == 0) {
                valueKeyCode = 'm';
            }
            valueKeyCode -= 4;
            if (valueKeyCode < 'a') {
                valueKeyCode = 'z';
            }
            Keyboard.write(valueKeyCode);
            return true;

        case KEY_RIGHT_ARROW:
            if (valueKeyCode > 0) {
                Keyboard.write(KEY_BACKSPACE);
            }
            if (valueKeyCode == 0) {
                valueKeyCode = 'm';
            }
            valueKeyCode += 4;
            if (valueKeyCode > 'z') {
                valueKeyCode = 'a';
            }
            Keyboard.write(valueKeyCode);
            return true;
    }
    return false;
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
    
    setLayout(layout);
    Keyboard.begin();

    // attachPCINT(digitalPinToPCINT(16), keyboard0, CHANGE);
    // attachPCINT(digitalPinToPCINT(14), keyboard1, CHANGE);
    // delay(100);
    // keyCnt0 = 0;
    // keyCnt1 = 0;

    fill_solid(leds, MAX_KEY, CRGB::Black);
    for (uint8_t i = 0; i < MAX_KEY; i++) {
        auto data = keysLayout[i].color;
        leds[data.index] = CRGB(data.R, data.G, data.B);
    };
    FastLED.show();
}

inline void readValue(int addr, uint8_t& value) {
    Wire.requestFrom(addr, 1);
    while (!Wire.available());
    value = ~Wire.read();
}

void process(uint8_t& curValue, KEYDATA* layout) {
    uint32_t time = millis();
    for (int i = 0; i < MAX_KEY / 2; i++) {
        uint8_t value = (layout[i].mask & curValue) > 0;
        if (value != layout[i].pressed) {
            if (time - layout[i].time > 50) {
                layout[i].pressed = value;
                if (layout[i].keyCode.word) {
                    if (layout[i].keyCode.word == FUNC_KEYCODE) {
                        if (!value) {
                            Keyboard.releaseAll();
                            valueKeyCode = 0;
                        }
                    }
                    else {
                        if (value) {
                            if (indexFuncKey >= 0 && indexFuncKey < MAX_KEY && layout[indexFuncKey].pressed) {
                                processFuncKeyPress(layout[i].keyCode.ext.lo);
                            }
                            else {
                                if (layout[i].keyCode.ext.hi) Keyboard.press(layout[i].keyCode.ext.hi);
                                if (layout[i].keyCode.ext.lo) Keyboard.press(layout[i].keyCode.ext.lo);
                            }
                        }
                        else {
                            if (indexFuncKey >= 0 && indexFuncKey < MAX_KEY && layout[indexFuncKey].pressed) {
                                processFuncKeyRelease(layout[i].keyCode.ext.lo);
                            }
                            else {
                                if (layout[i].keyCode.ext.lo) Keyboard.release(layout[i].keyCode.ext.lo);
                                if (layout[i].keyCode.ext.hi) Keyboard.release(layout[i].keyCode.ext.hi);
                            }
                        }
                    }
                }
            }
            layout[i].time = time;
        }
    }
}

void loop() {
    readValue(0x20, currentValue0);
    readValue(0x21, currentValue1);
    process(currentValue0, keysLayout0);
    process(currentValue1, keysLayout1);
    // keyCnt0 = 0;
    // keyCnt1 = 0;
}
