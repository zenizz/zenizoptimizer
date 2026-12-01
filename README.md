# Optimizer (by zeniz)

Лёгкое настольное приложение для Windows 10/11 на нативном C# WPF (один исполняемый файл без внешних зависимостей) для установки программ, GitHub-обходов, кастомизации и оптимизации Windows.

## Запуск
Запустите **`ZenizApp.exe`**.  
Для системных твиков (`HKLM`, службы, DNS, HOSTS, точка восстановления) нажмите красную кнопку **«Выдать права администратора»** в правом верхнем углу окна.

## Что включено

### 1. Приложения (WinGet + автоматический резерв на прямой установщик)
- **Telegram Desktop** (`WinGet` + официальный GitHub `telegramdesktop/tdesktop`)
- **Discord**, **Steam**, **Google Chrome**, **FACEIT Anti-Cheat**, **Windhawk**, **Proxifier**, **Google Antigravity**
- **BoosterX** (официальная загрузка в `C:\Tools\BoosterX\BoosterX.exe` + ярлык)
- **Microsoft Office 2021** (официальный `.img` с `officecdn.microsoft.com`, автоматическое монтирование и запуск `Setup.exe`)

### 2. Обходы блокировок (GitHub)
- **tg-ws-proxy** (`Flowseal/tg-ws-proxy`) — загрузка последнего релиза с GitHub в `C:\Tools\tg-ws-proxy\TgWsProxy.exe`, снятие `Zone.Identifier`, запуск/остановка и автозагрузка.
- **zapret-discord-youtube** (`Flowseal/zapret-discord-youtube`) — загрузка последнего `.zip` с GitHub в `C:\zapret\` (без кириллицы), выбор и запуск стратегий `general*.bat` и `service.bat`.
- **AI Unlocker (Antigravity)** (`confeden/Antigravity`) — загрузка и установка последнего релиза для работы Google Antigravity без VPN.

### 3. Твики и FPS — обратимые твики Windows
- **Игры и FPS:** Ultimate Performance, Game Mode, отключение Game Bar/DVR, Xbox Live, HAGS, MMCSS + Network Throttling, Raw Aim (ускорение мыши), MPO, VBS, HPET, TCPNoDelay.
- **Система, Приватность, Телеметрия ПО и Интерфейс Win 10/11.**

### 4. Инструменты
- **Очистка**, **Автозагрузка**, **UWP-приложения**, **DNS и Пинг**, **Фикс реестра**, **Редактор HOSTS**.

### 5. Кастомизация
- **Курсоры Windows 11 (Dark / Light)** — встроены в приложение (`assets/cursors.zip`), применяются мгновенно в 1 клик с возможностью вернуть стандартный курсор.
- **TranslucentTB** (`TranslucentTB/TranslucentTB`) — прозрачная панель задач с автозагрузкой.
- **Windhawk** — установка, запуск и переход к каталогу модов.

## Пересборка из исходников
```bat
build.bat
```
