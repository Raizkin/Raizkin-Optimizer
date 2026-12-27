using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace RaizkinOptimizer
{
    internal sealed class SmoothScrollViewer : ScrollViewer
    {
        static readonly DependencyProperty PositionProperty=DependencyProperty.Register(
            "Position",typeof(double),typeof(SmoothScrollViewer),
            new PropertyMetadata(0.0,(d,e)=>((SmoothScrollViewer)d).ScrollToVerticalOffset((double)e.NewValue)));
        double target;
        bool moving;
        int generation;

        protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
        {
            if(ScrollableHeight<=0){base.OnPreviewMouseWheel(e);return;}
            double start=moving?target:VerticalOffset;
            target=Math.Max(0,Math.Min(ScrollableHeight,start-e.Delta*0.75));
            e.Handled=true;
            if(!SystemParameters.ClientAreaAnimation){ScrollToVerticalOffset(target);return;}
            moving=true;
            int ticket=++generation;
            var animation=new DoubleAnimation(VerticalOffset,target,TimeSpan.FromMilliseconds(230)){
                EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}};
            animation.Completed+=(s,args)=>{
                if(ticket!=generation)return;
                moving=false;
                SetValue(PositionProperty,target);
                BeginAnimation(PositionProperty,null);
                ScrollToVerticalOffset(target);
            };
            BeginAnimation(PositionProperty,animation,System.Windows.Media.Animation.HandoffBehavior.SnapshotAndReplace);
        }
        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            var element=e.OriginalSource as DependencyObject;
            while(element!=null)
            {
                if(element is System.Windows.Controls.Primitives.ScrollBar)
                {
                    ++generation;moving=false;BeginAnimation(PositionProperty,null);break;
                }
                if(!(element is Visual)&&!(element is System.Windows.Media.Media3D.Visual3D))break;
                element=VisualTreeHelper.GetParent(element);
            }
            base.OnPreviewMouseLeftButtonDown(e);
        }
        protected override void OnScrollChanged(ScrollChangedEventArgs e)
        {
            base.OnScrollChanged(e);
            if(!moving)target=VerticalOffset;
        }
        public void ResetPosition()
        {
            ++generation;moving=false;target=0;
            BeginAnimation(PositionProperty,null);ScrollToTop();
        }
    }

    internal sealed partial class MainWindow
    {
        SmoothScrollViewer pageScroller;
        static readonly Dictionary<string,Geometry> iconGeometry=new Dictionary<string,Geometry>{
            {"Панель",Geometry.Parse("M3,10 L12,3 21,10 M5,9 L5,21 10,21 10,14 14,14 14,21 19,21 19,9")},
            {"Производительность",Geometry.Parse("M2,18 L7,12 11,15 16,7 22,4 M3,22 L22,22")},
            {"Твики",Geometry.Parse("M14,6 C16,3 19,3 21,4 L17,8 19,10 23,6 C23,10 21,13 17,13 L7,23 3,19 13,9 C12,8 13,7 14,6")},
            {"Утилиты",Geometry.Parse("M12,2 L21,7 21,17 12,22 3,17 3,7 Z M3,7 L12,12 21,7 M12,12 L12,22")},
            {"Очистка",Geometry.Parse("M14,12 L21,3 M12,10 L17,14 10,22 3,16 8,10 Z M8,15 L5,18 M11,17 L8,21")},
            {"Точки восстановления",Geometry.Parse("M3,7 L10,7 12,10 21,10 21,20 3,20 Z M3,7 L3,4 10,4 13,7")},
            {"DNS-менеджер",Geometry.Parse("M9,3 L15,3 15,8 9,8 Z M3,16 L9,16 9,21 3,21 Z M15,16 L21,16 21,21 15,21 Z M12,8 L12,12 6,12 6,16 M12,12 L18,12 18,16")},
            {"Настройки",Geometry.Parse("M10,3 L14,3 15,6 18,5 21,8 19,11 21,14 19,18 16,17 14,21 10,21 8,18 5,19 3,15 5,12 3,9 6,6 9,7 Z M15,12 A3,3 0 1 1 9,12 A3,3 0 1 1 15,12")},
            {"brand",Geometry.Parse("M12,2 L15,9 22,12 15,15 12,22 9,15 2,12 9,9 Z")},
            {"cpu",Geometry.Parse("M6,6 L18,6 18,18 6,18 Z M9,9 L15,9 15,15 9,15 Z M9,2 L9,6 M15,2 L15,6 M9,18 L9,22 M15,18 L15,22 M2,9 L6,9 M2,15 L6,15 M18,9 L22,9 M18,15 L22,15")},
            {"gpu",Geometry.Parse("M3,6 L21,6 21,17 3,17 Z M3,9 L1,9 1,20 M8,17 L8,20 16,20 16,17 M13,11 A3,3 0 1 1 7,11 A3,3 0 1 1 13,11 M17,10 L19,10")},
            {"ram",Geometry.Parse("M2,7 L22,7 22,16 2,16 Z M5,16 L5,19 M9,16 L9,19 M15,16 L15,19 M19,16 L19,19 M6,10 L9,10 9,13 6,13 Z M12,10 L15,10 15,13 12,13 Z")},
            {"system",Geometry.Parse("M2,4 L22,4 22,17 2,17 Z M8,21 L16,21 M12,17 L12,21")},
            {"disk",Geometry.Parse("M5,4 L19,4 22,14 22,19 2,19 2,14 Z M2,14 L22,14 M16,17 L18,17")},
            {"network",Geometry.Parse("M3,9 C8,4 16,4 21,9 M6,13 C10,9 14,9 18,13 M9,17 C11,15 13,15 15,17 M12,20 L12,20.2")},
            {"search",Geometry.Parse("M16,10 A6,6 0 1 1 4,10 A6,6 0 1 1 16,10 M14,14 L21,21")},
            {"language",Geometry.Parse("M12,2 A10,10 0 1 1 12,22 A10,10 0 1 1 12,2 M2,12 L22,12 M12,2 C7,7 7,17 12,22 C17,17 17,7 12,2")},
            {"down",Geometry.Parse("M4,8 L12,16 20,8")},
            {"clean",Geometry.Parse("M4,15 L14,5 19,10 9,20 Z M16,7 L21,2 M4,15 L2,20 8,21 M10,16 L14,20")},
            {"bin",Geometry.Parse("M4,7 L20,7 M9,7 L9,4 15,4 15,7 M6,7 L7,21 17,21 18,7 M10,11 L10,17 M14,11 L14,17")},
            {"thumb",Geometry.Parse("M3,5 L21,5 21,19 3,19 Z M3,16 L9,10 14,15 17,12 21,16 M16,8 L16,8.2")},
            {"check",Geometry.Parse("M4,12 L9,17 20,6")}
        };
        System.Windows.Shapes.Path IconPath(string name,Brush color,double size)
        {
            Geometry geometry;
            if(!iconGeometry.TryGetValue(name,out geometry))geometry=iconGeometry["brand"];
            return new System.Windows.Shapes.Path{
                Data=geometry,Stroke=color,StrokeThickness=1.8,StrokeStartLineCap=PenLineCap.Round,
                StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,
                Stretch=Stretch.Uniform,Width=size,Height=size,VerticalAlignment=VerticalAlignment.Center,
                IsHitTestVisible=false};
        }
        Border HeroPanel(string title,string description,string icon)
        {
            var grid=new Grid();grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            var left=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
            var mark=new Border{Width=46,Height=46,CornerRadius=new CornerRadius(13),Background=B("#44312F"),Margin=new Thickness(0,0,15,0),Child=IconPath(icon,B("#F18167"),23)};
            ((System.Windows.Shapes.Path)mark.Child).HorizontalAlignment=HorizontalAlignment.Center;left.Children.Add(mark);
            var copy=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            copy.Children.Add(new TextBlock{Text=T(title),FontSize=23,FontWeight=FontWeights.SemiBold,Foreground=Text});
            copy.Children.Add(new TextBlock{Text=T(description),FontSize=14,Foreground=Muted,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,3,0,0)});
            left.Children.Add(copy);grid.Children.Add(left);
            var art=new System.Windows.Shapes.Path{
                Data=Geometry.Parse("M 1,56 C 25,12 60,2 123,13 M 13,60 C 37,22 73,13 128,24 M 26,61 C 50,34 87,25 130,36 M 42,61 C 66,43 99,37 132,46"),
                Stroke=B("#F18167"),StrokeThickness=1.2,Opacity=.38,Width=132,Height=62,Stretch=Stretch.Uniform,IsHitTestVisible=false};
            Grid.SetColumn(art,1);grid.Children.Add(art);
            return new Border{Background=new LinearGradientBrush(ColorOf("#382923"),ColorOf("#2D2420"),0),
                BorderBrush=Line,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(16),
                Padding=new Thickness(20,16,20,16),Margin=new Thickness(0,0,0,14),Child=grid};
        }
        void AnimatePage()
        {
            if(!SystemParameters.ClientAreaAnimation)return;
            var shift=new TranslateTransform(0,0);
            content.RenderTransform=shift;
            var ease=new CubicEase{EasingMode=EasingMode.EaseOut};
            content.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0.65,1,TimeSpan.FromMilliseconds(160)){EasingFunction=ease});
            shift.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(6,0,TimeSpan.FromMilliseconds(200)){EasingFunction=ease});
        }
        void AnimateResults(UIElement element)
        {
            if(SystemParameters.ClientAreaAnimation)
                element.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.6,1,TimeSpan.FromMilliseconds(160)){
                    EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
        }
        BeginStoryboard OpacityAction(string name,double value,int milliseconds)
        {
            var animation=new DoubleAnimation{To=value,Duration=TimeSpan.FromMilliseconds(milliseconds),
                EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}};
            Storyboard.SetTargetName(animation,name);
            Storyboard.SetTargetProperty(animation,new PropertyPath(UIElement.OpacityProperty));
            var storyboard=new Storyboard();storyboard.Children.Add(animation);
            return new BeginStoryboard{Storyboard=storyboard};
        }
        void InstallModernChecks()
        {
            const string xaml=@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type CheckBox}'>
              <Setter Property='Foreground' Value='#F1F4F8'/><Setter Property='Cursor' Value='Hand'/>
              <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='{x:Type CheckBox}'>
              <Grid Background='Transparent'><Grid.ColumnDefinitions><ColumnDefinition Width='Auto'/><ColumnDefinition Width='*'/></Grid.ColumnDefinitions>
              <Border x:Name='Box' Width='23' Height='23' CornerRadius='7' Background='#272D36' BorderBrush='#596474' BorderThickness='1.5' VerticalAlignment='Center'>
              <Path x:Name='Tick' Data='M 3,9 L 7,13 L 15,5' Stroke='#FFFFFF' StrokeThickness='2.3' StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round' Width='16' Height='16' Stretch='Uniform' HorizontalAlignment='Center' VerticalAlignment='Center' Opacity='0'/></Border>
              <ContentPresenter Grid.Column='1' Margin='10,0,0,0' VerticalAlignment='Center' RecognizesAccessKey='True'/>
              </Grid><ControlTemplate.Triggers>
              <Trigger Property='IsChecked' Value='True'><Setter TargetName='Box' Property='Background' Value='#C7472D'/><Setter TargetName='Box' Property='BorderBrush' Value='#EF785D'/><Setter TargetName='Tick' Property='Opacity' Value='1'/></Trigger>
              <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Box' Property='BorderBrush' Value='#F19782'/></Trigger>
              <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Box' Property='BorderBrush' Value='#FFD0C3'/><Setter TargetName='Box' Property='BorderThickness' Value='2'/></Trigger>
              <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.45'/></Trigger>
              </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>";
            Resources[typeof(CheckBox)]=(Style)XamlReader.Parse(ThemeStyle(xaml));
        }
        void InstallModernInputs()
        {
            const string textStyle=@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type TextBox}'>
              <Setter Property='Foreground' Value='#F1F4F8'/><Setter Property='Background' Value='#232831'/><Setter Property='BorderBrush' Value='#343C48'/><Setter Property='BorderThickness' Value='1'/><Setter Property='Padding' Value='12,9'/><Setter Property='CaretBrush' Value='#F18167'/><Setter Property='SelectionBrush' Value='#9B4636'/>
              <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='{x:Type TextBox}'>
              <Border x:Name='Frame' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='9'>
              <ScrollViewer x:Name='PART_ContentHost' Margin='{TemplateBinding Padding}' VerticalAlignment='Center'/></Border>
              <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Frame' Property='BorderBrush' Value='#505B69'/></Trigger>
              <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Frame' Property='BorderBrush' Value='#F18167'/></Trigger>
              <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.45'/></Trigger></ControlTemplate.Triggers>
              </ControlTemplate></Setter.Value></Setter></Style>";
            const string itemStyle=@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type ComboBoxItem}'>
              <Setter Property='Foreground' Value='#F1F4F8'/><Setter Property='Padding' Value='12,8'/><Setter Property='Template'><Setter.Value>
              <ControlTemplate TargetType='{x:Type ComboBoxItem}'><Border x:Name='Item' Background='Transparent' CornerRadius='6' Padding='{TemplateBinding Padding}'>
              <ContentPresenter/></Border><ControlTemplate.Triggers>
              <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='Item' Property='Background' Value='#343C48'/></Trigger>
              <Trigger Property='IsSelected' Value='True'><Setter TargetName='Item' Property='Background' Value='#50352F'/></Trigger>
              </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>";
            const string comboStyle=@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type ComboBox}'>
              <Setter Property='Foreground' Value='#F1F4F8'/><Setter Property='Background' Value='#232831'/><Setter Property='BorderBrush' Value='#343C48'/><Setter Property='Padding' Value='12,9'/>
              <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='{x:Type ComboBox}'>
              <Grid><ToggleButton x:Name='Toggle' Focusable='False' ClickMode='Press' IsChecked='{Binding IsDropDownOpen,Mode=TwoWay,RelativeSource={RelativeSource TemplatedParent}}'>
              <ToggleButton.Template><ControlTemplate TargetType='{x:Type ToggleButton}'>
              <Border x:Name='Frame' Background='{Binding Background,RelativeSource={RelativeSource AncestorType=ComboBox}}' BorderBrush='{Binding BorderBrush,RelativeSource={RelativeSource AncestorType=ComboBox}}' BorderThickness='1' CornerRadius='9'>
              <Path Data='M 2,4 L 7,9 L 12,4' Stroke='#A4AEBB' StrokeThickness='1.7' StrokeStartLineCap='Round' StrokeEndLineCap='Round' Width='12' Height='6' Stretch='Uniform' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,12,0'/></Border>
              <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Frame' Property='BorderBrush' Value='#596474'/></Trigger>
              <Trigger Property='IsChecked' Value='True'><Setter TargetName='Frame' Property='BorderBrush' Value='#F18167'/></Trigger></ControlTemplate.Triggers>
              </ControlTemplate></ToggleButton.Template></ToggleButton>
              <ContentPresenter x:Name='SelectedContent' IsHitTestVisible='False' Margin='12,6,32,6' VerticalAlignment='Center' Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}' ContentStringFormat='{TemplateBinding SelectionBoxItemStringFormat}'/>
              <TextBlock x:Name='EmptyLabel' IsHitTestVisible='False' Text='{TemplateBinding Tag}' Foreground='#A4AEBB' Visibility='Collapsed' Margin='12,6,32,6' VerticalAlignment='Center'/>
              <Popup x:Name='PART_Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>
              <Border MinWidth='{Binding ActualWidth,RelativeSource={RelativeSource TemplatedParent}}' Background='#232831' BorderBrush='#343C48' BorderThickness='1' CornerRadius='9' Padding='4' Margin='0,3,0,0'>
              <Grid><ScrollViewer x:Name='ItemScroll' MaxHeight='{TemplateBinding MaxDropDownHeight}' VerticalScrollBarVisibility='Auto'><ItemsPresenter/></ScrollViewer>
              <TextBlock x:Name='EmptyPopup' Text='{TemplateBinding Tag}' Foreground='#A4AEBB' Padding='12,9' TextWrapping='Wrap' MaxWidth='360' Visibility='Collapsed'/></Grid></Border></Popup></Grid>
              <ControlTemplate.Triggers><Trigger Property='HasItems' Value='False'><Setter TargetName='EmptyLabel' Property='Visibility' Value='Visible'/><Setter TargetName='SelectedContent' Property='Visibility' Value='Collapsed'/><Setter TargetName='ItemScroll' Property='Visibility' Value='Collapsed'/><Setter TargetName='EmptyPopup' Property='Visibility' Value='Visible'/></Trigger>
              <Trigger Property='IsKeyboardFocusWithin' Value='True'><Setter Property='BorderBrush' Value='#F18167'/></Trigger>
              <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.45'/></Trigger></ControlTemplate.Triggers>
              </ControlTemplate></Setter.Value></Setter></Style>";
            Resources[typeof(TextBox)]=(Style)XamlReader.Parse(ThemeStyle(textStyle));
            Resources[typeof(ComboBoxItem)]=(Style)XamlReader.Parse(ThemeStyle(itemStyle));
            Resources[typeof(ComboBox)]=(Style)XamlReader.Parse(ThemeStyle(comboStyle));
        }
        void AnimateCheck(CheckBox check)
        {
            check.Checked+=(s,e)=>FadeCheck(check,true);
            check.Unchecked+=(s,e)=>FadeCheck(check,false);
        }
        void FadeCheck(CheckBox check,bool selected)
        {
            if(!SystemParameters.ClientAreaAnimation)return;
            check.ApplyTemplate();
            var tick=check.Template.FindName("Tick",check) as UIElement;
            if(tick==null)return;
            tick.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(selected?0:1,selected?1:0,TimeSpan.FromMilliseconds(150)){
                EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop});
        }
    }
}
