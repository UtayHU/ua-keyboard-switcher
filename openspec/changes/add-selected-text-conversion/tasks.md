# Tasks

## 1. Логіка хоткея й напряму (Core)

- [x] 1.1 Додати `HotkeyAction` (`None`, `LastWord`, `Selection`) і `TypedWordBuffer.ResolveHotkey()` за D1. Перевірка: тести для Pause без модифікаторів → `LastWord`, LShift/RShift+Pause → `Selection`, Ctrl/Alt/Win(+Shift)+Pause → `None`, а наявні тести буфера лишаються зеленими.
- [x] 1.2 Додати `DetectDirection(string)` поруч із `LayoutConverter` (D2). Перевірка: тести на сценарії spec `selected-text-conversion`: `ghbdsn vbh → привіт мир`, `руддщ цщкдв → hello world`, `Ghbdsn? ;jdnbq! → Привіт, жовтий!`, два рядки з `\r\n`, змішаний `руддщ world → hello world`, а для `12345` конвертація не змінює текст.

## 2. Win32-interop (App)

- [x] 2.1 Додати в `NativeMethods` функції буфера обміну (`OpenClipboard`, `CloseClipboard`, `EmptyClipboard`, `EnumClipboardFormats`, `GetClipboardData`, `SetClipboardData`, `RegisterClipboardFormat`, `GetClipboardSequenceNumber`), пам'яті (`GlobalAlloc`, `GlobalLock`, `GlobalUnlock`, `GlobalSize`, `GlobalFree`) і `GetAsyncKeyState`. Перевірка: `dotnet build` без попереджень.

## 3. Буфер обміну (App)

- [x] 3.1 Створити на UI-потоці message-only вікно-власник (`HwndSource` з `HWND_MESSAGE`) і `ClipboardService` з `OpenClipboard(owner)` і повторами (D4, D5). Перевірка: scratch-програма з consumer-подібного потоку записує й читає `CF_UNICODETEXT` через вікно з іншого потоку. Якщо не вийде, перейти на `Dispatcher.Invoke` за D4 і записати це в design.md.
- [x] 3.2 Реалізувати `ClipboardSnapshot` (захоплення HGLOBAL-форматів без GDI-дескрипторних, відновлення з `CanIncludeInClipboardHistory = 0`) і запис тимчасового тексту з маркерами виключення з історії й хмари (D5). Перевірка: scratch-програма кладе текст + довільний зареєстрований формат, знімає знімок, перезаписує буфер обміну, відновлює, і обидва формати байт у байт збігаються з початковими.

## 4. Оркестрація (App)

- [x] 4.1 Розширити `InputSender`: відпускання утримуваних Shift (`GetAsyncKeyState` + ін'єкція key-up, D3) і надсилання Ctrl+C / Ctrl+V одним `SendInput`. Перевірка: `dotnet build` без попереджень. Поведінку перевіряє 4.3.
- [x] 4.2 Додати `KeyboardLayoutService.FindLayout(language)` (D8). Перевірка: scratch-виклик повертає встановлені HKL для en-US і uk-UA та `null` для відсутньої мови.
- [x] 4.3 Реалізувати конвертацію виділення в `ConversionService` за `ResolveHotkey()`: знімок → Ctrl+C → очікування `GetClipboardSequenceNumber` (D6) → `DetectDirection` + `LayoutConverter` → тимчасовий текст → Ctrl+V → 300 мс → відновлення → перемикання розкладки → `TypedWordBuffer.Reset()` (D7, D8). Без журналювання тексту. Перевірка: вручну в Notepad сценарії spec `selected-text-conversion` (англійська й українська фраза, регістр і розділові знаки, два рядки, латиниця при українській розкладці, змішаний текст, перемикання розкладки, `abc` у буфері обміну зберігається, нічого не виділено, лише цифри), а також Pause, Shift+Pause і Alt+Pause без виділення за delta `hotkey-layout-conversion`.
- [x] 4.4 Додати `InputSender.SelectBeforeCaret(count)` (курсор у кінці виділення) і викликати його в `ConversionService` після відновлення буфера обміну (D9). Перевірка: у Notepad і VS Code після Shift+Pause вставлений текст виділений, а другий Shift+Pause повертає початковий текст, зокрема для двох рядків.

## 5. Документація

- [x] 5.1 Оновити `README.md`: відмітити «Конвертація виділеного тексту (Shift+Pause)», додати її у «Використання», а у «Відомі обмеження» дописати рядок у VS Code при порожньому виділенні, перевизначені Ctrl+C/Ctrl+V, скопійоване програмою виділення в історії Win+V і таблицю для Ukrainian (Enhanced). Перевірка: README описує поточну поведінку, нічого не обіцяє наперед.
- [x] 5.2 Оновити `README.md`: повторний Shift+Pause повертає текст (D9), а у «Відомі обмеження» додати автовідступи й formatOnPaste. Перевірка: README описує поточну поведінку.

## 6. Інтеграційна перевірка

- [x] 6.1 Пройти сценарії spec `selected-text-conversion` у VS Code (Shift утримується, без Ctrl+Shift+C/V-побічних ефектів, подвійний Shift+Pause повертає текст без дубліката) і в полі браузера, перевірити Win+V (немає конвертованого тексту) і повторно пройти сценарії `hotkey-layout-conversion` для Pause. Перевірка: усе поводиться як у specs, а `dotnet test` зелений.

## Workflow follow-up

- Після рев'ю заархівувати зміну (`openspec archive add-selected-text-conversion`).
