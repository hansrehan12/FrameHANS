# FrameHANS

[Bahasa Indonesia](README.md) · **English**

**Track FPS, 1% lows, and hardware usage while gaming on Windows.** Press **F8** to hide or show the overlay while FrameHANS keeps recording frame data.

**Windows 11 x64** · C# · .NET 10 · WPF · PresentMon

## Download FrameHANS

**[Download the Windows x64 installer (.exe)](https://github.com/hansrehan12/FrameHANS/releases/download/v1.1.0/FrameHANS-Setup.exe)** · [Portable ZIP](https://github.com/hansrehan12/FrameHANS/releases/download/v1.1.0/FrameHANS-1.1.0-win-x64.zip) · [Release notes and checksums](https://github.com/hansrehan12/FrameHANS/releases/tag/v1.1.0)

1. Run **FrameHANS-Setup.exe** and follow the prompts. You can choose to add a desktop shortcut.
2. Open **FrameHANS** from the Start menu. FrameHANS requests administrator privileges to read sensors and capture frame data. Approve the Windows prompt only if you trust the file. Standard accounts need administrator credentials.
3. Start your game. Press **F8** to show or hide the overlay.

Both downloads include .NET and PresentMon. For the portable version, select **Extract All**, then run **FrameHANS.exe** from the extracted folder. Keep **PresentMon.exe** in the same folder. The portable version also requires administrator privileges.

**Code → Download ZIP** and **Source code** contain only the source files. The installer and app are unsigned. To uninstall, go to **Settings → Apps → Installed apps → FrameHANS → Uninstall**.

![FPS Viewer with a frame graph, overlay preview, and position controls](docs/fps-viewer.png)

*The screenshot shows an internal test animation. Results vary by game and hardware.*

| View | What you can do |
| --- | --- |
| Monitor PC | Compare CPU, GPU, and RAM usage alongside disk activity. |
| FPS Viewer | Review the last 60 seconds, select a process, and adjust overlay position, size, and opacity. |

[Build from source](#build-from-source) · [Run a local test](#run-a-local-test) · [Limitations](#limitations)

## What's new in v1.1.0

- **Monitor PC** shows CPU, GPU, and RAM graphs side by side. The storage table separates drive capacity from read and write activity.
- Once recording starts, **Monitor PC** shows current, average, and peak FPS along with the 1% low.
- **FPS Viewer** previews the overlay using live data. Try different positions, text sizes, and background opacity levels before opening a game.
- FrameHANS automatically tracks the active full-screen or maximized app. You can also select a process manually.
- The startup screen loads hardware data before the dashboard opens. You can test ping to an IP address or hostname and show the result in the overlay.
- FrameHANS can read CPU temperature and power through PawnIO. You can select a fan channel from the available motherboard sensors.
- The main window has a new logo, a dark title bar, and controls to minimize, maximize, restore, or close it.

## Getting started

The interface uses Indonesian labels. The steps below pair those labels with their English meanings.

1. Open FrameHANS from Start or the portable folder. If you [built it from source](#build-from-source), open `app/FrameHANS.exe`. Allow a few seconds for Windows performance counters to collect two samples.
2. Start your game and enter gameplay. You can keep full-screen mode enabled if Windows can display the overlay over that game.
3. Automatic detection starts when FrameHANS opens. To select a process manually, click **Muat ulang** (Refresh), choose the app, then click **Mulai** (Start). After pressing **Stop**, click **Mulai** with no process selected to resume automatic detection.
4. Press **F8** or click **Overlay** in the upper right. Hiding the overlay keeps recording active. It stays hidden when you switch apps. Use **FPS Viewer** to choose what to show and adjust the position, size, and background opacity.
5. Click **Stop** to stop tracking the current process. Automatic detection can resume when another full-screen app gains focus.

In automatic mode, the overlay follows the active full-screen or maximized app. It hides when you return to the desktop or dashboard until another qualifying app gains focus.

Click **−** to minimize FrameHANS to the taskbar. Click **×** to stop monitoring and close the app.

### Full-screen games

**FPS Viewer** shows the presentation mode reported by PresentMon. While the game is active, FrameHANS checks the window order and brings the overlay to the front without taking focus. It leaves the game's display mode unchanged and does not inject code into the game.

Games can use different Windows presentation modes for full-screen output. Exclusive modes such as `Hardware: Legacy Flip` can hide the overlay even while FPS recording continues. Follow the game's rules and anti-cheat policies.

## Reading the results

- **Ping** measures ICMP latency to the IP address or hostname you enter. Click **Uji ping** (Test ping), then select **Tampilkan ping** (Show ping) in **FPS Viewer** to display the latest result. A timeout means no reply arrived in time.
- **FPS** counts present calls from one process and one active swap chain. The number of frames you see may differ. Peak and minimum FPS use complete one-second intervals. The calculation is independent of monitor refresh rate.
- **Average FPS** equals the number of frame intervals divided by their total duration in seconds. **1% low** equals 1,000 divided by the mean duration in milliseconds of the slowest 1% of intervals. FrameHANS rounds the sample count up and displays the result after 100 frames. The frame-time chart shows the last sample each second, so it can miss brief spikes.
- **Comparisons** work best if you repeat the same route at the same resolution for the same duration. Record your VSync and FPS cap settings. FrameHANS leaves game settings unchanged.
- **CPU, GPU, RAM, and disk** readings cover the whole PC. GPU usage reflects the busiest engine on the adapter with the largest dedicated memory allocation. On multi-GPU systems, the sensor may track a different adapter from the one running the game. Windows can supply CPU frequency when a clock sensor is unavailable.
- **Disk** shows used space, active time, and read and write rates. Capacity and rates use binary units. Cache data comes from the Windows Cache Bytes counter.
- **A dash (—)** means a reading is unavailable or the sensor is unsupported. On the Ryzen 5 5600 test PC, PawnIO provided temperature and power readings with administrator privileges. Sensor availability varies. We could not confirm whether Fan #2 was the CPU fan on that PC. Choose the appropriate channel in sensor settings.

## Build from source

Use Windows x64, PowerShell, and the .NET 10 SDK. From the project root, run the following commands.

~~~powershell
.\build.ps1
.\app\FrameHANS.exe
~~~

The script downloads PresentMon 2.6.1 x64 from the official release if needed, verifies its SHA-256 hash, and restores NuGet dependencies using `packages.lock.json`. The first build requires internet access. This local build requires the .NET 10 Desktop Runtime x64. Close FrameHANS before rebuilding.

## Run a local test

Close FrameHANS and run `app\FrameHANS.exe --check` from the project root. An internal WPF animation tests FPS capture. The overlay appears briefly, then the window minimizes, restores, and closes. These FPS results apply only to the test animation.

FrameHANS saves test statistics in `check.txt` beside the executable. The files `idle.png`, `check.png`, `viewer.png`, and `narrow.png` show each test stage. Overlay settings are stored in `settings.json`. These files stay on your PC.

## Limitations

Automatic detection uses window size and focus. Browsers and desktop apps can also trigger monitoring when they present frames. For multi-process browsers, readings may include frames from other windows of the same browser.

If no frames appear, check the process name, make sure the game has focus, and check ETW permissions for the Performance Log Users group. Exclusive full-screen modes, differences in process privileges, and game-specific restrictions can limit monitoring. The overlay uses a separate window. Compatibility varies by game.

## Components

- [Intel PresentMon](https://github.com/GameTechDev/PresentMon/releases/tag/v2.6.1) captures ETW frame events. License notices are in the `tools` folder.
- [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) provides optional sensor readings under MPL 2.0.
- Windows Performance Counters and GlobalMemoryStatusEx provide system data.
