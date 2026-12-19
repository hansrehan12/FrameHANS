using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Globalization;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace FrameHANS;

record Reading(double Current, double Avg, double Peak, double Low, double Min, double Ms, int Count, double Seconds, double[] History, double[] Times, string State);

sealed class Capture : IDisposable
{
    const string Hash = "809C339627136CB618B1C702A330045614D90BED42A9A4C74F0D817D8142845A";
    readonly string exe = Path.Combine(AppContext.BaseDirectory, "PresentMon.exe");
    readonly string session = "FrameHANS_" + Environment.ProcessId;
    readonly object gate = new();
    readonly Dictionary<string, List<(double t, double ms)>> chains = new();
    readonly List<double> history = new(), times = new();
    readonly SortedDictionary<int, int> bins = new(Comparer<int>.Create((a, b) => b.CompareTo(a)));
    readonly Stopwatch idle = new();
    Process? child;
    string? chain;
    string status = "Pilih aplikasi yang sedang berjalan";
    double start = -1, last, sum, peak, min = double.MaxValue, current, ms, next;
    int frames, inSecond;
    public bool Active => child != null;
    public int TargetPid { get; private set; }
    public string PresentMode { get; private set; } = "";
    int columns, pidIndex, chainIndex, timeIndex, deltaIndex, modeIndex;
    public void Start(int pid, string? browser = null)
    {
        Stop();
        using (var f = File.OpenRead(exe))
            if (Convert.ToHexString(SHA256.HashData(f)) != Hash) throw new IOException("PresentMon tidak sesuai versi. Build ulang.");
        lock (gate)
        {
            start = -1; chain = null; sum = last = peak = current = ms = next = 0; frames = inSecond = 0; min = double.MaxValue;
            chains.Clear(); bins.Clear(); history.Clear(); times.Clear(); idle.Reset();
            status = "Menunggu frame dari proses yang dipilih";
            columns = 0;
            PresentMode = "";
        }
        // Browser GPU processes can submit frames on behalf of the window process.
        string filter = browser == null ? $"--process_id {pid} --terminate_on_proc_exit" : $"--process_name {browser}.exe";
        var p = new Process { StartInfo = Info($"{filter} --v1_metrics --output_stdout --no_console_stats --no_track_gpu") };
        child = p;
        p.OutputDataReceived += (_, e) => { if (e.Data is string line) lock (gate) { if (child == p) Parse(line, browser == null ? pid : 0); } };
        p.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is string line && line.Contains("error", StringComparison.OrdinalIgnoreCase))
                lock (gate) { if (child == p) status = "ETW gagal. Periksa izin Performance Log Users."; }
        };
        try { p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine(); TargetPid = pid; }
        catch { child = null; p.Dispose(); throw; }
    }
    ProcessStartInfo Info(string args) => new(exe, "--session_name " + session + " " + args)
    {
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardOutput = true,
        RedirectStandardError = true
    };
    static bool Num(string s, out double value) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value);
    void Parse(string line, int pid)
    {
        // Resolve the CSV schema once. The application name can contain commas.
        var a = line.Split(',');
        if (a[0] == "Application")
        {
            pidIndex = Array.IndexOf(a, "ProcessID");
            chainIndex = Array.IndexOf(a, "SwapChainAddress");
            timeIndex = Array.IndexOf(a, "TimeInSeconds");
            deltaIndex = Array.IndexOf(a, "msBetweenPresents");
            modeIndex = Array.IndexOf(a, "PresentMode");
            if (pidIndex < 0 || chainIndex < 0 || timeIndex < 0 || deltaIndex < 0)
            {
                columns = 0;
                status = "Kolom PresentMon tidak sesuai.";
                return;
            }
            columns = a.Length;
            return;
        }
        int offset = a.Length - columns;
        if (columns == 0 || offset < 0 || !int.TryParse(a[offset + pidIndex], out int id) || (pid != 0 && pid != id) ||
            !Num(a[offset + timeIndex], out var t) || !Num(a[offset + deltaIndex], out var delta) || delta <= 0) return;
        var key = id + ":" + a[offset + chainIndex];
        if (chain != key)
        {
            if (chain != null && t - last < 2) return;
            if (!chains.TryGetValue(key, out var list)) chains[key] = list = new();
            list.Add((t, delta));
            if (list.Count < 4) return;
            chain = key;
            foreach (var f in list) if (f.t > last) Add(f.t, f.ms);
            chains.Clear();
        }
        else Add(t, delta);
        if (modeIndex >= 0) PresentMode = a[offset + modeIndex];
    }
    void Add(double t, double delta)
    {
        if (start < 0) { start = t; next = t + 1; }
        double previousMs = ms; idle.Restart(); status = "Merekam"; last = t; ms = delta; frames++; sum += delta;
        int bin = (int)Math.Clamp(Math.Round(delta * 100), 1, 6000000);
        bins[bin] = bins.GetValueOrDefault(bin) + 1;
        while (t >= next)
        {
            current = inSecond; peak = Math.Max(peak, current); min = Math.Min(min, current);
            history.Add(current); times.Add(previousMs);
            if (history.Count > 60) { history.RemoveAt(0); times.RemoveAt(0); }
            inSecond = 0; next++;
        }
        inSecond++;
    }
    public Reading Read()
    {
        lock (gate)
        {
            int k = (int)Math.Ceiling(frames * .01), left = k; double total = 0;
            foreach (var b in bins) { int take = Math.Min(left, b.Value); total += take * (double)b.Key; left -= take; if (left == 0) break; }
            bool stale = idle.Elapsed.TotalSeconds > 2;
            return new(Active && !stale ? current : 0, sum > 0 ? 1000 * frames / sum : 0, peak, total > 0 ? 100000 * k / total : 0, min == double.MaxValue ? 0 : min,
                Active && !stale ? ms : 0, frames, start < 0 ? 0 : last - start, history.ToArray(), times.ToArray(),
                stale && Active ? "Frame berhenti. Cek proses atau jendela game." : status);
        }
    }
    public bool Exited => child?.HasExited == true;
    public void Stop()
    {
        var p = child; if (p == null) return;
        lock (gate) { child = null; TargetPid = 0; status = frames > 0 ? "Sesi selesai" : "Tanpa frame. Cek proses dan izin ETW."; }
        try
        {
            if (!p.HasExited)
            {
                using var end = Process.Start(Info("--terminate_existing_session"));
                end?.WaitForExit(1500);
                if (!p.WaitForExit(1800)) p.Kill();
            }
        }
        catch (InvalidOperationException) { }
        finally { p.Dispose(); }
    }
    public void Dispose() => Stop();
}
