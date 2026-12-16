# GIGACODE.md — KeyboardMini v2.0

## Repo nature
Single-device firmware: **USB keyboard controller** on ATmega32U4 (Pro Micro). No tests, no lint, no CI. One `.cpp` entry point.

## Architecture
- **MCU**: ATmega32U4 @ 16 MHz, USB-HID keyboard
- **Keyboard matrix**: 2× PCF8574P I2C expanders (0x20, 0x21), 8 keys each, 16 total
- **PCINT**: D16 (PCINT0) → expander 0, D14 (PCINT3) → expander 1 — change interrupt triggers I2C read
- **LEDs**: WS2812 strip on D4, 16 LEDs (one per key), fixed per-key colors
- **Function key mode**: Hold arrow key → cycle through characters (↑/↓ single, ←/+4, →-4)
- **Debouncing**: 50ms in `process()`, no separate debounce library

## Build / run
```
pio run                    # build (default env: micro)
pio run -e micro -t upload # flash
pio run -t monitor         # serial monitor @ 9600 baud
```

**Three board envs**: `micro` (default), `sparkfun_promicro16`, `leonardo`. All ATmega32U4-compatible.

## Key files
| File | Purpose |
|---|---|
| `src/main.cpp` | Everything. Single file, ~300 lines |
| `platformio.ini` | Env configs + lib deps |
| `pinout.jpg` | Pro Micro pinout diagram |
| `BOX/` | 3D case (STL/3MF) |

## Dependencies (platformio.ini `lib_deps`)
- `arduino-libraries/Keyboard` — USB HID
- `gyverlibs/GyverIO` — not used in v2 (legacy, from v1)
- `fastled/FastLED` — WS2812 LEDs
- `nicohood/PinChangeInterrupt` — PCINT for key matrix

## Pitfalls
- **Serial monitor must be 9600 baud** — board switches to HID mode after `Serial.begin()`, speed detects mode
- `DEBUG_INFO` is `#define`d — guards `Serial.*` calls
- `include/`, `lib/`, `test/` are empty PlatformIO scaffolds — **do not add files there** unless you know what you're doing
- `.pio/` is build output — untracked, clean with `pio run -t clean`
- `#include <GyverIO.h>` compiles but **GyverIO is not used** in v2 code (kept for potential future use)
- `Keyboard.releaseAll()` is commented out in `process()` — keys released individually

## Code layout (main.cpp)
- Lines 1–68: `#defines`, structs (`KEYCODE`, `KEYDATA`, `COLOR`), key layout table (16 keys, 2 layouts)
- Lines 81–158: Function key handlers (`proccessFunkKeyPress/Release`) — arrow-key character cycling
- Lines 161–202: `setup()` — LEDs, I2C expanders, PCINT attach
- Lines 205–250: `readValue()` (I2C) + `process()` (debounce + key press/release)
- Lines 253–259: `loop()` — read expanders, process, clear flags
