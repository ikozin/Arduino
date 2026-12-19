# GIGACODE.md — KeyboardMini v2.0

## Repo nature
Single-device firmware: **USB keyboard controller** on ATmega32U4 (Pro Micro). No tests, no lint, no CI. Single `.cpp` entry point.

## Architecture
- **MCU**: ATmega32U4 @ 16 MHz, USB-HID keyboard (Arduino Micro/Leonardo)
- **Keyboard matrix**: 2× PCF8574P I2C expanders (0x20, 0x21), 8 keys each, 16 total
- **I2C**: polled in `loop()`, 400 kHz, data **inverted** (`~Wire.read()`) — expanders wired active-low
- **LEDs**: WS2812 strip on D4, 16 LEDs (one per key), fixed per-key colors set in `setup()`
- **Function key**: key index 3 (FUNC_KEYCODE=0xFFFF). Hold it → arrow keys cycle characters (↑/↓ single step, ←/+4, →/-4)
- **Debouncing**: 50ms threshold in `process()`, no external library
- **PCINT**: declared (`keyCnt0/1`) but **commented out** — keyboard uses polling loop, not interrupts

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
| `src/main.cpp` | Everything. Single file, ~317 lines |
| `platformio.ini` | Env configs + lib deps |
| `pinout.jpg` | Pro Micro pinout diagram |
| `KeyCaps.bmp` | Keycap layout bitmap |
| `BOX/` | 3D case (STL/3MF, Russian-named files) |

## Dependencies
- `arduino-libraries/Keyboard` — USB HID keyboard
- `fastled/FastLED` — WS2812 LEDs
- `nicohood/PinChangeInterrupt` — **not used** (PCINT commented out, polling in `loop()`)
- `gyverlibs/GyverIO` — **not used** (legacy from v1, included but no calls)

## Pitfalls
- **Serial monitor must be 9600 baud** — board switches to HID mode after `Serial.begin()`, speed determines mode
- `DEBUG_INFO` is `#define`d — guards all `Serial.*` calls
- `include/`, `lib/`, `test/` are empty PlatformIO scaffolds — **do not add files there**
- `.pio/` is build output — untracked, clean with `pio run -t clean`
- `Keyboard.releaseAll()` is commented out in `process()` — keys released individually per-key
- `readValue()` **inverts** I2C data with `~Wire.read()` — expanders wired active-low
- `layout[]` (not `layoutDef[]`) is the key mapping — 16 entries, index 3 = FUNC_KEYCODE (0xFFFF)
- Key physical layout is 4×4 column-major (see diagram in source comment, lines 49–58)

## Code layout (main.cpp, 317 lines)
- Lines 1–22: `#defines` (MAX_KEY=16, FUNC_KEYCODE=0xFFFF, debounce=50ms), structs, globals (`valueKeyCode`, `indexFuncKey`)
- Lines 24–64: Type defs (`KEYCODE` union, `KEYDATA`, `COLOR`, `KEYDATADEF`), macros (`MAKECOLORDEF`, `MAKE_KEYDATADEF`)
- Lines 69–89: `layout[]` — 16-entry key mapping (physical index → HID code + modifier + color)
- Lines 91–111: `keysLayout[]` — runtime state (16 keys, masks, colors). `keysLayout0` = first 8, `keysLayout1` = last 8
- Lines 129–144: `setLayout()` — copies `layout[]` into `keysLayout[]`, finds `indexFuncKey`
- Lines 146–216: `processFuncKeyRelease()` / `processFuncKeyPress()` — arrow-key character cycling
- Lines 218–260: `setup()` — LED boot animation, I2C init (400kHz, all inputs), `setLayout()`, `Keyboard.begin()`
- Lines 262–266: `readValue()` — I2C read with `~Wire.read()` (active-low)
- Lines 268–308: `process()` — 50ms debounce + press/release with func-key guard
- Lines 310–317: `loop()` — poll both expanders, process each half
