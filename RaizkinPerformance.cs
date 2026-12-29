using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RaizkinOptimizer
{
    internal sealed partial class MainWindow
    {
        const string GameBackupPath=@"Software\NorthstarOptimizer\GameProfile";
        const string GameGpuBackupPath=@"Software\NorthstarOptimizer\GameGpuBackup";
        const string GpuPreferencesPath=@"Software\Microsoft\DirectX\UserGpuPreferences";
        const string HighPowerPlan="8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
        DispatcherTimer gameTimer;
        ComboBox gamePicker;
        TextBlock gameMetrics;
        long sampledTicks;
        int sampledPid;
        DateTime sampledAt;
        TimeSpan sampledCpu;
        readonly Dictionary<int,PriorityBackup> priorityBackups=new Dictionary<int,PriorityBackup>();
        sealed class PriorityBackup { public long Started; public ProcessPriorityClass Priority; }
        sealed class GameTarget
        {
            public int Id; public long Started; public string Name;
            public override string ToString(){return Name+"  ·  PID "+Id;}
        }
        sealed class DisplayInfo
        {
            public string Name,Label; public bool Primary;
            public override string ToString(){return Label+(Primary?"  ★":"");}
        }

        void AddGamingTranslations()
        {
            AddT("Экран и частота","Display and refresh rate","Екран і частота");
            AddT("Экран не найден. Открой параметры экрана Windows.","No display was found. Open Windows display settings.","Екран не знайдено. Відкрийте параметри екрана Windows.");
            AddT("Текущий режим","Current mode","Поточний режим");
            AddT("Частота","Refresh rate","Частота");
            AddT("Применить частоту","Apply refresh rate","Застосувати частоту");
            AddT("Параметры экрана","Display settings","Параметри екрана");
            AddT("Оставить новый режим? Если экран работает нормально, нажми «Оставить». Иначе режим вернётся автоматически.","Keep this display mode? If the screen looks normal, select Keep. Otherwise it will revert automatically.","Залишити новий режим? Якщо екран працює нормально, натисніть «Залишити». Інакше режим повернеться автоматично.");
            AddT("Частота обновления","Refresh rate","Частота оновлення");
            AddT("Оставить","Keep","Залишити"); AddT("Вернуть","Revert","Повернути");
            AddT("Windows не приняла режим экрана","Windows rejected the display mode","Windows відхилила режим екрана");
            AddT("Частота сохранена","Refresh rate saved","Частоту збережено");
            AddT("Игровой профиль","Gaming profile","Ігровий профіль");
            AddT("Профиль сохраняет исходные значения. Восстановление вернёт выбранные параметры к состоянию до применения.","The profile saves the original values. Restore returns the selected settings to their previous state.","Профіль зберігає початкові значення. Відновлення поверне вибрані параметри до попереднього стану.");
            AddT("Мониторинг процесса","Process monitor","Моніторинг процесу");
            AddT("Выбери запущенную программу. Нагрузка CPU указана как доля всех логических ядер.","Select a running app. CPU usage is shown as a share of all logical cores.","Виберіть запущену програму. CPU показано як частку всіх логічних ядер.");
            AddT("Нет доступных процессов.","No accessible processes.","Немає доступних процесів.");
            AddT("Игровой режим Windows","Windows Game Mode","Ігровий режим Windows");
            AddT("Оптимизация оконных игр","Windowed game optimizations","Оптимізація ігор у вікні");
            AddT("Отключить запись игровых клипов","Disable game clip capture","Вимкнути запис ігрових кліпів");
            AddT("План высокой производительности","High Performance power plan","План високої продуктивності");
            AddT("Применить профиль","Apply profile","Застосувати профіль");
            AddT("Восстановить профиль","Restore profile","Відновити профіль");
            AddT("Профиль уже применён. Сначала восстанови сохранённые значения.","A profile is already active. Restore the saved values first.","Профіль уже застосовано. Спочатку відновіть збережені значення.");
            AddT("Применить выбранные параметры игрового профиля?","Apply the selected gaming profile settings?","Застосувати вибрані параметри ігрового профілю?");
            AddT("Вернуть параметры, сохранённые перед применением профиля?","Restore the settings saved before applying the profile?","Повернути параметри, збережені перед застосуванням профілю?");
            AddT("Профиль применён. Перезапусти игру, если она уже открыта.","Profile applied. Restart the game if it is already open.","Профіль застосовано. Перезапустіть гру, якщо вона відкрита.");
            AddT("Исходные параметры восстановлены.","Original settings restored.","Початкові параметри відновлено.");
            AddT("Игра и нагрузка","Game and usage","Гра і навантаження");
            AddT("Запусти Majestic и выбери процесс GTA. Нагрузка CPU указана как доля всех логических ядер.","Launch Majestic and select the GTA process. CPU usage is shown as a share of all logical cores.","Запустіть Majestic і виберіть процес GTA. CPU показано як частку всіх логічних ядер.");
            AddT("Процесс GTA не найден","GTA process not found","Процес GTA не знайдено");
            AddT("Приоритет выше обычного","Above normal priority","Пріоритет вище звичайного");
            AddT("Вернуть приоритет","Restore priority","Повернути пріоритет");
            AddT("Приоритет изменён","Priority changed","Пріоритет змінено");
            AddT("Приоритет восстановлен","Priority restored","Пріоритет відновлено");
            AddT("Выбранный процесс уже завершился. Обнови список и выбери его снова.","The selected process has exited. Refresh the list and select it again.","Вибраний процес уже завершився. Оновіть список і виберіть його знову.");
            AddT("Обновить","Refresh","Оновити");
            AddT("Открыть Xbox Game Bar","Open Xbox Game Bar","Відкрити Xbox Game Bar");
            AddT("Плавность","Smoothness","Плавність");
            AddT("Проверь частоту в Windows и включи счётчик FPS в оверлее. Для 120 Гц кадр занимает около 8,3 мс. Сравни график времени кадра в одном и том же месте игры. Если FPS скачет, попробуй стабильный лимит, который ПК удерживает. При VRR начни с лимита немного ниже частоты экрана.","Check the Windows refresh rate and enable an FPS counter in an overlay. At 120 Hz a frame takes about 8.3 ms. Compare frame times in the same game area. If FPS fluctuates, try a stable cap your PC can hold. With VRR, start slightly below the display refresh rate.","Перевірте частоту Windows і ввімкніть лічильник FPS в оверлеї. За 120 Гц кадр триває близько 8,3 мс. Порівнюйте час кадру в одному місці гри. Якщо FPS коливається, спробуйте стабільний ліміт. З VRR почніть із ліміту трохи нижче частоти екрана.");
            AddT("Процессор","Processor","Процесор"); AddT("Видеокарты","Graphics adapters","Відеокарти"); AddT("Память","Memory","Пам’ять");
            AddT("Недоступно","Unavailable","Недоступно");
            AddT("План отсутствует в списке Windows","Plan is not listed by Windows","План відсутній у списку Windows");
            AddT("Настройки GTA для плавности","GTA smoothness settings","Налаштування GTA для плавності");
            AddT("Для проверки выключи MSAA и MSAA отражений. Если кадры проседают в людных местах, уменьши плотность населения и расширенную дальность прорисовки. Сравни время кадра до и после.","For a test, turn off MSAA and reflection MSAA. If frames drop in busy areas, reduce population density and extended distance scaling. Compare frame times before and after.","Для перевірки вимкніть MSAA і MSAA відображень. Якщо кадри просідають у людних місцях, зменште щільність населення й розширену дальність промальовування. Порівняйте час кадру до і після.");
            AddT("Для экрана с G-SYNC попробуй лимит чуть ниже 120 FPS, например 117, если игра держит его стабильно. Если нет, выбери устойчивые 90 или 100 FPS и сравни график. Лимит можно задать в профиле игры в панели драйвера.","For a G-SYNC display, try a cap just below 120 FPS, such as 117, if the game can hold it. Otherwise compare a stable 90 or 100 FPS. The driver control panel can set a per-game cap.","Для екрана з G-SYNC спробуйте ліміт трохи нижче 120 FPS, наприклад 117, якщо гра стабільно його тримає. Інакше порівняйте стабільні 90 або 100 FPS. Ліміт можна задати у профілі гри в панелі драйвера.");
            AddT("Если камера движется плавно, а игроки телепортируются, проверь задержку соединения и состояние сервера.","If the camera is smooth but players teleport, check network latency and server status.","Якщо камера рухається плавно, а гравці телепортуються, перевірте затримку з’єднання і стан сервера.");
            AddT("Очистка системы","System cleanup","Очищення системи");
            AddT("Последняя очистка","Last cleanup","Останнє очищення");
            AddT("Удаляет доступные файлы из папки Temp текущего пользователя.","Deletes accessible files in the current user's Temp folder.","Видаляє доступні файли з папки Temp поточного користувача.");
            AddT("Удаляет доступные файлы кэша миниатюр Проводника.","Deletes accessible File Explorer thumbnail cache files.","Видаляє доступні файли кешу ескізів Провідника.");
            AddT("Очистить выбранное без возможности отмены?","Permanently delete the selected files?","Видалити вибрані файли без можливості скасування?");
            AddT("Корзина очищена.","Recycle Bin emptied.","Кошик очищено.");
            AddT("Корзина не очищена.","Could not empty Recycle Bin.","Не вдалося очистити кошик.");
            AddT("Удалено файлов","Files deleted","Файлів видалено"); AddT("Пропущено","Skipped","Пропущено");
            AddT("Открывает параметры графики Windows.","Opens Windows graphics settings.","Відкриває параметри графіки Windows.");
            AddT("Перезапустить службу Windows Audio?","Restart Windows Audio?","Перезапустити службу Windows Audio?");
            AddT("Аудиослужба перезапущена.","Audio service restarted.","Аудіослужбу перезапущено.");
            AddT("Видеокарта для GTA","GPU for GTA","Відеокарта для GTA");
            AddT("Выбери GTA5.exe. Windows запросит высокую производительность для этой программы после её перезапуска. На одном GPU эффект может отсутствовать.","Select GTA5.exe. Windows will request the high performance GPU for this app after restarting it. A single GPU may show no difference.","Виберіть GTA5.exe. Windows запросить високопродуктивний GPU після перезапуску програми. З одним GPU ефекту може не бути.");
            AddT("Выбрать EXE","Choose EXE","Вибрати EXE"); AddT("Запросить мощный GPU","Request high performance GPU","Запросити потужний GPU");
            AddT("Вернуть настройку GPU","Restore GPU preference","Повернути налаштування GPU");
            AddT("Выбери файл GTA5.exe или GTA5_*.exe.","Select GTA5.exe or GTA5_*.exe.","Виберіть GTA5.exe або GTA5_*.exe.");
            AddT("Для GTA уже сохранена настройка. Сначала восстанови её.","A GPU preference backup already exists. Restore it first.","Для GTA вже збережено налаштування. Спочатку відновіть його.");
            AddT("Запросить высокую производительность для выбранного EXE?","Request the high performance GPU for the selected EXE?","Запросити високу продуктивність для вибраного EXE?");
            AddT("Настройка GPU сохранена. Перезапусти игру.","GPU preference saved. Restart the game.","Налаштування GPU збережено. Перезапустіть гру.");
            AddT("Вернуть прежнюю настройку GPU?","Restore the previous GPU preference?","Повернути попереднє налаштування GPU?");
        }

        void PerformancePage()
        {
            GamingDisplayCard();
            GamingProfileCard();
            GamingGpuCard();
            GamingProcessCard();
            StartGamingMonitor();
        }
        void GamingDisplayCard()
        {
            var card=Card();var stack=new StackPanel();
            stack.Children.Add(new TextBlock{Text=T("Экран и частота"),FontSize=20,FontWeight=FontWeights.SemiBold});
            stack.Children.Add(new TextBlock{Text=HardwareSummary(),Foreground=Muted,Margin=new Thickness(0,5,0,12),TextWrapping=TextWrapping.Wrap});
            var displays=ReadDisplays();
            if(displays.Count==0)
                stack.Children.Add(new TextBlock{Text=T("Экран не найден. Открой параметры экрана Windows."),Foreground=Muted,TextWrapping=TextWrapping.Wrap});
            else
            {
                var picker=new ComboBox{ItemsSource=displays,MinWidth=260,Margin=new Thickness(0,0,8,8)};
                var rates=new ComboBox{MinWidth=90,Margin=new Thickness(0,0,8,8)};
                var current=new TextBlock{Foreground=Text,Margin=new Thickness(0,0,0,8)};
                Action update=()=>{
                    var display=picker.SelectedItem as DisplayInfo;if(display==null)return;
                    DevMode mode;
                    if(!TryCurrentMode(display.Name,out mode)){current.Text=T("Недоступно");return;}
                    current.Text=T("Текущий режим")+"  "+mode.Width+" × "+mode.Height+"  ·  "+mode.Frequency+" Hz";
                    rates.ItemsSource=DisplayModes(display.Name,mode).Keys.OrderBy(x=>x).ToList();
                    rates.SelectedItem=(int)mode.Frequency;
                    if(rates.SelectedIndex<0&&rates.Items.Count>0)rates.SelectedIndex=0;
                };
                picker.SelectionChanged+=(s,e)=>update();
                var row=new WrapPanel();row.Children.Add(picker);row.Children.Add(rates);
                row.Children.Add(ButtonAction("Применить частоту",()=>{
                    var display=picker.SelectedItem as DisplayInfo;
                    if(display==null||rates.SelectedItem==null)return;
                    ChangeRefreshRate(display.Name,(int)rates.SelectedItem);
                }));
                stack.Children.Add(current);stack.Children.Add(row);picker.SelectedIndex=0;
            }
            var settings=ButtonAction("Параметры экрана",()=>OpenSettings("ms-settings:display"));
            settings.HorizontalAlignment=HorizontalAlignment.Left;stack.Children.Add(settings);
            card.Child=stack;content.Children.Add(card);
        }

        void GamingProfileCard()
        {
            var card=Card();var stack=new StackPanel();
            stack.Children.Add(new TextBlock{Text=T("Профиль Windows"),FontSize=20,FontWeight=FontWeights.SemiBold});
            stack.Children.Add(new TextBlock{Text=T("Профиль сохраняет исходные значения. Восстановление вернёт выбранные параметры к состоянию до применения."),Foreground=Muted,Margin=new Thickness(0,5,0,10),TextWrapping=TextWrapping.Wrap});
            var game=GamingCheck("Игровой режим Windows",true);
            var windowed=GamingCheck("Оптимизация оконных игр",GetWindowsBuild()>=22000);
            windowed.IsEnabled=GetWindowsBuild()>=22000;
            var capture=GamingCheck("Отключить запись игровых клипов",false);
            var power=GamingCheck("План высокой производительности",false);
            bool hasPower=false;try{hasPower=Run("powercfg.exe","/list",true).IndexOf(HighPowerPlan,StringComparison.OrdinalIgnoreCase)>=0;}catch{}
            power.IsEnabled=hasPower;if(!hasPower)power.ToolTip=T("План отсутствует в списке Windows");
            foreach(var check in new[]{game,windowed,capture,power})stack.Children.Add(check);
            bool active=RegInt(GameBackupPath,"Active",0)==1;
            var row=new WrapPanel{Margin=new Thickness(0,10,0,0)};
            var apply=ButtonAction("Применить профиль",()=>ApplyGameProfile(game.IsChecked==true,windowed.IsChecked==true,capture.IsChecked==true,power.IsChecked==true));
            var restore=ButtonAction("Восстановить профиль",RestoreGameProfile);
            apply.IsEnabled=!active;restore.IsEnabled=active;
            if(active)stack.Children.Add(new TextBlock{Text=T("Профиль уже применён. Сначала восстанови сохранённые значения."),Foreground=Muted,TextWrapping=TextWrapping.Wrap});
            row.Children.Add(apply);row.Children.Add(restore);stack.Children.Add(row);
            card.Child=stack;content.Children.Add(card);
        }
        CheckBox GamingCheck(string label,bool value)
        {
            var check=new CheckBox{Content=T(label),IsChecked=value,Foreground=Text,Margin=new Thickness(0,4,0,4),FontSize=14};
            AnimateCheck(check);return check;
        }
        sealed class ProfileEntry
        {
            public string Path,Name;public int Group;
            public ProfileEntry(string path,string name,int group){Path=path;Name=name;Group=group;}
        }
        ProfileEntry[] GameProfileEntries()
        {
            return new[]{
                new ProfileEntry(@"Software\Microsoft\GameBar","AutoGameModeEnabled",0),
                new ProfileEntry(@"Software\Microsoft\GameBar","AllowAutoGameMode",0),
                new ProfileEntry(@"Software\Microsoft\DirectX\UserGpuPreferences","DirectXUserGlobalSettings",1),
                new ProfileEntry(gameDvr,"AppCaptureEnabled",2),
                new ProfileEntry(gameConfig,"GameDVR_Enabled",2)
            };
        }
        void ApplyGameProfile(bool game,bool windowed,bool capture,bool power)
        {
            if(RegInt(GameBackupPath,"Active",0)==1)throw new InvalidOperationException(T("Профиль уже применён. Сначала восстанови сохранённые значения."));
            if(!Confirm("Применить выбранные параметры игрового профиля?"))return;
            var entries=GameProfileEntries();bool[] groups={game,windowed,capture};
            string plan=power?GetActivePlanGuid():"";
            if(power&&String.IsNullOrEmpty(plan))throw new InvalidOperationException("Не удалось прочитать активный план питания.");
            using(var root=Registry.CurrentUser.CreateSubKey(GameBackupPath))
            {
                root.SetValue("Active",0,RegistryValueKind.DWord);
                root.SetValue("PowerGuid",plan,RegistryValueKind.String);
                for(int i=0;i<entries.Length;i++)
                {
                    var entry=entries[i];
                    using(var backup=root.CreateSubKey("Value"+i))
                    using(var source=Registry.CurrentUser.OpenSubKey(entry.Path))
                    {
                        backup.SetValue("Saved",groups[entry.Group]?1:0,RegistryValueKind.DWord);
                        if(!groups[entry.Group])continue;
                        bool exists=source!=null&&source.GetValueNames().Contains(entry.Name,StringComparer.OrdinalIgnoreCase);
                        backup.SetValue("Exists",exists?1:0,RegistryValueKind.DWord);
                        if(exists)
                        {
                            var kind=source.GetValueKind(entry.Name);
                            backup.SetValue("Kind",(int)kind,RegistryValueKind.DWord);
                            backup.SetValue("Data",source.GetValue(entry.Name,null,RegistryValueOptions.DoNotExpandEnvironmentNames),kind);
                        }
                    }
                }
                root.SetValue("Active",1,RegistryValueKind.DWord);
            }
            try
            {
                if(game){RegSet(@"Software\Microsoft\GameBar","AutoGameModeEnabled",1);RegSet(@"Software\Microsoft\GameBar","AllowAutoGameMode",1);}
                if(windowed)SetWindowedGameOptimization(true);
                if(capture){RegSet(gameDvr,"AppCaptureEnabled",0);RegSet(gameConfig,"GameDVR_Enabled",0);}
                if(power)RunElevated("powercfg.exe","/setactive "+HighPowerPlan);
            }
            catch
            {
                try{RestoreGameProfileValues();}catch{}
                throw;
            }
            ShowPage("Производительность");status.Text=T("Профиль применён. Перезапусти игру, если она уже открыта.");
        }
        void RestoreGameProfile()
        {
            if(!Confirm("Вернуть параметры, сохранённые перед применением профиля?"))return;
            RestoreGameProfileValues();ShowPage("Производительность");status.Text=T("Исходные параметры восстановлены.");
        }
        void RestoreGameProfileValues()
        {
            var errors=new List<string>();var entries=GameProfileEntries();
            using(var root=Registry.CurrentUser.OpenSubKey(GameBackupPath))
            {
                if(root==null||Convert.ToInt32(root.GetValue("Active",0))!=1)return;
                for(int i=0;i<entries.Length;i++)
                {
                    try
                    {
                        using(var backup=root.OpenSubKey("Value"+i))
                        {
                            if(backup==null||Convert.ToInt32(backup.GetValue("Saved",0))!=1)continue;
                            using(var target=Registry.CurrentUser.CreateSubKey(entries[i].Path))
                            {
                                if(Convert.ToInt32(backup.GetValue("Exists",0))==0)target.DeleteValue(entries[i].Name,false);
                                else target.SetValue(entries[i].Name,backup.GetValue("Data",null,RegistryValueOptions.DoNotExpandEnvironmentNames),(RegistryValueKind)Convert.ToInt32(backup.GetValue("Kind")));
                            }
                        }
                    }catch(Exception ex){errors.Add(ex.Message);}
                }
                string plan=Convert.ToString(root.GetValue("PowerGuid",""));
                if(!String.IsNullOrEmpty(plan))try{RunElevated("powercfg.exe","/setactive "+Guid.Parse(plan).ToString());}catch(Exception ex){errors.Add(ex.Message);}
            }
            if(errors.Count>0)throw new InvalidOperationException(String.Join("\n",errors.ToArray()));
            Registry.CurrentUser.DeleteSubKeyTree(GameBackupPath,false);
        }

        void GamingProcessCard()
        {
            var card=Card();var stack=new StackPanel();
            stack.Children.Add(new TextBlock{Text=T("Мониторинг процесса"),FontSize=20,FontWeight=FontWeights.SemiBold});
            stack.Children.Add(new TextBlock{Text=T("Выбери запущенную программу. Нагрузка CPU указана как доля всех логических ядер."),Foreground=Muted,Margin=new Thickness(0,5,0,10),TextWrapping=TextWrapping.Wrap});
            gamePicker=new ComboBox{MinWidth=240,Tag=T("Нет запущенных процессов"),HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,0,8)};
            gameMetrics=new TextBlock{Foreground=Muted,Margin=new Thickness(0,0,0,8),TextWrapping=TextWrapping.Wrap};
            var row=new WrapPanel();
            row.Children.Add(ButtonAction("Приоритет выше обычного",()=>SetGamePriority()));
            row.Children.Add(ButtonAction("Вернуть приоритет",()=>{if(!RestoreGamePriority())throw new InvalidOperationException(T("Недоступно"));status.Text=T("Приоритет восстановлен");}));
            row.Children.Add(ButtonAction("Обновить",()=>UpdateGameMonitor()));
            stack.Children.Add(gamePicker);stack.Children.Add(gameMetrics);stack.Children.Add(row);
            card.Child=stack;content.Children.Add(card);
        }
        List<GameTarget> FindGameProcesses()
        {
            var result=new List<GameTarget>();
            int session; using(var current=Process.GetCurrentProcess()) session=current.SessionId;
            Process[] processes;
            try{processes=Process.GetProcesses();}catch{return result;}
            foreach(var process in processes)
            {
                using(process)try
                {
                    if(process.SessionId==session)
                        result.Add(new GameTarget{Id=process.Id,Name=process.ProcessName,Started=process.StartTime.Ticks});
                }catch{}
            }
            return result.OrderBy(x=>x.Name,StringComparer.OrdinalIgnoreCase).ThenBy(x=>x.Id).ToList();
        }
        void StartGamingMonitor()
        {
            UpdateGameMonitor();
            gameTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
            gameTimer.Tick+=(s,e)=>UpdateGameMonitor();gameTimer.Start();
        }
        void StopGamingMonitor(){if(gameTimer!=null){gameTimer.Stop();gameTimer=null;}sampledPid=0;}
        void UpdateGameMonitor()
        {
            if(gamePicker==null||gameMetrics==null)return;
            var games=FindGameProcesses();var selected=gamePicker.SelectedItem as GameTarget;
            var existing=gamePicker.Items.Cast<GameTarget>().ToList();
            if(!existing.Select(x=>x.Id+":"+x.Started).SequenceEqual(games.Select(x=>x.Id+":"+x.Started)))
            {
                gamePicker.ItemsSource=games;
                gamePicker.SelectedItem=selected==null?null:games.FirstOrDefault(x=>x.Id==selected.Id&&x.Started==selected.Started);
                if(gamePicker.SelectedIndex<0&&games.Count>0)gamePicker.SelectedIndex=0;
            }
            var target=gamePicker.SelectedItem as GameTarget;
            if(target==null)
            {
                string hint="Нет доступных процессов.";
                gameMetrics.Text=T(hint);gamePicker.Tag=T(hint);sampledPid=0;return;
            }
            try
            {
                using(var process=Process.GetProcessById(target.Id))
                {
                    if(process.StartTime.Ticks!=target.Started){sampledPid=0;return;}
                    var now=DateTime.UtcNow;var cpu=process.TotalProcessorTime;
                    string usage="—";
                    if(sampledPid==target.Id&&sampledTicks==target.Started&&(now-sampledAt).TotalSeconds>0)
                    {
                        double percent=100*(cpu-sampledCpu).TotalSeconds/(now-sampledAt).TotalSeconds/Environment.ProcessorCount;
                        usage=Math.Max(0,Math.Min(100,percent)).ToString("F1",CultureInfo.CurrentCulture)+"%";
                    }
                    sampledPid=target.Id;sampledTicks=target.Started;sampledAt=now;sampledCpu=cpu;
                    gameMetrics.Text="CPU  "+usage+"     ·     RAM  "+(process.WorkingSet64/1073741824.0).ToString("F2",CultureInfo.CurrentCulture)+" GB     ·     "+process.PriorityClass;
                }
            }catch{gameMetrics.Text=T("Недоступно");sampledPid=0;}
        }
        void SetGamePriority()
        {
            var target=gamePicker==null?null:gamePicker.SelectedItem as GameTarget;
            if(target==null)throw new InvalidOperationException(T("Выбранный процесс уже завершился. Обнови список и выбери его снова."));
            using(var process=Process.GetProcessById(target.Id))
            {
                if(process.StartTime.Ticks!=target.Started)throw new InvalidOperationException(T("Выбранный процесс уже завершился. Обнови список и выбери его снова."));
                var old=process.PriorityClass;
                if(old==ProcessPriorityClass.High||old==ProcessPriorityClass.RealTime)return;
                bool added=!priorityBackups.ContainsKey(target.Id);
                if(added)priorityBackups[target.Id]=new PriorityBackup{Started=target.Started,Priority=old};
                try{process.PriorityClass=ProcessPriorityClass.AboveNormal;}catch{if(added)priorityBackups.Remove(target.Id);throw;}
            }
            status.Text=T("Приоритет изменён");UpdateGameMonitor();
        }
        bool RestoreGamePriority()
        {
            foreach(var item in priorityBackups.ToList())
            {
                try
                {
                    using(var process=Process.GetProcessById(item.Key))
                        if(process.StartTime.Ticks==item.Value.Started)process.PriorityClass=item.Value.Priority;
                    priorityBackups.Remove(item.Key);
                }
                catch(ArgumentException){priorityBackups.Remove(item.Key);}
                catch(InvalidOperationException){priorityBackups.Remove(item.Key);}
                catch{}
            }
            return priorityBackups.Count==0;
        }

        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct DisplayDevice
        {
            public int Size;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string Name;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string Description;
            public uint Flags;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string Id;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string Key;
        }
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct DevMode
        {
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string DeviceName;
            public ushort SpecVersion,DriverVersion,Size,DriverExtra;
            public uint Fields;
            public int PositionX,PositionY;
            public uint Orientation,FixedOutput;
            public short Color,Duplex,YResolution,TTOption,Collate;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string FormName;
            public ushort LogPixels;
            public uint BitsPerPixel,Width,Height,DisplayFlags,Frequency,ICMMethod,ICMIntent,MediaType,DitherType,Reserved1,Reserved2,PanningWidth,PanningHeight;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct MemoryStatus
        {
            public uint Length,Load;
            public ulong TotalPhysical,AvailablePhysical,TotalPageFile,AvailablePageFile,TotalVirtual,AvailableVirtual,AvailableExtendedVirtual;
        }
        [DllImport("user32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern bool EnumDisplayDevicesW(string device,uint index,ref DisplayDevice data,uint flags);
        [DllImport("user32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern bool EnumDisplaySettingsExW(string device,int mode,ref DevMode data,uint flags);
        [DllImport("user32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern int ChangeDisplaySettingsExW(string device,ref DevMode data,IntPtr window,uint flags,IntPtr param);
        [DllImport("kernel32.dll")]
        static extern bool GlobalMemoryStatusEx(ref MemoryStatus data);
        static DevMode NewDevMode(){return new DevMode{Size=(ushort)Marshal.SizeOf(typeof(DevMode))};}
        List<DisplayInfo> ReadDisplays()
        {
            var list=new List<DisplayInfo>();
            for(uint i=0;i<64;i++)
            {
                var device=new DisplayDevice{Size=Marshal.SizeOf(typeof(DisplayDevice))};
                if(!EnumDisplayDevicesW(null,i,ref device,0))break;
                if((device.Flags&1)==0||(device.Flags&8)!=0)continue;
                DevMode mode;if(!TryCurrentMode(device.Name,out mode))continue;
                list.Add(new DisplayInfo{Name=device.Name,Label=device.Description+" ("+device.Name+")",Primary=(device.Flags&4)!=0});
            }
            return list.OrderByDescending(x=>x.Primary).ToList();
        }
        bool TryCurrentMode(string device,out DevMode mode){mode=NewDevMode();return EnumDisplaySettingsExW(device,-1,ref mode,0);}
        Dictionary<int,DevMode> DisplayModes(string device,DevMode current)
        {
            var modes=new Dictionary<int,DevMode>();
            for(int i=0;i<4096;i++)
            {
                var mode=NewDevMode();if(!EnumDisplaySettingsExW(device,i,ref mode,0))break;
                if(mode.Width==current.Width&&mode.Height==current.Height&&mode.BitsPerPixel==current.BitsPerPixel&&(mode.DisplayFlags&2)==0&&mode.Frequency>1)
                    modes[(int)mode.Frequency]=mode;
            }
            return modes;
        }
        void ChangeRefreshRate(string device,int rate)
        {
            DevMode original;if(!TryCurrentMode(device,out original))throw new InvalidOperationException(T("Недоступно"));
            if(original.Frequency==rate)return;
            var modes=DisplayModes(device,original);DevMode selected;
            if(!modes.TryGetValue(rate,out selected))throw new InvalidOperationException(T("Windows не приняла режим экрана"));
            selected.Fields=0x400000;
            int test=ChangeDisplaySettingsExW(device,ref selected,IntPtr.Zero,2,IntPtr.Zero);
            if(test!=0)throw new InvalidOperationException(T("Windows не приняла режим экрана")+" ("+test+")");
            int result=ChangeDisplaySettingsExW(device,ref selected,IntPtr.Zero,0,IntPtr.Zero);
            if(result!=0)throw new InvalidOperationException(T("Windows не приняла режим экрана")+" ("+result+")");
            bool kept=false;
            try
            {
                if(ShowDialogCard("Частота обновления","Оставить новый режим? Если экран работает нормально, нажми «Оставить». Иначе режим вернётся автоматически.","Оставить","Вернуть",true,15))
                {
                    result=ChangeDisplaySettingsExW(device,ref selected,IntPtr.Zero,1,IntPtr.Zero);
                    if(result!=0)throw new InvalidOperationException(T("Windows не приняла режим экрана")+" ("+result+")");
                    kept=true;
                }
            }
            finally
            {
                if(!kept)
                {
                    original.Fields=0x400000;
                    int revert=ChangeDisplaySettingsExW(device,ref original,IntPtr.Zero,0,IntPtr.Zero);
                    if(revert!=0)throw new InvalidOperationException(T("Windows не приняла режим экрана")+" ("+revert+"). "+T("Параметры экрана"));
                }
                ShowPage("Производительность");
            }
            if(kept)status.Text=T("Частота сохранена")+"  ·  "+rate+" Hz";
        }
        string HardwareSummary()
        {
            string cpu=T("Недоступно"),ram=T("Недоступно");
            try{using(var key=Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))if(key!=null)cpu=Convert.ToString(key.GetValue("ProcessorNameString",cpu)).Trim();}catch{}
            try{var memory=new MemoryStatus{Length=(uint)Marshal.SizeOf(typeof(MemoryStatus))};if(GlobalMemoryStatusEx(ref memory))ram=(memory.TotalPhysical/1073741824.0).ToString("F1",CultureInfo.CurrentCulture)+" GB";}catch{}
            var adapters=new List<string>();
            for(uint i=0;i<64;i++){var device=new DisplayDevice{Size=Marshal.SizeOf(typeof(DisplayDevice))};if(!EnumDisplayDevicesW(null,i,ref device,0))break;if((device.Flags&8)==0&&!String.IsNullOrWhiteSpace(device.Description)&&!adapters.Contains(device.Description))adapters.Add(device.Description);}
            return T("Процессор")+": "+cpu+"\n"+T("Видеокарты")+": "+(adapters.Count==0?T("Недоступно"):String.Join(", ",adapters.ToArray()))+"  ·  "+T("Память")+": "+ram;
        }
    }
}
