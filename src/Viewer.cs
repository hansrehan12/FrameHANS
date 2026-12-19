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
        if (!registered) overlayButton.Content = "Tampilkan overlay (F8 sibuk)";
        overlay.Content = lines; overlay.SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(overlay).Handle;
            SetLong(handle, -20, GetLong(handle, -20) | 0x20 | 0x08000000 | 0x80);
        };
    }
    void Save() { try { File.WriteAllText(config, JsonSerializer.Serialize(options)); } catch { status.Text = "Pengaturan tidak dapat disimpan."; } }
    void SetupViewer()
    {
        settings.Children.Add(Section(Label("FPS Viewer     ·     Overlay transparan di atas jendela game", 19, Gold, true)));
        var mode = new ComboBox { ItemsSource = new[] { "FPS saja", "Ringkas", "Detail" }, SelectedIndex = Math.Clamp(options.Mode, 0, 2), Height = 32, Margin = new(0, 6, 20, 0) };
        var corner = new ComboBox { ItemsSource = new[] { "Kiri atas", "Kanan atas", "Kiri bawah", "Kanan bawah" }, SelectedIndex = Math.Clamp(options.Corner, 0, 3), Height = 32, Margin = new(0, 6, 20, 0) };
        var size = new Slider { Minimum = 16, Maximum = 48, Value = options.Size, Margin = new(0, 10, 20, 0) };
        var opacity = new Slider { Minimum = 0, Maximum = 100, Value = options.Opacity, Margin = new(0, 10, 20, 0) };
        StackPanel Pair(string name, Control c) { var s = new StackPanel(); s.Children.Add(Label(name)); s.Children.Add(c); return s; }
        settings.Children.Add(Section(Columns(Pair("Tampilan", mode), Pair("Posisi", corner), Pair("Ukuran teks", size), Pair("Kepekatan latar", opacity))));
        settings.Children.Add(Section(Label("Tekan F8 atau gunakan tombol overlay di kanan atas. Untuk bermain, pilih mode jendela atau borderless.", 15, Muted)));
        void Change() { options = new() { Mode = mode.SelectedIndex, Corner = corner.SelectedIndex, Size = size.Value, Opacity = opacity.Value }; if (overlay.IsVisible) RenderOverlay(); }
        mode.SelectionChanged += (_, _) => Change(); corner.SelectionChanged += (_, _) => Change(); size.ValueChanged += (_, _) => Change(); opacity.ValueChanged += (_, _) => Change(); Change();
    }
    void Toggle()
    {
        if (overlay.IsVisible) overlay.Hide(); else { RenderOverlay(); overlay.Show(); RenderOverlay(); }
        overlayButton.Content = (registered ? "F8   " : "") + (overlay.IsVisible ? "Sembunyikan overlay" : "Tampilkan overlay");
    }
    string prior = "";
    void RenderOverlay()
    {
        var s = sample; var r = reading; var o = options;
        string gpu = F(s.GPU, "%"), cpu = F(s.CPU, "%"), ram = F(s.Used, " GB", "0.0"), vram = F(s.Vram, " GB", "0.0");
        string fps = r.Current > 0 ? F(r.Current) : "—";
        string extra(double? t, double? c) => o.Mode != 2 ? "" : (t == null ? "" : "  " + F(t, " °C")) + (c == null ? "" : "  " + F(c, " MHz"));
        string frame = o.Mode == 2 && r.Ms > 0 ? "   " + F(r.Ms, " ms", "0.00") : "";
        string key = string.Join("|", gpu, cpu, ram, vram, fps, extra(s.GpuTemp, s.GClock), extra(s.CpuTemp, s.Clock), frame, JsonSerializer.Serialize(o));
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
        Line("FPS", White, fps);
        lines.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var screen = SystemParameters.WorkArea;
        overlay.Left = o.Corner % 2 == 0 ? screen.Left + 16 : screen.Right - lines.DesiredSize.Width - 16;
        overlay.Top = o.Corner < 2 ? screen.Top + 16 : screen.Bottom - lines.DesiredSize.Height - 16;
    }
}
static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        using var one = new Mutex(true, "Local\\FrameHANS.App", out bool fresh);
        if (!fresh) { MessageBox.Show("FrameHANS sudah berjalan."); return 0; }
        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        var win = new Main(); app.MainWindow = win;
        if (args.Contains("--check")) win.Loaded += async (_, _) => await win.Check();
        return app.Run(win);
    }
}
sealed partial class Main
{
    internal async Task Check()
    {
        var output = System.IO.Path.Combine(AppContext.BaseDirectory, "check.txt");
        try
        {
            await Task.Delay(3500);
            var anim = new System.Windows.Media.Animation.DoubleAnimation(.45, 1, TimeSpan.FromSeconds(.5)) { AutoReverse = true, RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever };
            fields["cpuTitle"].BeginAnimation(UIElement.OpacityProperty, anim);
            var test = new Target(Process.GetCurrentProcess().ProcessName, Environment.ProcessId);
            targets.ItemsSource = new[] { test }; targets.SelectedItem = test;
            StartStop(); Toggle();
            await Task.Delay(8500);
            var r = capture.Read();
            var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap((int)ActualWidth, (int)ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(this);
            var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
            using (var img = File.Create(System.IO.Path.Combine(AppContext.BaseDirectory, "check.png"))) encoder.Save(img);
            var s = sample;
            File.WriteAllText(output, $"fps={r.Current} count={r.Count} peak={r.Peak} avg={r.Avg} low={r.Low} ms={r.Ms} state={r.State} cpu={s.CPU} temp={s.CpuTemp} clock={s.Clock} gtemp={s.GpuTemp} gpu={s.Graphics} load={s.GPU} vram={s.Vram} ram={s.Used} disks={string.Join(" ", s.Disks)} overlay={overlay.IsVisible} hotkey={registered}");
            Page(1); Page(2); Page(0); Toggle(); StartStop();
        }
        catch (Exception e) { File.WriteAllText(output, e.ToString()); }
        finally { Close(); }
    }
}
