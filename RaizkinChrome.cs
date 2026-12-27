using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace RaizkinOptimizer
{
    internal sealed partial class MainWindow
    {
        Popup languagePopup;
        [DllImport("dwmapi.dll",PreserveSig=true)]
        static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
        static int ColorRef(Color color){return color.R|(color.G<<8)|(color.B<<16);}
        void UpdateChromeColors()
        {
            var source=PresentationSource.FromVisual(this) as HwndSource;
            if(source==null)return;
            if(source.CompositionTarget!=null)source.CompositionTarget.BackgroundColor=Bg.Color;
            try
            {
                int dark=Bg.Color.R<128?1:0, noBorder=unchecked((int)0xFFFFFFFE), caption=ColorRef(Side.Color), captionText=ColorRef(Text.Color);
                DwmSetWindowAttribute(source.Handle,20,ref dark,4);
                DwmSetWindowAttribute(source.Handle,19,ref dark,4);
                DwmSetWindowAttribute(source.Handle,34,ref noBorder,4);
                DwmSetWindowAttribute(source.Handle,35,ref caption,4);
                DwmSetWindowAttribute(source.Handle,36,ref captionText,4);
            }
            catch(DllNotFoundException){}
            catch(EntryPointNotFoundException){}
        }
        void InstallDarkChrome()
        {
            UseLayoutRounding=true;SnapsToDevicePixels=true;
            try
            {
                using(var icon=System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location))
                {
                    if(icon!=null)
                    {
                        var image=System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(icon.Handle,Int32Rect.Empty,
                            System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                        image.Freeze();Icon=image;
                    }
                }
            }
            catch(Exception){}
            SourceInitialized+=(s,e)=>{
                UpdateChromeColors();
            };
        }
        Border CreateBrandMark()
        {
            var canvas=new Canvas{Width=32,Height=32};
            var letter=new System.Windows.Shapes.Path{
                Data=Geometry.Parse("F0 M9,6 L21,6 25,10 24,15 20,19 25,26 18,26 13,20 11,20 10,26 5,26 Z M13,10 L12,15 18,15 20,13 20,11 19,10 Z"),
                Fill=new LinearGradientBrush(ColorOf("#FFB294"),ColorOf("#F05232"),55),
                IsHitTestVisible=false};
            canvas.Children.Add(letter);
            return new Border{
                Width=30,Height=30,CornerRadius=new CornerRadius(8),Margin=new Thickness(0,0,10,0),
                Background=new LinearGradientBrush(ColorOf("#493029"),ColorOf("#1C1717"),45),
                BorderBrush=B("#805044"),BorderThickness=new Thickness(1),
                Child=new Viewbox{Child=canvas,Stretch=Stretch.Uniform}};
        }
        void AddChromeTranslations()
        {
            AddT("Язык интерфейса","Interface language","Мова інтерфейсу");
            AddT("Твоя библиотека игр","Your game library","Твоя бібліотека ігор");
            AddT("Добавь EXE игры, чтобы запускать её одним нажатием.","Add a game EXE to launch it with one click.","Додай EXE гри, щоб запускати її одним натисканням.");
            AddT("Игра готова к запуску","Ready to launch","Гра готова до запуску");
            AddT("Файл игры не найден. Проверь путь в настройках игры.","Game file not found. Check the game path in its settings.","Файл гри не знайдено. Перевір шлях у налаштуваннях гри.");
        }
        Button CreateLanguageButton()
        {
            var button=Button("");button.Width=101;button.Height=34;button.Padding=new Thickness(8,4,8,4);
            button.Margin=new Thickness(8,8,15,8);button.VerticalAlignment=VerticalAlignment.Center;
            button.ToolTip=T("Язык интерфейса");button.Click+=OpenLanguageMenu;
            System.Windows.Automation.AutomationProperties.SetName(button,T("Язык интерфейса"));
            return button;
        }
        void UpdateLanguageButton()
        {
            if(languageButton==null)return;
            var row=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
            var globe=IconPath("language",Muted,17);globe.Margin=new Thickness(0,0,7,0);row.Children.Add(globe);
            row.Children.Add(new TextBlock{Text=language=="UK"?"UA":language,FontSize=13,FontWeight=FontWeights.SemiBold,Foreground=Text,VerticalAlignment=VerticalAlignment.Center});
            var arrow=IconPath("down",Muted,10);arrow.Margin=new Thickness(6,0,0,0);row.Children.Add(arrow);
            languageButton.Content=row;languageButton.ToolTip=T("Язык интерфейса");
            System.Windows.Automation.AutomationProperties.SetName(languageButton,T("Язык интерфейса"));
        }
        void OpenLanguageMenu(object sender,RoutedEventArgs e)
        {
            if(languagePopup!=null){languagePopup.IsOpen=false;languagePopup=null;return;}
            var popup=new Popup{PlacementTarget=languageButton,Placement=PlacementMode.Bottom,HorizontalOffset=-130,VerticalOffset=3,
                AllowsTransparency=true,StaysOpen=false,PopupAnimation=SystemParameters.ClientAreaAnimation?PopupAnimation.Fade:PopupAnimation.None};
            var panel=new StackPanel();
            panel.Children.Add(new TextBlock{Text=T("Язык интерфейса"),Foreground=Muted,FontSize=12,Margin=new Thickness(10,7,10,8)});
            Button first=null;
            foreach(var choice in new[]{new[]{"RU","Русский"},new[]{"EN","English"},new[]{"UK","Українська"}})
            {
                string code=choice[0];bool selected=language==code;
                var row=new Grid();row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(38)});
                row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
                row.Children.Add(new TextBlock{Text=code=="UK"?"UA":code,Foreground=selected?B("#F19782"):Muted,FontSize=11,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center});
                var name=new TextBlock{Text=choice[1],Foreground=Text,FontSize=14,VerticalAlignment=VerticalAlignment.Center};Grid.SetColumn(name,1);row.Children.Add(name);
                if(selected){var tick=IconPath("check",B("#F19782"),15);Grid.SetColumn(tick,2);row.Children.Add(tick);}
                var item=Button("");item.Content=row;item.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                item.Background=selected?B("#34303A"):Brushes.Transparent;item.BorderThickness=new Thickness(0);
                item.Margin=new Thickness(0,1,0,1);item.Padding=new Thickness(10,8,10,8);
                item.Click+=(s,args)=>{popup.IsOpen=false;SetLanguage(code);};panel.Children.Add(item);
                if(first==null||selected)first=item;
            }
            var frame=new Border{Width=224,Background=CardBg,BorderBrush=Line,BorderThickness=new Thickness(1),
                CornerRadius=new CornerRadius(13),Padding=new Thickness(6),Margin=new Thickness(8),
                Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=16,ShadowDepth=3,Opacity=.4,Color=Colors.Black},Child=panel};
            frame.PreviewKeyDown+=(s,args)=>{if(args.Key==Key.Escape){popup.IsOpen=false;languageButton.Focus();args.Handled=true;}};
            popup.Child=frame;popup.Closed+=(s,args)=>{if(languagePopup==popup)languagePopup=null;};
            languagePopup=popup;popup.IsOpen=true;
            if(first!=null)first.Focus();
        }
    }
}
