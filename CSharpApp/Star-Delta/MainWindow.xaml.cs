using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using S7.Net;

namespace PlcMonitorWpf;

public class Lamp : INotifyPropertyChanged
{
    public string Name { get; }
    public int Bit { get; }
    bool _isOn;
    public bool IsOn
    {
        get => _isOn;
        set { if (_isOn != value) { _isOn = value; PropertyChanged?.Invoke(this, new(nameof(IsOn))); } }
    }
    public Lamp(string name, int bit) { Name = name; Bit = bit; }
    public event PropertyChangedEventHandler? PropertyChanged;
}

public class MainViewModel : INotifyPropertyChanged
{
    // %Q0.x
    public Lamp MainContact  = new("Main_Contact", 0);
    public Lamp StarContact  = new("Star_Contact", 1);
    public Lamp DeltaContact = new("Delta_Contact", 2);
    // %M0.x
    public Lamp TimerOut     = new("Timer_Out", 2);

    public bool StartMem, StopMem;                       // %M0.0 , %M0.1
    public Lamp[] Lamps { get; }

    public string StartMemText => $"Start_Memory: {(StartMem ? "ON" : "OFF")}";
    public string StopMemText  => $"Stop_Memory: {(StopMem ? "ON" : "OFF")}";

    public MainViewModel() => Lamps = new[] { MainContact, StarContact, DeltaContact, TimerOut };

    public void Refresh()
    {
        PropertyChanged?.Invoke(this, new(nameof(StartMemText)));
        PropertyChanged?.Invoke(this, new(nameof(StopMemText)));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

public partial class MainWindow : Window
{
    // ====== غيّر الـ IP والـ CPU من هنا ======
    const string PlcIp = "192.168.0.20";
    const CpuType Cpu = CpuType.S71500;     // أو CpuType.S71500
    // =========================================

    readonly MainViewModel vm = new();
    readonly DispatcherTimer poll = new() { Interval = TimeSpan.FromMilliseconds(200) };
    Plc? plc;
    bool busy;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = vm;
        poll.Tick += async (_, _) => await Poll();
        Closing += (_, _) => { poll.Stop(); plc?.Close(); };
    }

    async void BtnCheck_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            BtnCheck.IsEnabled = false;
            LblStatus.Text = "Checking..."; LblStatus.Foreground = Brushes.DarkOrange;

            plc?.Close();
            plc = new Plc(Cpu, PlcIp, 0, 1);
            await plc.OpenAsync();

            LblStatus.Text = "Connected"; LblStatus.Foreground = Brushes.ForestGreen;
            poll.Start();
        }
        catch (Exception ex)
        {
            poll.Stop();
            plc = null;
            LblStatus.Text = "Connection failed"; LblStatus.Foreground = Brushes.Firebrick;
            MessageBox.Show(ex.Message, "Connection error");
        }
        finally { BtnCheck.IsEnabled = true; }
    }

    async Task Poll()
    {
        if (busy || plc is not { IsConnected: true }) return;
        busy = true;
        try
        {
            byte q = (await plc.ReadBytesAsync(DataType.Output, 0, 0, 1))[0];
            byte m = (await plc.ReadBytesAsync(DataType.Memory, 0, 0, 1))[0];

            vm.MainContact.IsOn  = (q & (1 << vm.MainContact.Bit))  != 0;
            vm.StarContact.IsOn  = (q & (1 << vm.StarContact.Bit))  != 0;
            vm.DeltaContact.IsOn = (q & (1 << vm.DeltaContact.Bit)) != 0;
            vm.TimerOut.IsOn     = (m & (1 << vm.TimerOut.Bit))     != 0;

            vm.StartMem = (m & 0b001) != 0;
            vm.StopMem  = (m & 0b010) != 0;
            vm.Refresh();
        }
        catch (Exception ex)
        {
            poll.Stop();
            LblStatus.Text = "Connection lost"; LblStatus.Foreground = Brushes.Firebrick;
            MessageBox.Show(ex.Message, "Read error");
        }
        finally { busy = false; }
    }

    async void BtnStartMem_Click(object sender, RoutedEventArgs e) => await WriteMem(0, !vm.StartMem);
    async void BtnStopMem_Click(object sender, RoutedEventArgs e)  => await WriteMem(1, !vm.StopMem);

    async Task WriteMem(int bit, bool value)
    {
        if (plc is not { IsConnected: true }) return;
        try { await plc.WriteBitAsync(DataType.Memory, 0, 0, bit, value); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Write error"); }
    }
}
