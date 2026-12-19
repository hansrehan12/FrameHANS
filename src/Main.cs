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

record Target(string Name, int Id) { public override string ToString() => Name; }
sealed class Options
{
    public string? FanId { get; set; }
    public bool ShowGooglePing { get; set; }
    public string PingTarget { get; set; } = "";
    public int Mode { get; set; } = 1;
    public int Corner { get; set; }
    public double Size { get; set; } = 26;
    public double Opacity { get; set; } = 55;
}

sealed partial class Main : Window
{
    const string Gold = Lime, Blue = "#84A4FF", Green = "#61E89D", Purple = "#CD96FF", Pink = "#EC90D4", Muted = "#ACB2BF", White = "#F7F8FF";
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
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
        border.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        border.SetBinding(Border.PaddingProperty, new System.Windows.Data.Binding("Padding") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter)); presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center); presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center); border.AppendChild(presenter);
        b.Template = new ControlTemplate(typeof(Button)) { VisualTree = border };
        b.MouseEnter += (_, _) => b.Opacity = .78; b.MouseLeave += (_, _) => b.Opacity = 1;
        b.Click += (_, _) => action(); return b;
    }
    static Border Section(UIElement child) => new() { Padding = new(18, 14, 18, 14), BorderBrush = Paint("#30333B"), BorderThickness = new(0, 1, 0, 0), Child = child };
    readonly Dictionary<string, TextBlock> fields = new();
    TextBlock Value(string id, double size = 18, string color = White)
    {
        var t = Label("—", size, color, true); if (id == "busy") t.ToolTip = "Beban thread CPU tersibuk"; fields.Add(id, t); return t;
    }
    StackPanel Stat(string id, string caption, string color = White, double size = 19)
    {
        var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        s.Children.Add(Label(caption, 13, Muted)); s.Children.Add(Value(id, size, color)); return s;
    }
    static Grid Chart(Polyline line, string color, int height)
    {
        var g = new Grid { Height = height, Margin = new(0, 6, 0, 6), ClipToBounds = true };
        for (int i = 0; i < 4; i++) g.Children.Add(new Border { Height = 1, Background = Paint("#30333A"), VerticalAlignment = VerticalAlignment.Top, Margin = new(0, i * (height - 1) / 3d, 0, 0) });
        var tint = Paint(color).Color;
        var fill = new Polygon { Fill = new LinearGradientBrush(Color.FromArgb(55, tint.R, tint.G, tint.B), Color.FromArgb(0, tint.R, tint.G, tint.B), 90) };
        g.Children.Add(fill); g.Tag = fill;
        line.Stroke = Paint(color); line.StrokeThickness = 2; g.Children.Add(line); return g;
    }
    static void Plot(Polyline line, double[] data, double scale)
    {
        var g = (Grid)line.Parent; var pts = new PointCollection();
        for (int i = 0; i < data.Length; i++) pts.Add(new(i * g.ActualWidth / Math.Max(1, data.Length - 1), g.ActualHeight - 2 - Math.Clamp(data[i] / scale, 0, 1) * (g.ActualHeight - 4)));
        line.Points = pts;
        if (g.Tag is Polygon fill && pts.Count > 1)
        {
            var area = new PointCollection(pts); area.Add(new(g.ActualWidth, g.ActualHeight)); area.Add(new(0, g.ActualHeight)); fill.Points = area;
        }
        else if (g.Tag is Polygon empty) empty.Points = null;
    }
    readonly Polyline fpsGraph = new(), gpuGraph = new();
    readonly StackPanel disks = new(), pc = new(), settings = new();
    readonly ComboBox targets = new() { Width = 260, Height = 34, FontSize = 14, VerticalContentAlignment = VerticalAlignment.Center, IsEditable = true, IsReadOnly = true };
    readonly TextBlock status = Label("Pilih aplikasi lalu tekan Mulai.", 14, Muted);
    readonly Button start;
    readonly Button sensorInfo;
    void ShowSensors()
    {
        var snapshot = sample;
        var popup = new Window { Title = "Sensor CPU", Width = 510, SizeToContent = SizeToContent.Height,
            Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Paint(Base),
            ResizeMode = ResizeMode.NoResize, Icon = Icon };
        var content = Space(new StackPanel(), 24, 22, 24, 22);
        popup.Content = content;
        void Note(string text)
        {
            var t = Label(text, 14, Muted);
            t.TextWrapping = TextWrapping.Wrap;
            content.Children.Add(Space(t, 0, 6, 0, 6));
        }
        content.Children.Add(Label("Sensor CPU", 21, White, true));
        Note(snapshot.Processor);
        Note("Suhu   " + F(snapshot.CpuTemp, " °C", "0.0") + "    " + snapshot.TempSource +
             "\nDaya paket CPU   " + F(snapshot.Power, " W", "0.0") +
             "\nKipas CPU   " + F(snapshot.Fan, " RPM") + "    " + snapshot.FanSource);
        if (!snapshot.PawnInstalled)
            Note("PawnIO belum terpasang. Pembacaan sensor Ryzen memerlukan driver ini. Setelah pemasangan, tutup lalu buka kembali FrameHANS.");
        else if (snapshot.CpuTemp == null || snapshot.Power == null)
            Note("PawnIO terdeteksi. Sensor Ryzen dan motherboard dapat memerlukan izin Administrator. Tutup aplikasi lalu buka dengan Jalankan sebagai administrator jika data ini dibutuhkan.");
        if (snapshot.SensorError.Length > 0) Note(snapshot.SensorError);
        content.Children.Add(Rule());
        content.Children.Add(Label("Sumber kipas CPU", 16, White, true));
        var choices = new ComboBox();
        StylePicker(choices);
        choices.Items.Add("Otomatis · hanya sensor berlabel CPU");
        choices.SelectedIndex = 0;
        foreach (var fan in snapshot.Fans)
        {
            choices.Items.Add(fan.Name + "    " + F(fan.Rpm, " RPM"));
            if (options.FanId == fan.Id) choices.SelectedIndex = choices.Items.Count - 1;
        }
        if (snapshot.Fans.Count == 0)
            Note("Motherboard belum melaporkan kanal kipas. Periksa CPU_FAN di menu H/W Monitor UEFI.");
        else
        {
            Note("Cocokkan kanal dengan CPU_FAN di UEFI. Pilihan ini hanya mengubah angka yang ditampilkan. Kecepatan kipas tidak berubah.");
            content.Children.Add(choices);
        }
        var actions = Row(Btn("Tutup", popup.Close));
        if (snapshot.Fans.Count > 0) actions.Children.Add(Btn("Simpan", () =>
        {
            options.FanId = choices.SelectedIndex > 0 ? snapshot.Fans[choices.SelectedIndex - 1].Id : null;
            Save(); popup.Close();
        }, true));
        actions.HorizontalAlignment = HorizontalAlignment.Right;
        content.Children.Add(Space(actions, 0, 14));
        popup.ShowDialog();
    }
    readonly HardwareReader reader = new();
    readonly Capture capture = new();
    readonly List<double> gpuHistory = new();
    Sample sample = new();
    Reading reading;
    bool polling, closed;
    bool pingPending;
    PingReading googlePing = new("—", "Mengukur…");
    readonly string config = System.IO.Path.Combine(AppContext.BaseDirectory, "settings.json");
    Options options = new();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    static string F(double? x, string unit = "", string format = "0") => x is double v && double.IsFinite(v) ? v.ToString(format) + unit : "—";
    void Set(string key, string s) => fields[key].Text = s;
    void Gauge(string key, double? v, string unit) { Set(key, F(v, unit)); }
    public Main()
    {
        Title = "FrameHANS"; MinWidth = 990; MinHeight = 560; Width = Math.Min(1190, SystemParameters.WorkArea.Width); Height = Math.Min(814, SystemParameters.WorkArea.Height - 16);
        Background = Paint(Base); FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"); WindowStartupLocation = WindowStartupLocation.CenterScreen;
        UseLayoutRounding = true; TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        try { options = JsonSerializer.Deserialize<Options>(File.ReadAllText(config)) ?? new(); } catch { }
        reading = capture.Read();
        var body = Space(new StackPanel(), 26, 0, 26, 18);
        overlayButton = Btn("◉  Overlay", Toggle);
        BuildWindow(body);
        start = Btn("Mulai", StartStop, true); start.Width = 94; start.Height = 40;
        StylePicker(targets); targets.Width = 250;
        refresh = Btn("Muat ulang", Refresh); refresh.Height = 40;
        var pick = Row(targets, Space(refresh, 9, 0, 5), start);
        welcome.Children.Add(Label("Pantau FPS aplikasi", 31, White, true));
        welcome.Children.Add(Space(Label("FPS mengikuti aplikasi aktif yang memenuhi layar.", 15, "#C1CAD6"), 0, 5, 0, 22));
        live.Children.Add(Columns(Stat("fps", "FPS sekarang", Lime, 37), Stat("avg", "Rata-rata"), Stat("peak", "Puncak"), Stat("low", "1% low")));
        live.Margin = new(0, 0, 0, 14);
        var controls = Stack(welcome, live, pick, Space(status, 0, 10)); controls.VerticalAlignment = VerticalAlignment.Center;
        status.Text = "Pemilihan manual juga tersedia untuk mode jendela."; status.FontSize = 13;
        var hero = new Grid { Height = 211, ClipToBounds = true };
        landscape.Children.Add(new System.Windows.Controls.Image { Source = Scenery(), Stretch = Stretch.Fill });
        landscape.HorizontalAlignment = HorizontalAlignment.Right; landscape.SizeChanged += (_, _) => landscape.Clip = new RectangleGeometry(new Rect(0, 0, landscape.ActualWidth, landscape.ActualHeight), 13, 13);
        hero.SizeChanged += (_, _) => landscape.Width = Math.Max(0, Math.Min(765, hero.ActualWidth - 330));
        hero.Children.Add(landscape);
        var chart = Space(Stack(Value("fpsScale", 13, Muted), Chart(fpsGraph, Lime, 120)), 552, 26, 24);
        hero.Children.Add(chart); chart.Visibility = Visibility.Collapsed;
        live.IsVisibleChanged += (_, _) => chart.Visibility = live.Visibility;
        controls.HorizontalAlignment = HorizontalAlignment.Left; controls.Width = 505; hero.Children.Add(Space(controls, 26));
        body.Children.Add(PanelBox(hero, 0));
        body.Children.Add(Space(pc, 0, 16)); body.Children.Add(Space(settings, 0, 16));
        Border Meter(string title, string id, Polyline plot, string color, params UIElement[] detail)
        {
            var heading = Stack(Label(title, 17, color, true), Space(Value(id + "Title", 13, Muted), 0, 4));
            var big = Value(id, 30);
            var graph = Chart(plot, color, 56); graph.ToolTip = "Beban selama 60 detik terakhir, skala 0–100%";
            return PanelBox(Stack(Ends(heading, big), Space(graph, 0, 17, 0, 11), Columns(detail)), 19);
        }
        var cpu = Meter("CPU", "cpu", cpuGraph, Mint, Stat("clock", "Frekuensi", White, 16), Stat("busy", "Max thread", White, 16), Stat("temp", "Suhu", White, 16));
        var gpu = Meter("GPU", "gpu", gpuGraph, Lilac, Stat("vram", "VRAM", White, 16), Stat("gclock", "Frekuensi", White, 16), Stat("gtemp", "Suhu", White, 16));
        var ram = Meter("RAM", "ram", ramGraph, "#77B5FF", Stat("used", "Terpakai", White, 16), Stat("free", "Tersedia", White, 16), Stat("cache", "Cache", White, 16));
        pc.Children.Add(Columns(Space(cpu, 0, 0, 10), Space(gpu, 5, 0, 5), Space(ram, 10)));
        var targetInput = new TextBox { Text = options.PingTarget, Width = 220, Padding = new(9, 7, 9, 7), Background = Paint(Base), Foreground = Paint(White), CaretBrush = Paint(White), BorderBrush = Paint(Edge) };
        targetInput.ToolTip = "Masukkan IP atau hostname, misalnya 8.8.8.8";
        System.Windows.Automation.AutomationProperties.SetName(targetInput, "IP atau hostname tujuan");
        var testPing = Btn("Uji ping", async () =>
        {
            if (pingPending) return;
            string address = targetInput.Text.Trim();
            if (Uri.CheckHostName(address) == UriHostNameType.Unknown && !System.Net.IPAddress.TryParse(address, out _))
            {
                Set("googlePingStatus", "Masukkan IP atau hostname yang valid.");
                return;
            }
            options.PingTarget = address;
            Save();
            targetInput.IsEnabled = false;
            try { await UpdateGooglePing(); }
            finally { targetInput.IsEnabled = true; }
        });
        var pingTitle = Row(Label("Ping", 16, White, true), Space(targetInput, 16), testPing);
        var pingStatus = Row(Value("googlePingStatus", 13, Muted), Space(Value("googlePing", 19, Mint), 16));
        Set("googlePingStatus", "IP atau hostname tujuan");
        pc.Children.Add(Space(PanelBox(Ends(pingTitle, pingStatus), 12), 0, 16));
        pc.Children.Add(Space(PanelBox(Stack(Ends(Label("Penyimpanan", 18, White, true), Label("Aktivitas seluruh PC", 13, Muted)), Rule(), disks), 18), 0, 16));
        sensorInfo = Btn("Sensor CPU", ShowSensors); sensorInfo.Padding = new(10, 5, 10, 5);
        pc.Children.Add(Space(Ends(Row(Label("Daya CPU    ", 13, Muted), Value("power", 13), Label("        Kipas CPU    ", 13, Muted), Value("fan", 13), Label("        Daya GPU    ", 13, Muted), Value("gpower", 13)), sensorInfo), 4, 10, 4));
        SetupViewer(); Page(0); live.Visibility = Visibility.Collapsed;
        Loaded += async (_, _) => await InitializeDashboard();
        timer.Tick += (_, _) => Tick();
        Closed += (_, _) => { closed = true; timer.Stop(); overlay.Close(); recordedProcess?.Dispose(); capture.Dispose(); if (!polling) reader.Dispose(); Save(); };
    }
    void Page(int n)
    {
        for (int i = 0; i < tabs.Count; i++) { tabs[i].Background = i == n ? Paint("#27352C") : Brushes.Transparent; tabs[i].Foreground = Paint(i == n ? Lime : Muted); }
        pc.Visibility = n == 0 ? Visibility.Visible : Visibility.Collapsed;

        settings.Visibility = n == 1 ? Visibility.Visible : Visibility.Collapsed;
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
        if (targets.SelectedItem == null) targets.Text = "Pilih aplikasi";
    }
    Process? recordedProcess;
    Target? recordedTarget;
    void StartStop()
    {
        if (capture.Active)
        {
            suppressedPid = capture.TargetPid;
            Stop();
            return;
        }
        suppressedPid = 0;
        candidatePid = 0;
        if (targets.SelectedItem is Target target)
        {
            StartTarget(target);
            manualCapture = capture.Active;
            SyncOverlay(FullscreenPlacement.ForegroundCandidate());
        }
        else
        {
            status.Text = "Deteksi otomatis siap. Buka aplikasi layar penuh atau maksimalkan jendelanya.";
        }
    }
    void StartTarget(Target t)
    {
        try
        {
            recordedProcess = Process.GetProcessById(t.Id);
            if (recordedProcess.ProcessName != t.Name) throw new ArgumentException();
            string name = t.Name.ToLowerInvariant();
            string? browser = name is "chrome" or "msedge" or "firefox" or "brave" or "opera" or "vivaldi" ? name : null;
            capture.Start(t.Id, browser);
            recordedTarget = t;
            start.Content = "Stop"; targets.IsEnabled = false; status.Text = "Menunggu frame…";
        }
        catch (Exception e) { recordedProcess?.Dispose(); recordedProcess = null; status.Text = "Gagal memulai. Muat ulang daftar. " + e.Message; }
    }
    void Stop()
    {
        SetOverlayVisible(false);
        manualCapture = false;
        recordedProcess?.Dispose();
        recordedProcess = null;
        recordedTarget = null;
        capture.Stop();
        targets.IsEnabled = true;
        start.Content = "Mulai";
        status.Text = capture.Read().State;
    }
    bool TargetExited()
    {
        try { return recordedProcess?.HasExited == true; }
        catch (System.ComponentModel.Win32Exception) { return false; }
    }
    int ticks;
    void Tick()
    {
        bool targetExited = TargetExited();
        if (targetExited || capture.Exited)
        {
            suppressedPid = targetExited ? 0 : capture.TargetPid;
            Stop();
        }
        int foregroundPid = FullscreenPlacement.ForegroundCandidate();
        DetectApplication(foregroundPid);
        reading = capture.Read(); var r = reading;
        bool show = capture.Active || r.Count > 0;
        welcome.Visibility = show ? Visibility.Collapsed : Visibility.Visible;
        live.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        landscape.Visibility = welcome.Visibility;
        if (refresh != null) { refresh.IsEnabled = !capture.Active; refresh.Opacity = capture.Active ? .45 : 1; }
        if (capture.Active) status.Text = (recordedTarget?.Name ?? "Aplikasi") + "   ·   " + r.State + "   ·   " + TimeSpan.FromSeconds(r.Seconds).ToString(@"hh\:mm\:ss");
        Set("fps", r.Current > 0 ? F(r.Current) : "—"); Set("avg", r.Count > 0 ? F(r.Avg, "", "0.0") : "—"); Set("peak", r.Peak > 0 ? F(r.Peak) : "—"); Set("low", r.Count >= 100 ? F(r.Low, "", "0.0") : "—");
        double top = Math.Max(60, Math.Ceiling(r.Peak / 30) * 30);
        Set("fpsScale", $"FPS   ·   hingga 60 detik terakhir   ·   0–{top}");
        Plot(fpsGraph, r.History, top);
        if (++ticks % 4 == 0) _ = UpdateHardware();

        SyncOverlay(foregroundPid);
        if (overlay.IsVisible || settings.IsVisible) RenderOverlay();
        UpdatePlacement();
    }
    async Task UpdateGooglePing()
    {
        if (pingPending || closed) return;
        pingPending = true;
        try
        {
            googlePing = new("—", "Mengukur…"); Set("googlePing", googlePing.Value); Set("googlePingStatus", googlePing.Status);
            googlePing = await GooglePing.MeasureAsync(options.PingTarget);
            if (closed) return;
            Set("googlePing", googlePing.Value);
            Set("googlePingStatus", googlePing.Status);
        }
        finally { pingPending = false; }
    }
    async Task UpdateHardware()
    {
        if (polling || closed) return; polling = true;
        try
        {
            sample = await Task.Run(reader.Poll); if (closed) return; var s = sample;
            s.SelectFan(options.FanId);
            fields["temp"].ToolTip = s.TempSource.Length > 0 ? s.TempSource : "Buka Sensor CPU untuk memeriksa sumber data.";
            fields["fan"].ToolTip = s.FanSource.Length > 0 ? s.FanSource : "Pilih sensor kipas motherboard di Sensor CPU.";
            sensorInfo.Content = !s.PawnInstalled && (s.CpuTemp == null || s.Power == null)
                ? "Sensor CPU  ·  PawnIO belum terpasang"
                : s.Fan == null && s.Fans.Count > 0 ? "Sensor CPU  ·  Pilih kipas" : "Sensor CPU";
            Set("cpuTitle", s.Processor.Replace(" 6-Core Processor", "").Trim()); Gauge("cpu", s.CPU, "%"); Gauge("temp", s.CpuTemp, "°C"); Gauge("busy", s.Busy, "%");
            Set("clock", F(s.Clock, " MHz")); Set("power", F(s.Power, " W")); Set("fan", F(s.Fan, " RPM"));
            Set("gpuTitle", s.Graphics.Replace("(R)", "").Replace("(TM)", "").Replace(" Graphics", "")); Set("gpu", F(s.GPU, "%")); Set("gtemp", F(s.GpuTemp, "°C"));
            if (s.GPU.HasValue) { gpuHistory.Add(s.GPU.Value); if (gpuHistory.Count > 60) gpuHistory.RemoveAt(0); }
            Plot(gpuGraph, gpuHistory.ToArray(), 100); Set("vram", F(s.Vram, " GB", "0.00")); Set("gclock", F(s.GClock, " MHz")); Set("gpower", F(s.GPower, " W"));
            Set("ramTitle", F(s.Total, " GB tersedia untuk sistem", "0.0")); Gauge("ram", s.Total > 0 ? s.Used / s.Total * 100 : null, "%");
            Set("used", F(s.Used, " GB", "0.0")); Set("free", F(s.Total - s.Used, " GB", "0.0")); Set("cache", F(s.Cache, " GB", "0.0"));
            void History(Polyline line, List<double> history, double? val) { if (val == null) return; history.Add(val.Value); if (history.Count > 60) history.RemoveAt(0); Plot(line, history.ToArray(), 100); }
            History(cpuGraph, cpuHistory, s.CPU); History(ramGraph, ramHistory, s.Total > 0 ? s.Used / s.Total * 100 : null);
            Grid DiskRow(params UIElement[] values) { var row = Columns(values); row.ColumnDefinitions[0].Width = new(0.65, GridUnitType.Star); row.ColumnDefinitions[1].Width = new(2.7, GridUnitType.Star); row.ColumnDefinitions[2].Width = new(1.55, GridUnitType.Star); return row; }
            disks.Children.Clear(); disks.Children.Add(DiskRow(new[] { "Drive", "Ruang terpakai", "Kapasitas", "Aktif", "Baca MB/s", "Tulis MB/s" }.Select(q => Label(q, 13, Muted)).ToArray()));
            foreach (var d in s.Disks)
            {
                var ratio = d.Total > 0 ? d.Used / d.Total : 0;
                var bar = new Grid { Height = 6, Margin = new(0, 0, 42, 0) };
                bar.Children.Add(new Border { Background = Paint("#343C49"), CornerRadius = new(3) });
                var fill = new Border { Background = Paint(ratio > .9 ? "#FFAF73" : Mint), CornerRadius = new(3), RenderTransform = new ScaleTransform(ratio, 1) };
                bar.Children.Add(fill);
                var line = DiskRow(Label(d.Name, 15, White, true), bar, Label($"{d.Used:0} / {d.Total:0} GB", 14), Label(F(d.Active, "%"), 14, White, true), Label(F(d.Read, "", "0.0")), Label(F(d.Write, "", "0.0")));
                line.Margin = new(0, 8, 0, 0); disks.Children.Add(line);
            }
        }
        catch (Exception e) { status.Text = "Sensor gagal dibaca. " + e.Message; }
        finally { polling = false; if (closed) reader.Dispose(); }
    }
}
