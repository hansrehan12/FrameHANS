using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace FrameHANS;

sealed partial class Main
{
    readonly Grid startup = new() { Background = Paint(Base) };
    readonly TextBlock phase = Label("Menyiapkan monitor", 15, Muted);
    readonly TextBlock percent = Label("0%", 16, Lime, true);
    readonly ScaleTransform progress = new(0, 1);
    readonly TaskCompletionSource initialized = new(TaskCreationOptions.RunContinuationsAsynchronously);
    int candidatePid, suppressedPid;
    bool testing, automaticCapture, autoOverlay = true;

    void PrepareStartup(DockPanel root)
    {
        var track = new Grid { Height = 6 };
        track.Children.Add(new Border { Background = Paint(Edge), CornerRadius = new(3) });
        track.Children.Add(new Border { Background = Paint(Lime), CornerRadius = new(3), RenderTransform = progress });
        var brand = Row(new Image { Source = Icon, Width = 59, Height = 59 }, Label(" Frame", 36, White, true), Label("HANS", 36, Lime, true));
        brand.HorizontalAlignment = HorizontalAlignment.Center;
        var center = Stack(brand, Space(Ends(phase, percent), 0, 38, 0, 12), track);
        center.Width = 390;
        center.VerticalAlignment = VerticalAlignment.Center;
        var artwork = new Image { Source = Scenery(), Stretch = Stretch.UniformToFill, Opacity = .72 };
        startup.Children.Add(artwork);
        startup.Children.Add(new Border { Background = new LinearGradientBrush(Color.FromArgb(50, 16, 19, 25), Color.FromArgb(242, 16, 19, 25), 90) });
        center.Background = Paint("#161D26");
        startup.Children.Add(PanelBox(center, 30));
        var card = (Border)startup.Children[2];
        card.VerticalAlignment = VerticalAlignment.Center;
        card.HorizontalAlignment = HorizontalAlignment.Center;
        startup.Margin = new(0,40,0,0);
        foreach (UIElement child in root.Children) if (child != root.Children[0]) child.IsEnabled = false;
        var layer = new Grid();
        layer.Children.Add(root);
        layer.Children.Add(startup);
        windowBody.Child = layer;
        Content = windowBody;
    }

    void Stage(int value, string caption)
    {
        phase.Text = caption;
        percent.Text = $"{value}%";
        double from = progress.ScaleX;
        progress.ScaleX = value / 100d;
        if (SystemParameters.ClientAreaAnimation)
            progress.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(from, value / 100d,
                TimeSpan.FromMilliseconds(180)) { EasingFunction = new QuadraticEase(), FillBehavior = FillBehavior.Stop });
    }

    async Task InitializeDashboard()
    {
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Background);
        if (closed) return;
        Refresh();
        Stage(20, "Membaca sensor perangkat");
        await UpdateHardware();
        if (closed) return;
        Stage(55, "Mengukur beban CPU, GPU, dan disk");
        await Task.Delay(850);
        if (closed) return;
        await UpdateHardware();
        if (closed) return;
        Stage(90, "Menyiapkan dashboard");
        if (closed) return;
        Tick();
        Stage(100, "Monitor siap");
        await Task.Delay(260);
        if (closed) return;
        var layer = (Grid)windowBody.Child;
        layer.Children.Remove(startup);
        foreach (UIElement child in ((DockPanel)layer.Children[0]).Children) child.IsEnabled = true;
        Register();
        timer.Start();
        initialized.TrySetResult();
    }

    void DetectGame()
    {
        if (testing || targets.IsDropDownOpen) return;
        int pid = FullscreenPlacement.ForegroundCandidate();
        if (automaticCapture)
            SetOverlayVisible(autoOverlay && capture.Active && pid == capture.TargetPid);

        if (capture.Active && !automaticCapture) return;
        if (pid == 0 || pid == suppressedPid || pid == capture.TargetPid || pid != candidatePid)
        {
            candidatePid = pid;
            return;
        }

        candidatePid = 0;
        try
        {
            using var application = Process.GetProcessById(pid);
            if (application.ProcessName is "explorer" or "ShellExperienceHost" or "SearchHost") return;
            var target = new Target(application.ProcessName, application.Id);
            if (capture.Active) Stop();
            Refresh();
            if (targets.ItemsSource is System.Collections.Generic.List<Target> list)
            {
                if (!list.Contains(target)) { list.Add(target); targets.Items.Refresh(); }
                targets.SelectedItem = target;
            }
            automaticCapture = true;
            StartTarget(target);
            if (!capture.Active) suppressedPid = pid;
            SetOverlayVisible(autoOverlay && capture.Active);
        }
        catch (ArgumentException) { }
        catch (InvalidOperationException) { }
        catch (System.ComponentModel.Win32Exception) { }
    }

    static void ThemeScroll(FrameworkElement host)
    {
        host.Resources[typeof(ScrollBar)] = (Style)XamlReader.Parse("""
<Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ScrollBar">
 <Style.Resources>
  <ControlTemplate x:Key="page" TargetType="RepeatButton"><Border Background="Transparent"/></ControlTemplate>
 </Style.Resources>
 <Setter Property="Width" Value="14"/>
 <Setter Property="Template"><Setter.Value>
  <ControlTemplate TargetType="ScrollBar">
   <Border Background="#161B23" Padding="3,4" CornerRadius="6">
    <Track x:Name="PART_Track" Orientation="Vertical" IsDirectionReversed="True">
     <Track.DecreaseRepeatButton><RepeatButton Command="ScrollBar.PageUpCommand" Template="{StaticResource page}"/></Track.DecreaseRepeatButton>
     <Track.Thumb><Thumb MinHeight="28"><Thumb.Template><ControlTemplate TargetType="Thumb">
      <Border x:Name="bar" Background="#53687A" CornerRadius="4"/>
      <ControlTemplate.Triggers>
       <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="bar" Property="Background" Value="#50E1C8"/></Trigger>
       <Trigger Property="IsDragging" Value="True"><Setter TargetName="bar" Property="Background" Value="#BCF769"/></Trigger>
      </ControlTemplate.Triggers>
     </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
     <Track.IncreaseRepeatButton><RepeatButton Command="ScrollBar.PageDownCommand" Template="{StaticResource page}"/></Track.IncreaseRepeatButton>
    </Track>
   </Border>
  </ControlTemplate>
 </Setter.Value></Setter>
</Style>
""");
    }
}
