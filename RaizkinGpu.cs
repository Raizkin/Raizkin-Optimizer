using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace RaizkinOptimizer
{
    internal sealed partial class MainWindow
    {
        const string GpuBackupStore=@"Software\NorthstarOptimizer\GpuBackups";
        sealed class GpuBackup
        {
            public string Key,Path;
            public override string ToString(){return Path;}
        }
        void AddGpuTranslations()
        {
            AddT("Обзор","Browse","Огляд");
            AddT("Выбрать EXE","Choose EXE","Вибрати EXE");
            AddT("Выбери существующий файл EXE.","Choose an existing EXE file.","Виберіть наявний файл EXE.");
            AddT("Видеокарта для программы","GPU for an app","Відеокарта для програми");
            AddT("Путь к EXE программы","App EXE path","Шлях до EXE програми");
            AddT("Выбери EXE программы. Windows применит предпочтение GPU после её перезапуска. На одном GPU эффект может отсутствовать.","Choose an app EXE. Windows applies the GPU preference after restarting the app. A single GPU may show no difference.","Виберіть EXE програми. Windows застосує перевагу GPU після її перезапуску. З одним GPU ефекту може не бути.");
            AddT("Запросить мощный GPU","Request high performance GPU","Запросити потужний GPU");
            AddT("Вернуть настройку GPU","Restore GPU preference","Повернути налаштування GPU");
            AddT("Сохранённые настройки GPU","Saved GPU preferences","Збережені налаштування GPU");
            AddT("Для этого EXE уже сохранена настройка GPU. Сначала восстанови её.","A GPU backup already exists for this EXE. Restore it first.","Для цього EXE вже збережено налаштування GPU. Спочатку відновіть його.");
            AddT("Запросить высокую производительность для выбранного EXE?","Request high performance for the selected EXE?","Запросити високу продуктивність для вибраного EXE?");
            AddT("Настройка GPU сохранена. Перезапусти программу.","GPU preference saved. Restart the app.","Налаштування GPU збережено. Перезапустіть програму.");
            AddT("Вернуть прежнюю настройку GPU?","Restore the previous GPU preference?","Повернути попереднє налаштування GPU?");
        }
        string ValidGpuExe(string value)
        {
            string path=(value??"").Trim().Trim('"');
            if(!String.Equals(Path.GetExtension(path),".exe",StringComparison.OrdinalIgnoreCase)||!File.Exists(path))
                throw new InvalidOperationException(T("Выбери существующий файл EXE."));
            return Path.GetFullPath(path);
        }
        void BrowseExe(TextBox target,TextBox name)
        {
            var dialog=new OpenFileDialog{Filter="Executable (*.exe)|*.exe",CheckFileExists=true,Title=T("Выбрать EXE")};
            if(dialog.ShowDialog(this)!=true)return;
            target.Text=dialog.FileName;
            if(name!=null&&String.IsNullOrWhiteSpace(name.Text))name.Text=Path.GetFileNameWithoutExtension(dialog.FileName);
        }
        TextBox GpuInput(StackPanel panel,string label,string value)
        {
            panel.Children.Add(new TextBlock{Text=T(label),Foreground=Muted,FontSize=12,Margin=new Thickness(0,7,0,4)});
            var input=GpuTextBox(label,value);panel.Children.Add(input);return input;
        }
        TextBox GpuTextBox(string label,string value)
        {
            var input=new TextBox{Text=value??"",Background=Bg,Foreground=Text,BorderBrush=Line,Padding=new Thickness(10,8,10,8),MinWidth=180};
            System.Windows.Automation.AutomationProperties.SetName(input,T(label));return input;
        }
        Button GpuSecondary(string label,System.Action action)
        {
            var button=Button(label);button.Margin=new Thickness(6,0,0,0);
            button.Click+=(s,e)=>{try{action();}catch(Exception ex){Message(T("Ошибка")+" "+ex.Message);}};
            return button;
        }
        static string GpuKey(string path)
        {
            using(var sha=SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(Path.GetFullPath(path).ToUpperInvariant()))).Replace("-","");
        }
        List<GpuBackup> ReadGpuBackups()
        {
            var result=new List<GpuBackup>();
            try
            {
                using(var legacy=Registry.CurrentUser.OpenSubKey(GameGpuBackupPath))
                    if(legacy!=null&&Convert.ToInt32(legacy.GetValue("Active",0))==1)
                        result.Add(new GpuBackup{Key=GameGpuBackupPath,Path=Convert.ToString(legacy.GetValue("Path",""))});
                using(var root=Registry.CurrentUser.OpenSubKey(GpuBackupStore))
                    if(root!=null)foreach(string id in root.GetSubKeyNames())
                        using(var item=root.OpenSubKey(id))
                            if(item!=null&&Convert.ToInt32(item.GetValue("Active",0))==1)
                                result.Add(new GpuBackup{Key=GpuBackupStore+"\\"+id,Path=Convert.ToString(item.GetValue("Path",""))});
            }catch{}
            return result.Where(x=>!String.IsNullOrWhiteSpace(x.Path)).ToList();
        }
        void SetGpuPreference(string input)
        {
            string path=ValidGpuExe(input);
            if(ReadGpuBackups().Any(x=>String.Equals(x.Path,path,StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException(T("Для этого EXE уже сохранена настройка GPU. Сначала восстанови её."));
            if(!Confirm("Запросить высокую производительность для выбранного EXE?"))return;
            string backupPath=GpuBackupStore+"\\"+GpuKey(path);
            using(var source=Registry.CurrentUser.OpenSubKey(GpuPreferencesPath))
            using(var backup=Registry.CurrentUser.CreateSubKey(backupPath))
            {
                bool exists=source!=null&&source.GetValueNames().Contains(path,StringComparer.OrdinalIgnoreCase);
                if(exists&&source.GetValueKind(path)!=RegistryValueKind.String)throw new InvalidOperationException("Unsupported GPU preference type.");
                backup.SetValue("Path",path,RegistryValueKind.String);backup.SetValue("Exists",exists?1:0,RegistryValueKind.DWord);
                backup.SetValue("Value",exists?Convert.ToString(source.GetValue(path)):"",RegistryValueKind.String);
                backup.SetValue("Active",1,RegistryValueKind.DWord);
            }
            try
            {
                using(var key=Registry.CurrentUser.CreateSubKey(GpuPreferencesPath))
                {
                    string previous=Convert.ToString(key.GetValue(path,""));
                    var parts=previous.Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries).Where(x=>!x.TrimStart().StartsWith("GpuPreference=",StringComparison.OrdinalIgnoreCase)).ToList();
                    parts.Add("GpuPreference=2");key.SetValue(path,String.Join(";",parts)+";",RegistryValueKind.String);
                }
            }
            catch{try{RestoreGpuPreference(new GpuBackup{Key=backupPath,Path=path},false);}catch{}throw;}
            ShowPage("Производительность");status.Text=T("Настройка GPU сохранена. Перезапусти программу.");
        }
        void RestoreGpuPreference(GpuBackup backup,bool confirm=true)
        {
            if(backup==null)return;
            if(confirm&&!Confirm("Вернуть прежнюю настройку GPU?"))return;
            using(var item=Registry.CurrentUser.OpenSubKey(backup.Key))
            {
                if(item==null||Convert.ToInt32(item.GetValue("Active",0))!=1)return;
                string path=Convert.ToString(item.GetValue("Path",""));
                if(String.IsNullOrWhiteSpace(path))throw new InvalidOperationException("Missing GPU preference backup path.");
                using(var key=Registry.CurrentUser.CreateSubKey(GpuPreferencesPath))
                {
                    if(Convert.ToInt32(item.GetValue("Exists",0))==0)key.DeleteValue(path,false);
                    else key.SetValue(path,Convert.ToString(item.GetValue("Value","")),RegistryValueKind.String);
                }
            }
            Registry.CurrentUser.DeleteSubKeyTree(backup.Key,false);
            if(confirm){ShowPage("Производительность");status.Text=T("Исходные параметры восстановлены.");}
        }
        void GamingGpuCard()
        {
            var card=Card();var panel=new StackPanel();
            panel.Children.Add(new TextBlock{Text=T("Видеокарта для программы"),FontSize=20,FontWeight=FontWeights.SemiBold});
            panel.Children.Add(new TextBlock{Text=T("Выбери EXE программы. Windows применит предпочтение GPU после её перезапуска. На одном GPU эффект может отсутствовать."),Foreground=Muted,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,8)});
            var path=GpuInput(panel,"Путь к EXE программы","");
            var row=new WrapPanel();
            row.Children.Add(GpuSecondary("Обзор",()=>BrowseExe(path,null)));
            row.Children.Add(ButtonAction("Запросить мощный GPU",()=>SetGpuPreference(path.Text)));
            panel.Children.Add(row);
            var backups=ReadGpuBackups();
            if(backups.Count>0)
            {
                panel.Children.Add(new TextBlock{Text=T("Сохранённые настройки GPU"),Foreground=Muted,FontSize=12,Margin=new Thickness(0,10,0,4)});
                var picker=new ComboBox{ItemsSource=backups,SelectedIndex=0,HorizontalAlignment=HorizontalAlignment.Stretch,Margin=new Thickness(0,0,0,8)};
                panel.Children.Add(picker);
                panel.Children.Add(ButtonAction("Вернуть настройку GPU",()=>RestoreGpuPreference(picker.SelectedItem as GpuBackup)));
            }
            card.Child=panel;content.Children.Add(card);
        }
    }
}
