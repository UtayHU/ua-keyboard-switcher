# Tasks

## 1. Налаштування й список винятків (Core)

- [x] 1.1 Додати `AppExclusionList` (рішення 5 у design): нормалізація записів (пробіли, порожні, дописування `.exe`, відкидання записів зі шляхом) і `IsExcluded(string?)` без урахування регістру. Перевірка: `[Theory]`-тести на сценарії spec `input-exclusions` «Порівняння імен програм» (інший регістр, запис без розширення, процес не в списку, `null`/порожнє ім'я → не виключена, запис із `\` нічому не відповідає).
- [x] 1.2 Додати `SwitcherSettings` з `Default` (KeePass.exe, KeePassXC.exe, 1Password.exe, Bitwarden.exe), `Parse(string)` і `Serialize()` на `System.Text.Json`. Перевірка: тести, що `Parse(Default.Serialize())` дає той самий список, порожній масив → порожній список, відсутнє поле → порожній список, невідомі поля ігноруються, синтаксична помилка й не-масив `excludedApps` → `FormatException`. `dotnet build` без нових попереджень і NuGet-пакетів.

## 2. Буфер без запису тексту (Core)

- [x] 2.1 Додати `TypedWordBuffer.IsRecording` (рішення 3): у `false` друковані клавіші, пробіл і Backspace не зберігаються, перехід у `false` очищає буфер, модифікатори відстежуються. Перевірка: тести, що з `IsRecording = false` після `ghbdsn` буфер порожній, Shift, натиснутий при `false` і утримуваний після переходу в `true`, дає `G` з Shift (scenario «Shift у полі пароля не губиться»), `ResolveHotkey` повертає `Selection` при утриманому Shift у режимі `false`. Наявні тести буфера лишаються зеленими.

## 3. Interop і хуки (App)

- [x] 3.1 Додати в `NativeMethods` `EVENT_OBJECT_FOCUS`, `OpenProcess`, `QueryFullProcessImageNameW`, `CloseHandle`, `PROCESS_QUERY_LIMITED_INFORMATION`. Додати в App `ForegroundProcess.GetFileName(hwnd)`, що повертає `null` за будь-якої помилки. Перевірка: `dotnet build` без попереджень. Scratch-виклик для вікна Notepad повертає `Notepad.exe`, для неіснуючого `hwnd` повертає `null`.
- [x] 3.2 Додати `InputEvent.FocusChanged` і WinEvent-хук `EVENT_OBJECT_FOCUS` в `InputHookHost` (рішення 2), зі зняттям у тому ж потоці. Додати спільний `HotkeyGate` з `volatile bool PassThrough`: keyboard-callback не ковтає Pause, коли прапорець встановлено (рішення 4), але подію в канал кладе. Перевірка: `dotnet build` без попереджень. Після закриття застосунку клавіатура й Pause у Notepad працюють як без перемикача.

## 4. Поле пароля через UI Automation (App)

- [x] 4.1 Додати посилання на `UIAutomationClient`/`UIAutomationTypes` (через `UseWPF`, без NuGet) і клас `FocusInspector` з методом `FocusState Inspect()` (`Normal` / `Password`; виняток → `Password`; `null`-елемент → `Normal`), у діагностиці лише тип винятку (рішення 1). Перевірка: `dotnet build` без попереджень і без нових пакетів у `obj/project.assets.json`. Scratch-виклик повертає `Password` для поля пароля в діалозі «Підключення до віддаленого робочого столу» / браузері й `Normal` для Notepad.

## 5. Оркестрація в `ConversionService` (App)

- [x] 5.1 Підтримувати стан `_foregroundExcluded` (на старті й на `ForegroundChanged`, через `ForegroundProcess` + `AppExclusionList`, з оновленням `HotkeyGate.PassThrough`) і стан поля (`Unknown` на `ForegroundChanged`/`FocusChanged`, лінивий `FocusInspector.Inspect()` на першому друкованому натисканні чи хоткеї). На `FocusChanged` викликати `_buffer.Reset()` без `ResetModifiers`. Перед кожним натисканням ставити `IsRecording`, а хоткеї у виключеній програмі чи полі пароля ігнорувати (рішення 4, 6). Перевірка: вручну в Notepad, полі вводу браузера та VS Code, що Pause і Shift+Pause працюють як раніше, а буфер скидається на клік, Alt+Tab, Enter.
- [x] 5.2 Перевірити вручну сценарії spec `input-exclusions` для полів пароля: набір і Pause в полі пароля в Chrome/Edge, у Firefox і в класичному діалозі Windows, Shift+Pause з виділеним паролем (буфер обміну не змінився), перехід із поля пароля у звичайне поле, автоперехід фокуса з логіна на пароль (`typed-word-tracking`). Оцінити, чи немає помітного сповільнення набору в Chrome. Результати й непідтверджені випадки записати в підсумок apply.

## 6. Файл налаштувань і запуск (App)

- [x] 6.1 Додати `SettingsStore` (рішення 5): створення файла з типовим списком, якщо його немає; читання без злиття; на помилку повертати `Default` і прапорець попередження, не перезаписуючи файл. Зібрати в `App.OnStartup`: `SettingsStore` → `AppExclusionList` → `ConversionService`/`HotkeyGate`, показати `MessageBox` українською для пошкодженого файла. Перевірка вручну: перший запуск створює `%AppData%\UaKeyboardSwitcher\settings.json` із чотирма записами. Файл зі зламаною комою дає попередження й лишається незмінним. Видалений `Bitwarden.exe` не повертається після перезапуску.
- [x] 6.2 Перевірити вручну сценарії «Перемикач прозорий у програмах-винятках»: додати `notepad.exe` до `excludedApps`, перезапустити. У Notepad Pause і Shift+Pause не змінюють текст і буфер обміну. Повернення в іншу програму (VS Code) після Notepad: Pause конвертує слово. Після перевірки прибрати `notepad.exe` з файла.

## 7. Документація та підсумкова перевірка

- [x] 7.1 Оновити `README.md`: у «Можливостях» відмітити ігнорування password-полів і винятки для програм (пункт про налаштування хоткея й трей лишається невідміченим), в «Використанні» описати `settings.json` і `excludedApps` з прикладом, у «Відомих обмеженнях» замінити пункт про password-поля на обмеження UIA (кастомні поля, термінали), додати UWP/`ApplicationFrameHost.exe` і «зміни файла діють після перезапуску». Відмітити пункт 5 у `RESEARCH.md` §7 лише щодо реалізованого. Перевірка: README не обіцяє нічого, чого не перевірено в 5.2 і 6.2.
- [x] 7.2 Запустити `dotnet build` і `dotnet test` з кореня. Перевірка: 0 попереджень, 0 помилок, усі тести зелені (135 наявних + нові). `git status` і `git diff` містять лише файли цієї зміни.

## Workflow follow-up

- Після погодження результатів ручної перевірки заархівувати зміну через `openspec-archive-change`.
