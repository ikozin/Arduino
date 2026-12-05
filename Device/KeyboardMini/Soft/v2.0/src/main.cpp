#include <Arduino.h>
#include <Wire.h>
#include <Keyboard.h>
#include <GyverIO.h>
#include <FastLED.h>
#include <PinChangeInterrupt.h>

#define DEBUG_INFO

#define MAX_KEY         16
#define FUNC_KEYCODE    0xFFFF
#define NO_KEYCODE      0x0000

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
    uint16_t    time;
    uint8_t     mask;
    uint8_t     pressed;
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

void process(int addr, KEYDATA* layout) {
    Wire.requestFrom(addr, 1);
    while (!Wire.available());
    byte state = ~Wire.read();
    for (int i = 0; i < MAX_KEY / 2; i++) {
        layout[i].pressed = (layout[i].mask & state) > 0; 
    }
}

void loop() {
    // static int index = 0;
    // static int timeCnt = 0;
    // if (timeCnt == 0) {
    //     fill_solid(leds, MAX_KEY, colors[index++]);
    //     FastLED.show();
    //     if (index == colCnt) index = 0;
    // }
    Serial.print(keyCnt0 ? '+': ' ');
    Serial.print(',');
    Serial.print(keyCnt1 ? '+': ' ');
    if (keyCnt0) process(0x20, keysLayout0);
    if (keyCnt1) process(0x21, keysLayout1);
    for (int i = 0; i < MAX_KEY; i++) {
        if (keysLayout[i].pressed) Serial.print((char)keysLayout[i].key);
    }
    Serial.println();
    keyCnt0 = 0;
    keyCnt1 = 0;
    delay(100);
    // timeCnt++;
    // if (timeCnt == 10) timeCnt = 0;
}
