using System;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;

namespace FrameHANS;

sealed partial class Main
{
    readonly Window overlay = new()
    {
        WindowStyle = WindowStyle.None,
        AllowsTransparency = true,
        Background = Brushes.Transparent,
        Topmost = true,
        ShowInTaskbar = false,
        ShowActivated = false,
        Focusable = false,
        ResizeMode = ResizeMode.NoResize,
        SizeToContent = SizeToContent.WidthAndHeight
    };
    readonly Button overlayButton;
    readonly FullscreenPlacement placement = new();
    readonly TextBlock displayInfo = Label("Mode layar terdeteksi saat merekam.", 13, Muted);
    bool followsGame;
    bool overlayEnabled = true;
    readonly StackPanel lines = new();
    [DllImport("user32")] static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint vk);
    [DllImport("user32", EntryPoint = "GetWindowLongW")] static extern int GetLong(IntPtr hwnd, int index);
    [DllImport("user32", EntryPoint = "SetWindowLongW")] static extern int SetLong(IntPtr hwnd, int index, int value);
    bool registered;
    void Register()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        registered = RegisterHotKey(hwnd, 12, 0x4000, 0x77);
        HwndSource.FromHwnd(hwnd)?.AddHook((IntPtr w, int msg, IntPtr a, IntPtr b, ref bool handled) =>
        {
            if (msg == 0x312 && a.ToInt32() == 12) { Toggle(); handled = true; }
            return IntPtr.Zero;
        });
        UpdateOverlayButton();
        overlay.Content = lines; overlay.SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(overlay).Handle;
            SetLong(handle, -20, GetLong(handle, -20) | 0x20 | 0x08000000 | 0x80);
        };
    }
    void Save() { try { File.WriteAllText(config, JsonSerializer.Serialize(options)); } catch { status.Text = "Pengaturan tidak dapat disimpan."; } }
    void SetupViewer()
    {

        var mode = new ComboBox { ItemsSource = new[] { "FPS saja", "Ringkas", "Detail" }, SelectedIndex = Math.Clamp(options.Mode, 0, 2), Height = 32, Margin = new(0, 6, 20, 0) };
        var corner = new ComboBox { ItemsSource = new[] { "Kiri atas", "Kanan atas", "Kiri bawah", "Kanan bawah" }, SelectedIndex = Math.Clamp(options.Corner, 0, 3), Height = 32, Margin = new(0, 6, 20, 0) };
        StylePicker(mode); StylePicker(corner); var size = new Slider { Minimum = 16, Maximum = 48, Value = options.Size, Margin = new(0, 10, 20, 0) };
        var opacity = new Slider { Minimum = 0, Maximum = 100, Value = options.Opacity, Margin = new(0, 10, 20, 0) };
        var sizeLabel = Label("", 14, Lime, true); var opacityLabel = Label("", 14, Lime, true);
        var mini = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new(18) };
        var preview = new Grid { Height = 310, ClipToBounds = true };
        preview.Children.Add(new System.Windows.Controls.Image { Source = Scenery(345), Stretch = Stretch.UniformToFill });
        preview.Children.Add(mini);
        preview.SizeChanged += (_, _) => preview.Clip = new RectangleGeometry(new Rect(0, 0, preview.ActualWidth, preview.ActualHeight), 10, 10);
        var showPing = new CheckBox { Content = "Tampilkan ping", IsChecked = options.ShowGooglePing, Foreground = Paint(White) };
        var inputs = Stack(Label("Tampilan overlay", 20, White, true), Space(Columns(Stack(Label("Mode", 13, Muted), mode), Stack(Label("Posisi", 13, Muted), corner)), 0, 17), Space(Ends(Label("Ukuran teks"), sizeLabel), 0, 18, 20), size, Space(Ends(Label("Kepekatan latar"), opacityLabel), 0, 14, 20), opacity, Space(showPing, 0, 12));
        settings.Children.Add(PanelBox(Stack(Columns(inputs, preview), Rule(), Label("F8 menampilkan overlay. Saat game memenuhi layar, overlay mengikuti monitor game.", 14, Muted), Space(displayInfo, 0, 7)), 22));
        void Change()
        {
            options = new() { FanId = options.FanId, PingTarget = options.PingTarget, ShowGooglePing = showPing.IsChecked == true, Mode = mode.SelectedIndex, Corner = corner.SelectedIndex, Size = size.Value, Opacity = opacity.Value };
            sizeLabel.Text = $"{size.Value:0} px"; opacityLabel.Text = $"{opacity.Value:0}%";
            mini.HorizontalAlignment = options.Corner % 2 == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            mini.VerticalAlignment = options.Corner < 2 ? VerticalAlignment.Top : VerticalAlignment.Bottom;
            if (overlay.IsVisible || settings.IsVisible) RenderOverlay();
        }
        previewLines = mini;
        size.TickFrequency = 1; size.IsSnapToTickEnabled = true; opacity.TickFrequency = 5; opacity.IsSnapToTickEnabled = true;
        mode.SelectionChanged += (_, _) => Change(); corner.SelectionChanged += (_, _) => Change(); size.ValueChanged += (_, _) => Change(); opacity.ValueChanged += (_, _) => Change();
        showPing.Checked += (_, _) => Change(); showPing.Unchecked += (_, _) => Change(); Change();
    }
    void Toggle()
    {
        overlayEnabled = !overlayEnabled;
        SyncOverlay(FullscreenPlacement.ForegroundCandidate());
        UpdateOverlayButton();
    }

    void SyncOverlay(int foregroundPid) =>
        SetOverlayVisible(overlayEnabled && capture.Active &&
            (manualCapture || foregroundPid == capture.TargetPid));

    void SetOverlayVisible(bool visible)
    {
        if (overlay.IsVisible == visible) return;
        if (visible) { RenderOverlay(); overlay.Show(); UpdatePlacement(); }
        else { overlay.Hide(); placement.Reset(); followsGame = false; prior = ""; }
    }

    void UpdateOverlayButton()
    {
        var shortcut = new Border { CornerRadius = new(4), BorderBrush = Paint(Edge), BorderThickness = new(1),
            Padding = new(6, 2, 6, 2), Child = Label("F8", 11, Muted, true) };
        string action = overlayEnabled ? "Matikan overlay" : "Aktifkan overlay";
        overlayButton.Content = Row(Label(overlayEnabled ? "Overlay aktif" : "Overlay mati", 14, overlayEnabled ? Lime : White),
            Space(shortcut, 10));
        overlayButton.ToolTip = registered ? action + " (F8)" : action + " · F8 tidak tersedia";
        System.Windows.Automation.AutomationProperties.SetName(overlayButton, action);
    }

    StackPanel? previewLines;
    string prior = "";
    void RenderOverlay()
    {
        var s = sample; var r = reading; var o = options;
        string gpu = F(s.GPU, "%"), cpu = F(s.CPU, "%"), ram = F(s.Used, " GB", "0.0"), vram = F(s.Vram, " GB", "0.0");
        string fps = r.Current > 0 ? F(r.Current) : "—";
        string extra(double? t, double? c) => o.Mode != 2 ? "" : (t == null ? "" : "  " + F(t, " °C")) + (c == null ? "" : "  " + F(c, " MHz"));
        string frame = o.Mode == 2 && r.Ms > 0 ? "   " + F(r.Ms, " ms", "0.00") : "";
        string ping = o.ShowGooglePing ? googlePing.Value : "";
        string key = string.Join("|", gpu, cpu, ram, vram, fps, extra(s.GpuTemp, s.GClock), extra(s.CpuTemp, s.Clock), frame, ping, JsonSerializer.Serialize(o));
        if (prior == key) return; prior = key;
        lines.Children.Clear(); lines.Background = new SolidColorBrush(Color.FromArgb((byte)(o.Opacity * 2.55), 6, 10, 16));
        void Line(string name, string color, string value)
        {
            var t = Label("", o.Size, White, true); t.FontFamily = new FontFamily("Consolas"); t.Margin = new(10, 1, 10, 1);
            if (name == "FPS") { t.FontSize *= 1.25; t.Text = fps + " FPS" + frame; }
            else
            {
                t.Inlines.Add(new System.Windows.Documents.Run(name.PadRight(5)) { Foreground = Paint(color) });
                t.Inlines.Add(new System.Windows.Documents.Run(value) { Foreground = Paint("#FFC14B") });
            }
            lines.Children.Add(t);
        }
        if (o.Mode > 0)
        {
            Line("GPU", "#55F098", gpu.PadLeft(7) + extra(s.GpuTemp, s.GClock));
            if (o.Mode == 2) Line("VRAM", "#55F098", vram.PadLeft(7));
            Line("CPU", "#55CCFF", cpu.PadLeft(7) + extra(s.CpuTemp, s.Clock)); Line("RAM", "#55CCFF", ram.PadLeft(7));
        }
        if (o.ShowGooglePing) Line("PING", "#50E1C8", ping.PadLeft(7));
        Line("FPS", White, fps);
        lines.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); if (!overlay.IsVisible) lines.Arrange(new Rect(lines.DesiredSize));
        if (previewLines != null)
        {
            previewLines.Children.Clear();
            var brush = new VisualBrush(lines) { Stretch = Stretch.Fill };
            double scale = Math.Min(.95, Math.Min(420 / lines.DesiredSize.Width, 255 / lines.DesiredSize.Height));
            previewLines.Children.Add(new Border { Width = lines.DesiredSize.Width * scale, Height = lines.DesiredSize.Height * scale, Background = brush });
        }
        if (!followsGame) DesktopCorner();
    }
    void DesktopCorner()
    {
        var o = options;
        var screen = SystemParameters.WorkArea;
        overlay.Left = o.Corner % 2 == 0 ? screen.Left + 16 : screen.Right - lines.DesiredSize.Width - 16;
        overlay.Top = o.Corner < 2 ? screen.Top + 16 : screen.Bottom - lines.DesiredSize.Height - 16;
    }
    void UpdatePlacement()
    {
        string result = "inactive";
        if (overlay.IsVisible && capture.Active && capture.TargetPid != Environment.ProcessId)
            result = placement.Update(new WindowInteropHelper(overlay).Handle, Environment.ProcessId, capture.TargetPid, options.Corner);
        else placement.Reset();
        bool follows = result is "placed" or "tracking";
        if (followsGame && !follows && overlay.IsVisible) DesktopCorner();
        followsGame = follows;
        string mode = capture.PresentMode;
        string info = !capture.Active ? "Mulai sesi untuk mendeteksi mode layar."
            : string.IsNullOrEmpty(mode) ? "Menunggu informasi layar dari PresentMon…"
            : mode.StartsWith("Hardware: Legacy", StringComparison.OrdinalIgnoreCase)
                ? mode + "   ·   Mode eksklusif dapat menutupi overlay. FPS tetap direkam."
            : result == "unavailable" ? mode + "   ·   Posisi overlay tidak dapat diperbarui."
            : mode + (follows ? "   ·   Mengikuti layar game" : "");
        if (displayInfo.Text != info) displayInfo.Text = info;
    }
}
static class Program
{
    [DllImport("user32.dll")]
    static extern bool AllowSetForegroundWindow(int processId);

