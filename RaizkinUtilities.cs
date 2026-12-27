namespace RaizkinOptimizer
{
    internal sealed partial class MainWindow
    {
        static string PowerPlanLabel(string plan)
        {
            switch(plan)
            {
                case "Balanced": return "Сбалансированный";
                case "High performance": return "Высокая производительность";
                case "Power saver": return "Экономия энергии";
                case "Ultimate Performance": return "Максимальная производительность";
                default: return plan;
            }
        }
        void AddUtilityTranslations()
        {
            AddT("Очистка диска","Disk Cleaner","Очищення диска");
            AddT("Очистить сейчас","Clean Now","Очистити зараз");
            AddT("Контроль памяти","Storage Sense","Контроль пам’яті");
            AddT("Сведения о системе","System Information","Відомості про систему");
            AddT("Просмотреть","View Info","Переглянути");
            AddT("Логические ядра","Logical cores","Логічні ядра");
            AddT("Быстрый запуск","Fast Startup","Швидкий запуск");
            AddT("План питания","Power Plan","План живлення");
            AddT("Выбери режим питания и производительности Windows.","Choose how Windows manages power and performance.","Виберіть режим живлення та продуктивності Windows.");
            AddT("Сбалансированный","Balanced","Збалансований");
            AddT("Высокая производительность","High Performance","Висока продуктивність");
            AddT("Экономия энергии","Power Saver","Економія енергії");
            AddT("Применить план","Apply plan","Застосувати план");
            AddT("Обновления Windows","Windows Updates","Оновлення Windows");
            AddT("Открывает параметры обновлений Windows.","Opens Windows Update settings.","Відкриває параметри оновлень Windows.");
            AddT("Параметры графики","Graphics Settings","Параметри графіки");
            AddT("Открывает параметры графики Windows.","Opens Windows graphics settings.","Відкриває параметри графіки Windows.");
            AddT("Очистка кеша DNS","Flush DNS Cache","Очищення кешу DNS");
            AddT("Очистить","Flush","Очистити");
            AddT("Перезапуск звука","Restart Audio Service","Перезапуск звуку");
            AddT("Перезапускает Windows Audio.","Restarts Windows Audio.","Перезапускає Windows Audio.");
            AddT("Перезапустить","Restart","Перезапустити");
            AddT("Сброс сети","Network Reset","Скидання мережі");
            AddT("Открывает параметры сброса сети Windows.","Opens Windows network reset settings.","Відкриває параметри скидання мережі Windows.");
            AddT("Твик включён","Tweak on","Твік увімкнено");
            AddT("Твик выключен","Tweak off","Твік вимкнено");
            AddT("Состояние твика в Windows","Tweak state in Windows","Стан твіка у Windows");
        }
    }
}
