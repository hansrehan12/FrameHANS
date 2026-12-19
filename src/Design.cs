using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Shell;
using System.Windows.Markup;

namespace FrameHANS;

sealed partial class Main
{
    const string Lime = "#BCF769", Mint = "#50E1C8", Lilac = "#B6A0FF", Surface = "#191E26", Base = "#101319", Edge = "#2A303A";
    readonly System.Collections.Generic.List<Button> tabs = new();
    readonly StackPanel live = new(), welcome = new();
    readonly Grid landscape = new();
    readonly Polyline cpuGraph = new(), ramGraph = new();
    readonly List<double> cpuHistory = new(), ramHistory = new();
    readonly Border windowBody = new();
    Button? refresh;
    static StackPanel Stack(params UIElement[] items)
    {
        var panel = new StackPanel(); foreach (var child in items) panel.Children.Add(child); return panel;
    }
    static T Space<T>(T element, double l = 0, double t = 0, double r = 0, double b = 0) where T : FrameworkElement
    {
        element.Margin = new(l, t, r, b); return element;
    }
    static Border PanelBox(UIElement child, int pad = 20, string fill = Surface) => new() { Child = child, Background = Paint(fill), Padding = new(pad), CornerRadius = new(14), BorderBrush = Paint(Edge), BorderThickness = new(1) };
    static DockPanel Ends(UIElement left, UIElement right)
    {
        var d = new DockPanel(); DockPanel.SetDock(right, Dock.Right); d.Children.Add(right); d.Children.Add(left); return d;
    }
    static Border Rule() => new() { Height = 1, Background = Paint(Edge), Margin = new(0, 13, 0, 11) };
    static Button Caption(string glyph, string description, Action click, bool close = false)
    {
        var b = Btn(glyph, click); b.ToolTip = description; b.FontFamily = new FontFamily("Segoe MDL2 Assets"); b.FontSize = 11; b.Width = 46; b.Height = 34;
        b.Margin = new(0); b.Padding = new(0); b.Background = Brushes.Transparent; b.Foreground = Paint(Muted);
        b.MouseEnter += (_, _) => { b.Background = Paint(close ? "#C42B32" : "#353C47"); b.Foreground = Brushes.White; b.Opacity = 1; };
        b.MouseLeave += (_, _) => { b.Background = Brushes.Transparent; b.Foreground = Paint(Muted); };
        System.Windows.Automation.AutomationProperties.SetName(b, description);
        return b;
    }
    void BuildWindow(StackPanel body)
    {
        WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 40, ResizeBorderThickness = new(6), GlassFrameThickness = new(0), CornerRadius = new(0), UseAeroCaptionButtons = false });
        var logo = new System.Windows.Controls.Image { Width = 25, Height = 25, Source = System.Windows.Media.Imaging.BitmapDecoder.Create(new Uri("pack://application:,,,/FrameHANS.ico"), System.Windows.Media.Imaging.BitmapCreateOptions.None, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad).Frames.Last() };
        RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.HighQuality);
        Icon = logo.Source;
        var brand = Row(Space(logo, 15, 0, 9), Label("Frame", 16, White, true), Label("HANS", 16, Lime, true));
        var zoom = Caption("\uE922", "Perbesar", () => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized);
        void Minimize() => WindowState = WindowState.Minimized;
        var controls = Row(Caption("\uE921", "Minimalkan", Minimize), zoom,
            Caption("\uE8BB", "Keluar", Close, true));
        WindowChrome.SetIsHitTestVisibleInChrome(controls, true);
        StateChanged += (_, _) =>
        {
            bool max = WindowState == WindowState.Maximized;
            zoom.Content = max ? "\uE923" : "\uE922"; zoom.ToolTip = max ? "Pulihkan" : "Perbesar";
            windowBody.Padding = max ? new Thickness(SystemParameters.WindowResizeBorderThickness.Left + 4) : new Thickness(0);
        };
        var title = new Border { Height = 40, Background = Paint("#141920"), Child = Ends(brand, controls), BorderThickness = new(0, 0, 0, 1), BorderBrush = Paint(Edge) };
        var root = new DockPanel(); DockPanel.SetDock(title, Dock.Top); root.Children.Add(title);
        var nav = Row();
        string[] names = { "Monitor PC", "FPS Viewer" };
        for (int i = 0; i < names.Length; i++)
        {
            int index = i; var tab = Btn(names[i], () => Page(index)); tab.FontSize = 15; tab.Padding = new(16, 9, 16, 9); tab.Margin = new(0, 0, 6, 0);
            tabs.Add(tab); nav.Children.Add(tab);
        }


        var header = Space(Ends(nav, overlayButton), 26, 15, 22, 15);
        DockPanel.SetDock(header, Dock.Top); root.Children.Add(header);
        root.Children.Add(new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
        ThemeScroll(root); PrepareStartup(root);
    }
    static void StylePicker(ComboBox box)
    {
        ThemeScroll(box); box.IsEditable = false; box.IsReadOnly = false; box.Height = 40; box.Foreground = Paint(White); box.FontSize = 14;
        box.Template = (ControlTemplate)XamlReader.Parse("""
<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ComboBox">
<Grid>
<ToggleButton Focusable="False" IsChecked="{Binding IsDropDownOpen, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}" ClickMode="Press">
<ToggleButton.Template><ControlTemplate TargetType="ToggleButton">
<Border x:Name="frame" CornerRadius="7" Background="#10151C" BorderBrush="#3B4552" BorderThickness="1"><Path Stroke="#C4CDDA" StrokeThickness="1.6" HorizontalAlignment="Right" VerticalAlignment="Center" Margin="0,0,14,0" Data="M0 0 L5 5 L10 0"/></Border>
<ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter TargetName="frame" Property="BorderBrush" Value="#BCF769"/></Trigger></ControlTemplate.Triggers>
</ControlTemplate></ToggleButton.Template></ToggleButton>
<TextBlock x:Name="hint" IsHitTestVisible="False" Margin="14,0,36,0" VerticalAlignment="Center" Foreground="#B8C3CF" Text="Pilih proses game" Visibility="Collapsed"/>
<ContentPresenter IsHitTestVisible="False" VerticalAlignment="Center" Margin="14,0,36,0" Content="{TemplateBinding SelectionBoxItem}" ContentTemplate="{TemplateBinding SelectionBoxItemTemplate}"/>
<Popup x:Name="PART_Popup" IsOpen="{TemplateBinding IsDropDownOpen}" Placement="Bottom" AllowsTransparency="True" Focusable="False">
<Border Background="#212833" CornerRadius="8" Padding="4" MinWidth="{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}" MaxHeight="300" BorderBrush="#414B58" BorderThickness="1">
<ScrollViewer VerticalScrollBarVisibility="Auto"><ItemsPresenter/></ScrollViewer></Border></Popup>
</Grid>
<ControlTemplate.Triggers><Trigger Property="SelectedIndex" Value="-1"><Setter TargetName="hint" Property="Visibility" Value="Visible"/></Trigger>
<Trigger Property="IsKeyboardFocusWithin" Value="True"><Setter Property="Opacity" Value="0.88"/></Trigger></ControlTemplate.Triggers>
</ControlTemplate>
""");
        box.ItemContainerStyle = (Style)XamlReader.Parse("""
<Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ComboBoxItem">
<Setter Property="Foreground" Value="#F4F7FC"/><Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ComboBoxItem"><Border x:Name="item" CornerRadius="4" Padding="12,8" Background="Transparent"><ContentPresenter/></Border>
<ControlTemplate.Triggers><Trigger Property="IsHighlighted" Value="True"><Setter TargetName="item" Property="Background" Value="#384454"/></Trigger><Trigger Property="IsSelected" Value="True"><Setter Property="Foreground" Value="#BCF769"/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
""");
    }
    // Static vector landscape only occupies the space reserved for the FPS chart before recording.
    static DrawingImage Scenery(double moonX = 432)
    {
        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, 680, 216))); dc.DrawRectangle(Paint("#19232B"), null, new Rect(0, 0, 680, 216));
            dc.DrawRectangle(new LinearGradientBrush(Paint("#121C29").Color, Paint("#36635D").Color, 90), null, new Rect(0, 0, 680, 216));
            var random = new Random(8);
            for (int i = 0; i < 90; i++) dc.DrawEllipse(Paint("#9AC5C9"), null, new Point(random.Next(680), random.Next(115)), .65, .65);
            dc.DrawEllipse(new LinearGradientBrush(Paint("#E1FF97").Color, Paint("#68EFC0").Color, 90), null, new(moonX, 94), 90, 90);
            for (int i = 0; i < 9; i++) dc.DrawRectangle(Paint("#305251"), null, new Rect(moonX - 92, 83 + i * 9, 184, 1 + i * .47));
            void Ridge(string color, params double[] y)
            {
                var shape = new StreamGeometry(); using (var ctx = shape.Open())
                {
                    ctx.BeginFigure(new(0, 216), true, true);
                    for (int i = 0; i < y.Length; i++) ctx.LineTo(new(i * 680d / (y.Length - 1), y[i]), true, false);
                    ctx.LineTo(new(680, 216), true, false);
                }
                dc.DrawGeometry(Paint(color), null, shape);
            }
            Ridge("#3D7474", 80, 100, 75, 103, 82, 112, 121, 98, 127, 119, 142, 111, 128, 90, 112, 74, 103, 65);
            Ridge("#26515B", 116, 93, 129, 122, 87, 100, 130, 142, 130, 158, 145, 134, 154, 132, 120, 92, 113, 85);
            Ridge("#193843", 170, 149, 123, 127, 144, 126, 157, 156, 169, 178, 171, 159, 142, 151, 113, 128, 110, 103);
            Ridge("#101F2B", 125, 153, 155, 129, 167, 153, 176, 187, 193, 185, 193, 177, 184, 164, 150, 161, 126, 122);
            for (int i = 0; i < 210; i++)
            {
                double x = random.Next(680), baseY = 211 - 0.13 * Math.Abs(x - 397) + random.Next(16);
                double height = 8 + Math.Pow(Math.Abs(x - 397) / 300, 2) * random.Next(80);
                for (int j = 0; j < 3; j++)
                {
                    double w = height * (.11 + j * .028), y = baseY - height + j * height * .24;
                    var geo = new StreamGeometry(); using (var path = geo.Open())
                    {
                        path.BeginFigure(new(x, y), true, true); path.LineTo(new(x - w, y + height * .56), true, false); path.LineTo(new(x + w, y + height * .56), true, false);
                    }
                    dc.DrawGeometry(Paint("#0E1B24"), null, geo);
                }
            }
            dc.DrawRectangle(new LinearGradientBrush(Paint(Surface).Color, Color.FromArgb(0, 25, 30, 38), 0), null, new Rect(0, 0, 310, 216)); dc.Pop();
        }
        group.Freeze(); return new DrawingImage(group);
    }
}
