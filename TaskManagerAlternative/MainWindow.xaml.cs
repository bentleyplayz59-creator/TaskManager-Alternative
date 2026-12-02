using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Security.Principal;
using System.ServiceProcess;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
namespace TaskManagerAlternative;
public partial class MainWindow : Window
{
 private readonly ObservableCollection<ProcessRow> rows = new();
 private readonly ObservableCollection<StartupRow> startupRows = new();
 private readonly ObservableCollection<ServiceRow> serviceRows = new();
 private readonly ObservableCollection<HistoryRow> historyRows = new();
 private readonly Dictionary<int,TimeSpan> lastCpu = new();
 private readonly Dictionary<int,HistoryRow> history = new();
 private readonly DispatcherTimer timer;
 private DateTime lastSample = DateTime.UtcNow;
 private string filter = "";
 public MainWindow()
 {
  InitializeComponent(); ProcessesGrid.ItemsSource=rows; StartupGrid.ItemsSource=startupRows; ServicesGrid.ItemsSource=serviceRows; HistoryGrid.ItemsSource=historyRows;
  CpuCount.Text=Environment.ProcessorCount.ToString();
  var identity=WindowsIdentity.GetCurrent();
  UserInfo.Text="Account: "+identity.Name+"\nSession ID: "+Process.GetCurrentProcess().SessionId+"\nComputer: "+Environment.MachineName+"\nDomain: "+Environment.UserDomainName+"\n64-bit operating system: "+Environment.Is64BitOperatingSystem+"\nApplication architecture: "+(Environment.Is64BitProcess?"64-bit":"32-bit")+"\nLogical processors: "+Environment.ProcessorCount+"\nWindows directory: "+Environment.GetFolderPath(Environment.SpecialFolder.Windows);
  timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)}; timer.Tick+=(_,_)=>RefreshProcesses(); Loaded+=(_,_)=>{RefreshProcesses();RefreshStartup();RefreshServices();timer.Start();}; Closed+=(_,_)=>timer.Stop();
 }
 private void Refresh_Click(object s,RoutedEventArgs e){RefreshProcesses();RefreshStartup();RefreshServices();}
 private void SearchBox_TextChanged(object s,TextChangedEventArgs e){filter=SearchBox.Text.Trim();RefreshProcesses();}
 private void RefreshProcesses()
 {
  int? selected=(ProcessesGrid.SelectedItem as ProcessRow)?.Id; var next=new List<ProcessRow>(); double cpuTotal=0; long memoryTotal=0; var now=DateTime.UtcNow; double elapsed=Math.Max(.1,(now-lastSample).TotalMilliseconds);
  foreach(var p in Process.GetProcesses())
  {
   try{
    string name=p.ProcessName,title=""; try{title=p.MainWindowTitle;}catch{}
    TimeSpan cpu=TimeSpan.Zero; try{cpu=p.TotalProcessorTime;}catch{}
    double pct=0;if(lastCpu.TryGetValue(p.Id,out var old))pct=Math.Max(0,(cpu-old).TotalMilliseconds/elapsed/Environment.ProcessorCount*100);
    lastCpu[p.Id]=cpu; long mem=0;try{mem=p.WorkingSet64;}catch{}
    if(filter.Length==0||name.Contains(filter,StringComparison.OrdinalIgnoreCase)||title.Contains(filter,StringComparison.OrdinalIgnoreCase)||p.Id.ToString().Contains(filter,StringComparison.OrdinalIgnoreCase)){
     next.Add(new ProcessRow{Name=name,Id=p.Id,Status=GetStatus(p),CpuPercent=pct.ToString("0.0")+"%",Memory=Fmt(mem),WindowTitle=title});
    }
    cpuTotal+=pct;memoryTotal+=mem;
    if(!history.TryGetValue(p.Id,out var h)){h=new HistoryRow{Name=name,Id=p.Id};history[p.Id]=h;historyRows.Add(h);}
    h.CpuTime=cpu.ToString(@"hh\:mm\:ss");if(mem>h.PeakBytes){h.PeakBytes=mem;h.PeakMemory=Fmt(mem);}
   }catch{}finally{p.Dispose();}
  }
  lastSample=now; rows.Clear();foreach(var r in next.OrderBy(v=>v.Name,StringComparer.OrdinalIgnoreCase))rows.Add(r);
  ProcessCountText.Text=next.Count+" processes";PerfProcessCount.Text=next.Count.ToString();
  long total=GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;double memPct=total>0?Math.Min(100,(double)memoryTotal/total*100):0;
  MemorySummary.Text="Memory "+memPct.ToString("0.0")+"%";MemoryValue.Text=Fmt(memoryTotal);MemoryBar.Value=memPct;
  double cpuPct=Math.Min(100,cpuTotal);CpuValue.Text=cpuPct.ToString("0.0")+"%";CpuBar.Value=cpuPct;
  historyRows.OrderByDescending(h=>h.PeakBytes).ToList();
  if(selected.HasValue)ProcessesGrid.SelectedItem=rows.FirstOrDefault(r=>r.Id==selected.Value);
  if(ProcessesGrid.SelectedItem is ProcessRow chosen)ShowDetails(chosen.Id);
  StatusText.Text="Updated "+DateTime.Now.ToString("T");
 }
 private static string GetStatus(Process p){try{return p.Responding?"Running":"Not responding";}catch{return "Unknown";}}
 private static string Fmt(long n){string[] u={"B","KB","MB","GB","TB"};double v=Math.Max(0,n);int i=0;while(v>=1024&&i<u.Length-1){v/=1024;i++;}return v.ToString("0.0")+" "+u[i];}
 private void EndTask_Click(object s,RoutedEventArgs e)
 {
  if(ProcessesGrid.SelectedItem is not ProcessRow row){StatusText.Text="Select a process first.";return;}
  try{using var p=Process.GetProcessById(row.Id);p.Kill();StatusText.Text="End task sent: "+row.Name;RefreshProcesses();}
  catch(Exception ex){StatusText.Text="Could not end "+row.Name+": "+ex.Message;}
 }
 private void ProcessesGrid_SelectionChanged(object s,SelectionChangedEventArgs e){if(ProcessesGrid.SelectedItem is ProcessRow r)ShowDetails(r.Id);}
 private void ShowDetails(int id)
 {
  try{using var p=Process.GetProcessById(id);string path="Unavailable";try{path=p.MainModule?.FileName??"Unavailable";}catch{};string title="";try{title=p.MainWindowTitle;}catch{}
   DetailsInfo.Text="Process: "+p.ProcessName+"\nPID: "+p.Id+"\nSession ID: "+p.SessionId+"\nResponding: "+GetStatus(p)+"\nMemory: "+Fmt(p.WorkingSet64)+"\nCPU time: "+p.TotalProcessorTime.ToString(@"hh\:mm\:ss")+"\nStarted: "+SafeStart(p)+"\nExecutable: "+path+"\nWindow title: "+title;
  }catch(Exception ex){DetailsInfo.Text="Process details unavailable: "+ex.Message;}
 }
 private static string SafeStart(Process p){try{return p.StartTime.ToString();}catch{return "Unavailable";}}
 private void RefreshStartup_Click(object s,RoutedEventArgs e)=>RefreshStartup();
 private void RefreshStartup()
 {
  startupRows.Clear();ReadStartupKey(Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run",false),"Enabled");
  ReadStartupKey(Registry.CurrentUser.OpenSubKey(@"Software\TaskManagerAlternative\DisabledStartup",false),"Disabled");
 }
 private void ReadStartupKey(RegistryKey? key,string state)
 {
  if(key==null)return;using(key)foreach(string name in key.GetValueNames()){object? value=key.GetValue(name);startupRows.Add(new StartupRow{Name=name,Command=value?.ToString()??"",State=state,Location=state=="Enabled"?"Current-user Run":"App-managed disabled entries",Disabled=state=="Disabled"});}
 }
 private void ToggleStartup_Click(object s,RoutedEventArgs e)
 {
  if(StartupGrid.SelectedItem is not StartupRow row){StatusText.Text="Select a startup entry.";return;}
  try{
   using var run=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
   using var disabled=Registry.CurrentUser.CreateSubKey(@"Software\TaskManagerAlternative\DisabledStartup");
   if(row.Disabled){using var backup=disabled.OpenSubKey(row.Name,false);object? value=backup?.GetValue("Command");if(value==null)throw new InvalidOperationException("Saved startup command was not found.");run.SetValue(row.Name,value,RegistryValueKind.String);disabled.DeleteSubKeyTree(row.Name,false);}
   else{object? value=run.GetValue(row.Name);if(value==null)throw new InvalidOperationException("Startup entry no longer exists.");using var item=disabled.CreateSubKey(row.Name);item.SetValue("Command",value.ToString()??"");run.DeleteValue(row.Name,false);}
   RefreshStartup();StatusText.Text=row.Disabled?"Startup entry enabled.":"Startup entry disabled for this user.";
  }catch(Exception ex){StatusText.Text="Startup change failed: "+ex.Message;}
 }
 private void RefreshServices_Click(object s,RoutedEventArgs e)=>RefreshServices();
 private void RefreshServices()
 {
  serviceRows.Clear();try{foreach(var svc in ServiceController.GetServices().OrderBy(v=>v.DisplayName)){try{serviceRows.Add(new ServiceRow{Name=svc.ServiceName,DisplayName=svc.DisplayName,Status=svc.Status.ToString()});}catch{}}}catch(Exception ex){StatusText.Text="Service list unavailable: "+ex.Message;}
 }
 private void StartService_Click(object s,RoutedEventArgs e)=>ChangeService(true);
 private void StopService_Click(object s,RoutedEventArgs e)=>ChangeService(false);
 private void ChangeService(bool start)
 {
  if(ServicesGrid.SelectedItem is not ServiceRow row){StatusText.Text="Select a service first.";return;}
  try{using var svc=new ServiceController(row.Name);if(start)svc.Start();else svc.Stop();svc.WaitForStatus(start?ServiceControllerStatus.Running:ServiceControllerStatus.Stopped,TimeSpan.FromSeconds(5));StatusText.Text=row.Name+(start?" started.":" stopped.");RefreshServices();}
  catch(Exception ex){StatusText.Text="Windows did not permit that service change: "+ex.Message;}
 }
}
public sealed class ProcessRow{public string Name{get;set;}="";public int Id{get;set;}public string Status{get;set;}="";public string CpuPercent{get;set;}="";public string Memory{get;set;}="";public string WindowTitle{get;set;}="";}
public sealed class StartupRow{public string Name{get;set;}="";public string Command{get;set;}="";public string State{get;set;}="";public string Location{get;set;}="";public bool Disabled{get;set;}}
public sealed class ServiceRow{public string Name{get;set;}="";public string DisplayName{get;set;}="";public string Status{get;set;}="";}
public sealed class HistoryRow{public string Name{get;set;}="";public int Id{get;set;}public string CpuTime{get;set;}="";public string PeakMemory{get;set;}="";public long PeakBytes{get;set;}}
