using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace RaizkinOptimizer
{
    internal sealed partial class MainWindow
    {
        string[] dashboardData;
        TextBlock[] dashboardValues;
        bool dashboardLoading;
        [DllImport("kernel32.dll",SetLastError=true)]
        static extern bool GetLogicalProcessorInformationEx(int relationship,IntPtr buffer,ref uint length);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern SafeFileHandle CreateFile(string name,uint access,uint share,IntPtr security,uint creation,uint flags,IntPtr template);
        [DllImport("kernel32.dll",SetLastError=true)]
        static extern bool DeviceIoControl(SafeFileHandle handle,uint code,byte[] input,uint inputSize,byte[] output,uint outputSize,out uint returned,IntPtr overlapped);
        [DllImport("kernel32.dll",SetLastError=true)]
        static extern uint GetSystemFirmwareTable(uint provider,uint id,byte[] buffer,uint size);
        static string ReadMemoryType()
        {
            try
            {
                const uint rsmb=0x52534D42;
                uint size=GetSystemFirmwareTable(rsmb,0,null,0);
                if(size<12||size>16777216)return "";
                byte[] data=new byte[size];
                if(GetSystemFirmwareTable(rsmb,0,data,size)!=size)return "";
                int pos=8;
                while(pos+4<=data.Length)
                {
                    int kind=data[pos],length=data[pos+1];
                    if(length<4||pos+length>data.Length)break;
                    if(kind==17&&length>0x12&&BitConverter.ToUInt16(data,pos+0x0C)!=0)
                    {
                        switch(data[pos+0x12])
                        {
                            case 0x12:return "DDR";
                            case 0x13:return "DDR2";
                            case 0x18:return "DDR3";
                            case 0x1A:return "DDR4";
                            case 0x22:return "DDR5";
                            case 0x23:return "LPDDR5";
                        }
                    }
                    if(kind==127)break;
                    int next=pos+length;
                    while(next+1<data.Length&&(data[next]!=0||data[next+1]!=0))next++;
                    pos=next+2;
                }
            }catch{}
            return "";
        }
        static string SingleDiskFromRegistry()
        {
            var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using(var root=Registry.LocalMachine.OpenSubKey(@"HARDWARE\DEVICEMAP\Scsi"))
                    if(root!=null)CollectDiskNames(root,0,names);
            }catch{}
            return names.Count==1?names.First():"";
        }
        static void CollectDiskNames(RegistryKey key,int depth,HashSet<string> names)
        {
            if(depth>5)return;
            foreach(string child in key.GetSubKeyNames())
            using(var sub=key.OpenSubKey(child))
            {
                if(sub==null)continue;
                if(child.StartsWith("Logical Unit Id",StringComparison.OrdinalIgnoreCase))
                {
                    string type=Convert.ToString(sub.GetValue("DeviceType",""));
                    string name=Convert.ToString(sub.GetValue("Identifier","")).Trim();
                    if(type=="DiskPeripheral"&&name.Length>0)names.Add(System.Text.RegularExpressions.Regex.Replace(name,@"\s{2,}"," "));
                }
                else CollectDiskNames(sub,depth+1,names);
            }
        }
        static string PhysicalCoreCount()
        {
            uint length=0;GetLogicalProcessorInformationEx(0,IntPtr.Zero,ref length);
            if(length==0)return "";
            IntPtr buffer=Marshal.AllocHGlobal((int)length);
            try
            {
                if(!GetLogicalProcessorInformationEx(0,buffer,ref length))return "";
                int count=0,offset=0;
                while(offset+8<=length)
                {
                    int size=Marshal.ReadInt32(buffer,offset+4);
                    if(size<8||offset+size>length)break;
                    if(Marshal.ReadInt32(buffer,offset)==0)count++;
                    offset+=size;
                }
                return count>0?count.ToString():"";
            }
            finally{Marshal.FreeHGlobal(buffer);}
        }
        static string SystemDiskModel(string drive)
        {
            try
            {
                using(var volume=CreateFile(@"\\.\"+drive.TrimEnd('\\'),0,3,IntPtr.Zero,3,0,IntPtr.Zero))
                {
                    byte[] number=new byte[12];uint returned;
                    if(volume.IsInvalid||!DeviceIoControl(volume,0x2D1080,null,0,number,12,out returned,IntPtr.Zero)||returned<12)return "";
                    uint disk=BitConverter.ToUInt32(number,4);
                    using(var physical=CreateFile(@"\\.\PhysicalDrive"+disk,0,3,IntPtr.Zero,3,0,IntPtr.Zero))
                    {
                        byte[] query=new byte[12],descriptor=new byte[4096];
                        if(physical.IsInvalid||!DeviceIoControl(physical,0x2D1400,query,12,descriptor,4096,out returned,IntPtr.Zero)||returned<32)return "";
                        Func<int,string> read=offset=>{
                            uint start=BitConverter.ToUInt32(descriptor,offset);
                            if(start==0||start>=returned)return "";
                            int end=(int)start;while(end<returned&&descriptor[end]!=0)end++;
                            return System.Text.Encoding.ASCII.GetString(descriptor,(int)start,end-(int)start).Trim();
                        };
                        string vendor=read(12),product=read(16);
                        return product.StartsWith(vendor,StringComparison.OrdinalIgnoreCase)?product:(vendor+" "+product).Trim();
                    }
                }
            }catch{return "";}
        }
        static string Capacity(ulong bytes)
        {
            return (bytes / 1073741824.0).ToString("F1", CultureInfo.CurrentCulture)+" GB";
        }
        static List<Dictionary<string,object>> QueryHardware(string query,params string[] fields)
        {
            var rows=new List<Dictionary<string,object>>();
            try
            {
                var options=new EnumerationOptions{Timeout=TimeSpan.FromSeconds(4),ReturnImmediately=true};
                using(var searcher=new ManagementObjectSearcher(new ManagementScope(@"\\.\root\cimv2"),new ObjectQuery(query),options))
                using(var results=searcher.Get())
                foreach(ManagementObject item in results)
                {
                    using(item)
                    {
                        var row=new Dictionary<string,object>();
                        foreach(string field in fields)try{row[field]=item[field];}catch{}
                        rows.Add(row);
                    }
                }
            }catch{}
            return rows;
        }
        static string HardwareValue(Dictionary<string,object> row,string field)
        {
            object value;
            return row!=null&&row.TryGetValue(field,out value)&&value!=null?Convert.ToString(value,CultureInfo.CurrentCulture).Trim():"";
        }
        static ulong HardwareNumber(Dictionary<string,object> row,string field)
        {
            ulong result;return UInt64.TryParse(HardwareValue(row,field),out result)?result:0;
        }
        static string ReadGpuMemory(string name)
        {
            try
            {
                using(var root=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Video"))
                {
                    if(root==null)return "";
                    foreach(string id in root.GetSubKeyNames())
                    using(var key=root.OpenSubKey(id+@"\0000"))
                    {
                        if(key==null)continue;
                        string desc=Convert.ToString(key.GetValue("DriverDesc",""));
                        if(!String.Equals(desc,name,StringComparison.OrdinalIgnoreCase))continue;
                        object raw=key.GetValue("HardwareInformation.qwMemorySize");
                        ulong bytes=raw is byte[]&&((byte[])raw).Length>=8?BitConverter.ToUInt64((byte[])raw,0):raw is long?unchecked((ulong)(long)raw):0;
                        if(bytes>0)return Capacity(bytes);
                    }
                }
            }catch{}
            return "";
        }
        string[] ReadDashboardHardware()
        {
            var data=new string[10];
            var cpus=QueryHardware("SELECT Name,NumberOfCores FROM Win32_Processor","Name","NumberOfCores");
            data[0]=String.Join(" / ",cpus.Select(x=>HardwareValue(x,"Name")).Where(x=>x.Length>0).Distinct().ToArray());
            ulong cores=0;foreach(var cpu in cpus)cores+=HardwareNumber(cpu,"NumberOfCores");
            data[1]=cores>0?cores.ToString():"";
            if(String.IsNullOrWhiteSpace(data[0]))try
            {
                using(var key=Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                    if(key!=null)data[0]=Convert.ToString(key.GetValue("ProcessorNameString","")).Trim();
            }catch{}
            if(String.IsNullOrWhiteSpace(data[1]))try{data[1]=PhysicalCoreCount();}catch{}
            var gpus=QueryHardware("SELECT Name FROM Win32_VideoController","Name").Select(x=>HardwareValue(x,"Name")).Where(x=>x.Length>0).Distinct().ToList();
            if(gpus.Count==0)try
            {
                for(uint i=0;i<64;i++)
                {
                    var device=new DisplayDevice{Size=Marshal.SizeOf(typeof(DisplayDevice))};
                    if(!EnumDisplayDevicesW(null,i,ref device,0))break;
                    if((device.Flags&8)==0&&!String.IsNullOrWhiteSpace(device.Description)&&!gpus.Contains(device.Description))gpus.Add(device.Description);
                }
            }catch{}
            data[2]=String.Join(" / ",gpus.ToArray());
            data[3]=gpus.Count>0?ReadGpuMemory(gpus[0]):"";
            var memory=new MemoryStatus{Length=(uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(MemoryStatus))};
            try{if(GlobalMemoryStatusEx(ref memory))data[4]=Capacity(memory.TotalPhysical);}catch{}
            var modules=QueryHardware("SELECT SMBIOSMemoryType FROM Win32_PhysicalMemory","SMBIOSMemoryType");
            ulong type=modules.Count>0?HardwareNumber(modules[0],"SMBIOSMemoryType"):0;
            data[5]=type==20?"DDR":type==21?"DDR2":type==24?"DDR3":type==26?"DDR4":type==34?"DDR5":type==35?"LPDDR5":"";
            if(data[5].Length==0)data[5]=ReadMemoryType();
            var os=QueryHardware("SELECT Caption,Version FROM Win32_OperatingSystem","Caption","Version").FirstOrDefault();
            data[6]=HardwareValue(os,"Caption");data[7]=HardwareValue(os,"Version");
            if(String.IsNullOrWhiteSpace(data[6])||String.IsNullOrWhiteSpace(data[7]))try
            {
                using(var key=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if(key!=null)
                    {
                        string product=Convert.ToString(key.GetValue("ProductName",""));
                        string build=Convert.ToString(key.GetValue("CurrentBuildNumber",""));
                        int number;if(Int32.TryParse(build,out number)&&number>=22000&&product.StartsWith("Windows 10"))product="Windows 11"+product.Substring(10);
                        if(String.IsNullOrWhiteSpace(data[6]))data[6]=product;
                        if(String.IsNullOrWhiteSpace(data[7]))data[7]=Convert.ToString(key.GetValue("DisplayVersion",""))+"  ·  "+build;
                    }
                }
            }catch{}
            string drive=Path.GetPathRoot(Environment.SystemDirectory);
            try
            {
                var volume=new DriveInfo(drive);
                data[8]=drive;data[9]=Capacity((ulong)volume.TotalSize);
                string fallbackModel=SystemDiskModel(drive);
                if(String.IsNullOrWhiteSpace(fallbackModel))fallbackModel=SingleDiskFromRegistry();
                if(!String.IsNullOrWhiteSpace(fallbackModel))data[8]=fallbackModel;
                string letter=drive.TrimEnd('\\');
                var partitions=QueryHardware("ASSOCIATORS OF {Win32_LogicalDisk.DeviceID='"+letter+"'} WHERE AssocClass=Win32_LogicalDiskToPartition","DeviceID");
                string partition=HardwareValue(partitions.FirstOrDefault(),"DeviceID");
                if(partition.Length>0)
                {
                    var disks=QueryHardware("ASSOCIATORS OF {Win32_DiskPartition.DeviceID='"+partition.Replace("\\","\\\\")+"'} WHERE AssocClass=Win32_DiskDriveToDiskPartition","Model");
                    string model=HardwareValue(disks.FirstOrDefault(),"Model");
                    if(model.Length>0)data[8]=model;
                }
            }catch{}
            return data;
        }
        Border DashboardTile(UniformGrid grid,string title,string subtitle,string icon,string color,string first,string second,int index)
        {
            var card=Card();card.Height=204;card.Margin=new Thickness(0,0,14,14);card.Padding=new Thickness(19);
            var stack=new StackPanel();
            var head=new StackPanel{Orientation=Orientation.Horizontal};
            var mark=new Border{Width=44,Height=44,CornerRadius=new CornerRadius(9),Background=B("#38302B"),Margin=new Thickness(0,0,12,0),Child=IconPath(icon,B(color),24)};
            ((System.Windows.Shapes.Path)mark.Child).HorizontalAlignment=HorizontalAlignment.Center;head.Children.Add(mark);
            var heading=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            heading.Children.Add(new TextBlock{Text=T(title),FontSize=18,FontWeight=FontWeights.SemiBold});
            heading.Children.Add(new TextBlock{Text=T(subtitle),Foreground=Muted,FontSize=13,Margin=new Thickness(0,3,0,0)});
            head.Children.Add(heading);stack.Children.Add(head);
            foreach(string label in new[]{first,second})
            {
                stack.Children.Add(new TextBlock{Text=T(label),Foreground=Muted,FontSize=12,Margin=new Thickness(0,12,0,3)});
                var value=new TextBlock{FontSize=15,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap,TextTrimming=TextTrimming.CharacterEllipsis};
                dashboardValues[index++]=value;stack.Children.Add(value);
            }
            card.Child=stack;grid.Children.Add(card);return card;
        }
        void HardwareDashboard()
        {
            var greeting=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,18)};
            greeting.Children.Add(new TextBlock{Text=T("Привет")+", ",FontSize=27,FontWeight=FontWeights.Bold});
            greeting.Children.Add(new TextBlock{Text=Environment.UserName,Foreground=Accent,FontSize=27,FontWeight=FontWeights.Bold});
            content.Children.Add(greeting);
            dashboardValues=new TextBlock[12];
            var grid=new UniformGrid{Columns=3};
            DashboardTile(grid,"Процессор","Информация о процессоре","cpu","#409BFF","Модель","Ядра",0);
            DashboardTile(grid,"Видеокарта","Графический адаптер","gpu","#20C7B6","Модель","Видеопамять",2);
            DashboardTile(grid,"Память","Оперативная память","ram","#C16BFF","Объём","Тип",4);
            DashboardTile(grid,"Система","Информация о Windows","system","#F65B68","Операционная система","Версия",6);
            DashboardTile(grid,"Накопитель","Системный диск","disk","#FF8C32","Модель","Общий объём",8);
            DashboardTile(grid,"Твики","Состояние настроек","Твики","#45C875","Доступно","Активно",10);
            grid.SizeChanged+=(s,e)=>{int columns=e.NewSize.Width<490?1:e.NewSize.Width<900?2:3;if(grid.Columns!=columns)grid.Columns=columns;};
            content.Children.Add(grid);
            var banner=Card();banner.Padding=new Thickness(15);var row=new DockPanel{LastChildFill=true};
            var open=ButtonAction("Открыть твики",()=>{selectedCategory="Все";ShowPage("Твики");});
            DockPanel.SetDock(open,Dock.Right);row.Children.Add(open);
            var copy=new StackPanel{Orientation=Orientation.Horizontal};
            var icon=IconPath("Твики",B("#45C875"),24);icon.Margin=new Thickness(3,0,15,0);copy.Children.Add(icon);
            var words=new StackPanel();words.Children.Add(new TextBlock{Text=T("Настройки Windows"),FontSize=16,FontWeight=FontWeights.SemiBold});
            words.Children.Add(new TextBlock{Text=T("Выбери доступные твики для своего компьютера."),Foreground=Muted,Margin=new Thickness(0,3,0,0)});
            copy.Children.Add(words);row.Children.Add(copy);banner.Child=row;content.Children.Add(banner);
            for(int i=0;i<10;i++)dashboardValues[i].Text=dashboardData!=null&&!String.IsNullOrWhiteSpace(dashboardData[i])?dashboardData[i]:T("Недоступно");
            dashboardValues[10].Text=tweaks.Count.ToString();dashboardValues[11].Text="…";
            if(dashboardLoading)return;
            dashboardLoading=true;
            ThreadPool.QueueUserWorkItem(_=>{
                string[] data=dashboardData;
                if(data==null)try{data=ReadDashboardHardware();}catch{data=new string[10];}
                int active=0;
                foreach(var tweak in tweaks)if(tweak.Ready&&tweak.Read!=null)try{if(tweak.Read())active++;}catch{}
                if(Dispatcher.HasShutdownStarted||Dispatcher.HasShutdownFinished)return;
                Dispatcher.BeginInvoke(new System.Action(()=>{
                    dashboardData=data;dashboardLoading=false;
                    if(currentPage!="Панель"||dashboardValues==null)return;
                    for(int i=0;i<10;i++)dashboardValues[i].Text=!String.IsNullOrWhiteSpace(data[i])?data[i]:T("Недоступно");
                    dashboardValues[11].Text=active.ToString();
                }));
            });
        }
        Border CategoryMark(string category)
        {
            string icon="brand",color="#B29A88";
            switch(category)
            {
                case "Общее":icon="Твики";color="#469EFF";break;
                case "Внешний вид":icon="system";color="#F18167";break;
                case "Производительность":icon="Производительность";color="#FFC43C";break;
                case "Приватность":icon="system";color="#45C875";break;
                case "Игры":icon="cpu";color="#20C7B6";break;
                case "Сеть":icon="network";color="#FF8C32";break;
                case "Видеокарта":icon="gpu";color="#F65B68";break;
            }
            var mark=new Border{Width=28,Height=28,CornerRadius=new CornerRadius(7),Background=B("#3B3029"),Child=IconPath(icon,B(color),16),ToolTip=T(category)};
            ((System.Windows.Shapes.Path)mark.Child).HorizontalAlignment=HorizontalAlignment.Center;
            return mark;
        }
        void AddDashboardTranslations()
        {
            AddT("Привет","Greetings","Вітаємо");
            AddT("Информация о процессоре","Processor information","Інформація про процесор");
            AddT("Видеокарта","Graphics card","Відеокарта");
            AddT("Графический адаптер","Graphics adapter","Графічний адаптер");
            AddT("Модель","Model","Модель");AddT("Ядра","Cores","Ядра");
            AddT("Видеопамять","VRAM","Відеопам’ять");
            AddT("Оперативная память","RAM","Оперативна пам’ять");
            AddT("Объём","Capacity","Обсяг");AddT("Тип","Type","Тип");
            AddT("Система","System","Система");AddT("Информация о Windows","Windows information","Інформація про Windows");
            AddT("Операционная система","Operating system","Операційна система");AddT("Версия","Version","Версія");
            AddT("Накопитель","Storage","Накопичувач");AddT("Системный диск","System disk","Системний диск");
            AddT("Общий объём","Total capacity","Загальний обсяг");
            AddT("Состояние настроек","Tweak status","Стан налаштувань");
            AddT("Доступно","Available","Доступно");AddT("Активно","Active","Активно");
            AddT("Открыть твики","Open tweaks","Відкрити твіки");
            AddT("Открыть","Open","Відкрити");
            AddT("Настройки Windows","Windows settings","Параметри Windows");
            AddT("Выбери доступные твики для своего компьютера.","Choose available tweaks for your PC.","Виберіть доступні твіки для свого комп’ютера.");
        }
    }
}
