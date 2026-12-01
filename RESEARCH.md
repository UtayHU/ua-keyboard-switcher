# Свій Punto Switcher: дослідження відкритих рішень

> Вижимка дослідження (грудень 2026) для старту проєкту.
> Ціль: автоперемикач розкладки EN ⇄ UK для Windows 11 на основі вже готових open-source рішень.

---

## 1. TL;DR

- Повноцінних open-source аналогів Punto **з автоперемиканням** небагато: **Mahou** (Windows, C#) і **XNeur** (Linux, C).
- Решта проєктів (SimpleSwitcher, keyboardswitch, dotSwitcher, Recaps) виправляють розкладку **за хоткеєм**, без автодетекту.
- Найкраща кодова база для механіки вводу: **SimpleSwitcher** (C++23, активний).
- Найкраще джерело алгоритму детекції: **XNeur** (n-грами) і **Mahou** (словник). Як рефересні ідеї також Rekey (словники + статистика послідовностей літер).
- **Ліцензія вирішує все:** Mahou і SimpleSwitcher під GPL. Якщо копіюєш їхній код, твій проєкт теж стає GPL. Для MIT-основи підходять keyboardswitch і reLayout.

---

## 2. Кандидати

| Проєкт | Платформа | Стек | Ліцензія | Автоперемикання | Стан | Посилання |
|---|---|---|---|---|---|---|
| **Mahou** | Windows | C# / .NET 4.0+, WinAPI, RawInput | GPL-2.0+ | ✅ словник (~150k слів) | повільно живий, останній реліз v2.9.0.1 | https://gitea.com/BladeMight/Mahou |
| **SimpleSwitcher** | Windows | C++23, CMake, ImGui | GPL-3.0 | ❌ хоткей | активний (~1000+ комітів, ~200★) | https://github.com/Aegel5/SimpleSwitcher |
| **keyboardswitch** | крос | C#, AvaloniaUI, ReactiveUI | MIT | ❌ хоткей | — | https://github.com/TolikPylypchuk/KeyboardSwitch |
| **reLayout** | Win + Mac | — | MIT | ? | новий, ~1★ | (alternativeto.net/software/relayout) |
| **dotSwitcher** | Windows | C# | open source | частково (останнє слово) | мертвий з 2015 | https://github.com/kurumpa/dotSwitcher |
| **Recaps** | Windows | C++ / Win32 | GPL-3.0 | ❌ (CapsLock + recode) | підтримується | https://sourceforge.net/p/recaps/code |
| **XNeur / gXNeur** | Linux (X11) | C | GPL | ✅ n-грами (proto/proto3) + hunspell/aspell | legacy | https://github.com/AndrewCrewKuznetsov/xneur-devel |
| **Rekey** | macOS | Swift | MIT | ✅ словники + статистика літер | новий, автор з України | (alternativeto.net/software/rekey) |
| **LangSwitcher** | macOS | Swift/Xcode | MIT | ❌ хоткей | — | https://github.com/reg2005/langSwitcher |
| **Mahou.py** | Windows | Python | — | ❌ (F6/F7) | beta | https://github.com/Snowgrass/Mahou.py |
| **Fliper** | Windows | AutoHotkey | open source | ❌ | — | https://github.com/beatlejute/Fliper |
| **Switcher3way** | macOS | — | ❓ схоже, лише релізи | ✅ + обробка неоднозначних uk/ru слів | — | https://github.com/WhisKeySwitch/switcher3way-releases |

---

## 3. Що брати з кожного

### Mahou
- Автоперемикання за словником (`AS_dict.txt`) і словник транслітерації (`TSDict.txt`).
- Перехід із `WH_KEYBOARD_LL` на **RawInput** (з v2.4.0.0). Варто подивитися, навіщо це зробили (стабільність і таймаути хука).
- Конвертація: виділений текст / останнє слово / останній рядок.
- Сніпети, панель мови, історія вводу.

### SimpleSwitcher
- Обробка хоткеїв: CapsLock, ScrollLock, RAlt, одинарні та подвійні натискання.
- **Буфер обміну:** очищення і відновлення після операцій.
- Винятки для окремих програм у JSON.
- Емуляція Alt+Shift, прапорці в треї.

### XNeur
- Ідея **n-грамних моделей**: генерація `proto`/`proto3` з розкладки й прикладів тексту (`xneur --generate`). Вони відсікають неможливі для мови поєднання літер.
- Комбінування з hunspell-словниками.

### keyboardswitch
- Чиста C#-архітектура під MIT, кросплатформений UI на Avalonia. Можна форкати без GPL-наслідків.

### Switcher3way (тільки ідея)
- Слова, валідні в обох мовах (uk/ru: «добре», «там»), конвертуються в мову, задану в налаштуваннях для неоднозначних слів.
- Самокорекція фрази: пам'ятає фразу, яку набирають.

---

## 4. Цільова архітектура

```
┌──────────────┐   ┌───────────────────┐   ┌───────────────┐   ┌──────────────┐
│ 1. Перехоплення│──▶│ 2. Буфер scan-кодів │──▶│ 3. Детектор    │──▶│ 4. Заміна     │
│ LL hook/RawInput│   │ (слово/фраза)      │   │ словник+n-грами│   │ BS + SendInput│
└──────────────┘   └───────────────────┘   └───────────────┘   │ + switch HKL │
                                                                └──────────────┘
```

1. **Перехоплення:** `SetWindowsHookEx(WH_KEYBOARD_LL)` або RawInput (як у Mahou).
2. **Буфер:** зберігати **scan-коди + стан Shift**, а не символи. Скидати буфер на клік мишею, зміну вікна, стрілки, Enter.
3. **Конвертація через фізичні клавіші:** символ → клавіша у вихідній розкладці → символ у цільовій. Таблиці й→q не масштабуються на довільні пари розкладок.
4. **Детекція:** hunspell uk/en + біграми/триграми. Перемикати, лише якщо слово валідне в іншій розкладці і невалідне в поточній. Окреме правило для неоднозначних слів.
5. **Заміна:** N × Backspace → `SendInput` з `KEYEVENTF_UNICODE` → перемикання розкладки (`PostMessage(hwnd, WM_INPUTLANGCHANGEREQUEST, 0, hkl)` або `ActivateKeyboardLayout`).

### Ядро конвертації (C#)

```csharp
[DllImport("user32.dll")]
static extern int ToUnicodeEx(uint vk, uint scan, byte[] state,
    [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder buf, int bufSize, uint flags, IntPtr hkl);

[DllImport("user32.dll")]
static extern uint MapVirtualKeyEx(uint code, uint mapType, IntPtr hkl);

// Збережене натискання (scan-код + Shift) → символ цільової розкладки
static string Convert(uint scan, bool shift, IntPtr targetHkl)
{
    uint vk = MapVirtualKeyEx(scan, 1 /* MAPVK_VSC_TO_VK */, targetHkl);
    var state = new byte[256];
    if (shift) state[0x10] = 0x80; // VK_SHIFT
    var sb = new StringBuilder(4);
    int n = ToUnicodeEx(vk, scan, state, sb, sb.Capacity, 0x4 /* не чіпати стан dead keys */, targetHkl);
    return n > 0 ? sb.ToString(0, n) : "";
}
```

---

## 5. Підводні камені

- **UIPI:** у вікнах програм, запущених з правами адміністратора, перемикання працює, лише якщо свічер теж запущений з цими правами (автозапуск через Task Scheduler з "Run with highest privileges").
- Деякі системні вікна (Диспетчер задач) ігнорують зміну розкладки. Ймовірно, це не виправити.
- Таймаут LL-хука: важка логіка в callback-і означає, що Windows тихо зніме хук. Детекцію треба винести в окремий потік.
- Ігри та повноекранні програми: автоматично вимикати свічер (як у Caramba).
- Паролі та поля типу password: не буферизувати і не конвертувати.
- Буфер обміну при конвертації виділеного тексту: зберегти й відновити (див. SimpleSwitcher).

---

## 6. Рішення, які треба прийняти

| Питання | Варіант A | Варіант B |
|---|---|---|
| Основа | Форк Mahou: швидко є словник і автоперемикання, але legacy .NET 4 і GPL | Свій код на .NET 8: чиста архітектура і своя ліцензія, але детекцію (~70% роботи) робити самому |
| Ліцензія | GPL: можна брати код із Mahou/SimpleSwitcher | MIT: лише ідеї з GPL-проєктів, код можна брати з keyboardswitch |
| UI | WinForms/WPF (простіше, лише Windows) | Avalonia (крос, як keyboardswitch) |
| Детекція v1 | Тільки словник hunspell | Словник + n-грами (як XNeur) |

**Попередня рекомендація:** .NET 8 + WPF або трей без UI, MIT, ідеї з XNeur, Mahou і SimpleSwitcher. Почати з режиму "за хоткеєм", автоперемикання додати другою ітерацією.

---

## 7. Наступні кроки

1. [ ] Обрати стек і ліцензію (розділ 6).
2. [ ] Склонувати для читання: Mahou, SimpleSwitcher, xneur-devel.
3. [x] Прототип: LL-хук → буфер scan-кодів → конвертація останнього слова за хоткеєм.
4. [ ] Детектор v1: hunspell `uk_UA` + `en_US`, unit-тести на парах «ghbdsn → привіт».
5. [x] Правила скидання буфера, винятки для програм, password-поля.
6. [ ] Автоперемикання + n-грами.
7. [x] Трей, автозапуск (зокрема через Task Scheduler).
8. [ ] Вікно налаштувань.

---

*Примітка:* дані про зірки, коміти й активність знято станом на грудень 2026, вони можуть змінитися. Ліцензії перевіряти в самих репозиторіях перед тим, як копіювати код.
