using System;
using Microsoft.Win32;

namespace RaizkinOptimizer
{
    internal sealed partial class MainWindow
    {
        const string ExplorerAdvanced=@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
        const string PreferenceBackups=@"Software\NorthstarOptimizer\Backups\Preferences";

        void AddExtraPreference(string id,string name,string en,string uk,string description,string enDescription,string ukDescription,
            string category,string path,string value,int defaultValue,int onValue,bool explorerRestart=false)
        {
            AddT(name,en,uk);AddT(description,enDescription,ukDescription);
            tweaks.Add(new Tweak{
                Name=name,Description=description,Category=category,Ready=true,RequiresExplorerRestart=explorerRestart,
                Read=()=>RegInt(path,value,defaultValue)==onValue,
                Write=enabled=>WriteExtraPreference(id,path,value,defaultValue,onValue,enabled)
            });
        }
        void WriteExtraPreference(string id,string path,string value,int defaultValue,int onValue,bool enabled)
        {
            string backupPath=PreferenceBackups+@"\"+id;
            if(enabled)
            {
                using(var backup=Registry.CurrentUser.CreateSubKey(backupPath))
                using(var source=Registry.CurrentUser.OpenSubKey(path))
                {
                    if(Convert.ToInt32(backup.GetValue("Active",0))!=1)
                    {
                        bool exists=source!=null&&Array.Exists(source.GetValueNames(),n=>String.Equals(n,value,StringComparison.OrdinalIgnoreCase));
                        if(exists&&source.GetValueKind(value)!=RegistryValueKind.DWord)
                            throw new InvalidOperationException("Неподдерживаемый тип параметра Windows.");
                        backup.SetValue("Exists",exists?1:0,RegistryValueKind.DWord);
                        backup.SetValue("Value",exists?Convert.ToInt32(source.GetValue(value)):defaultValue,RegistryValueKind.DWord);
                        backup.SetValue("Active",1,RegistryValueKind.DWord);
                    }
                }
                RegSet(path,value,onValue);
            }
            else
            {
                using(var backup=Registry.CurrentUser.OpenSubKey(backupPath))
                using(var target=Registry.CurrentUser.CreateSubKey(path))
                {
                    if(backup!=null&&Convert.ToInt32(backup.GetValue("Active",0))==1)
                    {
                        if(Convert.ToInt32(backup.GetValue("Exists",0))==0)target.DeleteValue(value,false);
                        else target.SetValue(value,Convert.ToInt32(backup.GetValue("Value",defaultValue)),RegistryValueKind.DWord);
                    }
                    else target.SetValue(value,defaultValue,RegistryValueKind.DWord);
                }
                Registry.CurrentUser.DeleteSubKeyTree(backupPath,false);
            }
        }
        void AddExtraTweaks()
        {
            AddExtraPreference("gameaudio","Отключить звук в игровых клипах","Disable game clip audio","Вимкнути звук в ігрових кліпах",
                "Выключает запись системного звука в клипах Xbox Game Bar.","Turns off system audio capture in Xbox Game Bar clips.","Вимикає запис системного звуку в кліпах Xbox Game Bar.",
                "Игры",gameDvr,"AudioCaptureEnabled",1,0);
            AddExtraPreference("gamecursor","Скрыть курсор в игровых клипах","Hide cursor in game clips","Приховати курсор в ігрових кліпах",
                "Не показывает указатель мыши в клипах Xbox Game Bar.","Hides the mouse pointer in Xbox Game Bar clips.","Не показує вказівник миші в кліпах Xbox Game Bar.",
                "Игры",gameDvr,"CursorCaptureEnabled",1,0);
            AddExtraPreference("extensions","Показывать расширения файлов","Show file extensions","Показувати розширення файлів",
                "Показывает расширения файлов в Проводнике.","Shows file extensions in File Explorer.","Показує розширення файлів у Провіднику.",
                "Внешний вид",ExplorerAdvanced,"HideFileExt",1,0,true);
            AddExtraPreference("hidden","Показывать скрытые файлы","Show hidden files","Показувати приховані файли",
                "Показывает скрытые файлы и папки в Проводнике.","Shows hidden files and folders in File Explorer.","Показує приховані файли й папки у Провіднику.",
                "Внешний вид",ExplorerAdvanced,"Hidden",2,1,true);
            AddExtraPreference("thispc","Открывать Проводник на этом компьютере","Open Explorer to This PC","Відкривати Провідник на цьому комп’ютері",
                "Открывает новые окна Проводника на странице «Этот компьютер».","Opens new File Explorer windows to This PC.","Відкриває нові вікна Провідника на сторінці «Цей комп’ютер».",
                "Внешний вид",ExplorerAdvanced,"LaunchTo",2,1);
            AddExtraPreference("fullpath","Показывать полный путь","Show full folder path","Показувати повний шлях",
                "Показывает полный путь в заголовке Проводника.","Shows the full folder path in the Explorer title bar.","Показує повний шлях у заголовку Провідника.",
                "Внешний вид",@"Software\Microsoft\Windows\CurrentVersion\Explorer\CabinetState","FullPath",0,1,true);
            AddExtraPreference("recent","Скрыть недавние файлы","Hide recent files","Приховати нещодавні файли",
                "Скрывает список недавних файлов в Проводнике.","Hides recent files in File Explorer.","Приховує список нещодавніх файлів у Провіднику.",
                "Приватность",ExplorerAdvanced,"ShowRecent",1,0,true);
            AddExtraPreference("frequent","Скрыть частые папки","Hide frequent folders","Приховати часті папки",
                "Скрывает часто используемые папки в Проводнике.","Hides frequently used folders in File Explorer.","Приховує часто використовувані папки у Провіднику.",
                "Приватность",ExplorerAdvanced,"ShowFrequent",1,0,true);
            AddExtraPreference("taskview","Скрыть представление задач","Hide Task View","Приховати перегляд завдань",
                "Убирает кнопку представления задач с панели задач.","Removes the Task View button from the taskbar.","Прибирає кнопку перегляду завдань із панелі завдань.",
                "Внешний вид",ExplorerAdvanced,"ShowTaskViewButton",1,0,true);
            AddExtraPreference("search","Скрыть поиск на панели задач","Hide taskbar search","Приховати пошук на панелі завдань",
                "Скрывает поле или значок поиска на панели задач.","Hides the search box or icon on the taskbar.","Приховує поле або значок пошуку на панелі завдань.",
                "Внешний вид",@"Software\Microsoft\Windows\CurrentVersion\Search","SearchboxTaskbarMode",1,0,true);
            AddExtraPreference("transparency","Отключить прозрачность Windows","Disable Windows transparency","Вимкнути прозорість Windows",
                "Отключает эффекты прозрачности интерфейса Windows.","Disables Windows transparency effects.","Вимикає ефекти прозорості інтерфейсу Windows.",
                "Внешний вид",@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","EnableTransparency",1,0);
            AddExtraPreference("advertising","Отключить рекламный идентификатор","Disable advertising ID","Вимкнути рекламний ідентифікатор",
                "Отключает рекламный идентификатор текущего пользователя.","Disables the current user's advertising ID.","Вимикає рекламний ідентифікатор поточного користувача.",
                "Приватность",@"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo","Enabled",1,0);
            AddExtraPreference("syncnotes","Скрыть уведомления синхронизации","Hide sync provider notifications","Приховати сповіщення синхронізації",
                "Скрывает уведомления поставщиков синхронизации в Проводнике.","Hides sync provider notifications in File Explorer.","Приховує сповіщення постачальників синхронізації у Провіднику.",
                "Внешний вид",ExplorerAdvanced,"ShowSyncProviderNotifications",1,0,true);
            AddExtraPreference("expand","Разворачивать текущую папку","Expand current folder","Розгортати поточну папку",
                "Разворачивает текущую папку в области навигации Проводника.","Expands the current folder in the Explorer navigation pane.","Розгортає поточну папку в області навігації Провідника.",
                "Внешний вид",ExplorerAdvanced,"NavPaneExpandToCurrentFolder",0,1,true);
            AddExtraPreference("separate","Отдельный процесс Проводника","Launch folder windows separately","Окремий процес Провідника",
                "Запускает окна папок в отдельном процессе Проводника.","Runs folder windows in a separate Explorer process.","Запускає вікна папок в окремому процесі Провідника.",
                "Общее",ExplorerAdvanced,"SeparateProcess",0,1);
            AddExtraPreference("checkboxes","Флажки выбора файлов","File selection check boxes","Прапорці вибору файлів",
                "Показывает флажки для выбора файлов и папок.","Shows check boxes for selecting files and folders.","Показує прапорці для вибору файлів і папок.",
                "Внешний вид",ExplorerAdvanced,"AutoCheckSelect",0,1,true);
            AddExtraPreference("apptracking","Отключить отслеживание запусков","Disable app launch tracking","Вимкнути відстеження запусків",
                "Отключает учёт запусков приложений для списка часто используемых программ.","Stops tracking app launches for frequently used programs.","Вимикає облік запусків програм для списку часто вживаних програм.",
                "Приватность",ExplorerAdvanced,"Start_TrackProgs",1,0);
            AddExtraPreference("documenttracking","Отключить историю документов","Disable document history","Вимкнути історію документів",
                "Отключает хранение истории недавно открытых документов Windows.","Disables Windows tracking of recently opened documents.","Вимикає збереження історії нещодавно відкритих документів Windows.",
                "Приватность",ExplorerAdvanced,"Start_TrackDocs",1,0);
            AddExtraPreference("badges","Скрыть значки уведомлений приложений","Hide taskbar app badges","Приховати позначки сповіщень програм",
                "Скрывает счётчики и точки уведомлений на значках панели задач. Сами уведомления остаются включены.",
                "Hides notification dots and counters on taskbar icons. Notifications remain enabled.",
                "Приховує лічильники й крапки на значках панелі завдань. Сповіщення залишаються ввімкненими.",
                "Внешний вид",ExplorerAdvanced,"TaskbarBadges",1,0,true);
            AddExtraPreference("desktopbutton","Показывать кнопку рабочего стола","Show desktop button","Показувати кнопку робочого столу",
                "Показывает кнопку сворачивания окон в конце панели задач в поддерживаемых версиях Windows 11.",
                "Shows the desktop button at the end of the taskbar on supported Windows 11 versions.",
                "Показує кнопку робочого столу в кінці панелі завдань у підтримуваних версіях Windows 11.",
                "Внешний вид",ExplorerAdvanced,"TaskbarSD",0,1,true);
            AddExtraPreference("titleaccent","Акцентный цвет заголовков","Accent color on title bars","Акцентний колір заголовків",
                "Окрашивает поддерживаемые заголовки окон и рамки в выбранный в Windows цвет.",
                "Uses the Windows accent color on supported window title bars and borders.",
                "Застосовує колір акценту Windows до підтримуваних заголовків і рамок вікон.",
                "Внешний вид",@"Software\Microsoft\Windows\DWM","ColorPrevalence",0,1);
            AddExtraPreference("taskaccent","Акцентный цвет панели задач","Accent color on taskbar","Акцентний колір панелі завдань",
                "Разрешает акцентный цвет для панели задач и меню «Пуск», когда это поддерживает тема Windows.",
                "Allows the accent color on the taskbar and Start menu when supported by the Windows theme.",
                "Дозволяє колір акценту для панелі завдань і меню «Пуск», якщо це підтримує тема Windows.",
                "Внешний вид",@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","ColorPrevalence",0,1);
            AddExtraPreference("libraries","Показывать библиотеки","Show Libraries","Показувати бібліотеки",
                "Добавляет раздел «Библиотеки» в область навигации Проводника.",
                "Adds Libraries to the File Explorer navigation pane.",
                "Додає розділ «Бібліотеки» до області навігації Провідника.",
                "Внешний вид",ExplorerAdvanced,"NavPaneShowLibraries",0,1,true);
            AddExtraPreference("allfolders","Показывать все папки в навигации","Show all folders in navigation","Показувати всі папки в навігації",
                "Разворачивает дерево навигации Проводника, включая дополнительные системные расположения.",
                "Expands Explorer navigation to include additional system locations.",
                "Розгортає дерево навігації Провідника, зокрема додаткові системні розташування.",
                "Внешний вид",ExplorerAdvanced,"NavPaneShowAllFolders",0,1,true);
            AddExtraPreference("filecolors","Выделять сжатые и зашифрованные файлы","Color compressed and encrypted files","Виділяти стиснені й зашифровані файли",
                "Показывает имена сжатых и зашифрованных файлов разными цветами в Проводнике.",
                "Displays compressed and encrypted file names in different colors in Explorer.",
                "Показує імена стиснених і зашифрованих файлів різними кольорами у Провіднику.",
                "Внешний вид",ExplorerAdvanced,"ShowCompColor",0,1,true);
        }
    }
}
