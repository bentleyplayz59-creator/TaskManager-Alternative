using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
namespace TaskManagerAlternative;
public partial class MainWindow : Window
{
    private readonly ObservableCollection<ProcessRow> _processes = new();
    private readonly DispatcherTimer _refreshTimer;
    private string _filter = "";
    public MainWindow()
    {
        InitializeComponent();
        ProcessesGrid.ItemsSource = _processes;
        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _refreshTimer.Tick += (_, _) => RefreshProcesses();
        Loaded += (_, _) => { RefreshProcesses(); _refreshTimer.Start(); };
        Closed += (_, _) => _refreshTimer.Stop();
    }
    private void Refresh_Click(object sender, RoutedEventArgs e) => RefreshProcesses();
    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) { _filter = SearchBox.Text.Trim(); RefreshProcesses(); }
    private void RefreshProcesses()
    {
        int? selectedId = (ProcessesGrid.SelectedItem as ProcessRow)?.Id;
        var current = new List<ProcessRow>();
        foreach (var process in Process.GetProcesses())
        {
            try
            {
                string name = process.ProcessName, windowTitle = "";
                try { windowTitle = process.MainWindowTitle; } catch { }
                if (_filter.Length > 0 && !name.Contains(_filter, StringComparison.OrdinalIgnoreCase) &&
                    !windowTitle.Contains(_filter, StringComparison.OrdinalIgnoreCase) &&
                    !process.Id.ToString().Contains(_filter, StringComparison.OrdinalIgnoreCase)) continue;
                string cpuTime = "Unavailable";
                try { cpuTime = process.TotalProcessorTime.ToString(@"hh\:mm\:ss"); } catch { }
                current.Add(new ProcessRow { Name = name, Id = process.Id, Status = GetStatus(process),
                    CpuTime = cpuTime, Memory = FormatBytes(process.WorkingSet64), WindowTitle = windowTitle });
            }
            catch { }
            finally { process.Dispose(); }
        }
        _processes.Clear();
        foreach (var item in current.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)) _processes.Add(item);
        ProcessCountText.Text = current.Count.ToString("N0") + " processes";
        long workingSetTotal = 0;
        foreach (var process in Process.GetProcesses())
        {
            try { workingSetTotal += process.WorkingSet64; } catch { }
            finally { process.Dispose(); }
        }
        long availableMemory = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
        double percentage = availableMemory > 0 ? (double)workingSetTotal / availableMemory * 100 : 0;
        MemorySummary.Text = "Memory: " + percentage.ToString("0.0") + "%";
        PerformanceMemory.Text = "Estimated process working set: " + FormatBytes(workingSetTotal) +
            " (" + percentage.ToString("0.0") + "% of available memory).";
        UpdatedText.Text = "Updated " + DateTime.Now.ToString("T");
        if (selectedId.HasValue) ProcessesGrid.SelectedItem = _processes.FirstOrDefault(x => x.Id == selectedId.Value);
    }
    private static string GetStatus(Process process) { try { return process.Responding ? "Running" : "Not responding"; } catch { return "Unknown"; } }
    private static string FormatBytes(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB", "TB" }; double size = Math.Max(0, bytes); int unit = 0;
        while (size >= 1024 && unit < units.Length - 1) { size /= 1024; unit++; }
        return size.ToString("0.0") + " " + units[unit];
    }
    private void EndTask_Click(object sender, RoutedEventArgs e)
    {
        if (ProcessesGrid.SelectedItem is not ProcessRow selected) return;
        var answer = MessageBox.Show("End process " + selected.Name + " (PID " + selected.Id +
            ")? Unsaved work in that process may be lost.", "Confirm end task", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.Yes) return;
        try { using var process = Process.GetProcessById(selected.Id); process.Kill(); process.WaitForExit(1500); RefreshProcesses(); }
        catch (Exception exception) { MessageBox.Show("Windows denied this operation. The process may be protected or require permissions unavailable to this app.\n\n" +
            exception.Message, "Unable to end task", MessageBoxButton.OK, MessageBoxImage.Information); }
    }
}
public sealed class ProcessRow
{
    public string Name { get; set; } = "";
    public int Id { get; set; }
    public string Status { get; set; } = "";
    public string CpuTime { get; set; } = "";
    public string Memory { get; set; } = "";
    public string WindowTitle { get; set; } = "";
}