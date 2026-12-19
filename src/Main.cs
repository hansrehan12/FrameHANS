using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text;

namespace FrameHANS;

record Target(string Name, int Id) { public override string ToString() => Name + "  ·  " + Id; }
sealed class Options
{
    public int Mode { get; set; } = 1;
    public int Corner { get; set; }
    public double Size { get; set; } = 26;
    public double Opacity { get; set; } = 55;
}

sealed partial class Main : Window
{
    const string Gold = "#FFBB58", Blue = "#84A4FF", Green = "#61E89D", Purple = "#CD96FF", Pink = "#EC90D4", Muted = "#ACB2BF", White = "#F7F8FF";
    static SolidColorBrush Paint(string color) => new((Color)ColorConverter.ConvertFromString(color));
    static TextBlock Label(string text, double size = 14, string color = White, bool bold = false) => new()
    {
        Text = text,
        Foreground = Paint(color),
        FontSize = size,
        FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
        VerticalAlignment = VerticalAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis
    };
    static StackPanel Row(params UIElement[] items)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var item in items) row.Children.Add(item); return row;
    }
    static Grid Columns(params UIElement[] items)
    {
        var grid = new Grid();
        foreach (var item in items) { grid.ColumnDefinitions.Add(new()); Grid.SetColumn(item, grid.Children.Count); grid.Children.Add(item); }
        return grid;
    }
    static Button Btn(string text, Action action, bool accent = false)
    {
        var b = new Button
        {
            Content = text,
            Background = Paint(accent ? Gold : "#282C34"),
            Foreground = Paint(accent ? "#141619" : White),
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            BorderThickness = new(0),
            Padding = new(15, 9, 15, 9),
            Margin = new(4, 0, 4, 0),
            Cursor = System.Windows.Input.Cursors.Hand
        };
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
        border.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        border.SetBinding(Border.PaddingProperty, new System.Windows.Data.Binding("Padding") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        border.AppendChild(new FrameworkElementFactory(typeof(ContentPresenter)));
        b.Template = new ControlTemplate(typeof(Button)) { VisualTree = border };
        b.MouseEnter += (_, _) => b.Opacity = .78; b.MouseLeave += (_, _) => b.Opacity = 1;
        b.Click += (_, _) => action(); return b;
    }
    static Border Section(UIElement child) => new() { Padding = new(18, 14, 18, 14), BorderBrush = Paint("#30333B"), BorderThickness = new(0, 1, 0, 0), Child = child };
    readonly Dictionary<string, TextBlock> fields = new();
    TextBlock Value(string id, double size = 18, string color = White)
    {
        var t = Label("—", size, color, true); fields.Add(id, t); return t;
    }
    StackPanel Stat(string id, string caption, string color = White, double size = 19)
    {
        var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        s.Children.Add(Label(caption, 13, Muted)); s.Children.Add(Value(id, size, color)); return s;
    }
    readonly Dictionary<string, Polyline> rings = new();
    StackPanel Dial(string id, string title, string color)
    {
        var box = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new(0, 8, 0, 8) };
        var g = new Grid { Width = 102, Height = 91 };
        g.Children.Add(Arc("#2B2E37", 100));
        rings[id] = Arc(color, 0); g.Children.Add(rings[id]);
        var t = Value(id, 20); t.HorizontalAlignment = HorizontalAlignment.Center; g.Children.Add(t);
        box.Children.Add(g); var l = Label(title, 13, Muted); l.HorizontalAlignment = HorizontalAlignment.Center; box.Children.Add(l); return box;
    }
    static Polyline Arc(string color, double amount) => new() { Stroke = Paint(color), StrokeThickness = 8, Points = Circle(amount) };
    static PointCollection Circle(double amount)
    {
        var points = new PointCollection(); for (int i = 0; i <= Math.Clamp(amount, 0, 100); i++)
        {
            var r = (135 + i * 2.7) * Math.PI / 180; points.Add(new(51 + 42 * Math.Cos(r), 48 + 42 * Math.Sin(r)));
        }
        return points;
    }
    static Grid Chart(Polyline line, string color, int height)
    {
        var g = new Grid { Height = height, Margin = new(0, 6, 0, 6), ClipToBounds = true };
        for (int i = 0; i < 4; i++) g.Children.Add(new Border { Height = 1, Background = Paint("#30333A"), VerticalAlignment = VerticalAlignment.Top, Margin = new(0, i * (height - 1) / 3d, 0, 0) });
        line.Stroke = Paint(color); line.StrokeThickness = 2; g.Children.Add(line); return g;
    }
    static void Plot(Polyline line, double[] data, double scale)
    {
        var g = (Grid)line.Parent; var pts = new PointCollection();
        for (int i = 0; i < data.Length; i++) pts.Add(new(i * g.ActualWidth / Math.Max(1, data.Length - 1), g.ActualHeight - 2 - Math.Clamp(data[i] / scale, 0, 1) * (g.ActualHeight - 4)));
        line.Points = pts;
    }
    readonly Polyline fpsGraph = new(), gpuGraph = new(), timeGraph = new();
    readonly StackPanel disks = new(), pc = new(), session = new(), settings = new();
    readonly ComboBox targets = new() { Width = 260, Height = 34, FontSize = 14, VerticalContentAlignment = VerticalAlignment.Center, IsEditable = true, IsReadOnly = true };
    readonly TextBlock status = Label("Pilih proses game lalu tekan Mulai.", 14, Muted);
    readonly Button start;
    readonly HardwareReader reader = new();
    readonly Capture capture = new();
    readonly List<double> gpuHistory = new();
    Sample sample = new();
    Reading reading;
    bool polling, closed;
    readonly string config = System.IO.Path.Combine(AppContext.BaseDirectory, "settings.json");
    Options options = new();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    static string F(double? x, string unit = "", string format = "0") => x is double v && double.IsFinite(v) ? v.ToString(format) + unit : "—";
    void Set(string key, string s) => fields[key].Text = s;
    void Gauge(string key, double? v, string unit) { Set(key, F(v, unit)); rings[key].Points = Circle(v ?? 0); }
    public Main()
    {
        Title = "FrameHANS"; Width = 1170; Height = Math.Min(887, SystemParameters.WorkArea.Height - 24); MinWidth = 990; MinHeight = 580;
        Background = Paint("#111216"); FontFamily = new FontFamily("Segoe UI"); WindowStartupLocation = WindowStartupLocation.CenterScreen;
        try { options = JsonSerializer.Deserialize<Options>(File.ReadAllText(config)) ?? new(); } catch { }
        reading = capture.Read();
        var body = new StackPanel { Margin = new(22, 0, 22, 0) };
        Content = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var title = Row(Label("◴  ", 31, Gold, true), Label("Frame", 25, White, true), Label("HANS", 25, Gold, true));
        var nav = Row(Btn("Monitor PC", () => Page(0)), Btn("Sesi FPS", () => Page(1)), Btn("FPS Viewer", () => Page(2)));
        nav.HorizontalAlignment = HorizontalAlignment.Center;
        var hot = Btn("F8   Tampilkan overlay", Toggle); hot.HorizontalAlignment = HorizontalAlignment.Right; overlayButton = hot;
        var head = new DockPanel { Margin = new(16, 13, 16, 13) }; DockPanel.SetDock(hot, Dock.Right); head.Children.Add(hot); head.Children.Add(title); head.Children.Add(nav); body.Children.Add(head);
        start = Btn("Mulai", StartStop, true);
        var select = Row(targets, Btn("Muat ulang", Refresh), start);
        var bar = new DockPanel(); bar.Children.Add(select); status.Margin = new(14, 0, 0, 0); bar.Children.Add(status); body.Children.Add(Section(bar));
        var graph = new StackPanel(); graph.Children.Add(Value("fpsScale", 13, Muted)); graph.Children.Add(Chart(fpsGraph, Gold, 78));
        body.Children.Add(Section(Columns(Columns(Stat("fps", "FPS kini", Gold, 39), Stat("avg", "Rata-rata"), Stat("peak", "Puncak"), Stat("low", "1% low")), graph)));
        body.Children.Add(pc); body.Children.Add(session); body.Children.Add(settings);
        var cpu = new StackPanel(); cpu.Children.Add(Value("cpuTitle", 17, Blue)); cpu.Children.Add(Columns(Dial("cpu", "Beban", Blue), Dial("temp", "Suhu", Blue), Dial("busy", "Thread tersibuk", Blue)));
        cpu.Children.Add(Columns(Stat("clock", "Frekuensi"), Stat("power", "Daya CPU"), Stat("fan", "Kipas CPU")));
        var gpu = new StackPanel(); gpu.Children.Add(Value("gpuTitle", 17, Green)); gpu.Children.Add(Value("gpuLine", 15)); gpu.Children.Add(Chart(gpuGraph, Green, 96));
        gpu.Children.Add(Columns(Stat("vram", "VRAM terpakai"), Stat("gclock", "Frekuensi"), Stat("gpower", "Daya GPU")));
        pc.Children.Add(Columns(Section(cpu), Section(gpu)));
        var ram = new StackPanel(); ram.Children.Add(Value("ramTitle", 17, Purple)); ram.Children.Add(Columns(Dial("ram", "Beban", Purple), Stat("used", "Terpakai"), Stat("free", "Tersedia"), Stat("cache", "Cache")));
        var disk = new StackPanel(); disk.Children.Add(Label("Disk    ·    Kapasitas dan aktivitas", 17, Pink, true)); disk.Children.Add(disks);
        pc.Children.Add(Columns(Section(ram), Section(disk)));
        session.Children.Add(Section(Columns(Stat("duration", "Durasi"), Stat("count", "Frame"), Stat("min", "FPS minimum"), Stat("ms", "Frame terakhir"), Btn("Ekspor CSV", Export))));
        session.Children.Add(Value("timeTitle", 16, Gold)); session.Children.Add(Chart(timeGraph, Gold, 170));
        session.Children.Add(Label("Garis menunjukkan frame terakhir tiap detik. Lonjakan tinggi berarti jeda antar-frame lebih lama.", 14, Muted));
        SetupViewer(); Page(0);
        body.Children.Add(Section(Label("F8 untuk overlay     ·     — berarti data belum tersedia     ·     FPS dihitung per proses, pemakaian hardware untuk seluruh PC", 13, Muted)));
        Loaded += (_, _) => { Register(); Refresh(); UpdateHardware(); timer.Start(); };
        timer.Tick += (_, _) => Tick();
        Closed += (_, _) => { closed = true; timer.Stop(); overlay.Close(); capture.Dispose(); if (!polling) reader.Dispose(); Save(); };
    }
    void Page(int n)
    {
        pc.Visibility = n == 0 ? Visibility.Visible : Visibility.Collapsed;
        session.Visibility = n == 1 ? Visibility.Visible : Visibility.Collapsed;
        settings.Visibility = n == 2 ? Visibility.Visible : Visibility.Collapsed;
    }
    void Refresh()
    {
        if (capture.Active) { status.Text = "Hentikan sesi sebelum mengganti proses."; return; }
        int? id = (targets.SelectedItem as Target)?.Id;
        var list = new List<Target>();
        foreach (var p in Process.GetProcesses())
        {
            using (p) try { if (p.Id != Environment.ProcessId && p.MainWindowHandle != IntPtr.Zero) list.Add(new(p.ProcessName, p.Id)); } catch { }
        }
        targets.ItemsSource = list.OrderBy(t => t.Name).ToList(); targets.SelectedItem = list.Find(t => t.Id == id);
        if (targets.SelectedItem == null) targets.Text = "Pilih proses game";
    }
    void StartStop()
    {
        if (capture.Active) { Stop(); return; }
        if (targets.SelectedItem is not Target t) { status.Text = "Pilih proses game dari daftar."; return; }
        try
        {
            using var p = Process.GetProcessById(t.Id); if (p.ProcessName != t.Name) throw new ArgumentException();
            capture.Start(t.Id); start.Content = "Stop"; targets.IsEnabled = false; status.Text = "Menunggu frame…";
        }
        catch (Exception e) { status.Text = "Gagal memulai. Muat ulang daftar. " + e.Message; }
    }
    void Stop() { capture.Stop(); targets.IsEnabled = true; start.Content = "Mulai"; status.Text = capture.Read().State; }
    int ticks;
    void Tick()
    {
        if (capture.Exited) Stop();
        reading = capture.Read(); var r = reading;
        if (capture.Active) status.Text = r.State + "   ·   " + TimeSpan.FromSeconds(r.Seconds).ToString(@"hh\:mm\:ss");
        Set("fps", r.Current > 0 ? F(r.Current) : "—"); Set("avg", r.Count > 0 ? F(r.Avg, "", "0.0") : "—"); Set("peak", r.Peak > 0 ? F(r.Peak) : "—"); Set("low", r.Count >= 100 ? F(r.Low, "", "0.0") : "—");
        Set("duration", TimeSpan.FromSeconds(r.Seconds).ToString(@"hh\:mm\:ss")); Set("count", F(r.Count)); Set("min", r.Peak > 0 ? F(r.Min) : "—"); Set("ms", r.Ms > 0 ? F(r.Ms, " ms", "0.0") : "—");
        double top = Math.Max(60, Math.Ceiling(r.Peak / 30) * 30), limit = Math.Max(20, Math.Ceiling(r.Times.DefaultIfEmpty().Max() / 10) * 10);
        Set("fpsScale", $"FPS   ·   hingga 60 detik terakhir   ·   0–{top}"); Set("timeTitle", $"Waktu antar-frame    ·    0–{limit} ms");
        Plot(fpsGraph, r.History, top); Plot(timeGraph, r.Times, limit);
        if (++ticks % 4 == 0) UpdateHardware();
        if (overlay.IsVisible) RenderOverlay();
    }
    async void UpdateHardware()
    {
        if (polling || closed) return; polling = true;
        try
        {
            sample = await Task.Run(reader.Poll); if (closed) return; var s = sample;
            Set("cpuTitle", "CPU    ·    " + s.Processor); Gauge("cpu", s.CPU, "%"); Gauge("temp", s.CpuTemp, "°C"); Gauge("busy", s.Busy, "%");
            Set("clock", F(s.Clock, " MHz")); Set("power", F(s.Power, " W")); Set("fan", F(s.Fan, " RPM"));
            Set("gpuTitle", "GPU    ·    " + s.Graphics); Set("gpuLine", "Beban  " + F(s.GPU, "%") + "      Suhu  " + F(s.GpuTemp, " °C"));
            if (s.GPU.HasValue) { gpuHistory.Add(s.GPU.Value); if (gpuHistory.Count > 60) gpuHistory.RemoveAt(0); }
            Plot(gpuGraph, gpuHistory.ToArray(), 100); Set("vram", F(s.Vram, " GB", "0.00")); Set("gclock", F(s.GClock, " MHz")); Set("gpower", F(s.GPower, " W"));
            Set("ramTitle", "RAM    ·    " + F(s.Total, " GB", "0.0")); Gauge("ram", s.Total > 0 ? s.Used / s.Total * 100 : null, "%");
            Set("used", F(s.Used, " GB", "0.0")); Set("free", F(s.Total - s.Used, " GB", "0.0")); Set("cache", F(s.Cache, " GB", "0.0"));
            disks.Children.Clear(); disks.Children.Add(Columns(Label("Terpakai", 13, Muted), Label("Aktif", 13, Muted), Label("Baca MB/s", 13, Muted), Label("Tulis MB/s", 13, Muted)));
            foreach (var d in s.Disks)
            {
                var info = new StackPanel(); info.Children.Add(Label($"{d.Name} {d.Used:0}/{d.Total:0} GB", 13));
                info.Children.Add(new ProgressBar { Height = 5, Margin = new(0, 4, 12, 0), Maximum = d.Total, Value = d.Used, Foreground = Paint(Pink), Background = Paint("#30323A"), BorderThickness = new(0) });
                var line = Columns(info, Label(F(d.Active, "%"), 15, Pink, true), Label(F(d.Read, "", "0.0")), Label(F(d.Write, "", "0.0")));
                line.Margin = new(0, 8, 0, 0); disks.Children.Add(line);
            }
        }
        catch (Exception e) { status.Text = "Sensor gagal dibaca. " + e.Message; }
        finally { polling = false; if (closed) reader.Dispose(); }
    }
    void Export()
    {
        var r = reading; if (r.Count == 0) { status.Text = "Belum ada frame untuk diekspor."; return; }
        var dlg = new Microsoft.Win32.SaveFileDialog { Filter = "CSV|*.csv", FileName = "FrameHANS-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".csv" };
        if (dlg.ShowDialog() != true) return;
        try { File.WriteAllText(dlg.FileName, "seconds,frames,avg_fps,peak_fps,min_fps,low_1pct\n" + FormattableString.Invariant($"{r.Seconds:F2},{r.Count},{r.Avg:F2},{r.Peak},{r.Min},{(r.Count >= 100 ? r.Low.ToString("F2", CultureInfo.InvariantCulture) : "")}\n")); status.Text = "Ringkasan disimpan."; }
        catch (Exception e) { status.Text = e.Message; }
    }
}
