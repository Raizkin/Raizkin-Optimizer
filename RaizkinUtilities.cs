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
            AddT("План питания","Power Plan","План живлення");
            AddT("Сбалансированный","Balanced","Збалансований");
            AddT("Высокая производительность","High Performance","Висока продуктивність");
            AddT("Экономия энергии","Power Saver","Економія енергії");
            AddT("Максимальная производительность","Ultimate Performance","Максимальна продуктивність");
            AddT("Применить план","Apply plan","Застосувати план");
            AddT("План отсутствует в списке Windows","Plan is not available in Windows","Плану немає у списку Windows");
            AddT("Активирован план","Power plan activated","Активовано план");
        }
    }
}
