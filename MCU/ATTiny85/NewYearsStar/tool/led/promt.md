Промт для создания проекта LedStarSimulator
Создай WPF-приложение LED Star Simulator на .NET 10 с архитектурой MVVM.

## Общие требования
- Язык: C# с WPF
- Фреймворк: .NET 10.0-windows
- Архитектура: MVVM (Model-View-ViewModel)
- Стиль: тёмная тема с акцентами красного цвета (#e94560)
- Размеры окна: 1050×700, центрирование при запуске
- Панели: левая 25%, центр 50%, правая 25% (с GridSplitter для изменения ширины)

## Структура проекта
LedStarSimulator/
 ├── Models/
 │ ├── LedStarModel.cs # Модель цвета и режимов
 │ ├── LedStarModelProvider.cs # Геометрия позиций LED
 │ ├── SequenceData.cs # Типы данных последовательности
 │ └── StarConfig.cs # Константы конфигурации
 ├── ViewModels/
 │ ├── LedStarViewModel.cs # Основной ViewModel
 │ ├── RelayCommand.cs # ICommand реализация
 │ ├── FileParser.cs # Парсер .bin (частичный класс)
 │ ├── FileParser.SingleColor.cs
 │ ├── FileParser.ColorWithIndices.cs
 │ ├── FileParser.FullArray.cs
 │ ├── FileParser.BackgroundWithIndices.cs
 │ ├── SequenceItemFactory.cs # Фабрика SequenceItem
 │ ├── HexValidator.cs # Валидация HEX-ввода
 │ └── ErrorMessages.cs # Сообщения об ошибках
 ├── Views/
 │ └── StarRenderer.cs # Рендеринг звезды на Canvas
 ├── MainWindow.xaml
 ├── MainWindow.xaml.cs
 └── App.xaml / App.xaml.cs


## Модель (Models)

### StarConfig.cs
Константы конфигурации:
- LedCount = 21 (1 центр + 5 лучей × 4 элемента)
- OuterRadius = 150.0, InnerRatio = 0.4
- LedRadius = 14.0, CanvasSize = 500.0
- LineThickness = 1.5, LineOpacity = 0.15
- LedOpacity = 0.9, GlowRadiusFactor = 1.4
- Цвета: LineBrush, TextBrush, StrokeBrush (белые), InitialLedColor (жёлтый RGB 255,200,50)

### LedStarModelProvider.cs
Статический класс с методом GetPositions() → IReadOnlyList<Point>.
Генерирует 21 позицию:
1. Центр (0,0)
2. 5 лучей, каждый содержит 4 точки: внутренний кончик → ребро (внешний) → внешний кончик → ребро (внутренний)
Углы: outerAngle = -π/2 + i×2π/5, innerAngle = -π/2 + π/5 + i×2π/5

### LedStarModel.cs
Класс с состоянием:
- Count → StarConfig.LedCount
- SelectedLedIndex (0-20) с событием SelectedLedIndexChanged
- AllLedsMode (true = все LED одного цвета, false = только выбранный)
- Red, Green, Blue (0-255) с Clamp и UpdateColors()
- Color → Color.FromRgb(Red, Green, Blue)
- LedColors → Color[] (21 элемент)
- События: Changed, SelectedLedIndexChanged, PropertyChanged
- Методы: UpdateColors(), SetLedColor(index, color), GetLedColor(index)
- Приватные поля: _selectedLedIndex=0, _red=255, _green=200, _blue=50, _prevRed/prevGreen/prevBlue
- Приватные методы: Clamp(v), ClampIndex(index)

### SequenceData.cs
Enum SequenceItemType: SingleColor=0, ColorWithIndices=1, FullArray=2, BackgroundWithIndices=3

Статический класс SequenceItemTypeExtensions с методом GetFixedSize(this SequenceItemType type) → int:
- SingleColor → 3
- ColorWithIndices → 4
- FullArray → StarConfig.LedCount × 3
- BackgroundWithIndices → 7

Абстрактный класс SequenceItem:
- Time (short, 2 байта, int16)
- Type (SequenceItemType)
- DataDescription (abstract string)

Классы-наследники:
1. SingleColorItem: Red, Green, Blue (byte), DataDescription → $"RGB({Red}, {Green}, {Blue})"
2. ColorWithIndicesItem: Red, Green, Blue, IndexCount, Indices (byte[]), DataDescription → $"RGB(...) + {IndexCount} LEDs"
3. FullArrayItem: Colors ((byte R,G,B)[21]), DataDescription → $"Array[{Length}] RGB(...)...RGB(...)"
4. BackgroundWithIndicesItem: BackgroundRed/Green/Blue, LedRed/Green/Blue, IndexCount, Indices, DataDescription → $"BG(...) LED(...) + {IndexCount} LEDs"

## ViewModel (ViewModels)

### RelayCommand.cs
Класс с Action<object> _execute, Func<object, bool>? _canExecute.
Реализация ICommand с CommandManager.RequerySuggested.

### ErrorMessages.cs
Статический класс с константами ошибок на русском:
- SingleColorInsufficientData, ColorWithIndicesInsufficientData, FullArrayInsufficientData, BackgroundWithIndicesInsufficientData
- ColorWithIndicesArrayInsufficientData, BackgroundWithIndicesArraySizeInsufficientData, BackgroundWithIndicesArrayInsufficientData
- UnknownTypeCode = "Неизвестный тип данных: {0}"
- FileLoadError = "Ошибка при загрузке файла:\n{0}", FileLoadErrorTitle = "Ошибка"

### HexValidator.cs
Статический класс:
- MaxLengthWithHash=7, MaxLengthWithoutHash=6
- IsAsciiHexDigit(char c)
- IsValid(string text)
- CanAcceptInput(string currentText, char newChar)
- ExtractHex(string text) → строка без # если длина 6
- FormatHex(byte r, byte g, byte b) → $"#{r:X2}{g:X2}{b:X2}"
- RemoveHash(string text) (private)

### SequenceItemFactory.cs
Статический класс с методом FromTypeCode(byte typeCode, short time) → SequenceItem:
- switch по typeCode (0-3), создаёт соответствующий тип с Time и Type
- _ → throw InvalidOperationException(UnknownTypeCode)

### FileParser.cs (+ 4 partial файла)
Статический partial класс:
- Константы: FileEndMarker=0xFF, TypeCodeMask=0x7F, HasTimeFlag=0x80
- Parse(string filePath):
  - Чтение всех байтов
  - Цикл: typeByte = bytes[offset++]
  - Если typeByte == 0xFF → break
  - hasTime = (typeByte & 0x80) != 0
  - typeCode = typeByte & 0x7F
  - Если hasTime: time = (short)((bytes[offset+1] << 8) | bytes[offset]); offset += 2
  - item = SequenceItemFactory.FromTypeCode(typeCode, time)
  - item = ParseItemData(bytes, ref offset, item)
  - items.Add(item)
- ParseItemData: switch по типу, вызывает соответствующий метод

Partial-классы:
1. ParseSingleColor: проверка offset+3, чтение R,G,B
2. ParseColorWithIndices: проверка offset+4, чтение R,G,B,count, затем count байт индексов
3. ParseFullArray: проверка offset+63, чтение 21×(R,G,B)
4. ParseBackgroundWithIndices: проверка offset+7, чтение BG(R,G,B), LED(R,G,B), count, затем count байт индексов

### LedStarViewModel.cs
Класс с INotifyPropertyChanged:

Поля:
- readonly LedStarModel _star
- int _red, _green, _blue, _selectedLedIndex
- string _hexValue
- bool _allLedsMode, _isAnimating
- SolidColorBrush _colorPreviewBrush (замороженная)

Конструктор:
- _star = new LedStarModel()
- Инициализация полей из _star
- _colorPreviewBrush = CreateColorBrush() (жёлтый RGB 255,200,50)
- Команды: SetRed(255,0,0), SetGreen(0,255,0), SetBlue(0,64,255), SetWhite(255,255,255), SetBlack(0,0,0), SetYellow(255,255,0), SetCyan(0,255,255), SetPink(255,0,255)
- OpenFileCommand, ExecuteCommand, ExecuteAllCommand

Свойства:
- Red, Green, Blue: SetProperty + SetColorComponent + UpdateHexFromModel + InvalidateColorBrush
- HexValue: SetProperty + ParseHexValue
- LedIndices: Enumerable.Range(0, 21)
- SelectedLedIndex: SetProperty + _star.SelectedLedIndex + UpdateSelectedLedColor
- AllLedsMode: SetProperty + _star.AllLedsMode + SyncFromModel (если true)
- ColorPreviewBrush: => _colorPreviewBrush
- Star: internal LedStarModel => _star
- SequenceItems: ObservableCollection<SequenceItem>
- CurrentFileName: string
- SelectedSequenceItem: SequenceItem? (для привязки DataGrid)

Методы:
- SetColorComponent(ref int field, int value, Action<int,int,int> setToStar): SetProperty + setToStar + UpdateHexFromModel + InvalidateColorBrush
- SetColor(int r, int g, int b): устанавливает _red/_green/_blue и _star, UpdateColors, UpdateHexFromModel, OnPropertyChanged для Red/Green/Blue/ColorPreviewBrush, InvalidateColorBrush, если !_allLedsMode → UpdateSelectedLedColor
- SyncFromModel(): Red = _star.Red, Green = _star.Green, Blue = _star.Blue
- UpdateSelectedLedColor(): цвет из _star.GetLedColor(_selectedLedIndex)
- ParseHexValue(string text): ExtractHex, если длина 6 → парсит RGB, UpdateColors, SyncFromModel
- UpdateHexFromModel(): HexValue = HexValidator.FormatHex(...)
- OpenFile(): OpenFileDialog, FileParser.Parse, добавление в SequenceItems
- ExecuteSelected(): switch по SelectedSequenceItem, вызывает ExecuteXXX, await Task.Delay(Time)
- ExecuteAll(): foreach по SequenceItems, switch, await Task.Delay(item.Time)
- ExecuteSingleColor, ExecuteColorWithIndices, ExecuteFullArray, ExecuteBackgroundWithIndices: заглушки, устанавливающие цвета в _star
- InvalidateColorBrush(): _colorPreviewBrush.Freeze() + CreateColorBrush()
- CreateColorBrush(): new SolidColorBrush(Color.FromRgb(255,200,50)).Freeze()

## View (Views)

### StarRenderer.cs
Класс с Canvas _canvas, Ellipse[] _ledElements, Point[] _ledPositions, Dictionary<string, SolidColorBrush> _brushCache, _strokeBrushCache.

Событие: LedSelected (Action<int>)

Методы:
- Constructor: BuildStarVisuals()
- UpdateColors(Color[] colors, int selectedLedIndex):
  - Для каждого LED: Fill = GetCachedColorBrush(R,G,B), Stroke = strokeBrush
  - Если i == selectedLedIndex: Stroke = Brushes.Yellow, StrokeThickness = 3
  - Иначе: Stroke = strokeBrush, StrokeThickness = StarConfig.LineThickness
- ClearCache(): _brushCache.Clear(), _strokeBrushCache.Clear()

Private методы:
- BuildStarVisuals(): GetPositions() → ComputeCenteringOffset → CreateLedElements + DrawStarLines
- ComputeCenteringOffset: GetBounds → offsetX = (CanvasSize - (maxX-minX))/2 - minX
- CreateLedElements: для каждой позиции → CreateLedEllipse + CreateIndexText
- CreateLedEllipse: Ellipse с Fill, Stroke, Opacity, Cursor.Hand, PreviewMouseLeftButtonDown → LedSelected(ledIndex)
- CreateIndexText: TextBlock с index.ToString(), IsHitTestVisible=false
- DrawStarLines: Line между positions[i-1] и positions[i], IsHitTestVisible=false
- GetBounds: цикл по positions, minX/maxX/minY/maxY (без LINQ)
- GetCachedColorBrush(r,g,b): Dictionary, brush.Freeze()

## MainWindow.xaml
Разметка с Grid 3 колонки (1*, Auto, 2*, Auto, 1*), MinWidth=150 для боковых панелей.

Левая панель (Background="#16213e"):
- Заголовок "Данные"
- Кнопка "📂 Открыть файл" (Command=OpenFileCommand)
- TextBlock CurrentFileName
- TextBlock "Элементы последовательности"
- Две кнопки: "▶ Выполнить" (ExecuteCommand), "⏭ Выполнить всё" (ExecuteAllCommand)
- DataGrid с ItemsSource=SequenceItems, SelectedItem=SelectedSequenceItem, колонки: Тип, Время, Данные

Центральная панель:
- Canvas x:Name="StarCanvas" Width=500 Height=500 Background="#0f0f1e"

Правая панель (Background="#16213e", ScrollViewer):
- Заголовок "LED Star Simulator" + подзаголовок "21 светодиод · 5-конечная звезда"
- Border ColorPreview с Background={Binding ColorPreviewBrush}
- GroupBox "Выбор LED": ComboBox ItemsSource=LedIndices, SelectedIndex=SelectedLedIndex, CheckBox "Все" (AllLedsMode)
- GroupBox "Красный (R)": Slider Red + TextBox RedValue
- GroupBox "Зелёный (G)": Slider Green + TextBox GreenValue
- GroupBox "Синий (B)": Slider Blue + TextBox BlueValue
- TextBlock "Быстрые цвета" + 8 кнопок (Красный, Зелёный, Синий, Белый, Чёрный, Жёлтый, Циан, Розовый)
- TextBlock "Цвет в HEX" + TextBox с PreviewTextInput/PreviewMouseUp

## MainWindow.xaml.cs
- _viewModel = new LedStarViewModel(), DataContext = _viewModel
- _starRenderer = new StarRenderer(StarCanvas, _viewModel.Star.Count)
- Подписка: _starRenderer.LedSelected → _viewModel.SelectedLedIndex = index
- _viewModel.Star.Changed → _starRenderer.UpdateColors
- _viewModel.Star.SelectedLedIndexChanged → _starRenderer.UpdateColors
- Hex validation через HexValidator
- OnClosed: _starRenderer.ClearCache()

## Стили
- SectionHeader: TextBlock, FontSize=18, Bold, Foreground=#e0e0e0
- ValueTextBox: TextBox, Width=55, Foreground=#e0e0e0, Background=#2a2a3e
- SliderStyle: VerticalAlignment=Center, TickFrequency=1, Min=0, Max=255
- RedSlider/GreenSlider/BlueSlider: Foreground и BorderBrush соответствующих цветов
- ChannelBlock: GroupBox, Foreground=#d0d0d0, BorderBrush=#3a3a5e
- QuickColorButton: Button, Width=80, Height=30
- WindowsDataGridColumnHeader: Background=#f3f3f3, Foreground=#333333, SemiBold

## Важные детали
- Все комментарии и XML-документация на русском языке
- using директивы: стандартные библиотеки первыми (alphabetical), затем пользовательские
- using static ErrorMessages только в FileParser.cs
- Все SolidColorBrush замораживаются через Freeze()
- Кэширование кистей в Dictionary<string, SolidColorBrush>
- GridSplitter для изменения ширины панелей
- DataGrid в стиле Windows (белый фон, чередующиеся строки)
- Анимация с блокировкой команд через _isAnimating
- Задержки между элементами анимации из поля Time (int16)