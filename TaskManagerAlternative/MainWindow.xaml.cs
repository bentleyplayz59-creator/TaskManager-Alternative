using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
namespace TaskManagerAlternative;
public partial class MainWindow : Window {
 private readonly ObservableCollection<Row> rows = new(); private readonly DispatcherTimer timer; private string filter = "";
 public MainWindow(){InitializeComponent();ProcessesGrid.ItemsSource=rows;timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};timer.Tick+=(_,_)=>LoadProcesses();Loaded+=(_,_)=>{LoadProcesses();timer.Start();};Closed+=(_,_)=>timer.Stop();}
 private void Refresh_Click(object s,RoutedEventArgs e)=>LoadProcesses();
 private void SearchBox_TextChanged(object s,TextChangedEventArgs e){filter=SearchBox.Text.Trim();LoadProcesses();}
 private void LoadProcesses(){int? selected=(ProcessesGrid.SelectedItem as Row)?.Id;var list=new List<Row>();foreach(var p in Process.GetProcesses()){try{string n=p.ProcessName,t="";try{t=p.MainWindowTitle;}catch{}if(filter.Length>0&&!n.Contains(filter,StringComparison.OrdinalIgnoreCase)&&!t.Contains(filter,StringComparison.OrdinalIgnoreCase)&&!p.Id.ToString().Contains(filter))continue;string cpu=+§uçâçT";try{cpu=p.TotalProcessorTime.ToString(@"hh\:mm\:ss");}catch{}list.Add(new Row{Name=n,Id=p.Id,Status=StatusOf(p),CpuTime=cpu,Memory=Fmt(p.WorkingSet64),WindowTitle=t});}catch{}finally{p.Dispose();}}rows.Clear();foreach(var r in list.OrderBy(x=>x.Name,StringComparer.OrdinalIgnoreCase))rows.Add(r);CountText.Text=$"{list.Count:N0} processes";long mem=0;foreach(var p in Process.GetProcesses()){try{mem+=p.WorkingSet64;}catch{}finally{p.Dispose();}}long total=GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;double pct=total>0?(double)mem/total*100:0;MemoryInfo.Text=$"Estimated process working set: {Fmt(mem)} ({pct:0.0}% of available memory).";UpdatedText.Text=$"Updated {DateTime.Now:T}";if(selected.HasValue)ProcessesGrid.SelectedItem=rows.FirstOrDefault(x=>x.Id==selected.Value);}
 private static string StatusOf(Process p){try{return p.Responding?"Running":"Not responding";}catch{return "Unknown";}}
 private static string Fmt(long b){string[] u={"B","KB","MB","GB","TB"};double n=Math.Max(0,b);int i=0;while(n>=1024&&i<u.Length-1){n/=1024;i++;}return $"{n:0.0} {u[i]}";}
 private void EndTask_Click(object s,RoutedEventArgs e){if(ProcessesGrid.SelectedItem is not Row r)return;if(MessageBox.Show($"End process {r.Name} (PID {r.Id})? Unsaved work may be lost.","Confirm end task",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;try{using var p=Process.GetProcessById(r.Id);p.Kill();p.WaitForExit(1500);LoadProcesses();}catch(Exception ex){MessageBox.Show($"Windows denied this operation. The process may be protected or require permissions unavailable to this app.\n{ex.Message}","Unable to end task",MessageBoxButton.OK,MessageBoxImage.Information);}}
}
public sealed class Row{public string Name{get;set;}="";public int Id{get;set;}public string Status{get;set;}="";public string CpuTime{get;set;}="";public string Memory{get;set;}="";public string WindowTitle{get;set;}="";}