    static void RequestRestore(EventWaitHandle restore)
    {
        using var current = Process.GetCurrentProcess();
        foreach (var other in Process.GetProcessesByName(current.ProcessName))
        {
            using (other)
            {
                try
                {
                    if (other.Id != current.Id && other.SessionId == current.SessionId &&
                        string.Equals(other.MainModule?.FileName, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase))
                        AllowSetForegroundWindow(other.Id);
                }
                catch (InvalidOperationException) { }
                catch (System.ComponentModel.Win32Exception) { }
            }
        }
        restore.Set();
    }

    [STAThread]
    static int Main(string[] args)
    {
        using var restore = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\FrameHANS.Restore");
        using var one = new Mutex(true, "Local\\FrameHANS.App", out bool fresh);
        if (!fresh) { RequestRestore(restore); return 0; }
        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        var win = new Main { ShowInTaskbar = true };
        app.MainWindow = win;
        var listener = ThreadPool.RegisterWaitForSingleObject(restore, (_, _) =>
            app.Dispatcher.InvokeAsync(win.RestoreDashboard), null, Timeout.Infinite, false);
        if (args.Contains("--check")) win.Loaded += async (_, _) => await win.Check();
        try { return app.Run(win); }
        finally { listener.Unregister(null); }
    }
}
sealed partial class Main
{
    WindowState previousState = WindowState.Normal;

