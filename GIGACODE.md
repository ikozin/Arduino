# GIGACODE.md — Arduino Hobbyist Repo

## Repository nature
Personal electronics/hobbyist collection (~77 projects). **Not** a standard software project — no root build, test, lint, or CI. Each sub-project is standalone.

## Architecture
- **Arduino IDE projects**: `.ino` files with optional `.cpp`/`.h` in the same directory
- **PlatformIO projects**: `platformio.ini` + `src/main.cpp` + `.vscode/` config
- **ESPHome**: `esphome/` subdirectories (e.g., `LilyGO-TTGO/T-7/esphome/`)

## Key directories
- `MCU/` — microcontroller projects (ATTiny85, ATMEGA328, RP2040, ESP32 variants)
- `Device/` — custom hardware boards (keyboards, motor drivers, test boards, LCD boards)
- `Display/` — display drivers (SSD1306, ILI948X, custom TFT, LCD2004)
- `Sensor/` — sensor projects (WS2812, BME280, IR, HLK-LD24xx)
- `LilyGO-TTGO/` — ESP32 dev boards (T-7, T-Display, EPD)
- `Radio/` — FM radio projects (MP1090S, RDA5807M)
- `CAJOE (GeigerCounter)/` — Geiger counter (CAJOE design)
- `Архив/` — archived/old projects
- `Tools/`, `Fonts/`, `BCD/` — utilities and shared resources

## PlatformIO projects
Each PIO project has its own `platformio.ini`. To work on one:
1. Navigate to the project directory
2. Run `pio run` (build), `pio run -t upload` (flash), `pio run -t monitor` (serial)
3. VSCode workspace configs are in `.vscode/` subdirectories

## Arduino IDE projects
- Single-file: `.ino` only
- Multi-file: `.ino` + `.cpp`/`.h` in same directory
- Libraries may be vendored locally (e.g., `lib/` subdirs)

## Conventions
- Commits use **conventional commits** format (`feat:`, `fix:`, `refactor:`, `docs:`)
- Directory names are often in **Russian** — don't rename them
- Code is in **C/C++** (Arduino framework)
- No tests, no linting, no formatting rules enforced at repo level

## Pitfalls
- `.gitignore` is minimal — build artifacts (`.pio/`, `bin/`, `obj/`) are **untracked** but expected
- `.nojekyll` present — repo may serve as GitHub Pages site
- Some projects have **vendored libraries** — check `lib/` subdirs before assuming standard library availability
- `MCU/ATTiny85/NewYearsStar/` has a more structured setup (README, HISTORY, DOCS, skills) — check subdirectory docs for complex projects
