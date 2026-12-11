# GIGACODE.md — LedStarSimulator

## Сущность проекта
Два проекта в одном каталоге:
- **LedStarSimulator** (net8.0-windows, WPF, `WinExe`) — визуализация и управление 21-свветодиодной 5-конечной звездой, загрузка `.bin`, ручное управление, анимации
- **demo** (net10.0-windows, консольный `Exe`) — генератор `demo.bin` с 16 демо-эффектами, **исключён** из основного проекта (`<Compile Remove="demo\**" />`)

## Технологии
- **C#** + **WPF** + **.NET 8.0-windows** (Nullable enable, ImplicitUsings enable)
- **Без внешних зависимостей** — всё написано с нуля
- **MVVM** — Models / ViewModels / Views, RelayCommand / AsyncRelayCommand

## Архитектура
```
Models/           — LedStarModel (состояние + геометрия), LedStarModelProvider (позиции), SequenceData (enum + типы), StarConfig (константы)
ViewModels/       — LedStarViewModel (главный), RelayCommand, AsyncRelayCommand, FileParser (+4 partial), SequenceItemFactory, HexValidator, ErrorMessages
Views/            — StarRenderer (отрисовка на Canvas)
MainWindow.xaml   — UI-разметка, DataContext = LedStarViewModel
demo/             — DemoGenerator, DemoFileWriter, IEffect + 16 Effect*.cs (net10.0, отдельный .csproj)
```

## Ключевые факты
- **21 LED**: 1 центр + 5 лучей × 4 элемента. Нумерация 0–20 по часовой стрелке, начиная с нижнего внутреннего кончика
- **Бинарный формат**: `[typeByte][timeLE2][данные]...[0xFF]`. typeByte: старший бит 0x80 = наличие времени, младшие 7 бит = код типа
- **4 типа данных**: SingleCode (3B), ColorWithIndices (4+N), FullArray (63B = 21×RGB), BackgroundWithIndices (7+N)
- **Анимация**: `AsyncRelayCommand`, `CancellationTokenSource`, флаг `_isAnimating` блокирует команды, `ExecutingItemIndex` подсвечивает текущий элемент в DataGrid
- **Оптимизация**: `FileParser.Optimize` заменяет FullArray на компактные типы (SingleColor / ColorWithIndices)
- **Кисти**: все `SolidColorBrush` замораживаются через `.Freeze()`, кэшируются в `Dictionary<string, SolidColorBrush>` по ключу `r,g,b`

## Сборка и запуск
```bash
dotnet build          # оба проекта
dotnet run            # LedStarSimulator (по умолчанию)
dotnet run --project demo/LedStarDemo.csproj   # генерация demo.bin
```

## Конвенции
- Комментарии и XML-документация (`/// <summary>`) — **на русском**
- Имена классов, методов, свойств — **PascalCase** (английский)
- Приватные поля — `_camelCase`
- `using` директивы: стандартные библиотеки первыми (alphabetical), затем `LedStarSimulator.*`
- `using static ErrorMessages` — **только** в `FileParser.cs`
- UI-строки в XAML — на русском

## Подводные камни
- **Windows PowerShell не поддерживает `&&`** — использовать `;` или запускать команды отдельно
- **Два разных .NET**: `LedStarSimulator.csproj` → net8.0, `demo/LedStarDemo.csproj` → net10.0 — не путать при редактировании
- `demo/` **исключён** из основного проекта через `<Compile Remove="demo\**" />` — файлы там компилируются только в `LedStarDemo.csproj`
- WPF hit-testing: элементы с `Opacity = 0.001` не получают события — использовать `IsHitTestVisible = false` для Line и TextBlock (индексы)
- `obj/` и `bin/` — build-артефакты, не коммитить
- Готовые `.bin` в корне: `AT24LC512.bin`, `AT24LC512_optimized.bin`, `demo.bin`, `demo_optimized.bin`

## Существующие скиллы
Детальные инструкции в `skills/ledstar-skills.md`:
- **mvvm-architecture** — правила разделения Model/ViewModel/View
- **binary-file-parser** — формат `.bin`, 4 типа данных, partial-классы
- **animation-system** — AsyncRelayCommand, CancellationToken, блокировка
- **star-renderer** — отрисовка на Canvas, кэширование кистей, hit-testing
- **code-standards** — язык комментариев, using директивы, naming rules