    protected override void OnStateChanged(EventArgs e)
    {
        if (WindowState != WindowState.Minimized) previousState = WindowState;
        base.OnStateChanged(e);
    }

    internal void RestoreDashboard()
    {
        if (closed) return;
        if (!IsVisible) Show();
        if (WindowState == WindowState.Minimized) WindowState = previousState;
        var dialog = OwnedWindows.OfType<Window>().FirstOrDefault(w => w.IsVisible);
        (dialog ?? this).Activate();
    }

    internal async Task Check()
    {
        var output = System.IO.Path.Combine(AppContext.BaseDirectory, "check.txt");
        try
        {
            void Snap(string name)
            {
                UpdateLayout(); var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap((int)ActualWidth, (int)ActualHeight, 96, 96, PixelFormats.Pbgra32);
                bmp.Render(this);
                var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
                encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
                using (var img = File.Create(System.IO.Path.Combine(AppContext.BaseDirectory, name + ".png"))) encoder.Save(img);
            }
            testing = true; await initialized.Task; await Task.Delay(350); Snap("idle");
            var anim = new System.Windows.Media.Animation.DoubleAnimation(.45, 1, TimeSpan.FromSeconds(.5)) { AutoReverse = true, RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever };
            fields["cpuTitle"].BeginAnimation(UIElement.OpacityProperty, anim);
            var test = new Target(Process.GetCurrentProcess().ProcessName, Environment.ProcessId);
            targets.ItemsSource = new[] { test }; targets.SelectedItem = test;
            StartStop();
            await Task.Delay(8500);
            var r = capture.Read();
            Snap("check");
            var s = sample;
            File.WriteAllText(output, $"fps={r.Current} count={r.Count} peak={r.Peak} avg={r.Avg} low={r.Low} ms={r.Ms} state={r.State} cpu={s.CPU} temp={s.CpuTemp} power={s.Power} rpm={s.Fan} fans={s.Fans.Count} pawn={s.PawnInstalled} clock={s.Clock} gtemp={s.GpuTemp} gpu={s.Graphics} load={s.GPU} vram={s.Vram} ram={s.Used} disks={string.Join(" ", s.Disks)} overlay={overlay.IsVisible} hotkey={registered}");
            Page(1); await Task.Delay(320); Snap("viewer"); Page(0); Toggle(); StartStop(); WindowState = WindowState.Minimized; await Task.Delay(300); WindowState = WindowState.Normal; Width = 990; await Task.Delay(400); Snap("narrow");
        }
        catch (Exception e) { File.WriteAllText(output, e.ToString()); }
        finally { Close(); }
    }
}
