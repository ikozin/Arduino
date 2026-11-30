# NewYearsStar

Прошивка для новогодней звёзды на базе микроконтроллера **ATtiny85** с управлением адресными светодиодами **WS2812** (21 LED).

Данные о цветовых паттернах хранятся во внешнем EEPROM (AT24LC512) и читаются по шине I2C.

## Аппаратная часть

| Компонент | Количество | Примечание |
|-----------|------------|------------|
| ATtiny85 | 1 | Основной контроллер |
| WS2812 | 21 | Адресные светодиоды |
| AT24LC512 | 1 | Внешняя EEPROM, I2C |

### Распиновка

| Пин ATtiny85 | Функция |
|--------------|---------|
| PB1 | LED Strip (DATA) |
| PB2 | I2C SCL |
| PB3 | I2C SDA |

## Стек

- **Платформа:** PlatformIO
- **Фреймворк:** Arduino
- **Библиотеки:**
  - [FastLED](https://github.com/FastLED/FastLED) — управление WS2812
  - TinyWireM (модифицированная копия) — I2C Master для ATtiny
    - В файле `lib/TinyWireM/TinyWireM.h` увеличено `USI_BUF_SIZE` с 32 до **64** байт
    - Необходимо для корректного приёма больших блоков данных из EEPROM AT24LC512

## Сборка и прошивка

### Требования

- [PlatformIO](https://platformio.org/)
- Программатор для ATtiny (например, Arduino как ISP)

### Команды PlatformIO

```bash
# Сборка
pio run

# Прошивка через USBASP/ISP
pio run --target upload
```

### Параметры платы

| Параметр | Значение |
|----------|----------|
| Board | ATtiny25/45/85 |
| Clock | Internal 8 MHz |
| Processor | ATtiny85 |
| Programmer | Arduino as ISP |

### Фьюзы

- Oscillator: Internal RC 8 MHz
- CKDIV8: **Отключён** (CPU работает на 8 МГц)

## Формат данных в EEPROM

Данные представляют собой последовательность паттернов. Каждый паттерн начинается с **флага**, который определяет режим и наличие задержки.

### Структура флага

```
Bit 7:  MASK_TIME  (0x80) — наличие задержки
Bits 0-6: MASK_MODE (0x7F) — режим отображения
```

### Режимы

| Значение | Режим | Описание |
|----------|-------|----------|
| 0 | MODE_FILL | Заполнить все LED одним цветом |
| 1 | MODE_COUNT | Залить N светодиодов цветом по индексам |
| 2 | MODE_RAW | Прямая установка цвета для каждого LED (21 байт) |
| 3 | MODE_FILL_COUNT | Заполнить фон одним цветом, N светодиодов — другим |

### Форматы паттернов

**Без задержки (bit 7 = 0):**
```
[flag] [color]                     — MODE_FILL
[flag] [color][count][1..N]        — MODE_COUNT
[flag] [color][color][count][1..N] — MODE_FILL_COUNT
[flag] [1..21 color]               — MODE_RAW
```

**С задержкой (bit 7 = 1):**
```
[flag] [time(2B)] [color]          — MODE_FILL
[flag] [time(2B)] [color][count]... — MODE_COUNT
[flag] [time(2B)] [color][color]... — MODE_FILL_COUNT
[flag] [time(2B)] [1..21 color]     — MODE_RAW
```

- **color** — 3 байта (R, G, B)
- **time** — 2 байта (мс, little-endian)
- **count** — 1 байт (количество индексов)

### Цикл

Чтение начинается с адреса `0x0000`. При встрече значения флага `0xFF` цикл перезапускается с начала.

## Структура проекта

```
├── src/
│   └── main.cpp          — Основной код
├── lib/
│   └── TinyWireM/        — I2C Master библиотека (локальная)
├── include/               — Заголовочные файлы
├── PCB/                   — Файлы печатных плат (Gerber, DIP)
├── tool/                  — Инструменты для работы с EEPROM
│   ├── led/
│   └── prog_tool/
├── test/                  — Тесты
├── platformio.ini         — Конфигурация PlatformIO
└── AT24LC512.bin          — Бинарный дамп EEPROM
```

## Лицензия

MIT
