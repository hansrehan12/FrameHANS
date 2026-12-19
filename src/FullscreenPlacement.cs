using System;
using System.Runtime.InteropServices;

namespace FrameHANS
{
    // Use only regular desktop composition. The only window we reposition is our own HUD.
    public sealed class FullscreenPlacement
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Rect { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)]
        struct MonitorInfo { public int Size; public Rect Screen, Work; public uint Flags; }
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window, out Rect bounds);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);
        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr window, uint command);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr window);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr window);
        static bool Covers(Rect bounds, Rect area) =>
            bounds.Left <= area.Left + 2 && bounds.Top <= area.Top + 2 &&
            bounds.Right >= area.Right - 2 && bounds.Bottom >= area.Bottom - 2;
        static bool FillsMonitor(IntPtr window, Rect bounds, MonitorInfo monitor) =>
            Covers(bounds, monitor.Screen) || (IsZoomed(window) && Covers(bounds, monitor.Work));

        const uint NoSize = 1, NoActivate = 0x10, NoOwnerZOrder = 0x200;
        static readonly IntPtr Topmost = new IntPtr(-1);
        IntPtr lastGame;
        long nextCheck;
        public void Reset() { lastGame = IntPtr.Zero; nextCheck = 0; }
        public static int ForegroundCandidate()
        {
            IntPtr window = GetForegroundWindow();
            if (window == IntPtr.Zero || IsIconic(window) || !IsWindowVisible(window) ||
                GetWindowThreadProcessId(window, out uint pid) == 0 || pid == Environment.ProcessId) return 0;
            var info = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
            if (!GetMonitorInfo(MonitorFromWindow(window, 2), ref info) ||
                !GetWindowRect(window, out var bounds)) return 0;
            return FillsMonitor(window, bounds, info) ? (int)pid : 0;
        }
        public static bool GameAbove(IntPtr game, IntPtr hud)
        {
            // Bound traversal even if another application rearranges windows during this check.
            for (int i = 0; i < 128 && hud != IntPtr.Zero; i++)
            {
                hud = GetWindow(hud, 3); // GW_HWNDPREV
                if (hud == game) return true;
            }
            return false;
        }
        public string Update(IntPtr hud, int ownerPid, int gamePid, int corner)
        {
            uint pid;
            IntPtr game = GetForegroundWindow();
            if (gamePid <= 0 || game == IntPtr.Zero || GetWindowThreadProcessId(game, out pid) == 0 ||
                pid != gamePid || IsIconic(game) || hud == IntPtr.Zero || !IsWindowVisible(hud) ||
                GetWindowThreadProcessId(hud, out pid) == 0 || pid != ownerPid || hud == game)
            {
                Reset();
                return "inactive";
            }
            var info = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
            Rect bounds, overlay;
            if (!GetMonitorInfo(MonitorFromWindow(game, 2), ref info) ||
                !GetWindowRect(game, out bounds) || !GetWindowRect(hud, out overlay)) return "unavailable";
            var screen = info.Screen;
            if (bounds.Left > screen.Left + 2 || bounds.Top > screen.Top + 2 ||
                bounds.Right < screen.Right - 2 || bounds.Bottom < screen.Bottom - 2)
            {
                Reset();
                return "windowed";
            }
            int gap = Math.Max(8, (int)GetDpiForWindow(hud) / 6);
            int x = corner % 2 == 0 ? screen.Left + gap : screen.Right - gap - (overlay.Right - overlay.Left);
            int y = corner < 2 ? screen.Top + gap : screen.Bottom - gap - (overlay.Bottom - overlay.Top);
            long now = Environment.TickCount64;
            bool changed = game != lastGame || overlay.Left != x || overlay.Top != y;
            if (!changed && (now < nextCheck || !GameAbove(game, hud))) return "tracking";
            nextCheck = now + 1000;
            lastGame = game;
            return SetWindowPos(hud, Topmost, x, y, 0, 0, NoSize | NoActivate | NoOwnerZOrder)
                ? "placed" : "unavailable";
        }
    }
}
