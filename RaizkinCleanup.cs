using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace RaizkinOptimizer
{
    internal sealed partial class MainWindow
    {
        const string CleanupStore=@"Software\NorthstarOptimizer\Cleanup";
        bool cleanupRunning;
        CleanupResult latestCleanup;
        sealed class CleanupResult
        {
            public long Bytes,Files,Skipped;
            public long? BinBytes;
            public int BinState;
            public string Date,Error;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct RecycleInfo { public int Size;public long Bytes,Items; }
        [DllImport("shell32.dll",CharSet=CharSet.Unicode,EntryPoint="SHQueryRecycleBinW",ExactSpelling=true)]
        static extern int QueryRecycleBin(string root,ref RecycleInfo info);
        [DllImport("shell32.dll",CharSet=CharSet.Unicode,EntryPoint="SHEmptyRecycleBinW",ExactSpelling=true)]
        static extern int SHEmptyRecycleBin(IntPtr window,string root,uint flags);

        void AddCleanupTranslations()
        {
            AddT("Выбери данные для удаления. Заблокированные файлы будут пропущены.","Choose data to delete. Locked files will be skipped.","Виберіть дані для видалення. Заблоковані файли буде пропущено.");
            AddT("Результат очистки","Cleanup result","Результат очищення");
            AddT("Удалено данных","Data deleted","Даних видалено");
            AddT("Файлов удалено","Files deleted","Файлів видалено");
            AddT("Очистка выполняется…","Cleanup in progress…","Очищення триває…");
            AddT("Очистка завершена","Cleanup complete","Очищення завершено");
            AddT("Объём корзины неизвестен","Recycle Bin size unknown","Обсяг кошика невідомий");
            AddT("Объём корзины приблизительный","Recycle Bin size is approximate","Обсяг кошика приблизний");
            AddT("Корзина не очищена","Recycle Bin was not emptied","Кошик не очищено");
            AddT("Выбери хотя бы один пункт.","Select at least one item.","Виберіть хоча б один пункт.");
            AddT("Размер рассчитан по длине удалённых файлов.","Size is based on deleted file lengths.","Розмір обчислено за довжиною видалених файлів.");
            AddT("Временные файлы","Temporary files","Тимчасові файли");
            AddT("Очистить корзину","Empty Recycle Bin","Очистити кошик");
            AddT("Кэш миниатюр","Thumbnail cache","Кеш ескізів");
            AddT("Очистить выбранное","Clean selected","Очистити вибране");
        }
        string FormatCleanupBytes(long bytes)
        {
            string[] units=language=="EN"?new[]{"B","KB","MB","GB","TB"}:new[]{"Б","КБ","МБ","ГБ","ТБ"};
            double value=Math.Max(0,bytes);int unit=0;
            while(value>=1024&&unit<units.Length-1){value/=1024;unit++;}
            return value.ToString(unit==0?"0":"0.##",CultureInfo.CurrentCulture)+" "+units[unit];
        }
        static long? RecycleSize()
        {
            try{var info=new RecycleInfo{Size=Marshal.SizeOf(typeof(RecycleInfo))};return QueryRecycleBin(null,ref info)==0?(long?)Math.Max(0,info.Bytes):null;}catch{return null;}
        }
        static void DeleteCleanupFiles(string directory,string pattern,CleanupResult result)
        {
            try
            {
                foreach(string file in Directory.EnumerateFiles(directory,pattern,SearchOption.TopDirectoryOnly))
                {
                    try
                    {
                        var info=new FileInfo(file);
                        if(!info.Exists)continue;
                        if((info.Attributes&FileAttributes.ReparsePoint)!=0){result.Skipped++;continue;}
                        long size=info.Length;
                        File.Delete(file);
                        result.Bytes+=size;result.Files++;
                    }
                    catch{result.Skipped++;}
                }
            }
            catch(DirectoryNotFoundException){}
            catch{result.Skipped++;}
        }
        void StartCleanup(bool temp,bool bin,bool thumbs)
        {
            if(cleanupRunning||!(temp||bin||thumbs))return;
            string selected=String.Join(", ",new[]{temp?T("Временные файлы"):null,bin?T("Очистить корзину"):null,thumbs?T("Кэш миниатюр"):null}.Where(x=>x!=null).ToArray());
            if(!Confirm(T("Очистить выбранное без возможности отмены?")+" "+selected))return;
            cleanupRunning=true;ShowPage("Очистка");status.Text=T("Очистка выполняется…");
            ThreadPool.QueueUserWorkItem(_=>{
                var result=new CleanupResult{Date=DateTime.Now.ToString("g",CultureInfo.CurrentCulture)};
                try
                {
                    if(temp)DeleteCleanupFiles(Path.GetTempPath(),"*",result);
                    if(thumbs)DeleteCleanupFiles(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\Windows\Explorer"),"thumbcache_*.db",result);
                    if(bin)
                    {
                        long? before=RecycleSize();
                        int hr=SHEmptyRecycleBin(IntPtr.Zero,null,7);
                        if(hr==0)
                        {
                            result.BinState=1;long? after=RecycleSize();
                            if(before.HasValue&&after.HasValue)result.BinBytes=Math.Max(0,before.Value-after.Value);
                        }
                        else{result.BinState=2;result.Error="0x"+hr.ToString("X8");}
                    }
                }
                catch(Exception ex){result.Error=ex.Message;}
                if(Dispatcher.HasShutdownStarted||Dispatcher.HasShutdownFinished)return;
                Dispatcher.BeginInvoke(new System.Action(()=>{
                    cleanupRunning=false;
                    latestCleanup=result;
                    try
                    {
                        RegStringSet(CleanupStore,"Date",result.Date);
                        RegStringSet(CleanupStore,"Bytes",result.Bytes.ToString(CultureInfo.InvariantCulture));
                        RegStringSet(CleanupStore,"Files",result.Files.ToString(CultureInfo.InvariantCulture));
                        RegStringSet(CleanupStore,"Skipped",result.Skipped.ToString(CultureInfo.InvariantCulture));
                        RegStringSet(CleanupStore,"BinState",result.BinState.ToString(CultureInfo.InvariantCulture));
                        RegStringSet(CleanupStore,"BinBytes",result.BinBytes.HasValue?result.BinBytes.Value.ToString(CultureInfo.InvariantCulture):"");
                        RegStringSet(CleanupStore,"Error",result.Error??"");
                    }catch{}
                    if(currentPage=="Очистка")ShowPage("Очистка");
                    status.Text=T("Очистка завершена")+"  ·  "+FormatCleanupBytes(result.Bytes+(result.BinBytes??0));
                    if(result.Error!=null)status.Text+="  ·  "+result.Error;
                }));
            });
        }
        CleanupResult ReadCleanupResult()
        {
            if(latestCleanup!=null)return latestCleanup;
            string date=RegString(CleanupStore,"Date","");if(String.IsNullOrEmpty(date))return null;
            long bytes,files,skipped,binBytes;int binState;
            Int64.TryParse(RegString(CleanupStore,"Bytes","0"),out bytes);
            Int64.TryParse(RegString(CleanupStore,"Files","0"),out files);
            Int64.TryParse(RegString(CleanupStore,"Skipped","0"),out skipped);
            Int32.TryParse(RegString(CleanupStore,"BinState","0"),out binState);
            bool known=Int64.TryParse(RegString(CleanupStore,"BinBytes",""),out binBytes);
            return new CleanupResult{Date=date,Bytes=bytes,Files=files,Skipped=skipped,BinState=binState,
                BinBytes=known?(long?)binBytes:null,Error=RegString(CleanupStore,"Error","")};
        }
        void CleanupPage()
        {
            content.Children.Add(HeroPanel("Очистка системы","Выбери данные для удаления. Заблокированные файлы будут пропущены.","clean"));
            var result=ReadCleanupResult();
            if(cleanupRunning)Info("Очистка выполняется…","");
            else if(result!=null)
            {
                var card=Card();var panel=new StackPanel();
                panel.Children.Add(new TextBlock{Text=T("Результат очистки"),Foreground=Muted,FontSize=13});
                long total=result.Bytes+(result.BinBytes??0);
                string prefix=result.BinState==1?(result.BinBytes.HasValue?"≈ ":"≥ "):"";
                panel.Children.Add(new TextBlock{Text=prefix+FormatCleanupBytes(total),FontSize=30,FontWeight=FontWeights.SemiBold,Foreground=B("#74D6A4"),Margin=new Thickness(0,3,0,4)});
                string details=T("Файлов удалено")+": "+result.Files+"  ·  "+T("Пропущено")+": "+result.Skipped+"  ·  "+result.Date;
                panel.Children.Add(new TextBlock{Text=details,Foreground=Muted,TextWrapping=TextWrapping.Wrap});
                string note=result.BinState==1?T(result.BinBytes.HasValue?"Объём корзины приблизительный":"Объём корзины неизвестен"):result.BinState==2?T("Корзина не очищена"):T("Размер рассчитан по длине удалённых файлов.");
                panel.Children.Add(new TextBlock{Text=note+(String.IsNullOrEmpty(result.Error)?"":"  ·  "+result.Error),Foreground=Muted,FontSize=12,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,0)});
                card.Child=panel;content.Children.Add(card);
            }
            var options=new StackPanel();content.Children.Add(options);
            var temp=CleanOption(options,"Временные файлы","Удаляет доступные файлы из папки Temp текущего пользователя.",true,"clean");
            var bin=CleanOption(options,"Очистить корзину","Безвозвратно очищает Корзину.",false,"bin");
            var thumbs=CleanOption(options,"Кэш миниатюр","Удаляет доступные файлы кэша миниатюр Проводника.",false,"thumb");
            var clean=ButtonAction("Очистить выбранное",()=>StartCleanup(temp.IsChecked==true,bin.IsChecked==true,thumbs.IsChecked==true));
            System.Action update=()=>{clean.IsEnabled=!cleanupRunning&&(temp.IsChecked==true||bin.IsChecked==true||thumbs.IsChecked==true);};
            foreach(var check in new[]{temp,bin,thumbs}){check.IsEnabled=!cleanupRunning;check.Checked+=(s,e)=>update();check.Unchecked+=(s,e)=>update();}
            update();clean.HorizontalAlignment=HorizontalAlignment.Right;clean.Margin=new Thickness(0,4,0,12);content.Children.Add(clean);
        }
        CheckBox CleanOption(Panel panel,string name,string description,bool selected,string icon)
        {
            var card=Card();var grid=new Grid();grid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            var mark=new Border{Width=37,Height=37,CornerRadius=new CornerRadius(10),Background=B("#303744"),Margin=new Thickness(0,0,14,0),Child=IconPath(icon,Muted,19)};
            ((System.Windows.Shapes.Path)mark.Child).HorizontalAlignment=HorizontalAlignment.Center;grid.Children.Add(mark);
            var copy=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            copy.Children.Add(new TextBlock{Text=T(name),FontSize=15,FontWeight=FontWeights.SemiBold});
            copy.Children.Add(new TextBlock{Text=T(description),Foreground=Muted,Margin=new Thickness(0,3,0,0),TextWrapping=TextWrapping.Wrap});
            Grid.SetColumn(copy,1);grid.Children.Add(copy);
            var check=new CheckBox{IsChecked=selected,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(12,0,0,0)};
            AutomationProperties.SetName(check,T(name));AnimateCheck(check);Grid.SetColumn(check,2);grid.Children.Add(check);
            card.MouseLeftButtonUp+=(s,e)=>{if(check.IsEnabled&&!check.IsMouseOver){check.IsChecked=check.IsChecked!=true;e.Handled=true;}};
            card.Child=grid;card.Padding=new Thickness(18,15,18,15);panel.Children.Add(card);return check;
        }
        void CleanupTemp(){StartCleanup(true,false,false);}
    }
}
