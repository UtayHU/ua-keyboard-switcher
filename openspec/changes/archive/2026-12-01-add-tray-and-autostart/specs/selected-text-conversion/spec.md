# Spec Delta

## MODIFIED Requirements

### Requirement: Shift+Pause не доходить до програми
Система SHALL перехоплювати Shift+Pause, щоб активна програма не отримувала Pause. Під час копіювання й вставки утримуваний Shift MUST NOT перетворювати Ctrl+C/Ctrl+V на Ctrl+Shift+C/Ctrl+Shift+V. Виняток: якщо активне вікно належить програмі зі списку винятків (див. `input-exclusions`) або перемикач на паузі (див. `tray-control`), Shift+Pause SHALL доходити до програми, і система SHALL нічого не копіювати й не вставляти.

#### Scenario: Shift утримується під час конвертації
- **WHEN** у VS Code виділено `ghbdsn` і користувач натискає Shift+Pause, не відпускаючи Shift
- **THEN** текст замінено на `привіт`, і жодна команда Ctrl+Shift+C/Ctrl+Shift+V не спрацьовує

#### Scenario: Shift+Pause у програмі-винятку
- **WHEN** активне вікно належить програмі зі списку винятків, у ньому виділено текст, і користувач натискає Shift+Pause
- **THEN** програма отримує Shift+Pause, а виділення, розкладка й буфер обміну не змінюються

#### Scenario: Shift+Pause на паузі перемикача
- **WHEN** перемикач на паузі, у Notepad виділено текст, і користувач натискає Shift+Pause
- **THEN** Notepad отримує Shift+Pause, а виділення, розкладка й буфер обміну не змінюються
