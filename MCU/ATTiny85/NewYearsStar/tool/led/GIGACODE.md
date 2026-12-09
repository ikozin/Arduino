# GIGACODE.md — LedStarSimulator

## Сущность проекта
WPF-приложение (C#, .NET 8.0-windows) для визуализации и управления 21-свветодиодной 5-конечной звездой. Загрузка `.bin` файлов последовательностей LED-анимаций, ручное управление цветом каждого LED, демо-эффекты.

## Технологии
- **C#** + **WPF** + **.NET 8.0-windows** (Nullable enable, ImplicitUsings enable)
- **Без внешних зависимостей** — всё написано с нуля
- **MVVM** — Models / ViewModels / Views, RelayCommand/AsyncRelayCommand

## Архитектура
```
Models/           — LedStarModel (состояние + геометрия), LedStarModelProvider (позиции), SequenceData (enum + типы), StarConfig (константы)
ViewModels/       — LedStarViewModel (главный), RelayCommand, AsyncRelayCommand, FileParser (+4 partial класса), SequenceItemFactory, HexValidator, ErrorMessages
Views/            — StarRenderer (отрисовка на Canvas)
MainWindow.xaml   — UI-разметка, DataContext = LedStarViewModel
demo/             — DemoGenerator (генерация .bin), IEffect интерфейс, 15+ демо-эффектов (EffectRainbowCascade, EffectCenterPulse, EffectRingWave и др.)
```

## Ключевые факты
- **21 LED**: 1 центр + 5 лучей × 4 элемента. Нумерация 0–20 по часовой стрелке, начиная с нижнего внутреннего кончика
- **Бинарный формат**: `[typeByte][timeLE2][данные]...[0xFF]`. typeByte: старший бит 0x80 = наличие времени, младшие 7 бит = код типа
- **4 типа данных**: SingleColor (3 байта), ColorWithIndices (4+N), FullArray (63 байта = 21×RGB), BackgroundWithIndices (7+N)
- **Анимация**: `AsyncRelayCommand`, `CancellationTokenSource`, флаг `_isAnimating` блокирует команды, `ExecutingItemIndex` подсвечивает текущий элемент в DataGrid
- **Оптимизация**: `FileParser.Optimize` заменяет FullArray на компактные типы (SingleColor / ColorWithIndices)
- **Кисти**: все `SolidColorBrush` замораживаются через `.Freeze()`, кэшируются в `Dictionary<string, SolidColorBrush>` по ключу `r,g,b`

## Сборка и запуск
```bash
dotnet build
dotnet run
```

## Конвенции
- Комментарии и XML-документация (`/// <summary>`) — **на русском**
- Имена классов, методов, свойств — **PascalCase** (английский)
- Приватные поля — `_camelCase`
- `using` директивы: стандартные библиотеки первыми (alphabetical), затем пользовательские (`LedStarSimulator.*`)
- `using static ErrorMessages` — **только** в `FileParser.cs`
- UI-строки в XAML — на русском

## Подводные камни
- **Windows PowerShell не поддерживает `&&`** как разделитель команд — использовать `;` или запускать команды отдельно
- `.csproj` указывает `.NET 8.0-windows`, но `DOCS.md` упоминает `.NET 10.0` — ориентироваться на `.csproj`
- WPF hit-testing: элементы с `Opacity = 0.001` не получают события — использовать `IsHitTestVisible = false` для Line и TextBlock (индексы)
- Glow-эффект удалён по запросу пользователя
- `obj/` и `bin/` — build-артефакты, не коммитить
- Готовые `.bin` файлы лежат в корне проекта: `AT24LC512.bin`, `AT24LC512_optimized.bin`, `demo.bin`, `demo_optimized.bin`

## Существующие скиллы
Детальные инструкции в `skills/ledstar-skills.md`:
- **mvvm-architecture** — правила разделения Model/ViewModel/View
- **binary-file-parser** — формат `.bin`, 4 типа данных, partial-классы
- **animation-system** — AsyncRelayCommand, CancellationToken, блокировка
- **star-renderer** — отрисовка на Canvas, кэширование кистей, hit-testing
- **code-standards** — язык комментариев, using директивы, naming rules
