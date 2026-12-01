# Tasks

## 1. Модель натискань і класифікація клавіш (Core)

- [x] 1.1 Додати `KeyStroke` (ScanCode, VirtualKey, Shift, CapsLock) і `KeyKind` (Printable, Space, Backspace, Reset, Modifier, Hotkey, Ignored) у `UaKeyboardSwitcher.Core`. Перевірка: `dotnet build` проходить.
- [x] 1.2 Реалізувати класифікатор VK → `KeyKind` за правилами зі spec `typed-word-tracking` (основний блок друкований; Enter/Tab/Esc/стрілки/Home/End/PgUp/PgDn/Delete/Insert/numpad дають Reset; `VK_PAUSE` є Hotkey). Перевірка: theory-тести на кожну групу клавіш проходять.

## 2. Буфер слова (Core)

- [x] 2.1 Реалізувати `TypedWordBuffer` з обробкою подій down/up: запис друкованих клавіш і пробілу, Backspace, відстеження Shift, скидання на Reset і на Ctrl/Alt/Win/AltGr-комбінації, а також явний `Reset()` для миші й зміни вікна. Перевірка: тести на сценарії spec `typed-word-tracking` (опечатка + Backspace, Backspace на порожньому, Enter, Ctrl+Z, Shift, CapsLock) проходять.

## 3. Планування заміни (Core)

- [x] 3.1 Додати інтерфейс `IKeystrokeTranslator` і `ConversionPlanner`, що повертає `ReplacementPlan(Backspaces, Text)` для останнього слова з пробілами в кінці (D5). Перевірка: тести з фейковим перекладачем на базі `LayoutConverter` для `ghbdsn → привіт`, `ghbdsn vbh → ghbdsn мир`, пробілу в кінці, `Ghbdsn → Привіт` і порожнього буфера (план порожній) проходять.

## 4. Win32-interop (App)

- [x] 4.1 Додати `Interop/NativeMethods.cs` з P/Invoke (`SetWindowsHookEx`, `CallNextHookEx`, `UnhookWindowsHookEx`, `GetMessage`, `SetWinEventHook`, `GetKeyState`, `ToUnicodeEx`, `MapVirtualKeyEx`, `GetKeyboardLayout`, `GetKeyboardLayoutList`, `GetForegroundWindow`, `GetWindowThreadProcessId`, `SendInput`, `PostMessage`) і структурами `KBDLLHOOKSTRUCT`, `INPUT`. Перевірка: `dotnet build` без попереджень interop-аналізатора.
- [x] 4.2 Реалізувати `WindowsKeystrokeTranslator` (D4) і `KeyboardLayoutService` (поточна HKL активного вікна, пошук пари en-US/uk-UA, перемикання через `WM_INPUTLANGCHANGEREQUEST`) (D6). Перевірка: тимчасовий ручний виклик у debug показує `привіт` для scan-кодів `ghbdsn` з українською HKL.
- [x] 4.3 Реалізувати `InputSender`: один `SendInput` з N × `VK_BACK` + символи `KEYEVENTF_UNICODE`. Перевірка: ручний виклик у Notepad замінює текст як очікується.

## 5. Хуки й оркестрація (App)

- [x] 5.1 Реалізувати `InputHookHost`: фоновий потік із циклом повідомлень, `WH_KEYBOARD_LL`, `WH_MOUSE_LL`, `EVENT_SYSTEM_FOREGROUND`. Callback відкидає `LLKHF_INJECTED`, знімає CapsLock, пише подію в `Channel`, поглинає Pause (D2). Коректно знімає хуки при зупинці. Перевірка: після закриття застосунку клавіатура працює нормально, а Pause у Notepad не доходить до програми.
- [x] 5.2 Реалізувати `ConversionService` (consumer каналу): оновлює `TypedWordBuffer`, на Pause будує план, виконує `InputSender` і перемикає розкладку, а поза парою EN/UK нічого не робить. Не журналює вміст буфера. Перевірка: сценарії spec `hotkey-layout-conversion` вручну в Notepad (`ghbdsn`, `руддщ`, `Ghbdsn`, `;jdnbq`, два слова, пробіл у кінці, подвійний Pause, порожній буфер).
- [x] 5.3 Змінити запуск: прибрати `StartupUri`, у `App.OnStartup` додати `Mutex` проти другої копії, запуск `InputHookHost` + `ConversionService`, а `MainWindow` зробити вікном-статусом. Закриття вікна зупиняє хуки (D7). Перевірка: друга копія показує повідомлення й завершується, а закриття вікна завершує процес.

## 6. Документація

- [x] 6.1 Оновити `README.md`: відмітити «Конвертація останнього слова за хоткеєм (Pause)», додати розділ «Використання» та «Відомі обмеження» (адмін-вікна/UIPI, автодоповнення, password-поля, тільки EN/UK). Перевірка: README описує поточну поведінку, нічого не обіцяє наперед.
- [x] 6.2 У `RESEARCH.md` відмітити крок 3 «Наступних кроків» як виконаний. Перевірка: чекбокс стоїть.

## 7. Інтеграційна перевірка

- [x] 7.1 Пройти сценарії обох specs вручну в Notepad, браузері (поле вводу) і VS Code, а також скидання на клік, Alt+Tab, Enter. Перевірка: усі сценарії поводяться як у specs, а `dotnet test` зелений.

## Workflow follow-up

- Після рев'ю заархівувати зміну (`openspec archive add-hotkey-last-word-conversion`), щоб specs потрапили в `openspec/specs/`.
