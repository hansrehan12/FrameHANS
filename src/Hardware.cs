using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using LibreHardwareMonitor.Hardware;
using Microsoft.Win32;

namespace FrameHANS;

record Disk(string Name, double Used, double Total, double? Active, double? Read, double? Write);
record FanChannel(string Id, string Name, double? Rpm);
sealed class Sample
{
    public readonly List<FanChannel> Fans = new();
    public string SensorError = "";
    public string TempSource = "";
    public string FanSource = "";
    public bool PawnInstalled;
    public void SelectFan(string? id)
    {
        var match = string.IsNullOrEmpty(id)
            ? Fans.FirstOrDefault(f => f.Name.Replace(" ", "").Replace("_", "").ToUpperInvariant() is "CPUFAN" or "CPUFAN1" or "CPU")
            : Fans.FirstOrDefault(f => f.Id == id);
        Fan = match?.Rpm;
        FanSource = match?.Name ?? "";
    }
    public string Processor = "CPU", Graphics = "GPU";
    public double? CPU, GPU, CpuTemp, GpuTemp, Clock, GClock, Power, GPower, Fan, Busy, Vram, Cache;
    public double Used, Total;
    public List<Disk> Disks = new();
}

sealed class HardwareReader : IDisposable
{
    readonly Computer sensors = new() { IsCpuEnabled = true, IsGpuEnabled = true, IsMotherboardEnabled = true };
    string openError = "";
    static void Board(IHardware board, Sample x)
    {
        try
        {
            board.Update();
            foreach (var sensor in board.Sensors)
            {
                if (sensor.SensorType == SensorType.Fan)
                    x.Fans.Add(new(sensor.Identifier.ToString(), sensor.Name, sensor.Value is >= 0 and < 50000 ? sensor.Value : null));
                if (sensor.SensorType == SensorType.Temperature && sensor.Value is > 0 and < 150 &&
                    sensor.Name.Trim().ToUpperInvariant() is "CPU" or "CPU SOCKET" or "CPU PACKAGE" && x.CpuTemp == null)
                {
                    x.CpuTemp = sensor.Value;
                    x.TempSource = "Motherboard · " + sensor.Name;
                }
            }
        }
        catch (Exception ex) { x.SensorError = board.HardwareType + " · " + ex.GetType().Name; }
        foreach (var child in board.SubHardware) Board(child, x);
    }
    readonly Dictionary<string, CounterSample> previous = new();
    readonly Dictionary<string, PerformanceCounterCategory> cats = new();
    readonly string cpu = Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", "CPU")?.ToString()?.Trim() ?? "CPU";
    bool initialized, ready;
    [StructLayout(LayoutKind.Sequential)]
    struct Memory { public uint size, load; public ulong total, free, page, available, virt, vfree, extended; }
    [DllImport("kernel32")] static extern bool GlobalMemoryStatusEx(ref Memory m);
    const double GB = 1073741824d;
    Dictionary<string, double> Values(string cat, string counter, bool raw = false)
    {
        var result = new Dictionary<string, double>();
        try
        {
            if (!cats.TryGetValue(cat, out var category)) cats[cat] = category = new PerformanceCounterCategory(cat);
            var data = category.ReadCategory()[counter];
            if (data == null) return result;
            foreach (InstanceData i in data.Values)
            {
                var key = cat + counter + i.InstanceName;
                if (raw) result[i.InstanceName] = i.RawValue;
                else if (previous.TryGetValue(key, out var old)) result[i.InstanceName] = CounterSample.Calculate(old, i.Sample);
                previous[key] = i.Sample;
            }
        }
        catch (Exception) { }
        return result;
    }
    static double? First(Dictionary<string, double> data, string key) => data.TryGetValue(key, out var d) ? d : null;
    public Sample Poll()
    {
        var x = new Sample { Processor = cpu };
        var m = new Memory { size = (uint)Marshal.SizeOf<Memory>() };
        if (GlobalMemoryStatusEx(ref m)) { x.Total = m.total / GB; x.Used = (m.total - m.free) / GB; }
        var processors = Values("Processor", "% Processor Time");
        x.CPU = First(processors, "_Total");
        x.Busy = processors.Where(v => v.Key != "_Total").Select(v => (double?)v.Value).Max();
        x.Cache = Values("Memory", "Cache Bytes", true).Values.FirstOrDefault(double.NaN) / GB;
        var gpu = Values("GPU Engine", "Utilization Percentage");
        var memory = Values("GPU Adapter Memory", "Dedicated Usage", true);
        var adapter = memory.OrderByDescending(e => e.Value).FirstOrDefault();
        if (adapter.Key != null) x.Vram = adapter.Value / GB;
        x.GPU = gpu.Where(e => e.Key.Contains("luid_") && (adapter.Key == null || e.Key.Contains(adapter.Key)))
            .GroupBy(e => e.Key.Substring(e.Key.IndexOf("luid_", StringComparison.Ordinal)))
            .Select(g => (double?)Math.Clamp(g.Sum(v => v.Value), 0, 100)).Max();
        var idle = Values("PhysicalDisk", "% Idle Time");
        var read = Values("PhysicalDisk", "Disk Read Bytes/sec");
        var write = Values("PhysicalDisk", "Disk Write Bytes/sec");
        foreach (var d in DriveInfo.GetDrives())
        {
            try
            {
                if (d.DriveType != DriveType.Fixed || !d.IsReady) continue;
                string name = d.Name[..2];
                var key = idle.Keys.FirstOrDefault(k => k.Split(' ').Contains(name, StringComparer.OrdinalIgnoreCase)) ?? "";
                x.Disks.Add(new(name, (d.TotalSize - d.TotalFreeSpace) / GB, d.TotalSize / GB,
                    idle.TryGetValue(key, out var v) ? Math.Clamp(100 - v, 0, 100) : null, First(read, key) / 1048576, First(write, key) / 1048576));
            }
            catch (IOException) { }
        }
        if (!initialized)
        {
            initialized = true;
            try { sensors.Open(); ready = true; }
            catch (Exception ex) { openError = "Sensor · " + ex.GetType().Name; }
        }
        x.SensorError = openError;
        x.PawnInstalled = LibreHardwareMonitor.PawnIo.PawnIo.IsInstalled;
        if (ready) foreach (var hw in sensors.Hardware)
        {
            try
            {
                if (hw.HardwareType == HardwareType.Motherboard) { Board(hw, x); continue; }
                hw.Update();
                double? Sensor(SensorType type, string name = "") => hw.Sensors.Where(s => s.SensorType == type && s.Name.Contains(name, StringComparison.OrdinalIgnoreCase) && s.Value.HasValue && (type == SensorType.Load || s.Value.Value > 0)).Select(s => (double?)s.Value).Max();
                if (hw.HardwareType == HardwareType.Cpu)
                {
                    var temp = hw.Sensors.Where(s => s.SensorType == SensorType.Temperature && s.Value is > 0 and < 150)
                        .OrderBy(s => s.Name.Contains("Tctl/Tdie") ? 0 : s.Name.Contains("Tdie") ? 1 :
                            s.Name.Contains("Tctl") ? 2 : s.Name.Contains("Package") ? 3 : 4)
                        .FirstOrDefault(s => s.Name.Contains("Tctl") || s.Name.Contains("Tdie") || s.Name.Contains("Package"));
                    if (temp != null) { x.CpuTemp = temp.Value; x.TempSource = temp.Name; }
                    x.Power = Sensor(SensorType.Power, "Package"); x.Clock = Sensor(SensorType.Clock, "Core");
                    x.CPU ??= Sensor(SensorType.Load, "Total");
                }
                if (hw.HardwareType.ToString().StartsWith("Gpu"))
                {
                    x.Graphics = hw.Name; x.GpuTemp = Sensor(SensorType.Temperature, "Core") ?? Sensor(SensorType.Temperature);
                    x.GClock = Sensor(SensorType.Clock, "Core"); x.GPower = Sensor(SensorType.Power);
                    x.GPU ??= Sensor(SensorType.Load, "3D");
                }
            }
            catch (Exception ex) { x.SensorError = hw.HardwareType + " · " + ex.GetType().Name; }
        }
        x.SelectFan(null);
        x.Clock ??= First(Values("Processor Information", "Processor Frequency", true), "_Total");
        return x;
    }
    public void Dispose() { if (ready) sensors.Close(); }
}
