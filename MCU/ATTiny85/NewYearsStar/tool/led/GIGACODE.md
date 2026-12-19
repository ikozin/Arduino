# GIGACODE.md — LedStarSimulator

## Сущность
Два проекта в одном каталоге:
- **LedStarSimulator** (net10.0-windows, WPF, `WinExe`) — визуализация 21-LED звезды, загрузка `.bin`, анимации
- **demo** (net10.0-windows, консольный `Exe`) — генератор `.bin` с 21 демо-эффектом, **исключён** из основного проекта (`<Compile Remove="demo\**" />`)

## Технологии
C# + WPF + .NET 10.0-windows, Nullable enable, ImplicitUsings, без внешних зависимостей, MVVM.

## Архитектура
```
Models/          — LedStarModel, LedStarModelProvider, SequenceData, StarConfig
ViewModels/      — LedStarViewModel, RelayCommand, AsyncRelayCommand, FileParser (+4 partial), SequenceItemFactory, HexValidator, ErrorMessages
Views/           — StarRenderer (Canvas-рендеринг)
MainWindow.xaml  — UI, DataContext = LedStarViewModel
demo/            — DemoGenerator, DemoFileWriter, IEffect + 21 Effect*.cs, EffectArrays (базовый)
```

## Ключевые факты
- **21 LED**: 1 центр + 5 лучей × 4. Нумерация 0–20 по часовой стрелке, начиная с нижнего внутреннего кончика
- **Бинарный формат**: `[typeByte][timeLE2][данные]...[0xFF]`. typeByte: 0x80 = есть время, младшие 7 бит = код типа
- **4 типа данных**: SingleColor (3B), ColorWithIndices (4+N), FullArray (63B), BackgroundWithIndices (7+N)
- **Анимация**: `AsyncRelayCommand` + `CancellationTokenSource`, флаг `_isAnimating` блокирует команды
- **Оптимизация**: `FileParser.Optimize` заменяет FullArray на компактные типы
- **Кисти**: `SolidColorBrush.Freeze()`, кэш по ключу `r,g,b`

## Демо-эффекты (21)
Базовый класс `EffectArrays` — для эффектов «фон + подсветка индексов» (RingWaveIn/Out/Full, Stiks).
Остальные — самостоятельные `sealed class` + `IEffect`.
> README.md устарел (указывает 16 эффектов).

## Сборка
```bash
dotnet build          # оба проекта
dotnet run            # LedStarSimulator
dotnet run --project demo/LedStarDemo.csproj   # перегенерировать все .bin в effects/
make_bin.cmd          # собрать AT24LC512.bin из эффектов (Windows batch)
```

## Конвенции
- Комментарии и XML-документация — **на русском**; имена — **PascalCase** (английский)
- Приватные поля — `_camelCase`
- `using`: стандартные библиотеки первыми (alphabetical), затем `LedStarSimulator.*`
- `using static ErrorMessages` — **только** в `FileParser.cs`
- UI-строки в XAML — на русском
- `sealed class` для эффектов, `internal` для `EffectArrays`

## Подводные камни
- **PowerShell не поддерживает `&&`** — использовать `;`
- `demo/` исключён через `<Compile Remove="demo\**" />` — файлы компилируются только в `LedStarDemo.csproj`
- WPF hit-testing: `Opacity = 0.001` не работает — использовать `IsHitTestVisible = false` для Line/TextBlock
- `obj/`, `bin/` — не коммитить
- Готовые `.bin` в корне: `AT24LC512.bin`, `AT24LC512_optimized.bin`, `demo.bin`, `demo_optimized.bin`
- Сгенерированные `.bin` в `effects/` — артефакты, не коммитить (если не добавлены явно)

## Скиллы
Детальные инструкции: `skills/ledstar-skills.md`
- **mvvm-architecture** — правила Model/ViewModel/View
- **binary-file-parser** — формат `.bin`, 4 типа данных
- **animation-system** — AsyncRelayCommand, CancellationToken, блокировка
- **star-renderer** — Canvas-рендеринг, кэширование кистей, hit-testing
- **code-standards** — язык комментариев, using, naming
