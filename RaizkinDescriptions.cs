using System.Linq;

namespace RaizkinOptimizer
{
    internal sealed partial class MainWindow
    {
        void DescribeTweak(string name,string ru,string en,string uk)
        {
            var tweak=tweaks.FirstOrDefault(x=>x.Name==name);
            if(tweak==null)return;
            tweak.Description=ru;
            AddT(ru,en,uk);
        }
        void RenameShortcut(string oldName,string ru,string en,string uk)
        {
            var tweak=tweaks.FirstOrDefault(x=>x.Name==oldName);
            if(tweak==null)return;
            tweak.Name=ru;
            AddT(ru,en,uk);
        }
        void ImproveTweakDescriptions()
        {
            DescribeTweak("Отключить запись Xbox Game Bar",
                "Запрещает захват игровых клипов для текущего пользователя. Запись Xbox Game Bar станет недоступна.",
                "Disables game clip capture for the current user. Xbox Game Bar recording will be unavailable.",
                "Забороняє запис ігрових кліпів для поточного користувача. Запис Xbox Game Bar стане недоступним.");
            DescribeTweak("Удалить Xbox Game Bar",
                "Удаляет Xbox Game Bar для текущего пользователя. Для возврата установи её из Microsoft Store.",
                "Removes Xbox Game Bar for the current user. Reinstall it from Microsoft Store to restore it.",
                "Видаляє Xbox Game Bar для поточного користувача. Щоб повернути її, встанови з Microsoft Store.");
            DescribeTweak("Установить Xbox Game Bar",
                "Открывает страницу Xbox Game Bar в Microsoft Store для установки или восстановления.",
                "Opens the Xbox Game Bar page in Microsoft Store to install or restore it.",
                "Відкриває сторінку Xbox Game Bar у Microsoft Store для встановлення чи відновлення.");
            DescribeTweak("Тёмная тема Windows",
                "Включает тёмное оформление приложений и системы Windows. При отключении включает светлое оформление.",
                "Enables dark mode for Windows and apps. Turning it off selects light mode.",
                "Вмикає темне оформлення програм і системи Windows. Вимкнення обирає світле оформлення.");
            DescribeTweak("Панель задач слева",
                "Переносит значки панели задач влево в Windows 11. Для применения может потребоваться перезапуск Проводника.",
                "Aligns taskbar icons to the left in Windows 11. Explorer may need to restart.",
                "Переносить значки панелі завдань ліворуч у Windows 11. Може знадобитися перезапуск Провідника.");
            DescribeTweak("24-часовой формат",
                "Меняет короткий формат времени Windows на 24-часовой для текущего пользователя.",
                "Sets the Windows short time format to 24 hours for the current user.",
                "Змінює короткий формат часу Windows на 24-годинний для поточного користувача.");
            DescribeTweak("Максимальная производительность",
                "Активирует план Ultimate Performance, если он доступен. Может увеличить энергопотребление. Выключение выбирает сбалансированный план.",
                "Activates Ultimate Performance when available. It may use more power. Turning it off selects Balanced.",
                "Активує план Ultimate Performance, якщо він доступний. Може збільшити споживання енергії. Вимкнення обирає збалансований план.");
            DescribeTweak("Подробный BSOD",
                "Добавляет технические параметры к синему экрану ошибки Windows. Полезно при диагностике сбоев.",
                "Shows technical parameters on the Windows blue error screen. Useful when diagnosing crashes.",
                "Додає технічні параметри до синього екрана помилки Windows. Корисно для діагностики збоїв.");
            DescribeTweak("Отключить фоновые приложения Store",
                "Запрещает фоновую работу поддерживаемым приложениям Microsoft Store. Их фоновые уведомления могут перестать приходить.",
                "Stops supported Microsoft Store apps from running in the background. Their background notifications may stop.",
                "Забороняє фонову роботу підтримуваним програмам Microsoft Store. Їхні фонові сповіщення можуть припинитися.");
            DescribeTweak("Отключить Copilot",
                "Включает политику отключения встроенного Copilot в Windows. Новые версии приложения могут не подчиняться этой политике.",
                "Enables the policy that disables integrated Windows Copilot. Newer app versions may not honor it.",
                "Вмикає політику вимкнення вбудованого Copilot у Windows. Нові версії програми можуть її ігнорувати.");
            DescribeTweak("Отключить быстрый запуск",
                "Отключает гибридный запуск после завершения работы. Включение компьютера может занять больше времени.",
                "Disables hybrid startup after shutdown. Starting the PC may take longer.",
                "Вимикає гібридний запуск після завершення роботи. Увімкнення комп’ютера може тривати довше.");
            DescribeTweak("Отключить гибернацию",
                "Отключает гибернацию и быстрый запуск, удаляя файл гибернации. Освобождает место на системном диске.",
                "Disables hibernation and Fast Startup and removes the hibernation file. Frees space on the system drive.",
                "Вимикає гібернацію та швидкий запуск і видаляє файл гібернації. Звільняє місце на системному диску.");
            DescribeTweak("Отключить отслеживание",
                "Запрещает доступ к местоположению для текущего пользователя. Другие виды сбора данных эта настройка не отключает.",
                "Denies location access for the current user. Other data collection is unaffected.",
                "Забороняє доступ до місцезнаходження для поточного користувача. Інші види збору даних не змінює.");
            DescribeTweak("Отключить подсказки",
                "Скрывает часть советов и рекомендаций Windows для текущего пользователя.",
                "Hides some Windows tips and recommendations for the current user.",
                "Приховує частину порад і рекомендацій Windows для поточного користувача.");
            DescribeTweak("Отключить ускорение мыши",
                "Отключает ускорение указателя Windows. Игры с прямым вводом мыши могут не измениться.",
                "Disables Windows pointer acceleration. Games using raw mouse input may be unaffected.",
                "Вимикає прискорення вказівника Windows. Ігри з прямим введенням миші можуть не змінитися.");
            DescribeTweak("Отключить WiFi Sense",
                "Запрещает автоматическое подключение к сетям Wi-Fi, разрешённым производителем. Требуются права администратора.",
                "Disallows automatic connections to OEM-provisioned Wi-Fi networks. Administrator rights are required.",
                "Забороняє автоматичне підключення до мереж Wi-Fi, дозволених виробником. Потрібні права адміністратора.");
            DescribeTweak("Завершить задачу в меню",
                "Добавляет команду завершения процесса в меню значка панели задач Windows 11.",
                "Adds an end-process command to the Windows 11 taskbar icon menu.",
                "Додає команду завершення процесу до меню значка панелі завдань Windows 11.");
            DescribeTweak("Игровой режим",
                "Включает игровой режим Windows, который управляет фоновыми задачами во время игры. Прирост FPS зависит от системы.",
                "Enables Windows Game Mode to manage background tasks during games. FPS gains depend on the system.",
                "Вмикає ігровий режим Windows для керування фоновими завданнями під час гри. Зростання FPS залежить від системи.");
            DescribeTweak("Включить HAGS",
                "Включает аппаратное планирование GPU на совместимых видеокартах и драйверах. Требуется перезагрузка.",
                "Enables hardware GPU scheduling on compatible hardware and drivers. A restart is required.",
                "Вмикає апаратне планування GPU на сумісних відеокартах і драйверах. Потрібне перезавантаження.");
            DescribeTweak("Скрыть виджеты",
                "Убирает кнопку виджетов с панели задач Windows 11. Сам компонент виджетов остаётся установленным.",
                "Hides the Widgets button on the Windows 11 taskbar. The Widgets component remains installed.",
                "Прибирає кнопку віджетів із панелі завдань Windows 11. Компонент віджетів залишається встановленим.");
            DescribeTweak("Убрать задержку меню",
                "Убирает задержку появления вложенных меню Windows при наведении указателя.",
                "Removes the hover delay before Windows submenus appear.",
                "Прибирає затримку появи вкладених меню Windows при наведенні вказівника.");
            DescribeTweak("Оптимизация оконных игр",
                "Включает оптимизацию совместимых игр DirectX 10/11 в окне и без рамки. Перезапусти игру после изменения.",
                "Enables optimizations for compatible DirectX 10/11 games in windowed and borderless modes. Restart the game afterward.",
                "Вмикає оптимізацію сумісних ігор DirectX 10/11 у вікні та без рамки. Після зміни перезапусти гру.");
            DescribeTweak("Удалить интеграцию Bing",
                "Меняет параметр веб-поиска Bing в поиске Windows. На новых версиях Windows он может не действовать.",
                "Changes the Bing web-search setting in Windows Search. Newer Windows versions may ignore it.",
                "Змінює параметр вебпошуку Bing у пошуку Windows. Нові версії Windows можуть його ігнорувати.");
            DescribeTweak("Старое контекстное меню",
                "Возвращает классическое контекстное меню Проводника в Windows 11. Для применения нужен перезапуск Проводника.",
                "Restores the classic Explorer context menu in Windows 11. Explorer must restart to apply it.",
                "Повертає класичне контекстне меню Провідника у Windows 11. Для застосування потрібен перезапуск Провідника.");
            DescribeTweak("Показывать секунды",
                "Добавляет секунды к часам на панели задач в поддерживаемых версиях Windows.",
                "Adds seconds to the taskbar clock on supported Windows versions.",
                "Додає секунди до годинника на панелі завдань у підтримуваних версіях Windows.");

            DescribeTweak("Оптимизация сети",
                "Открывает параметры сети Windows для проверки подключения. Изменения выбираются в системных настройках.",
                "Opens Windows network settings to inspect the connection. Choose changes in Windows Settings.",
                "Відкриває параметри мережі Windows для перевірки з’єднання. Зміни обираються в системних параметрах.");
            DescribeTweak("Оптимизация NVIDIA",
                "Открывает NVIDIA Control Panel для настройки видеокарты. Профиль выбирается в панели NVIDIA.",
                "Opens NVIDIA Control Panel to configure the GPU. Select a profile in the NVIDIA panel.",
                "Відкриває NVIDIA Control Panel для налаштування відеокарти. Профіль обирається в панелі NVIDIA.");
            DescribeTweak("Удалить игровые приложения",
                "Открывает список установленных приложений Windows. Выбери ненужные игры и удали их там.",
                "Opens Windows installed apps. Select and uninstall unwanted games there.",
                "Відкриває список установлених програм Windows. Обери й видали непотрібні ігри там.");
            DescribeTweak("Удалить OneDrive",
                "Открывает список установленных приложений для удаления OneDrive. Перед удалением проверь синхронизацию файлов.",
                "Opens installed apps to uninstall OneDrive. Check file synchronization before uninstalling.",
                "Відкриває список установлених програм для видалення OneDrive. Перед видаленням перевір синхронізацію файлів.");
            DescribeTweak("PowerShell 7 по умолчанию",
                "Открывает настройки Windows Terminal, если он установлен. Профиль PowerShell 7 выбирается в терминале.",
                "Opens Windows Terminal settings if installed. Choose the PowerShell 7 profile in the terminal.",
                "Відкриває параметри Windows Terminal, якщо його встановлено. Профіль PowerShell 7 обирається в терміналі.");
            DescribeTweak("Службы в ручной режим",
                "Открывает список служб Windows. Тип запуска каждой службы меняется вручную в её свойствах.",
                "Opens Windows Services. Change each service's startup type manually in its properties.",
                "Відкриває список служб Windows. Тип запуску кожної служби змінюється вручну в її властивостях.");
            DescribeTweak("Время UTC",
                "Открывает параметры даты и времени Windows. Часовой пояс выбирается в системных настройках.",
                "Opens Windows date and time settings. Select the time zone in Windows Settings.",
                "Відкриває параметри дати й часу Windows. Часовий пояс обирається в системних параметрах.");
            DescribeTweak("Приоритет процессов",
                "Открывает Диспетчер задач. Приоритет процесса можно изменить на вкладке «Подробности».",
                "Opens Task Manager. You can change a process priority on the Details tab.",
                "Відкриває Диспетчер завдань. Пріоритет процесу можна змінити на вкладці «Докладно».");

            RenameShortcut("Оптимизация сети","Параметры сети","Network settings","Параметри мережі");
            RenameShortcut("Оптимизация NVIDIA","Панель NVIDIA","NVIDIA Control Panel","Панель NVIDIA");
            RenameShortcut("Удалить игровые приложения","Установленные игры","Installed games","Установлені ігри");
            RenameShortcut("Удалить OneDrive","Удаление OneDrive","Uninstall OneDrive","Видалення OneDrive");
            RenameShortcut("PowerShell 7 по умолчанию","Настройки терминала","Terminal settings","Параметри термінала");
            RenameShortcut("Службы в ручной режим","Службы Windows","Windows Services","Служби Windows");
            RenameShortcut("Время UTC","Дата и время","Date and time","Дата й час");
            RenameShortcut("Приоритет процессов","Приоритет процессов","Process priority","Пріоритет процесів");
            RenameShortcut("Отключить WiFi Sense","Запретить автоподключение Wi-Fi","Block automatic Wi-Fi connections","Заборонити автопідключення Wi-Fi");
            RenameShortcut("Отключить отслеживание","Запретить доступ к местоположению","Block location access","Заборонити доступ до місцезнаходження");
        }
    }
}
