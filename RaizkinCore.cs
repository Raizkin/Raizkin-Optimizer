using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Markup;
using Microsoft.Win32;

namespace RaizkinOptimizer
{
    internal static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            try
            {
                var app = new Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                var window = new MainWindow();
                app.MainWindow = window;
                if(args.Any(x=>String.Equals(x,"--dashboard",StringComparison.OrdinalIgnoreCase)))window.OpenDashboard();
                app.Run(window);
            }
            catch (Exception ex)
            {
                string log = Path.Combine(Path.GetTempPath(), "RaizkinOptimizer-startup-error.txt");
                try { File.WriteAllText(log, ex.ToString()); } catch { }
                MessageBox.Show("Raizkin Optimizer не смог запуститься. Подробности сохранены в:\n" + log + "\n\n" + ex.Message, "Ошибка запуска", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    internal sealed partial class MainWindow : Window
    {
        static SolidColorBrush S(string hex){return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));}
        static readonly SolidColorBrush Bg = S("#1B1714"), Side = S("#1D1916"), CardBg = S("#2D2420"), Line = S("#44352D"), Muted = S("#B29A88"), Text = S("#F3E8DE");
        static readonly SolidColorBrush Accent = S("#D64D32");
        readonly Grid shell = new Grid();
        readonly StackPanel content = new StackPanel();
        readonly TextBlock status = new TextBlock();
        readonly TextBlock pageTitle = new TextBlock();
        readonly TextBox search = new TextBox();
        Grid searchHost;
        TextBlock searchHint;
        UniformGrid currentTweakGrid;
        System.Windows.Threading.DispatcherTimer searchDelay;
        readonly Dictionary<string,Button> navButtons = new Dictionary<string,Button>();
        readonly Dictionary<string,TextBlock> navLabels = new Dictionary<string,TextBlock>();
        readonly Dictionary<string,System.Windows.Shapes.Path> navIcons = new Dictionary<string,System.Windows.Shapes.Path>();
        readonly Dictionary<string,string[]> translations = new Dictionary<string,string[]>();
        Button languageButton;
        TextBlock newBadgeLabel;
        TextBlock profileSubtitle;
        readonly string[] categories = { "Все", "Общее", "Внешний вид", "Производительность", "Приватность", "Игры", "Сеть", "Видеокарта" };
        string selectedCategory = "Все", currentPage = "Панель", theme = "Тёмная", language="RU";
        readonly List<Tweak> tweaks = new List<Tweak>();
        readonly string gameDvr = @"Software\Microsoft\Windows\CurrentVersion\GameDVR";
        readonly string gameConfig = @"Software\Microsoft\Windows\CurrentVersion\GameConfigStore";
        const string Ultimate = "e9a42b02-d5df-448d-aa00-03f14749eb61";

        sealed class Tweak { public string Name, Description, Category, UnavailableReason, ActionLabel, RestartNote; public Func<bool> Read; public Action<bool> Write; public Action RunAction; public bool Ready, ActionAvailable, ActionIsShortcut, RequiresRestart, RequiresExplorerRestart; }
        static Brush B(string hex) { return (Brush)new BrushConverter().ConvertFromString(hex); }

        public MainWindow()
        {
            var workArea=SystemParameters.WorkArea;
            Title = "Raizkin Optimizer"; Width = Math.Min(1500,workArea.Width-24); Height = Math.Min(900,workArea.Height-24); MinWidth = Math.Min(900,workArea.Width); MinHeight = Math.Min(580,workArea.Height); WindowStartupLocation = WindowStartupLocation.CenterScreen; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.CanResize; Background = Bg; Foreground = Text; FontFamily = new FontFamily("Segoe UI");
            LoadTheme();
            InstallDarkChrome();
            string savedLanguage=RegString(@"Software\NorthstarOptimizer\Preferences","Language","RU");
            if(savedLanguage=="RU"||savedLanguage=="EN"||savedLanguage=="UK")language=savedLanguage;
            BuildTranslations(); AddStateTranslations(); AddGamingTranslations(); AddGpuTranslations(); AddCleanupTranslations(); AddChromeTranslations(); AddDashboardTranslations(); AddThemeTranslations(); BuildTweaks(); BuildShell(); ShowPage("Панель");
            Closed+=(s,e)=>{StopGamingMonitor();RestoreGamePriority();};
        }
        internal void OpenDashboard(){ShowPage("Панель");}

        void BuildTranslations()
        {
            AddUtilityTranslations();
            AddT("Локальная версия","Local edition","Локальна версія");
            AddT("Панель","Dashboard","Панель"); AddT("Твики","Tweaks","Твіки"); AddT("Утилиты","Utilities","Утиліти"); AddT("Очистка","Cleanup","Очищення"); AddT("Точки восстановления","Restore Points","Точки відновлення"); AddT("DNS-менеджер","DNS Manager","DNS-менеджер"); AddT("Настройки","Settings","Налаштування"); AddT("Разное (Premium)","Miscellaneous (Premium)","Різне (Premium)"); AddT("Spoofer (Premium)","Spoofer (Premium)","Spoofer (Premium)"); AddT("Новое","New","Нове");
            AddT("Все","All","Усі"); AddT("Общее","General","Загальне"); AddT("Внешний вид","Appearance","Зовнішній вигляд"); AddT("Производительность","Performance","Продуктивність"); AddT("Приватность","Privacy","Приватність"); AddT("Игры","Games","Ігри"); AddT("Сеть","Network","Мережа"); AddT("Видеокарта","GPU","Відеокарта");
            AddT("Отключить запись Xbox Game Bar","Disable Xbox Game Bar recording","Вимкнути запис Xbox Game Bar"); AddT("Выключает запись игровых клипов для текущего пользователя.","Turns off game clip recording for the current user.","Вимикає запис ігрових кліпів для поточного користувача.");
            AddT("Удалить Xbox Game Bar","Remove Xbox Game Bar","Видалити Xbox Game Bar");
            AddT("Удаляет Xbox Game Bar для текущего пользователя. Для установки открой Microsoft Store.","Removes Xbox Game Bar for the current user. Open Microsoft Store to reinstall it.","Видаляє Xbox Game Bar для поточного користувача. Для встановлення відкрийте Microsoft Store.");
            AddT("Удалить","Remove","Видалити"); AddT("Установить Xbox Game Bar","Install Xbox Game Bar","Установити Xbox Game Bar");
            AddT("Открыть Microsoft Store","Open Microsoft Store","Відкрити Microsoft Store");
            AddT("Открывает страницу Xbox Game Bar в Microsoft Store.","Opens the Xbox Game Bar page in Microsoft Store.","Відкриває сторінку Xbox Game Bar у Microsoft Store.");
            AddT("Удалить Xbox Game Bar для текущего пользователя? Запись и оверлей станут недоступны до повторной установки.","Remove Xbox Game Bar for the current user? Recording and the overlay will be unavailable until reinstalled.","Видалити Xbox Game Bar для поточного користувача? Запис і накладення стануть недоступними до повторного встановлення.");
            AddT("Xbox Game Bar не установлен для текущего пользователя.","Xbox Game Bar is not installed for this user.","Xbox Game Bar не встановлено для поточного користувача.");
            AddT("Xbox Game Bar удалён.","Xbox Game Bar was removed.","Xbox Game Bar видалено.");
            AddT("Тёмная тема Windows","Windows Dark Theme","Темна тема Windows"); AddT("Переключает тему приложений Windows между тёмной и светлой.","Switches Windows apps between dark and light themes.","Перемикає тему програм Windows між темною та світлою.");
            AddT("Панель задач слева","Left-aligned taskbar","Панель завдань ліворуч"); AddT("Выравнивает значки панели задач влево (Windows 11).","Aligns taskbar icons to the left (Windows 11).","Вирівнює значки панелі завдань ліворуч (Windows 11).");
            AddT("24-часовой формат","24-hour clock","24-годинний формат"); AddT("Показывает время в формате 24 часа для текущего пользователя.","Shows time in 24-hour format for the current user.","Показує час у 24-годинному форматі для поточного користувача.");
            AddT("Максимальная производительность","Ultimate Performance","Максимальна продуктивність"); AddT("Включает план Ultimate Performance Windows.","Enables the Windows Ultimate Performance power plan.","Вмикає план живлення Ultimate Performance у Windows.");
            AddT("Подробный BSOD","Detailed BSOD","Докладний BSOD"); AddT("Показывает дополнительную информацию на синем экране.","Shows extra information on the blue screen.","Показує додаткову інформацію на синьому екрані.");
            AddT("Отключить фоновые приложения Store","Disable Store background apps","Вимкнути фонові програми Store"); AddT("Запрещает приложениям Store работать в фоне.","Stops Store apps from running in the background.","Забороняє програмам Store працювати у фоновому режимі.");
            AddT("Отключить Copilot","Disable Copilot","Вимкнути Copilot"); AddT("Отключает Microsoft Copilot в Windows.","Disables Microsoft Copilot in Windows.","Вимикає Microsoft Copilot у Windows.");
            AddT("Отключить изоляцию ядра","Disable Core Isolation","Вимкнути ізоляцію ядра"); AddT("Настройка изоляции ядра Windows.","Windows Core Isolation setting.","Налаштування ізоляції ядра Windows.");
            AddT("Отключить динамический тикинг","Disable Dynamic Ticking","Вимкнути динамічне цокання"); AddT("Настройка динамической частоты системного таймера.","System timer dynamic tick setting.","Налаштування динамічного цокання системного таймера.");
            AddT("Отключить быстрый запуск","Disable Fast Startup","Вимкнути швидкий запуск"); AddT("Изменяет быстрый запуск Windows.","Changes Windows Fast Startup.","Змінює швидкий запуск Windows.");
            AddT("Отключить гибернацию","Disable Hibernation","Вимкнути гібернацію"); AddT("Управляет режимом гибернации Windows.","Controls Windows hibernation.","Керує режимом гібернації Windows.");
            AddT("Отключить отслеживание","Disable Location Tracking","Вимкнути відстеження місцезнаходження"); AddT("Настройка доступа к местоположению.","Location access setting.","Налаштування доступу до місцезнаходження.");
            AddT("Отключить подсказки","Disable Tips","Вимкнути підказки"); AddT("Убирает подсказки Windows с экрана блокировки.","Removes Windows tips from the lock screen.","Прибирає підказки Windows з екрана блокування.");
            AddT("Отключить ускорение мыши","Disable Mouse Acceleration","Вимкнути прискорення миші"); AddT("Изменяет ускорение указателя мыши.","Changes mouse pointer acceleration.","Змінює прискорення вказівника миші.");
            AddT("Отключить WiFi Sense","Disable WiFi Sense","Вимкнути WiFi Sense"); AddT("Управляет функцией общего доступа Wi-Fi.","Controls Wi-Fi sharing.","Керує спільним доступом до Wi-Fi.");
            AddT("Завершить задачу в меню","End task in menu","Завершити завдання в меню"); AddT("Добавляет завершение задачи в контекстное меню.","Adds End task to the context menu.","Додає завершення завдання до контекстного меню.");
            AddT("Игровой режим","Game Mode","Ігровий режим"); AddT("Включает игровой режим Windows.","Enables Windows Game Mode.","Вмикає ігровий режим Windows.");
            AddT("Включить HAGS","Enable HAGS","Увімкнути HAGS"); AddT("Включает аппаратное ускорение GPU.","Enables GPU hardware scheduling.","Вмикає апаратне планування GPU.");
            AddT("Оптимизация оконных игр","Windowed Game Optimization","Оптимізація ігор у вікні"); AddT("Включает системную оптимизацию игр DirectX 10/11 в окне и без рамки. После изменения перезапусти игру.","Enables Windows optimizations for windowed and borderless DirectX 10/11 games. Restart the game after changing this.","Вмикає системну оптимізацію ігор DirectX 10/11 у вікні та без рамки. Після зміни перезапустіть гру.");
            AddT("Скрыть виджеты","Hide Widgets","Приховати віджети"); AddT("Скрывает кнопку виджетов на панели задач.","Hides the Widgets button on the taskbar.","Приховує кнопку віджетів на панелі завдань.");
            AddT("Убрать задержку меню","Remove Menu Delay","Прибрати затримку меню"); AddT("Убирает задержку открытия меню.","Removes the menu opening delay.","Прибирає затримку відкриття меню.");
            AddT("Оптимизация сети","Network Optimization","Оптимізація мережі"); AddT("Оптимизирует настройки сети.","Optimizes network settings.","Оптимізує налаштування мережі.");
            AddT("Оптимизация NVIDIA","NVIDIA Optimization","Оптимізація NVIDIA"); AddT("Настраивает параметры видеокарты NVIDIA.","Optimizes NVIDIA graphics settings.","Оптимізує налаштування відеокарти NVIDIA.");
            AddT("Удалить игровые приложения","Remove Gaming Apps","Видалити ігрові програми"); AddT("Удаление предустановленных игр.","Removes preinstalled games.","Видаляє попередньо встановлені ігри.");
            AddT("Удалить интеграцию Bing","Remove Bing Integration","Видалити інтеграцію Bing"); AddT("Убирает Bing из поиска Windows.","Removes Bing from Windows Search.","Прибирає Bing з пошуку Windows.");
            AddT("Удалить OneDrive","Remove OneDrive","Видалити OneDrive"); AddT("Удаляет интеграцию OneDrive.","Removes OneDrive integration.","Видаляє інтеграцію OneDrive.");
            AddT("Старое контекстное меню","Old Context Menu","Старе контекстне меню"); AddT("Возвращает контекстное меню Windows 10.","Restores the Windows 10 context menu.","Повертає контекстне меню Windows 10.");
            AddT("PowerShell 7 по умолчанию","PowerShell 7 by default","PowerShell 7 за замовчуванням"); AddT("Устанавливает PowerShell 7 как оболочку по умолчанию.","Sets PowerShell 7 as the default shell.","Встановлює PowerShell 7 як оболонку за замовчуванням.");
            AddT("Службы в ручной режим","Set services to Manual","Служби в ручний режим"); AddT("Переводит выбранные службы в ручной запуск.","Sets selected services to manual startup.","Переводить вибрані служби в ручний режим запуску.");
            AddT("Время UTC","UTC Time","Час UTC"); AddT("Устанавливает отображение времени в UTC.","Displays time in UTC.","Відображає час у форматі UTC.");
            AddT("Приоритет процессов","Process Priority","Пріоритет процесів"); AddT("Настраивает приоритет процессов Win32.","Adjusts Win32 process priority.","Налаштовує пріоритет процесів Win32.");
            AddT("Показывать секунды","Show Seconds","Показувати секунди"); AddT("Показывает секунды рядом с часами панели задач.","Shows seconds next to the taskbar clock.","Показує секунди поруч із годинником панелі завдань.");
            AddT("Скоро","Coming soon","Незабаром"); AddT("Поиск твиков","Search tweaks","Пошук твиків"); AddT("Подтверждение","Confirm","Підтвердження"); AddT("Применить","Apply","Застосувати"); AddT("Отмена","Cancel","Скасувати"); AddT("Понятно","Got it","Зрозуміло"); AddT("Включить","Enable","Увімкнути"); AddT("Отключить","Disable","Вимкнути"); AddT("Включить твик","Enable tweak","Увімкнути твік"); AddT("Отключить твик","Disable tweak","Вимкнути твік"); AddT("Включено","Enabled","Увімкнено"); AddT("Выключено","Disabled","Вимкнено"); AddT("Не удалось применить настройку.","Could not apply the setting.","Не вдалося застосувати налаштування.");
            AddT("Добро пожаловать","Welcome","Ласкаво просимо"); AddT("Активный план питания","Active power plan","Активний план живлення"); AddT("Процессор","Processor","Процесор"); AddT("логических ядер","logical cores","логічних ядер");
            AddT("Создать точку восстановления","Create restore point","Створити точку відновлення"); AddT("Создаёт точку восстановления Windows перед настройками.","Creates a Windows restore point before changes.","Створює точку відновлення Windows перед змінами.");
            AddT("Disk Cleaner","Disk Cleaner","Очищення диска"); AddT("Освободи место, удалив временные файлы.","Free up space by removing temporary files.","Звільніть місце, видаливши тимчасові файли."); AddT("Clean Now","Clean Now","Очистити зараз"); AddT("Storage Sense","Storage Sense","Контроль пам’яті"); AddT("Автоматически освобождает место от ненужных файлов.","Automatically frees space by removing files you don't need.","Автоматично звільняє місце, видаляючи непотрібні файли."); AddT("System Information","System Information","Відомості про систему"); AddT("Посмотреть сведения о системе.","View detailed information about your system.","Переглянути відомості про систему."); AddT("View Info","View Info","Переглянути"); AddT("Fast Startup","Fast Startup","Швидкий запуск"); AddT("Настройка быстрого запуска Windows.","Improve boot times by optimizing startup settings.","Налаштування швидкого запуску Windows."); AddT("Settings","Settings","Налаштування"); AddT("Power Plan","Power Plan","План живлення"); AddT("Choose how Windows manages power and performance.","Choose how Windows manages power and performance.","Виберіть, як Windows керує живленням і продуктивністю."); AddT("Apply","Apply","Застосувати"); AddT("Windows Updates","Windows Updates","Оновлення Windows"); AddT("Control how Windows handles automatic updates.","Control how Windows handles automatic updates.","Керуйте автоматичними оновленнями Windows."); AddT("Open","Open","Відкрити"); AddT("Graphics Driver","Graphics Driver","Графічний драйвер"); AddT("Перезапусти видеодрайвер сочетанием Win + Ctrl + Shift + B.","Restart your graphics driver with Win + Ctrl + Shift + B.","Перезапустіть графічний драйвер клавішами Win + Ctrl + Shift + B."); AddT("Restart","Restart","Перезапустити"); AddT("Flush DNS Cache","Flush DNS Cache","Очистити кеш DNS"); AddT("Исправляет некоторые проблемы соединения очисткой DNS-кэша.","Fix connection issues by clearing the DNS resolver cache.","Виправляє деякі проблеми з’єднання очищенням кешу DNS."); AddT("Flush","Flush","Очистити"); AddT("Restart Audio Service","Restart Audio Service","Перезапустити аудіослужбу"); AddT("Перезапускает Windows Audio.","Fix sound issues by restarting Windows Audio.","Перезапускає Windows Audio."); AddT("Network Reset","Network Reset","Скидання мережі"); AddT("Сброс сетевых параметров Windows.","Reset your network stack to fix connectivity problems.","Скидає мережеві параметри Windows.");
            AddT("Выполнить","Run","Виконати"); AddT("Откройте Windows Settings для изменения параметра.","Open Windows Settings to change this option.","Відкрийте Параметри Windows, щоб змінити це налаштування."); AddT("Активный адаптер","Active adapter","Активний адаптер"); AddT("Активный Ethernet/Wi-Fi адаптер не найден.","No active Ethernet/Wi-Fi adapter found.","Активний адаптер Ethernet/Wi-Fi не знайдено."); AddT("Автоматически (DHCP)","Automatic (DHCP)","Автоматично (DHCP)"); AddT("Вернуть DNS от роутера/провайдера","Use router/ISP DNS","Використовувати DNS роутера/провайдера"); AddT("Внешний вид","Appearance","Зовнішній вигляд"); AddT("Выбери цвет акцента приложения.","Choose the app accent color.","Виберіть колір акценту програми."); AddT("Оранжевый","Orange","Помаранчевий"); AddT("Синий","Blue","Синій"); AddT("Фиолетовый","Purple","Фіолетовий"); AddT("Зелёный","Green","Зелений"); AddT("Профиль","Profile","Профіль"); AddT("Тема приложения: ","App theme: ","Тема програми: "); AddT("Имя Windows не меняется.","The Windows account name is not changed.","Ім’я облікового запису Windows не змінюється."); AddT("О программе","About","Про програму");
            AddT("Balanced","Balanced","Збалансований"); AddT("High performance","High Performance","Висока продуктивність"); AddT("Power saver","Power Saver","Економія енергії"); AddT("Ultimate Performance","Ultimate Performance","Максимальна продуктивність"); AddT("Активирован план","Plan activated","План активовано"); AddT("Требуется перезапуск","Restart required","Потрібен перезапуск"); AddT("Ошибка","Error","Помилка"); AddT("DNS-кэш очищен.","DNS cache flushed.","Кеш DNS очищено."); AddT("Удалено временных файлов: ","Temporary files removed: ","Тимчасових файлів видалено: "); AddT("Этот раздел Premium пока не подключён.","This Premium section is not available yet.","Цей розділ Premium ще недоступний."); AddT("Твик ещё не подключён","This tweak is not available yet","Цей твік ще недоступний"); AddT("Действие пока не подключено.","This action is not connected yet.","Цю дію ще не підключено."); AddT("Отключение защиты Windows в эту сборку не включено.","Disabling Windows protection is not included in this build.","Вимкнення захисту Windows не входить до цієї збірки."); AddT("Изменение загрузочной конфигурации пока не подключено.","Boot configuration changes are not connected yet.","Зміни конфігурації завантаження ще не підключені."); AddT("Не подключено","Not connected","Не підключено"); AddT("Готово","Ready","Готово"); AddT("Подключено функций","Features connected","Підключено функцій"); AddT("Открыть настройки","Open Settings","Відкрити параметри"); AddT("Открыть NVIDIA Control Panel","Open NVIDIA Control Panel","Відкрити NVIDIA Control Panel"); AddT("Открыть приложения Windows","Open Windows Apps","Відкрити програми Windows"); AddT("Открыть настройки терминала","Open Terminal settings","Відкрити параметри термінала"); AddT("Открыть службы Windows","Open Windows Services","Відкрити служби Windows"); AddT("Открыть настройки даты и времени","Open Date & Time settings","Відкрити параметри дати й часу"); AddT("Открыть диспетчер задач","Open Task Manager","Відкрити диспетчер завдань"); AddT("Ошибка запуска","Startup error","Помилка запуску");
            AddT("System Cleanup","System Cleanup","Очищення системи"); AddT("Последняя очистка: ещё не выполнялась","Last cleaned: not yet","Останнє очищення: ще не виконувалося"); AddT("Clean Temporary Files","Clean Temporary Files","Очистити тимчасові файли"); AddT("Удаляет пользовательские временные файлы.","Removes user temporary files.","Видаляє тимчасові файли користувача."); AddT("Clean Prefetch Files","Clean Prefetch Files","Очистити файли Prefetch"); AddT("Удаляет файлы Prefetch Windows.","Removes Windows Prefetch files.","Видаляє файли Prefetch Windows."); AddT("Empty Recycle Bin (Dangerous)","Empty Recycle Bin (Dangerous)","Очистити кошик (небезпечно)"); AddT("Безвозвратно очищает Корзину.","Permanently empties the Recycle Bin.","Назавжди очищає кошик."); AddT("Clean Windows Update Cache","Clean Windows Update Cache","Очистити кеш Windows Update"); AddT("Удаляет загруженные файлы обновлений.","Removes downloaded update files.","Видаляє завантажені файли оновлень."); AddT("Clear Thumbnail Cache","Clear Thumbnail Cache","Очистити кеш ескізів"); AddT("Удаляет кэш миниатюр Проводника.","Removes File Explorer thumbnail cache.","Видаляє кеш ескізів Провідника."); AddT("Clean Selected","Clean Selected","Очистити вибране");
        }
        // Entries below label the difference between a real local tweak and a shortcut to Windows Settings.
        void AddStateTranslations()
        {
            AddT("Работает автоматически","Works automatically","Працює автоматично"); AddT("Открывает страницу настроек","Opens a settings page","Відкриває сторінку параметрів"); AddT("Готовое действие","Action available","Дія доступна"); AddT("Открыто","Opened","Відкрито"); AddT("Функция недоступна на этой версии Windows.","This feature is unavailable on this Windows version.","Ця функція недоступна у цій версії Windows."); AddT("Нужна Windows 11.","Requires Windows 11.","Потрібна Windows 11."); AddT("Параметр записан в Windows. Перезапусти Проводник, чтобы увидеть изменение.","The setting was saved. Restart File Explorer to see the change.","Параметр збережено. Перезапустіть Провідник, щоб побачити зміни."); AddT("Настройка записана. Перезагрузи компьютер, чтобы применить её.","The setting was saved. Restart your PC to apply it.","Параметр збережено. Перезавантажте комп’ютер, щоб застосувати його."); AddT("Перезапусти игру, чтобы применить изменение.","Restart the game to apply the change.","Перезапустіть гру, щоб застосувати зміну."); AddT("Готовые переключатели","Working toggles","Працюючі перемикачі"); AddT("Готовые действия","Ready actions","Готові дії"); AddT("Ссылки на настройки","Settings shortcuts","Посилання на параметри"); AddT("Недоступно","Unavailable","Недоступно"); AddT("Открывает системные настройки; изменение нужно завершить там.","Opens Windows Settings; finish the change there.","Відкриває Параметри Windows; завершіть зміну там."); AddT("Открывает список установленных приложений. Удаление выполняется вручную.","Opens installed apps. Uninstall them manually there.","Відкриває список установлених програм. Видаліть їх вручну там."); AddT("Открывает NVIDIA Control Panel. Сам профиль видеокарты не меняет.","Opens NVIDIA Control Panel. It does not change GPU settings.","Відкриває NVIDIA Control Panel. Параметри відеокарти не змінює."); AddT("NVIDIA Control Panel на этом компьютере не найдена.","NVIDIA Control Panel was not found on this PC.","NVIDIA Control Panel не знайдена на цьому комп’ютері."); AddT("Открывает Диспетчер задач; приоритет нужно выбрать вручную.","Opens Task Manager; choose a process priority manually.","Відкриває Диспетчер завдань; виберіть пріоритет вручну."); AddT("Открывает службы Windows; режим запуска нужно менять вручную.","Opens Windows Services; change startup type manually.","Відкриває служби Windows; змініть тип запуску вручну."); AddT("Удаление OneDrive запущено. Дождись завершения деинсталлятора.","OneDrive removal started. Wait for the uninstaller to finish.","Видалення OneDrive запущено. Дочекайтеся завершення деінсталятора."); AddT("Удалить OneDrive с этого компьютера? Файлы в облаке не удаляются.","Uninstall OneDrive from this PC? Cloud files will not be deleted.","Видалити OneDrive з цього комп’ютера? Файли у хмарі не видаляються."); AddT("Установщик OneDrive не найден.","The OneDrive uninstaller was not found.","Програму видалення OneDrive не знайдено.");
        }
        void AddT(string ru,string en,string uk){translations[ru]=new[]{en,ru,uk};}
        string T(string value){string[] choices;if(language=="RU")return value;if(translations.TryGetValue(value,out choices))return choices[language=="EN"?0:2];return value;}

        void BuildShell()
        {
            InstallModernChecks();
            InstallModernInputs();
            shell.Background=Bg;
            shell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(50) }); shell.RowDefinitions.Add(new RowDefinition());
            shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(215) }); shell.ColumnDefinitions.Add(new ColumnDefinition());
            var topbar = new DockPanel { Background = Side, LastChildFill = true };
            var topFrame=new Border{Background=Side,BorderBrush=Line,BorderThickness=new Thickness(0,0,0,1),Child=topbar};
            Grid.SetRow(topFrame,0); Grid.SetColumnSpan(topFrame,2); shell.Children.Add(topFrame);
            var close = TopButton("×"); close.Click += (s,e)=>Close(); DockPanel.SetDock(close,Dock.Right); topbar.Children.Add(close);
            var max = TopButton("□"); max.Click += (s,e)=>{WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;}; DockPanel.SetDock(max,Dock.Right); topbar.Children.Add(max);
            var min = TopButton("—"); min.Click += (s,e)=>WindowState=WindowState.Minimized; DockPanel.SetDock(min,Dock.Right); topbar.Children.Add(min);
            languageButton=CreateLanguageButton();UpdateLanguageButton();DockPanel.SetDock(languageButton,Dock.Right);topbar.Children.Add(languageButton);
            var titleDrag = new StackPanel { Orientation=Orientation.Horizontal, VerticalAlignment=VerticalAlignment.Center, Margin=new Thickness(20,0,0,0) };
            titleDrag.Children.Add(CreateBrandMark());
            titleDrag.Children.Add(new TextBlock { Text="RAIZKIN OPTIMIZER", FontWeight=FontWeights.SemiBold, VerticalAlignment=VerticalAlignment.Center, FontSize=13 });
            var free = new Border { Background=CardBg, BorderBrush=Line, BorderThickness=new Thickness(1), CornerRadius=new CornerRadius(12), Padding=new Thickness(10,4,10,4), Margin=new Thickness(12,0,0,0), Child=new TextBlock{Text="DESKTOP",Foreground=Muted,FontSize=10,FontWeight=FontWeights.SemiBold} }; titleDrag.Children.Add(free);
            titleDrag.MouseLeftButtonDown += (s,e)=>{if(e.ClickCount==2)WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;else DragMove();}; topbar.Children.Add(titleDrag);
            var sidebar = new DockPanel { Background = Side, Margin = new Thickness(0), LastChildFill=true }; Grid.SetColumn(sidebar, 0); Grid.SetRow(sidebar,1); shell.Children.Add(sidebar);
            var nav = new StackPanel{Margin=new Thickness(0,2,0,0)}; sidebar.Children.Add(nav);
            string[][] links = { new[]{"⌂", "Панель"}, new[]{"⚒", "Твики"}, new[]{"▣", "Производительность"}, new[]{"⬡", "Утилиты"}, new[]{"♧", "Очистка"}, new[]{"▱", "Точки восстановления"}, new[]{"▤", "DNS-менеджер"}, new[]{"⚙", "Настройки"} };
            foreach (var item in links)
            {
                var name = item[1]; var row = new StackPanel { Orientation=Orientation.Horizontal, VerticalAlignment=VerticalAlignment.Center };
                var navIcon=IconPath(name,Muted,19);navIcon.Margin=new Thickness(0,0,12,0);row.Children.Add(navIcon);navIcons[name]=navIcon;
                var navText=new TextBlock { Text=T(name), FontSize=13, Foreground=Muted, VerticalAlignment=VerticalAlignment.Center, TextWrapping=TextWrapping.Wrap };row.Children.Add(navText);navLabels[name]=navText;
                if(name=="Утилиты"){newBadgeLabel=new TextBlock{Text=T("Новое"),FontSize=10,Foreground=Bg};row.Children.Add(new Border { Background=Accent, CornerRadius=new CornerRadius(10), Padding=new Thickness(7,2,7,2), Margin=new Thickness(7,0,0,0), Child=newBadgeLabel });}
                var button = new Button { Content = row, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(14, 12, 8, 12), Margin = new Thickness(10, 2, 10, 2), Background = Brushes.Transparent, Foreground = Muted, BorderThickness = new Thickness(0), FontSize = 14 };
                button.FocusVisualStyle=null;ApplyRoundedButton(button,8);
                if(!name.Contains("Premium"))navButtons[name]=button;
                button.Click += delegate { if (name.Contains("Premium")) Message("Этот раздел Premium пока не подключён."); else ShowPage(name); }; nav.Children.Add(button);
            }
            var profile = new StackPanel();
            profile.Children.Add(new TextBlock{Text="RAIZKIN",Foreground=Text,FontWeight=FontWeights.SemiBold,FontSize=12});
            profileSubtitle=new TextBlock{Text=T("Локальная версия"),Foreground=Muted,FontSize=11,Margin=new Thickness(0,3,0,0)};profile.Children.Add(profileSubtitle);
            var profileCard=new Border{Background=CardBg,BorderBrush=Line,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(12),Padding=new Thickness(12),Margin=new Thickness(12,0,12,16),Child=profile};
            DockPanel.SetDock(profileCard,Dock.Bottom); sidebar.Children.Add(profileCard);
            sidebar.Children.Remove(nav);sidebar.Children.Add(nav);
            var right = new Grid(); right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); right.RowDefinitions.Add(new RowDefinition()); right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); Grid.SetColumn(right, 1); shell.Children.Add(right);
            Grid.SetRow(right,1);
            var top = new DockPanel { Margin = new Thickness(30, 20, 30, 15) }; pageTitle.FontSize = 28; pageTitle.FontWeight = FontWeights.SemiBold; top.Children.Add(pageTitle); Grid.SetRow(top, 0); right.Children.Add(top);
            pageScroller = new SmoothScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = content, Margin = new Thickness(30, 0, 24, 0) };ApplyScrollbarTheme(pageScroller);Grid.SetRow(pageScroller, 1); right.Children.Add(pageScroller);
            status.Text = ""; status.Foreground = Muted; status.Margin = new Thickness(30, 6, 30, 9); Grid.SetRow(status, 2); right.Children.Add(status);
            Content = shell;
        }

        Button TopButton(string text){var b=new Button{Content=text,Width=42,Height=50,Background=Brushes.Transparent,Foreground=Muted,BorderThickness=new Thickness(0),FontSize=15,Padding=new Thickness(0),FocusVisualStyle=null};ApplyRoundedButton(b,7);b.MouseEnter+=(s,e)=>b.Background=B("#303744");b.MouseLeave+=(s,e)=>b.Background=Brushes.Transparent;return b;}

        void SetLanguage(string code)
        {
            language=code;
            try{RegStringSet(@"Software\NorthstarOptimizer\Preferences","Language",code);}catch{}
            UpdateLanguageButton();if(profileSubtitle!=null)profileSubtitle.Text=T("Локальная версия");
            if(newBadgeLabel!=null)newBadgeLabel.Text=T("Новое");
            foreach(var label in navLabels)label.Value.Text=T(label.Key);ShowPage(currentPage);
        }
        void ApplyScrollbarTheme(ScrollViewer viewer)
        {
            string markup=@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type ScrollBar}'><Setter Property='Width' Value='8'/><Setter Property='Background' Value='#15181E'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='{x:Type ScrollBar}'><Grid Width='8' Background='#15181E'><Track x:Name='PART_Track' IsDirectionReversed='True'><Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Focusable='False' Opacity='0'/></Track.DecreaseRepeatButton><Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='{x:Type Thumb}'><Border x:Name='ThumbBorder' Background='#46505E' CornerRadius='4' Margin='1'/><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='ThumbBorder' Property='Background' Value='#687587'/></Trigger><Trigger Property='IsDragging' Value='True'><Setter TargetName='ThumbBorder' Property='Background' Value='#C7472D'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Thumb.Template></Thumb></Track.Thumb><Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Focusable='False' Opacity='0'/></Track.IncreaseRepeatButton></Track></Grid></ControlTemplate></Setter.Value></Setter></Style>";
            viewer.Resources.Add(typeof(ScrollBar),(Style)XamlReader.Parse(markup));
        }

        void BuildTweaks()
        {
            tweaks.Add(new Tweak { Name="Отключить запись Xbox Game Bar", Description="Выключает запись игровых клипов для текущего пользователя.", Category="Игры", Ready=true, Read=()=>RegInt(gameDvr,"AppCaptureEnabled",1)==0, Write=v=>{ RegSet(gameDvr,"AppCaptureEnabled",v?0:1); RegSet(gameConfig,"GameDVR_Enabled",v?0:1); } });
            tweaks.Add(new Tweak { Name="Удалить Xbox Game Bar", Description="Удаляет Xbox Game Bar для текущего пользователя. Для установки открой Microsoft Store.", Category="Игры" });
            tweaks.Add(new Tweak { Name="Установить Xbox Game Bar", Description="Открывает страницу Xbox Game Bar в Microsoft Store.", Category="Игры" });
            ConfigureActionTweak("Удалить Xbox Game Bar","Удалить","Удаляет Xbox Game Bar для текущего пользователя. Для установки открой Microsoft Store.",RemoveXboxGameBar,false);
            ConfigureActionTweak("Установить Xbox Game Bar","Открыть Microsoft Store","Открывает страницу Xbox Game Bar в Microsoft Store.",()=>OpenSettings("ms-windows-store://pdp/?ProductId=9NZKPSTSNW4P"));
            tweaks.Add(new Tweak { Name="Тёмная тема Windows", Description="Переключает тему приложений Windows между тёмной и светлой.", Category="Внешний вид", Ready=true, Read=()=>RegInt(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1)==0&&RegInt(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","SystemUsesLightTheme",1)==0, Write=v=>{RegSet(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",v?0:1);RegSet(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","SystemUsesLightTheme",v?0:1);BroadcastSettingChange("ImmersiveColorSet");} });
            tweaks.Add(new Tweak { Name="Панель задач слева", Description="Выравнивает значки панели задач влево (Windows 11).", Category="Внешний вид", Ready=true, RequiresExplorerRestart=true, Read=()=>RegInt(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced","TaskbarAl",1)==0, Write=v=>RegSet(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced","TaskbarAl",v?0:1) });
            tweaks.Add(new Tweak { Name="24-часовой формат", Description="Показывает время в формате 24 часа для текущего пользователя.", Category="Общее", Ready=true, Read=()=>Is24HourTime(), Write=v=>SetClockFormat(v) });
            foreach (var x in new[]{
                new[]{"Максимальная производительность","Включает план Ultimate Performance Windows.","Производительность"},
                new[]{"Подробный BSOD","Показывает дополнительную информацию на синем экране.","Общее"},
                new[]{"Отключить фоновые приложения Store","Запрещает приложениям Store работать в фоне.","Приватность"},
                new[]{"Отключить Copilot","Отключает Microsoft Copilot в Windows.","Приватность"},
                new[]{"Отключить быстрый запуск","Изменяет быстрый запуск Windows.","Производительность"},
                new[]{"Отключить гибернацию","Управляет режимом гибернации Windows.","Производительность"},
                new[]{"Отключить отслеживание","Настройка доступа к местоположению.","Приватность"},
                new[]{"Отключить подсказки","Убирает подсказки Windows с экрана блокировки.","Приватность"},
                new[]{"Отключить ускорение мыши","Изменяет ускорение указателя мыши.","Игры"},
                new[]{"Отключить WiFi Sense","Управляет функцией общего доступа Wi-Fi.","Сеть"},
                new[]{"Завершить задачу в меню","Добавляет завершение задачи в контекстное меню.","Внешний вид"},
                new[]{"Игровой режим","Включает игровой режим Windows.","Игры"},
                new[]{"Включить HAGS","Включает аппаратное ускорение GPU.","Видеокарта"},
                new[]{"Оптимизация оконных игр","Включает системную оптимизацию игр DirectX 10/11 в окне и без рамки. После изменения перезапусти игру.","Игры"},
                new[]{"Скрыть виджеты","Скрывает кнопку виджетов на панели задач.","Внешний вид"},
                new[]{"Убрать задержку меню","Убирает задержку открытия меню.","Внешний вид"},
                new[]{"Оптимизация сети","Оптимизирует настройки сети.","Сеть"},
                new[]{"Оптимизация NVIDIA","Настраивает параметры видеокарты NVIDIA.","Видеокарта"},
                new[]{"Удалить игровые приложения","Удаление предустановленных игр.","Игры"},
                new[]{"Удалить интеграцию Bing","Убирает Bing из поиска Windows.","Приватность"},
                new[]{"Удалить OneDrive","Удаляет интеграцию OneDrive.","Общее"},
                new[]{"Старое контекстное меню","Возвращает контекстное меню Windows 10.","Внешний вид"},
                new[]{"PowerShell 7 по умолчанию","Устанавливает PowerShell 7 как оболочку по умолчанию.","Общее"},
                new[]{"Службы в ручной режим","Переводит выбранные службы в ручной запуск.","Производительность"},
                new[]{"Время UTC","Устанавливает отображение времени в UTC.","Общее"},
                new[]{"Приоритет процессов","Настраивает приоритет процессов Win32.","Производительность"},
                new[]{"Показывать секунды","Показывает секунды рядом с часами панели задач.","Внешний вид"}
            }) tweaks.Add(new Tweak { Name=x[0], Description=x[1], Category=x[2], Ready=false });

            ConfigureTweak("Максимальная производительность",()=>IsUltimatePlanActive(),v=>ActivatePowerPlan(v?"Ultimate Performance":"Balanced"));
            ConfigureTweak("Подробный BSOD",()=>MachineInt(@"SYSTEM\CurrentControlSet\Control\CrashControl","DisplayParameters",0)!=0,v=>SetMachineInt(@"SYSTEM\CurrentControlSet\Control\CrashControl","DisplayParameters",v?1:0));
            ConfigureTweak("Отключить фоновые приложения Store",()=>RegInt(@"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications","GlobalUserDisabled",0)!=0,v=>RegSet(@"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications","GlobalUserDisabled",v?1:0));
            ConfigureTweak("Отключить Copilot",()=>RegInt(@"Software\Policies\Microsoft\Windows\WindowsCopilot","TurnOffWindowsCopilot",0)!=0,v=>RegSet(@"Software\Policies\Microsoft\Windows\WindowsCopilot","TurnOffWindowsCopilot",v?1:0));
            ConfigureTweak("Отключить быстрый запуск",()=>MachineInt(@"SYSTEM\CurrentControlSet\Control\Session Manager\Power","HiberbootEnabled",1)==0,v=>SetMachineInt(@"SYSTEM\CurrentControlSet\Control\Session Manager\Power","HiberbootEnabled",v?0:1),true);
            ConfigureTweak("Отключить гибернацию",()=>!File.Exists(Path.Combine(Environment.GetEnvironmentVariable("SystemDrive"),"hiberfil.sys")),v=>RunElevated("powercfg.exe",v?"/hibernate off":"/hibernate on"));
            ConfigureTweak("Отключить отслеживание",()=>String.Equals(RegString(@"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location","Value","Allow"),"Deny",StringComparison.OrdinalIgnoreCase),v=>RegStringSet(@"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location","Value",v?"Deny":"Allow"));
            ConfigureTweak("Отключить подсказки",()=>RegInt(@"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager","SoftLandingEnabled",1)==0,v=>{RegSet(@"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager","SoftLandingEnabled",v?0:1);RegSet(@"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager","SubscribedContent-338389Enabled",v?0:1);});
            ConfigureTweak("Отключить ускорение мыши",()=>RegString(@"Control Panel\Mouse","MouseSpeed","1")=="0",v=>{RegStringSet(@"Control Panel\Mouse","MouseSpeed",v?"0":"1");RegStringSet(@"Control Panel\Mouse","MouseThreshold1",v?"0":"6");RegStringSet(@"Control Panel\Mouse","MouseThreshold2",v?"0":"10");});
            ConfigureTweak("Отключить WiFi Sense",()=>MachineInt(@"SOFTWARE\Microsoft\WcmSvc\wifinetworkmanager\config","AutoConnectAllowedOEM",1)==0,v=>SetMachineInt(@"SOFTWARE\Microsoft\WcmSvc\wifinetworkmanager\config","AutoConnectAllowedOEM",v?0:1));
            ConfigureTweak("Завершить задачу в меню",()=>RegInt(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings","TaskbarEndTask",0)!=0,v=>RegSet(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings","TaskbarEndTask",v?1:0),false,true);
            ConfigureTweak("Игровой режим",()=>RegInt(@"Software\Microsoft\GameBar","AutoGameModeEnabled",0)!=0,v=>{RegSet(@"Software\Microsoft\GameBar","AutoGameModeEnabled",v?1:0);RegSet(@"Software\Microsoft\GameBar","AllowAutoGameMode",v?1:0);});
            ConfigureTweak("Включить HAGS",()=>MachineInt(@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers","HwSchMode",1)==2,v=>SetMachineInt(@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers","HwSchMode",v?2:1),true);
            ConfigureTweak("Скрыть виджеты",()=>RegInt(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced","TaskbarDa",1)==0,v=>RegSet(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced","TaskbarDa",v?0:1),false,true);
            ConfigureTweak("Убрать задержку меню",()=>RegString(@"Control Panel\Desktop","MenuShowDelay","400")=="0",v=>{RegStringSet(@"Control Panel\Desktop","MenuShowDelay",v?"0":"400");BroadcastSettingChange(@"Control Panel\Desktop");});
            ConfigureTweak("Удалить интеграцию Bing",()=>RegInt(@"Software\Microsoft\Windows\CurrentVersion\Search","BingSearchEnabled",1)==0,v=>RegSet(@"Software\Microsoft\Windows\CurrentVersion\Search","BingSearchEnabled",v?0:1));
            ConfigureTweak("Старое контекстное меню",()=>Registry.CurrentUser.OpenSubKey(@"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32")!=null,v=>{string key=@"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";if(v){using(var sub=Registry.CurrentUser.CreateSubKey(key+"\\InprocServer32")){sub.SetValue("","",RegistryValueKind.String);}}else Registry.CurrentUser.DeleteSubKeyTree(key,false);},false,true);
            ConfigureTweak("Показывать секунды",()=>RegInt(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced","ShowSecondsInSystemClock",0)!=0,v=>RegSet(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced","ShowSecondsInSystemClock",v?1:0),false,true);
            ConfigureTweak("Оптимизация оконных игр",()=>IsWindowedGameOptimizationEnabled(),v=>SetWindowedGameOptimization(v));
            var windowed=tweaks.FirstOrDefault(x=>x.Name=="Оптимизация оконных игр");if(windowed!=null)windowed.RestartNote="Перезапусти игру, чтобы применить изменение.";
            ConfigureActionTweak("Оптимизация сети","Открыть настройки", "Открывает системные настройки; изменение нужно завершить там.",()=>OpenSettings("ms-settings:network-status"));
            ConfigureActionTweak("Оптимизация NVIDIA","Открыть NVIDIA Control Panel", "Открывает NVIDIA Control Panel. Сам профиль видеокарты не меняет.",RunNvidiaControlPanel);
            ConfigureActionTweak("Удалить игровые приложения","Открыть приложения Windows", "Открывает список установленных приложений. Удаление выполняется вручную.",()=>OpenSettings("ms-settings:appsfeatures"));
            ConfigureActionTweak("Удалить OneDrive","Открыть приложения Windows", "Открывает список установленных приложений. Удаление выполняется вручную.",()=>OpenSettings("ms-settings:appsfeatures"));
            ConfigureActionTweak("PowerShell 7 по умолчанию","Открыть настройки терминала", "Открывает системные настройки; изменение нужно завершить там.",()=>{try{Process.Start("wt.exe","settings");}catch{OpenSettings("ms-settings:defaultapps");}});
            ConfigureActionTweak("Службы в ручной режим","Открыть службы Windows", "Открывает службы Windows; режим запуска нужно менять вручную.",()=>Process.Start("services.msc"));
            ConfigureActionTweak("Время UTC","Открыть настройки даты и времени", "Открывает системные настройки; изменение нужно завершить там.",()=>OpenSettings("ms-settings:dateandtime"));
            ConfigureActionTweak("Приоритет процессов","Открыть диспетчер задач", "Открывает Диспетчер задач; приоритет нужно выбрать вручную.",()=>Process.Start("taskmgr.exe"));
            if(String.IsNullOrEmpty(FindNvidiaControlPanel()))MarkActionUnavailable("Оптимизация NVIDIA","NVIDIA Control Panel на этом компьютере не найдена.");
            AddExtraTweaks();
            ImproveTweakDescriptions();
            MarkUnsupportedWindowsTweaks();
            tweaks.RemoveAll(x=>!(x.Ready&&x.Read!=null&&x.Write!=null)&&!(x.ActionAvailable&&x.RunAction!=null));
        }

        void ConfigureTweak(string name,Func<bool> read,Action<bool> write){ConfigureTweak(name,read,write,false,false);}
        void ConfigureTweak(string name,Func<bool> read,Action<bool> write,bool restart){ConfigureTweak(name,read,write,restart,false);}
        void ConfigureTweak(string name,Func<bool> read,Action<bool> write,bool restart,bool explorerRestart){var tweak=tweaks.FirstOrDefault(x=>x.Name==name);if(tweak!=null){tweak.Read=read;tweak.Write=write;tweak.Ready=true;tweak.RequiresRestart=restart;tweak.RequiresExplorerRestart=explorerRestart;tweak.UnavailableReason="";}}
        void ConfigureActionTweak(string name,string label,string description,Action action){ConfigureActionTweak(name,label,description,action,true);}
        void ConfigureActionTweak(string name,string label,string description,Action action,bool settingsShortcut){var tweak=tweaks.FirstOrDefault(x=>x.Name==name);if(tweak!=null){tweak.ActionAvailable=true;tweak.ActionIsShortcut=settingsShortcut;tweak.ActionLabel=label;tweak.RunAction=action;tweak.Description=description;tweak.UnavailableReason="";}}
        void MarkActionUnavailable(string name,string reason){var tweak=tweaks.FirstOrDefault(x=>x.Name==name);if(tweak!=null){tweak.ActionAvailable=false;tweak.RunAction=null;tweak.UnavailableReason=reason;}}
        void RemoveXboxGameBar()
        {
            string query=Run("powershell.exe","-NoProfile -NonInteractive -Command \"Get-AppxPackage -Name Microsoft.XboxGamingOverlay -ErrorAction Stop | Select-Object -ExpandProperty PackageFullName\"",true).Trim();
            if(String.IsNullOrEmpty(query)){Message("Xbox Game Bar не установлен для текущего пользователя.");return;}
            if(!Confirm("Удалить Xbox Game Bar для текущего пользователя? Запись и оверлей станут недоступны до повторной установки."))return;
            Run("powershell.exe","-NoProfile -NonInteractive -Command \"Get-AppxPackage -Name Microsoft.XboxGamingOverlay -ErrorAction Stop | Remove-AppxPackage -ErrorAction Stop; if (Get-AppxPackage -Name Microsoft.XboxGamingOverlay -ErrorAction Stop) { exit 1 }\"",true);
            status.Text=T("Xbox Game Bar удалён.");
        }
        void MarkUnsupportedWindowsTweaks()
        {
            int build=GetWindowsBuild();
            if(build<22000)foreach(string name in new[]{"Панель задач слева","Завершить задачу в меню","Скрыть виджеты","Старое контекстное меню","Оптимизация оконных игр"})MarkUnavailable(name,"Нужна Windows 11.");
            if(build<19041)MarkUnavailable("Включить HAGS","Функция недоступна на этой версии Windows.");
        }
        int GetWindowsBuild(){try{using(var key=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")){int build;if(key!=null&&Int32.TryParse(Convert.ToString(key.GetValue("CurrentBuildNumber","0")),out build))return build;}}catch{}return Environment.OSVersion.Version.Build;}
        void MarkUnavailable(string name,string reason){var tweak=tweaks.FirstOrDefault(x=>x.Name==name);if(tweak!=null){tweak.Ready=false;tweak.Read=null;tweak.Write=null;tweak.UnavailableReason=reason;}}
        string FindNvidiaControlPanel()
        {
            try{using(var key=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\nvcplui.exe")){if(key!=null){string path=Convert.ToString(key.GetValue(null,""));if(File.Exists(path))return path;}}}catch{}
            string pf=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),pf86=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            foreach(string path in new[]{Path.Combine(pf,@"NVIDIA Corporation\Control Panel Client\nvcplui.exe"),Path.Combine(pf86,@"NVIDIA Corporation\Control Panel Client\nvcplui.exe"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),"nvcplui.exe")})if(File.Exists(path))return path;
            try
            {
                string appId=Run("powershell.exe","-NoProfile -NonInteractive -Command \"Get-StartApps | Where-Object { $_.AppID -like 'NVIDIACorp.NVIDIAControlPanel_*!*' } | Select-Object -First 1 -ExpandProperty AppID\"",true).Trim();
                if(appId.StartsWith("NVIDIACorp.NVIDIAControlPanel_",StringComparison.OrdinalIgnoreCase))return @"shell:AppsFolder\"+appId;
            }catch{}
            return null;
        }
        void RunNvidiaControlPanel(){string path=FindNvidiaControlPanel();if(String.IsNullOrEmpty(path))throw new FileNotFoundException("NVIDIA Control Panel не найдена.");if(path.StartsWith(@"shell:AppsFolder\",StringComparison.OrdinalIgnoreCase))Process.Start("explorer.exe","\""+path+"\"");else Process.Start(path);}
        bool Is24HourTime(){string format=RegString(@"Control Panel\International","sShortTime",CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern);return format.IndexOf('H')>=0&&format.IndexOf("tt",StringComparison.OrdinalIgnoreCase)<0;}
        bool IsWindowedGameOptimizationEnabled(){string value=RegString(@"Software\Microsoft\DirectX\UserGpuPreferences","DirectXUserGlobalSettings","");return System.Text.RegularExpressions.Regex.IsMatch(value,@"(?:^|;)SwapEffectUpgradeEnable=1(?:;|$)",System.Text.RegularExpressions.RegexOptions.IgnoreCase);}
        void SetWindowedGameOptimization(bool enabled)
        {
            const string path=@"Software\Microsoft\DirectX\UserGpuPreferences",name="DirectXUserGlobalSettings";
            string current=RegString(path,name,"");var parts=current.Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries).Where(x=>!x.TrimStart().StartsWith("SwapEffectUpgradeEnable=",StringComparison.OrdinalIgnoreCase)).ToList();parts.Add("SwapEffectUpgradeEnable="+(enabled?"1":"0"));RegStringSet(path,name,String.Join(";",parts)+";");
        }
        void SetClockFormat(bool enabled)
        {
            const string intl=@"Control Panel\International", backupPath=@"Software\NorthstarOptimizer\Backups\Clock";
            using(var values=Registry.CurrentUser.CreateSubKey(intl))using(var backup=Registry.CurrentUser.CreateSubKey(backupPath))
            {
                if(enabled)
                {
                    if(backup.GetValue("sShortTime")==null)backup.SetValue("sShortTime",Convert.ToString(values.GetValue("sShortTime",CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern)),RegistryValueKind.String);
                    if(backup.GetValue("sTimeFormat")==null)backup.SetValue("sTimeFormat",Convert.ToString(values.GetValue("sTimeFormat",CultureInfo.CurrentCulture.DateTimeFormat.LongTimePattern)),RegistryValueKind.String);
                    values.SetValue("sShortTime","HH:mm",RegistryValueKind.String);values.SetValue("sTimeFormat","HH:mm:ss",RegistryValueKind.String);
                }
                else
                {
                    string shortTime=Convert.ToString(backup.GetValue("sShortTime",CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern));string timeFormat=Convert.ToString(backup.GetValue("sTimeFormat",CultureInfo.CurrentCulture.DateTimeFormat.LongTimePattern));
                    values.SetValue("sShortTime",shortTime,RegistryValueKind.String);values.SetValue("sTimeFormat",timeFormat,RegistryValueKind.String);backup.DeleteValue("sShortTime",false);backup.DeleteValue("sTimeFormat",false);
                }
            }
            BroadcastSettingChange("intl");
        }
        [DllImport("user32.dll",CharSet=CharSet.Auto)] static extern IntPtr SendMessageTimeout(IntPtr hWnd,uint msg,IntPtr wParam,string lParam,uint flags,uint timeout,out IntPtr result);
        void BroadcastSettingChange(string section){IntPtr result;SendMessageTimeout(new IntPtr(0xffff),0x1A,IntPtr.Zero,section,0x0002,1500,out result);}
        void OpenSettings(string uri){Process.Start(new ProcessStartInfo(uri){UseShellExecute=true});}

        void ShowPage(string page)
        {
            StopGamingMonitor();
            bool changed=currentPage!=page;
            currentPage = page; content.Children.Clear(); pageTitle.Text = T(page); pageTitle.Visibility = (page=="Панель"||page=="Твики"||page=="Утилиты"||page=="DNS-менеджер")?Visibility.Collapsed:Visibility.Visible;
            foreach(var entry in navButtons){bool active=entry.Key==page;entry.Value.Background=active?Line:Brushes.Transparent;entry.Value.BorderBrush=active?Accent:Brushes.Transparent;entry.Value.BorderThickness=new Thickness(active?3:0,0,0,0);navLabels[entry.Key].Foreground=active?Accent:Muted;navIcons[entry.Key].Stroke=active?Accent:Muted;}
            switch(page)
            {
                case "Панель": Dashboard(); break;
                case "Производительность": PerformancePage(); break;
                case "Твики": TweaksPage(); break;
                case "Утилиты": UtilitiesPage(); break;
                case "Очистка": CleanupPage(); break;
                case "Точки восстановления": RestorePage(); break;
                case "DNS-менеджер": DnsPage(); break;
                case "Настройки": SettingsPage(); break;
                default: Info("Раздел пока не подключён", "Функции этого раздела появятся в следующих версиях."); break;
            }
            if(changed){if(pageScroller!=null)pageScroller.ResetPosition();AnimatePage();}
        }

        void Dashboard()
        {
            HardwareDashboard();
        }

        void TweaksPage()
        {
            if(searchDelay==null)
            {
                searchHost=new Grid{Margin=new Thickness(0,0,0,12)};
                searchHint=new TextBlock{Foreground=Muted,FontSize=15,Margin=new Thickness(42,0,0,0),VerticalAlignment=VerticalAlignment.Center,IsHitTestVisible=false};
                searchHost.Children.Add(search);
                var searchIcon=IconPath("search",Muted,18);searchIcon.HorizontalAlignment=HorizontalAlignment.Left;searchIcon.Margin=new Thickness(15,0,0,0);
                searchHost.Children.Add(searchIcon);searchHost.Children.Add(searchHint);
                searchDelay=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(130)};
                searchDelay.Tick+=(s,e)=>{searchDelay.Stop();if(currentPage=="Твики"&&currentTweakGrid!=null){RenderTweakCards(currentTweakGrid);AnimateResults(currentTweakGrid);}};
                search.TextChanged+=(s,e)=>{searchHint.Visibility=String.IsNullOrEmpty(search.Text)?Visibility.Visible:Visibility.Collapsed;if(currentPage=="Твики"){searchDelay.Stop();searchDelay.Start();}};
            }
            search.Padding = new Thickness(42,11,15,11); search.VerticalContentAlignment=VerticalAlignment.Center; search.Background = CardBg; search.Foreground=Text; search.BorderBrush = Line; search.BorderThickness=new Thickness(1); search.FontSize=15; search.ToolTip = T("Поиск твиков");searchHint.Text=T("Поиск твиков");content.Children.Add(searchHost);
            var tabs = new WrapPanel { Margin = new Thickness(0,0,0,10) }; content.Children.Add(tabs);
            foreach(string c in categories) { var b=Button(T(c)); b.Padding=new Thickness(15,9,15,9); b.Margin=new Thickness(0,0,8,7); if(c==selectedCategory){b.Background=Accent;b.BorderBrush=Accent;} b.Click+=(s,e)=>{selectedCategory=c;ShowPage("Твики");}; tabs.Children.Add(b); }
            int connected=tweaks.Count(x=>x.Ready&&x.Read!=null&&x.Write!=null);int actions=tweaks.Count(x=>x.ActionAvailable&&!x.ActionIsShortcut);int helpers=tweaks.Count(x=>x.ActionAvailable&&x.ActionIsShortcut);
            var summary=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,12)};
            summary.Children.Add(new TextBlock{Text=T("Готовые переключатели")+": "+connected,Foreground=B("#37C979"),FontSize=12,Margin=new Thickness(2,0,18,0)});
            summary.Children.Add(new TextBlock{Text=T("Готовые действия")+": "+actions,Foreground=B("#37C979"),FontSize=12,Margin=new Thickness(0,0,18,0)});
            summary.Children.Add(new TextBlock{Text=T("Ссылки на настройки")+": "+helpers,Foreground=B("#3195FF"),FontSize=12,Margin=new Thickness(0,0,18,0)});
            content.Children.Add(summary);
            var grid=new UniformGrid{Columns=4};currentTweakGrid=grid;content.Children.Add(grid);
            grid.SizeChanged+=(s,e)=>{int columns=Math.Max(1,Math.Min(4,(int)(e.NewSize.Width/255)));if(grid.Columns!=columns)grid.Columns=columns;};
            RenderTweakCards(grid);
        }

        void RenderTweakCards(UniformGrid grid)
        {
            grid.Children.Clear();
            foreach(var t in tweaks.Where(x=>(selectedCategory=="Все"||x.Category==selectedCategory)&&(String.IsNullOrWhiteSpace(search.Text)||T(x.Name).IndexOf(search.Text,StringComparison.OrdinalIgnoreCase)>=0||T(x.Description).IndexOf(search.Text,StringComparison.OrdinalIgnoreCase)>=0)))
            {
                var card=Card();card.CornerRadius=new CornerRadius(13);card.Padding=new Thickness(18);card.Margin=new Thickness(0,0,12,12);card.MinHeight=208;
                var layout=new Grid();layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});layout.RowDefinitions.Add(new RowDefinition());
                var header=new DockPanel{LastChildFill=false};
                bool toggle=t.Ready&&t.Read!=null&&t.Write!=null;bool helper=t.ActionAvailable&&t.RunAction!=null;
                bool active=false;if(toggle)try{active=t.Read();}catch{continue;}
                var category=CategoryMark(t.Category);
                DockPanel.SetDock(category,Dock.Left);header.Children.Add(category);
                if(toggle)
                {
                    var state=new TextBlock{Text=T(active?"Твик включён":"Твик выключен"),FontSize=12,
                        Foreground=active?Text:Muted,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,7,0)};
                    var sw=MakeSwitch(t,active,state);
                    var control=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
                    control.Children.Add(state);control.Children.Add(sw);
                    DockPanel.SetDock(control,Dock.Right);header.Children.Add(control);
                }
                Grid.SetRow(header,0);layout.Children.Add(header);
                var name=new TextBlock{Text=T(t.Name),FontSize=15,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,0)};Grid.SetRow(name,1);layout.Children.Add(name);
                string cardDescription=T(t.Description);if(!t.Ready&&!helper&&!String.IsNullOrWhiteSpace(t.UnavailableReason))cardDescription+="\n"+T(t.UnavailableReason);
                var desc=new TextBlock{Text=cardDescription,Foreground=Muted,FontSize=13,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,0)};Grid.SetRow(desc,2);layout.Children.Add(desc);
                if(helper){var open=ButtonAction(t.ActionIsShortcut?"Открыть":t.ActionLabel,()=>{try{t.RunAction();if(t.ActionIsShortcut)status.Text=T("Открыто")+": "+T(t.Name);}catch(Exception ex){Message(T("Ошибка")+": "+ex.Message);}});open.Padding=new Thickness(9,5,9,5);open.FontSize=11;open.Margin=new Thickness(0);open.ToolTip=T(t.ActionLabel);DockPanel.SetDock(open,Dock.Right);header.Children.Add(open);}
                card.Child=layout;grid.Children.Add(card);
            }
        }

        Border MakeSwitch(Tweak t,bool active,TextBlock state)
        {
            var railBrush=new SolidColorBrush(active?Accent.Color:Line.Color);
            var rail=new Border{Width=48,Height=24,CornerRadius=new CornerRadius(12),Background=railBrush,Padding=new Thickness(2),Focusable=true,Cursor=System.Windows.Input.Cursors.Hand,ToolTip=t.Name,FocusVisualStyle=null};
            var move=new TranslateTransform(active?24:0,0);
            var dot=new System.Windows.Shapes.Ellipse{Width=20,Height=20,Fill=Brushes.White,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center,RenderTransform=move};rail.Child=dot;
            Action<bool> setVisual=delegate(bool value){
                Color from=railBrush.Color;Color to=value?Accent.Color:Line.Color;
                if(!SystemParameters.ClientAreaAnimation){railBrush.Color=to;move.X=value?24:0;return;}
                railBrush.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(from,to,TimeSpan.FromMilliseconds(180)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
                move.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(move.X,value?24:0,TimeSpan.FromMilliseconds(180)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
            };
            Action<bool> apply=delegate(bool value){
                if(ChangeTweak(t,value))
                {
                    active=t.Read();setVisual(active);
                    state.Text=T(active?"Твик включён":"Твик выключен");state.Foreground=active?Text:Muted;
                }
            };
            System.Windows.Automation.AutomationProperties.SetName(rail,T(t.Name));
            rail.ToolTip=T("Состояние твика в Windows");
            rail.MouseLeftButtonUp+=(s,e)=>{apply(!active);e.Handled=true;};
            rail.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Space||e.Key==System.Windows.Input.Key.Enter){apply(!active);e.Handled=true;}};
            return rail;
        }
        Color ColorOf(string value){return (Color)ColorConverter.ConvertFromString(value);}
        Border Badge(string label,string bg,string fg){return new Border{Background=new SolidColorBrush(ColorOf(bg)),CornerRadius=new CornerRadius(7),Padding=new Thickness(6,3,6,3),Margin=new Thickness(0,0,7,0),Child=new TextBlock{Text=label,Foreground=B(fg),FontSize=13,FontWeight=FontWeights.SemiBold}};}
        void SetActiveBadge(Border badge,bool active){if(badge==null)return;Color target=ColorOf(active?"#126B3A":"#392A22");var brush=badge.Background as SolidColorBrush;if(brush==null){badge.Background=new SolidColorBrush(target);}else{Color from=brush.Color;brush.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(from,target,TimeSpan.FromMilliseconds(150)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});}var label=badge.Child as TextBlock;if(label!=null){label.Text=active?"✓":"ϟ";label.Foreground=B(active?"#FFFFFF":"#FFC21A");}}

        bool ChangeTweak(Tweak t,bool value)
        {
            if(!Confirm(T(value?"Включить твик":"Отключить твик")+": «"+T(t.Name)+"»?"))return false;
            try { t.Write(value); bool actual=t.Read(); if(actual!=value)throw new InvalidOperationException("Windows не подтвердил изменение. Проверь права администратора и повтори."); string note=t.RequiresRestart?" · "+T("Настройка записана. Перезагрузи компьютер, чтобы применить её."):t.RequiresExplorerRestart?" · "+T("Параметр записан в Windows. Перезапусти Проводник, чтобы увидеть изменение."):!String.IsNullOrWhiteSpace(t.RestartNote)?" · "+T(t.RestartNote):""; status.Text=(value?"✓ "+T("Включено"):"○ "+T("Выключено"))+": "+T(t.Name)+note; status.Foreground=value?B("#37C979"):Muted; return true; }
            catch(Exception ex) { Message(T("Не удалось применить настройку.")+"\n\n"+ex.Message); return false; }
        }

        void UtilitiesPage()
        {
            UtilityRow("Очистка диска","Освободи место, удалив временные файлы.",ButtonAction("Очистить сейчас",CleanupTemp));
            UtilityRow("Контроль памяти","Автоматически освобождает место от ненужных файлов.",ButtonAction("Открыть",()=>OpenSettings("ms-settings:storagesense")));
            UtilityRow("Сведения о системе","Посмотреть сведения о системе.",ButtonAction("Просмотреть",()=>Message(Environment.MachineName+"\n"+Environment.OSVersion+"\n"+Environment.ProcessorCount+" "+T("Логические ядра"))));
            var fast=tweaks.FirstOrDefault(x=>x.Name=="Отключить быстрый запуск");
            if(fast!=null&&fast.Ready)UtilityRow("Быстрый запуск","Настройка быстрого запуска Windows.",UtilityToggle(fast,true));
            string[] planKeys={"Balanced","High performance","Power saver","Ultimate Performance"};var plans=new ComboBox{Width=220,Padding=new Thickness(8),Background=Bg,Foreground=Text,BorderBrush=Line}; foreach(string p in planKeys)plans.Items.Add(T(PowerPlanLabel(p))); plans.SelectedIndex=GetActivePlanIndex();
            var apply=ButtonAction("Применить",()=>{if(plans.SelectedIndex>=0)SetPowerPlan(planKeys[plans.SelectedIndex]);});var powerRight=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};powerRight.Children.Add(plans);powerRight.Children.Add(apply);UtilityRow("План питания","Выбери режим питания и производительности Windows.",powerRight);
            UtilityRow("Обновления Windows","Открывает параметры обновлений Windows.",ButtonAction("Открыть",()=>OpenSettings("ms-settings:windowsupdate")));
            UtilityRow("Параметры графики","Открывает параметры графики Windows.",ButtonAction("Открыть",()=>OpenSettings("ms-settings:display-advancedgraphics")));
            UtilityRow("Очистка кеша DNS","Исправляет некоторые проблемы соединения очисткой DNS-кэша.",ButtonAction("Очистить",()=>{Run("ipconfig.exe","/flushdns",true);status.Text=T("DNS-кэш очищен.");}));
            UtilityRow("Перезапуск звука","Перезапускает Windows Audio.",ButtonAction("Перезапустить",()=>{if(Confirm("Перезапустить службу Windows Audio?")){RunElevated("powershell.exe","-NoProfile -NonInteractive -Command \"try { Restart-Service -Name Audiosrv -Force -ErrorAction Stop; exit 0 } catch { exit 1 }\"");status.Text=T("Аудиослужба перезапущена.");}}));
            UtilityRow("Сброс сети","Открывает параметры сброса сети Windows.",ButtonAction("Открыть",()=>OpenSettings("ms-settings:network-advancedsettings")));
        }

        CheckBox UtilityToggle(Tweak tweak,bool inverse)
        {
            var check=new CheckBox{IsChecked=inverse?!tweak.Read():tweak.Read(),Foreground=Text,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8)};
            System.Windows.Automation.AutomationProperties.SetName(check,T(tweak.Name));AnimateCheck(check);
            check.Click+=(s,e)=>{
                bool desired=inverse?check.IsChecked!=true:check.IsChecked==true;
                ChangeTweak(tweak,desired);
                check.IsChecked=inverse?!tweak.Read():tweak.Read();
            };
            return check;
        }
        Button ButtonAction(string label,Action action){var b=Button(label);b.Background=Accent;b.BorderBrush=Accent;b.FontWeight=FontWeights.SemiBold;b.Margin=new Thickness(6,0,0,0);b.Click+=(s,e)=>{try{action();}catch(Exception ex){Message(T("Ошибка")+": "+ex.Message);}};return b;}
        void UtilityRow(string title,string description,FrameworkElement right){var card=Card();var grid=new Grid();grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});var copy=new StackPanel{VerticalAlignment=VerticalAlignment.Center};copy.Children.Add(new TextBlock{Text=T(title),FontSize=16,FontWeight=FontWeights.SemiBold});copy.Children.Add(new TextBlock{Text=T(description),Foreground=Muted,Margin=new Thickness(0,4,12,0),TextWrapping=TextWrapping.Wrap});grid.Children.Add(copy);Grid.SetColumn(right,1);right.VerticalAlignment=VerticalAlignment.Center;grid.Children.Add(right);card.Padding=new Thickness(16);card.MinHeight=62;card.Child=grid;content.Children.Add(card);}

        void RestorePage(){ Action("Создать точку восстановления", "Создаёт точку через Windows System Restore.", CreateRestorePoint); Action("Открыть восстановление системы", "Открывает системное окно восстановления.", ()=>Process.Start("rstrui.exe")); Info("Удаление точек", "Массовое удаление точек восстановления не добавлено."); }
        void CreateRestorePoint(){ if(!Confirm("Создать точку восстановления Windows?"))return; RunElevated("powershell.exe","-NoProfile -NonInteractive -Command \"try { Checkpoint-Computer -Description 'Raizkin Optimizer' -RestorePointType MODIFY_SETTINGS -ErrorAction Stop; exit 0 } catch { exit 1 }\""); Message("Windows завершила запрос на создание точки восстановления."); }

        void DnsPage()
        {
            var adapters=NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up && (n.NetworkInterfaceType==NetworkInterfaceType.Ethernet||n.NetworkInterfaceType==NetworkInterfaceType.Wireless80211)).ToList();
            Info("Активный адаптер", adapters.Count==0?"Активный Ethernet/Wi-Fi адаптер не найден.":adapters[0].Name);
            DnsAction("Cloudflare", "1.1.1.1 / 1.0.0.1", new[]{"1.1.1.1","1.0.0.1"}, adapters);
            DnsAction("Google", "8.8.8.8 / 8.8.4.4", new[]{"8.8.8.8","8.8.4.4"}, adapters);
            DnsAction("Quad9", "9.9.9.9 / 149.112.112.112", new[]{"9.9.9.9","149.112.112.112"}, adapters);
            DnsAction("Автоматически (DHCP)", "Вернуть DNS от роутера/провайдера", null, adapters);
        }
        void DnsAction(string name,string desc,string[] ips,List<NetworkInterface> adapters){Action(name,desc,()=>{if(adapters.Count==0){Message("Нет активного проводного или Wi-Fi адаптера.");return;}var nic=adapters[0];if(!Confirm("Изменить DNS адаптера «"+nic.Name+"»?"))return;string quoted="\""+nic.Name.Replace("\"","")+"\"";string args=ips==null?"interface ipv4 set dnsservers name="+quoted+" source=dhcp":"interface ipv4 set dnsservers name="+quoted+" static "+ips[0]+" primary";RunElevated("netsh.exe",args);if(ips!=null&&ips.Length>1)RunElevated("netsh.exe","interface ipv4 add dnsservers name="+quoted+" address="+ips[1]+" index=2");status.Text="DNS изменён для "+nic.Name;});}

        void SettingsPage()
        {
            ThemeSettings();
        }

        void SetPowerPlan(string plan)
        {
            if(!Confirm(T("Применить план")+" «"+T(PowerPlanLabel(plan))+"»?"))return;
            ActivatePowerPlan(plan);
        }
        void ActivatePowerPlan(string plan)
        {
            string[] ids={"381b4222-f694-41f0-9685-ff5bb260df2e","8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c","a1841308-3541-4fab-bc81-f71556f20b4a",Ultimate};
            int index=Array.IndexOf(new[]{"Balanced","High performance","Power saver","Ultimate Performance"},plan);
            if(index<0)throw new ArgumentException("Unknown power plan.");
            string id=ids[index],schemes=Run("powercfg.exe","/list",true);
            if(id==Ultimate)
            {
                id=FindUltimatePlanGuid(schemes);
                if(String.IsNullOrEmpty(id))
                {
                    id=Guid.NewGuid().ToString();
                    RunElevated("powercfg.exe","/duplicatescheme "+Ultimate+" "+id);
                    if(Run("powercfg.exe","/list",true).IndexOf(id,StringComparison.OrdinalIgnoreCase)<0)throw new InvalidOperationException("План Ultimate Performance не найден после создания.");
                }
                RegStringSet(@"Software\NorthstarOptimizer\Power","UltimateGuid",id);
            }
            else if(schemes.IndexOf(id,StringComparison.OrdinalIgnoreCase)<0)
            {
                throw new InvalidOperationException(T("План отсутствует в списке Windows"));
            }
            RunElevated("powercfg.exe","/setactive "+id); status.Text=T("Активирован план")+": "+T(PowerPlanLabel(plan));
        }

        string FindUltimatePlanGuid(string listing)
        {
            string saved=RegString(@"Software\NorthstarOptimizer\Power","UltimateGuid","");
            Guid parsed;
            if(Guid.TryParse(saved,out parsed)&&listing.IndexOf(parsed.ToString(),StringComparison.OrdinalIgnoreCase)>=0)return parsed.ToString();
            foreach(string line in listing.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries))
            {
                if(line.IndexOf(Ultimate,StringComparison.OrdinalIgnoreCase)>=0||line.IndexOf("Ultimate Performance",StringComparison.OrdinalIgnoreCase)>=0||line.IndexOf("Максимальная производительность",StringComparison.OrdinalIgnoreCase)>=0||line.IndexOf("Максимальна продуктивність",StringComparison.OrdinalIgnoreCase)>=0)
                {
                    var match=System.Text.RegularExpressions.Regex.Match(line,"[0-9a-fA-F]{8}-(?:[0-9a-fA-F]{4}-){3}[0-9a-fA-F]{12}");
                    if(match.Success)return match.Value;
                }
            }
            return null;
        }
        [DllImport("powrprof.dll")] static extern uint PowerGetActiveScheme(IntPtr root,out IntPtr scheme);
        [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr memory);
        string lastUnknownPlan,lastUnknownUltimate;
        bool IsUltimatePlanActive()
        {
            string active=GetActivePlanGuid();
            if(String.Equals(active,Ultimate,StringComparison.OrdinalIgnoreCase)||String.Equals(active,RegString(@"Software\NorthstarOptimizer\Power","UltimateGuid",""),StringComparison.OrdinalIgnoreCase)&&active.Length>0)return true;
            if(String.IsNullOrEmpty(active)||active=="381b4222-f694-41f0-9685-ff5bb260df2e"||active=="8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c"||active=="a1841308-3541-4fab-bc81-f71556f20b4a")return false;
            if(lastUnknownPlan!=active){lastUnknownUltimate=FindUltimatePlanGuid(Run("powercfg.exe","/list",true));lastUnknownPlan=active;}
            return String.Equals(active,lastUnknownUltimate,StringComparison.OrdinalIgnoreCase);
        }
        string GetActivePlanGuid()
        {
            IntPtr pointer=IntPtr.Zero;
            try
            {
                if(PowerGetActiveScheme(IntPtr.Zero,out pointer)==0&&pointer!=IntPtr.Zero)
                    return ((Guid)Marshal.PtrToStructure(pointer,typeof(Guid))).ToString();
            }
            catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
            finally{if(pointer!=IntPtr.Zero)LocalFree(pointer);}
            string listing=Run("powercfg.exe","/list",true);
            foreach(string line in listing.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries))
                if(line.TrimEnd().EndsWith("*"))
                {
                    var match=System.Text.RegularExpressions.Regex.Match(line,"[0-9a-fA-F]{8}-(?:[0-9a-fA-F]{4}-){3}[0-9a-fA-F]{12}");
                    if(match.Success)return match.Value;
                }
            return String.Empty;
        }
        int GetActivePlanIndex(){string id=GetActivePlanGuid();string[] ids={"381b4222-f694-41f0-9685-ff5bb260df2e","8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c","a1841308-3541-4fab-bc81-f71556f20b4a"};int index=Array.FindIndex(ids,x=>String.Equals(x,id,StringComparison.OrdinalIgnoreCase));if(index>=0)return index;string ultimate=FindUltimatePlanGuid(Run("powercfg.exe","/list",true));return String.Equals(id,ultimate,StringComparison.OrdinalIgnoreCase)?3:-1;}

        int RegInt(string path,string name,int fallback){try{using(var key=Registry.CurrentUser.OpenSubKey(path))return key==null?fallback:Convert.ToInt32(key.GetValue(name,fallback));}catch{return fallback;}}
        void RegSet(string path,string name,int value){using(var key=Registry.CurrentUser.CreateSubKey(path)){key.SetValue(name,value,RegistryValueKind.DWord);}}
        string RegString(string path,string name,string fallback){try{using(var key=Registry.CurrentUser.OpenSubKey(path))return key==null?fallback:Convert.ToString(key.GetValue(name,fallback));}catch{return fallback;}}
        void RegStringSet(string path,string name,string value){using(var key=Registry.CurrentUser.CreateSubKey(path)){key.SetValue(name,value,RegistryValueKind.String);}}
        int MachineInt(string path,string name,int fallback){try{using(var key=Registry.LocalMachine.OpenSubKey(path))return key==null?fallback:Convert.ToInt32(key.GetValue(name,fallback));}catch{return fallback;}}
        void SetMachineInt(string path,string name,int value){RunElevated("reg.exe","add \"HKLM\\"+path+"\" /v "+name+" /t REG_DWORD /d "+value+" /f");}
        static string Run(string file,string args,bool wait)
        {
            var p=new Process();p.StartInfo.FileName=file;p.StartInfo.Arguments=args;p.StartInfo.UseShellExecute=false;p.StartInfo.CreateNoWindow=true;p.StartInfo.RedirectStandardOutput=true;p.StartInfo.RedirectStandardError=true;p.Start();string output=p.StandardOutput.ReadToEnd();string error=p.StandardError.ReadToEnd();p.WaitForExit();string result=(output+Environment.NewLine+error).Trim();if(p.ExitCode!=0)throw new InvalidOperationException(String.IsNullOrWhiteSpace(result)?file+" завершилась с кодом "+p.ExitCode:result);return result;
        }

        static void RunElevated(string file,string args)
        {
            var p=new Process();p.StartInfo.FileName=file;p.StartInfo.Arguments=args;p.StartInfo.UseShellExecute=true;p.StartInfo.Verb="runas";p.StartInfo.WindowStyle=ProcessWindowStyle.Hidden;p.Start();p.WaitForExit();if(p.ExitCode!=0)throw new InvalidOperationException(file+" завершилась с кодом "+p.ExitCode+".");
        }

        void Action(string title,string description,Action action){var card=Card();var grid=new Grid();grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});var stack=new StackPanel();stack.Children.Add(new TextBlock{Text=T(title),FontSize=16,FontWeight=FontWeights.SemiBold});stack.Children.Add(new TextBlock{Text=T(description),Foreground=Muted,Margin=new Thickness(0,4,12,0),TextWrapping=TextWrapping.Wrap});grid.Children.Add(stack);var b=Button("Выполнить");Grid.SetColumn(b,1);b.VerticalAlignment=VerticalAlignment.Center;b.Background=Accent;b.Click+=(s,e)=>{try{action();}catch(Exception ex){Message(T("Ошибка")+": "+ex.Message);}};grid.Children.Add(b);card.Child=grid;content.Children.Add(card);}
        void Info(string title,string description){InfoIn(content,title,description);}
        void InfoIn(Panel parent,string title,string description){var card=Card();var stack=new StackPanel();stack.Children.Add(new TextBlock{Text=T(title),FontSize=16,FontWeight=FontWeights.SemiBold});stack.Children.Add(new TextBlock{Text=T(description),Foreground=Muted,Margin=new Thickness(0,4,0,0),TextWrapping=TextWrapping.Wrap});card.Child=stack;parent.Children.Add(card);}
        Border Card()
        {
            var edge=new SolidColorBrush(Line.Color);
            var card=new Border{Background=CardBg,BorderBrush=edge,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(13),Padding=new Thickness(18),Margin=new Thickness(0,0,0,12)};
            var lift=new TranslateTransform();card.RenderTransform=lift;
            card.MouseEnter+=(s,e)=>{
                if(SystemParameters.ClientAreaAnimation)
                {
                    edge.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(edge.Color,Accent.Color,TimeSpan.FromMilliseconds(160)));
                    lift.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(-2,TimeSpan.FromMilliseconds(160)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
                }
                else edge.Color=Accent.Color;
            };
            card.MouseLeave+=(s,e)=>{
                if(SystemParameters.ClientAreaAnimation)
                {
                    edge.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(edge.Color,Line.Color,TimeSpan.FromMilliseconds(200)));
                    lift.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(0,TimeSpan.FromMilliseconds(200)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
                }
                else edge.Color=Line.Color;
            };
            return card;
        }
        Button Button(string text){var b=new Button{Content=T(text),Padding=new Thickness(12,8,12,8),Margin=new Thickness(0,0,6,6),Background=CardBg,Foreground=Text,BorderBrush=Line,BorderThickness=new Thickness(1),Cursor=System.Windows.Input.Cursors.Hand,FocusVisualStyle=null,HorizontalContentAlignment=HorizontalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center};ApplyRoundedButton(b,8);return b;}
        void ApplyRoundedButton(Button button,double radius)
        {
            var template=new ControlTemplate(typeof(Button));
            var surface=new FrameworkElementFactory(typeof(Border),"Surface");surface.SetValue(Border.CornerRadiusProperty,new CornerRadius(radius));surface.SetBinding(Border.BackgroundProperty,new System.Windows.Data.Binding("Background"){RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)});surface.SetBinding(Border.BorderBrushProperty,new System.Windows.Data.Binding("BorderBrush"){RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)});surface.SetBinding(Border.BorderThicknessProperty,new System.Windows.Data.Binding("BorderThickness"){RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)});
            var layers=new FrameworkElementFactory(typeof(Grid));
            var glow=new FrameworkElementFactory(typeof(Border),"HoverLayer");glow.SetValue(Border.BackgroundProperty,B("#25FFFFFF"));glow.SetValue(Border.CornerRadiusProperty,new CornerRadius(radius));glow.SetValue(UIElement.OpacityProperty,0.0);glow.SetValue(UIElement.IsHitTestVisibleProperty,false);layers.AppendChild(glow);
            var presenter=new FrameworkElementFactory(typeof(ContentPresenter));presenter.SetBinding(ContentPresenter.ContentProperty,new System.Windows.Data.Binding("Content"){RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)});presenter.SetBinding(ContentPresenter.ContentTemplateProperty,new System.Windows.Data.Binding("ContentTemplate"){RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)});presenter.SetBinding(ContentPresenter.MarginProperty,new System.Windows.Data.Binding("Padding"){RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)});presenter.SetBinding(ContentPresenter.HorizontalAlignmentProperty,new System.Windows.Data.Binding("HorizontalContentAlignment"){RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)});presenter.SetBinding(ContentPresenter.VerticalAlignmentProperty,new System.Windows.Data.Binding("VerticalContentAlignment"){RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)});layers.AppendChild(presenter);surface.AppendChild(layers);template.VisualTree=surface;
            var hover=new Trigger{Property=System.Windows.Controls.Button.IsMouseOverProperty,Value=true};
            if(SystemParameters.ClientAreaAnimation){hover.EnterActions.Add(OpacityAction("HoverLayer",1,130));hover.ExitActions.Add(OpacityAction("HoverLayer",0,180));}
            else hover.Setters.Add(new Setter(UIElement.OpacityProperty,1.0,"HoverLayer"));
            template.Triggers.Add(hover);
            var focus=new Trigger{Property=System.Windows.Controls.Button.IsKeyboardFocusedProperty,Value=true};focus.Setters.Add(new Setter(Border.BorderBrushProperty,B("#F19782"),"Surface"));focus.Setters.Add(new Setter(Border.BorderThicknessProperty,new Thickness(2),"Surface"));template.Triggers.Add(focus);
            var pressed=new Trigger{Property=System.Windows.Controls.Button.IsPressedProperty,Value=true};pressed.Setters.Add(new Setter(UIElement.OpacityProperty,.78,"Surface"));template.Triggers.Add(pressed);
            var disabled=new Trigger{Property=UIElement.IsEnabledProperty,Value=false};disabled.Setters.Add(new Setter(UIElement.OpacityProperty,.48,"Surface"));template.Triggers.Add(disabled);
            button.Template=template;
        }
        bool Confirm(string text){return ShowDialogCard(T("Подтверждение"),T(text),T("Применить"),T("Отмена"),true);}
        void Message(string text){ShowDialogCard("Raizkin Optimizer",T(text),T("Понятно"),"",false);}
        bool ShowDialogCard(string title,string body,string primary,string secondary,bool confirm,int timeoutSeconds=0)
        {
            title=T(title);body=T(body);primary=T(primary);secondary=T(secondary);
            var dialog=new Window{Owner=this,Width=480,MinHeight=210,MaxHeight=520,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,AllowsTransparency=true,Background=Brushes.Transparent,Foreground=Text};
            var frame=new Border{Background=CardBg,BorderBrush=Line,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(16),Padding=new Thickness(20),Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=22,ShadowDepth=3,Opacity=.32,Color=Colors.Black}};
            var layout=new Grid();layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});layout.RowDefinitions.Add(new RowDefinition());layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            var top=new DockPanel();var close=Button("×");close.Width=34;close.Height=30;close.Margin=new Thickness(0);close.HorizontalAlignment=HorizontalAlignment.Right;close.Click+=(s,e)=>dialog.DialogResult=false;DockPanel.SetDock(close,Dock.Right);top.Children.Add(close);top.Children.Add(new TextBlock{Text=title,FontSize=17,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center});Grid.SetRow(top,0);layout.Children.Add(top);
            var messageRow=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,18,0,18)};
            var icon=new Border{Width=34,Height=34,CornerRadius=new CornerRadius(17),Background=B(confirm?"#463323":"#26352B"),Margin=new Thickness(0,0,12,0),Child=new TextBlock{Text=confirm?"?":"✓",Foreground=confirm?B("#FFC21A"):B("#37C979"),FontSize=18,FontWeight=FontWeights.Bold,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
            var messageText=new TextBlock{Text=body,FontSize=14,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,MaxWidth=345};
            messageRow.Children.Add(icon);messageRow.Children.Add(messageText);Grid.SetRow(messageRow,1);layout.Children.Add(messageRow);
            var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
            if(confirm){var cancel=Button(secondary);cancel.MinWidth=90;cancel.Click+=(s,e)=>dialog.DialogResult=false;actions.Children.Add(cancel);}
            var ok=Button(primary);ok.MinWidth=108;ok.Background=Accent;ok.BorderBrush=Accent;ok.FontWeight=FontWeights.SemiBold;ok.Click+=(s,e)=>dialog.DialogResult=true;actions.Children.Add(ok);Grid.SetRow(actions,2);layout.Children.Add(actions);
            frame.Child=layout;dialog.Content=frame;
            if(SystemParameters.ClientAreaAnimation)
            {
                var shift=new TranslateTransform(0,0);frame.RenderTransform=shift;
                dialog.Loaded+=(s,e)=>{
                    frame.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.45,1,TimeSpan.FromMilliseconds(150)));
                    shift.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(6,0,TimeSpan.FromMilliseconds(180)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
                };
            }
            System.Windows.Threading.DispatcherTimer timer=null;
            if(timeoutSeconds>0)
            {
                int remaining=timeoutSeconds;
                messageText.Text=body+"\n"+remaining+" s";
                timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
                timer.Tick+=(s,e)=>{remaining--;messageText.Text=body+"\n"+remaining+" s";if(remaining<=0){timer.Stop();if(dialog.IsVisible)dialog.DialogResult=false;}};
                timer.Start();
            }
            try{return dialog.ShowDialog()==true;}finally{if(timer!=null)timer.Stop();}
        }
    }
}

