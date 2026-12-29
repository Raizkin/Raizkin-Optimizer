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
        void ImproveTweakDescriptions()
        {
            DescribeTweak("Отключить запись Xbox Game Bar",
                "Отключает фоновый захват игровых клипов для текущего пользователя. Оверлей Game Bar остаётся доступен; прирост плавности зависит от системы.",
                "Disables background game clip capture for this user. The Game Bar overlay stays available; any smoothness improvement depends on the system.",
                "Вимикає фоновий запис ігрових кліпів для цього користувача. Оверлей Game Bar залишається доступним; вплив на плавність залежить від системи.");
            DescribeTweak("Игровой режим",
                "Включает игровой режим Windows, который управляет фоновыми задачами во время игры. Прирост FPS зависит от системы.",
                "Enables Windows Game Mode, which manages background tasks while you play. FPS gains depend on the system.",
                "Вмикає ігровий режим Windows, який керує фоновими завданнями під час гри. Приріст FPS залежить від системи.");
            DescribeTweak("Отключить ускорение мыши",
                "Отключает ускорение указателя Windows для более предсказуемого движения мыши. Игры с raw input могут не измениться.",
                "Disables Windows pointer acceleration for more predictable mouse movement. Games using raw input may be unaffected.",
                "Вимикає прискорення вказівника Windows для передбачуванішого руху миші. Ігри з raw input можуть не змінитися.");
            DescribeTweak("Оптимизация оконных игр",
                "Включает оптимизацию совместимых игр DirectX 10/11 в оконном и безрамочном режиме. Перезапусти игру после изменения.",
                "Enables optimizations for compatible DirectX 10/11 games in windowed and borderless modes. Restart the game afterward.",
                "Вмикає оптимізацію сумісних ігор DirectX 10/11 у вікні та без рамки. Після зміни перезапусти гру.");
            DescribeTweak("Включить HAGS",
                "Включает аппаратное планирование GPU на совместимых видеокартах и драйверах. Может не повысить FPS; нужна перезагрузка.",
                "Enables hardware GPU scheduling on compatible graphics cards and drivers. It may not improve FPS; a restart is required.",
                "Вмикає апаратне планування GPU на сумісних відеокартах і драйверах. Може не підвищити FPS; потрібне перезавантаження.");
        }
    }
}
