using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace RaizkinOptimizer
{
    internal sealed partial class MainWindow
    {
        static readonly string[] themeNames={"Системная","Тёмная","Светлая","Фиолетовая","Серая","Классическая"};
        static readonly Dictionary<string,string[]> palettes=new Dictionary<string,string[]>{
            {"Тёмная",new[]{"#1B1714","#1D1916","#2D2420","#44352D","#B29A88","#F3E8DE","#D64D32"}},
            {"Светлая",new[]{"#F5F1ED","#EDE6DF","#FFFCF8","#D7C9BE","#68574C","#30231D","#B73F28"}},
            {"Фиолетовая",new[]{"#191520","#201A29","#2C2338","#453653","#BBA9CE","#F1E8FB","#9256CF"}},
            {"Серая",new[]{"#191B1E","#202226","#292C31","#3D4148","#AAB0BA","#EDF0F4","#667D9B"}},
            {"Классическая",new[]{"#16191E","#1C2027","#242A33","#37414E","#A6B1C0","#F1F4F8","#C7472D"}}
        };
        void AddThemeTranslations()
        {
            AddT("Системная","System","Системна");AddT("Тёмная","Dark","Темна");
            AddT("Светлая","Light","Світла");AddT("Фиолетовая","Purple","Фіолетова");
            AddT("Серая","Gray","Сіра");AddT("Классическая","Classic","Класична");
            AddT("Тема приложения","App theme","Тема програми");
        }
        void LoadTheme()
        {
            string saved=RegString(@"Software\NorthstarOptimizer\Preferences","Theme","Тёмная");
            theme=Array.IndexOf(themeNames,saved)>=0?saved:"Тёмная";
            ApplyPalette(theme);
        }
        void ApplyPalette(string name)
        {
            string resolved=name;
            if(name=="Системная")
                resolved=RegInt(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",0)==1?"Светлая":"Тёмная";
            if(!palettes.ContainsKey(resolved))resolved="Тёмная";
            var p=palettes[resolved];
            var brushes=new[]{Bg,Side,CardBg,Line,Muted,Text,Accent};
            for(int i=0;i<brushes.Length;i++)brushes[i].Color=ColorOf(p[i]);
        }
        string ThemeStyle(string source)
        {
            var colors=new Dictionary<string,Color>(StringComparer.OrdinalIgnoreCase){
                {"#F1F4F8",Text.Color},{"#232831",CardBg.Color},{"#343C48",Line.Color},
                {"#A4AEBB",Muted.Color},{"#F18167",Accent.Color},{"#C7472D",Accent.Color},
                {"#EF785D",Accent.Color},{"#F19782",Accent.Color},{"#FFD0C3",Accent.Color},
                {"#272D36",Bg.Color},{"#596474",Line.Color},{"#505B69",Muted.Color},
                {"#50352F",Line.Color},{"#9B4636",Accent.Color}
            };
            return Regex.Replace(source,@"#[0-9A-Fa-f]{6}",m=>{
                Color color;return colors.TryGetValue(m.Value,out color)?color.ToString():m.Value;
            });
        }
        void ThemeSettings()
        {
            var card=Card();var stack=new StackPanel();
            stack.Children.Add(new TextBlock{Text=T("Тема приложения"),FontSize=18,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,12)});
            var row=new WrapPanel();
            foreach(string name in themeNames)
            {
                string choice=name;var button=Button(T(choice));
                button.MinWidth=105;button.Padding=new Thickness(12,10,12,10);
                if(choice==theme){button.Background=Accent;button.BorderBrush=Accent;button.Foreground=Brushes.White;}
                button.Click+=(s,e)=>{
                    theme=choice;ApplyPalette(choice);
                    try{RegStringSet(@"Software\NorthstarOptimizer\Preferences","Theme",choice);}catch{}
                    InstallModernChecks();InstallModernInputs();UpdateChromeColors();ShowPage("Настройки");
                };
                row.Children.Add(button);
            }
            stack.Children.Add(row);card.Child=stack;content.Children.Add(card);
            Info("О программе","Raizkin Optimizer · Windows");
        }
    }
}
