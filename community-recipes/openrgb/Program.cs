using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace RgbPanel;

internal sealed record Target(string Name, string Effect, string? Location = null, string? Serial = null, string? OffMode = null);
internal sealed record Settings(string OpenRgbExecutable, string ClientConfig, int Port, Target[] Targets, double CycleSeconds = 8);
internal sealed record Bound(Device Device, Target Target);
internal sealed record State(int Pid, long Started, bool On);

internal static class Program
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true, WriteIndented = true };

    private static int Main(string[] args)
    {
        string directory = AppContext.BaseDirectory;
        string statePath = Path.Combine(directory, "state.json");
        string logPath = Path.Combine(directory, "rgb-panel.log");
        string mutexName = @"Local\RgbPanel-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(directory.ToUpperInvariant())))[..20];
        try
        {
            if (args.FirstOrDefault() == "self-test") { SelfTest(); return 0; }
            var settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(Path.Combine(directory, "settings.json")), Json)
                ?? throw new InvalidDataException("Missing settings.");
            if (settings.Port is < 1 or > 65535 || !double.IsFinite(settings.CycleSeconds) || settings.CycleSeconds is < 2 or > 60)
                throw new InvalidDataException("Invalid port or cycle duration.");
            using var server = GetServer(settings.Port);
            long started = server.StartTime.ToUniversalTime().Ticks;
            if (args.FirstOrDefault() == "list")
            {
                using var sdk = new OpenRgbSdk(settings.Port);
                File.WriteAllText(Path.Combine(directory, "devices.json"), JsonSerializer.Serialize(sdk.List(), Json));
                return 0;
            }
            if (args.FirstOrDefault() == "effect") return Effect(settings, server, started, statePath, mutexName);
            using var gate = new Mutex(false, mutexName);
            if (!gate.WaitOne(TimeSpan.FromSeconds(30))) throw new TimeoutException("Lighting command busy.");
            try
            {
                Bound[] targets;
                using (var sdk = new OpenRgbSdk(settings.Port)) targets = Bind(settings.Targets, sdk.List());
                var previous = ReadState(statePath);
                var request = args.FirstOrDefault() ?? "toggle";
                bool enabled = request switch
                {
                    "on" => true, "off" => false,
                    "toggle" => previous is not { On: true } || previous.Pid != server.Id || previous.Started != started,
                    _ => throw new ArgumentException("Use list, on, off or toggle.")
                };
                // Stop the animator before any new commands. An unsuccessful transition never records ON.
                SaveState(statePath, new State(server.Id, started, false));
                foreach (var bound in targets)
                {
                    string index = bound.Device.Index.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    RunClient(settings, "--device", index, "--mode", "Direct", "--color", enabled ? "FFFFFF" : "000000");
                    string? mode = enabled ? bound.Target.Effect : bound.Target.OffMode;
                    if (mode is not null && mode != "software-rainbow")
                        RunClient(settings, "--device", index, "--mode", mode);
                }
                SaveState(statePath, new State(server.Id, started, enabled));
                if (enabled && targets.Any(x => x.Target.Effect == "software-rainbow"))
                    Process.Start(new ProcessStartInfo(Environment.ProcessPath!, "effect") { UseShellExecute = false, CreateNoWindow = true })?.Dispose();
                File.AppendAllText(logPath, $"{DateTimeOffset.Now:u} {(enabled ? "ON" : "OFF")}{Environment.NewLine}");
                return 0;
            }
            finally { gate.ReleaseMutex(); }
        }
        catch (Exception ex)
        {
            File.AppendAllText(logPath, $"{DateTimeOffset.Now:u} ERROR {ex.Message}{Environment.NewLine}");
            return 1;
        }
    }

    internal static Bound[] Bind(Target[] targets, Device[] devices)
    {
        if (targets is null || targets.Length == 0) throw new InvalidDataException("Configure at least one target.");
        var result = new List<Bound>();
        foreach (var target in targets)
        {
            var matches = devices.Where(d => d.Name == target.Name && (target.Location is null || d.Location == target.Location)
                && (target.Serial is null || d.Serial == target.Serial)).ToArray();
            if (matches.Length != 1) throw new InvalidDataException($"Target '{target.Name}' needs an unambiguous location or serial (matched {matches.Length}).");
            var device = matches[0];
            if (result.Any(b => b.Device.Index == device.Index)) throw new InvalidDataException("Duplicate target.");
            if (device.LedCount == 0 || !device.Modes.Contains("Direct") ||
                (target.Effect != "software-rainbow" && !device.Modes.Contains(target.Effect)) ||
                (target.OffMode is not null && !device.Modes.Contains(target.OffMode)))
                throw new InvalidDataException($"Unsupported modes for '{device.Name}'. Run list and check the settings.");
            result.Add(new Bound(device, target));
        }
        return [.. result];
    }

    private static int Effect(Settings settings, Process server, long started, string statePath, string mutexName)
    {
        using var owner = new Mutex(false, mutexName + "-effect");
        if (!owner.WaitOne(TimeSpan.FromSeconds(2))) return 0;
        try
        {
            using var sdk = new OpenRgbSdk(settings.Port);
            var targets = Bind(settings.Targets, sdk.List()).Where(b => b.Target.Effect == "software-rainbow").ToArray();
            using var gate = new Mutex(false, mutexName);
            var clock = Stopwatch.StartNew();
            while (!server.HasExited)
            {
                if (!gate.WaitOne(TimeSpan.FromSeconds(30))) return 1;
                try
                {
                    if (ReadState(statePath) is not { On: true } state || state.Pid != server.Id || state.Started != started) return 0;
                    foreach (var target in targets) sdk.Rainbow(target.Device, clock.Elapsed.TotalSeconds / settings.CycleSeconds);
                }
                finally { gate.ReleaseMutex(); }
                Thread.Sleep(125);
            }
            return 0;
        }
        finally { owner.ReleaseMutex(); }
    }

    private static State? ReadState(string path) => File.Exists(path) ? JsonSerializer.Deserialize<State>(File.ReadAllText(path), Json) : null;
    private static void SaveState(string path, State state)
    {
        string temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(state, Json));
        File.Move(temp, path, true);
    }

    private static Process GetServer(int port)
    {
        using var netstat = Process.Start(new ProcessStartInfo("netstat.exe", "-ano -p tcp")
        { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true })!;
        var lines = netstat.StandardOutput.ReadToEnd().Split('\n');
        netstat.WaitForExit();
        var matches = lines.Select(l => l.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .Where(p => p.Length == 5 && p[0] == "TCP" && p[1] == $"127.0.0.1:{port}" && p[2] == "0.0.0.0:0").ToArray();
        if (matches.Length != 1) throw new InvalidOperationException("Local OpenRGB server not found.");
        var process = Process.GetProcessById(int.Parse(matches[0][4]));
        if (process.ProcessName != "OpenRGB") { process.Dispose(); throw new InvalidOperationException("Unexpected listener."); }
        return process;
    }

    private static void RunClient(Settings settings, params string[] arguments)
    {
        if (!Path.IsPathFullyQualified(settings.OpenRgbExecutable) || !Path.IsPathFullyQualified(settings.ClientConfig))
            throw new InvalidDataException("Use absolute OpenRGB and client configuration paths.");
        var info = new ProcessStartInfo(settings.OpenRgbExecutable)
        { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(settings.OpenRgbExecutable)! };
        foreach (string argument in new[] { "--config", settings.ClientConfig, "--nodetect", "--client", $"127.0.0.1:{settings.Port}" }.Concat(arguments))
            info.ArgumentList.Add(argument);
        using var process = Process.Start(info)!;
        if (!process.WaitForExit(15000)) { process.Kill(); throw new TimeoutException("OpenRGB client did not exit."); }
        if (process.ExitCode != 0) throw new InvalidOperationException($"OpenRGB returned {process.ExitCode}.");
    }

    private static void SelfTest()
    {
        var devices = new[] { new Device(7, "RAM", "slot-A", "", 4, ["Direct", "Rainbow"]), new Device(2, "RAM", "slot-B", "", 4, ["Direct", "Rainbow"]) };
        if (Bind([new Target("RAM", "Rainbow", "slot-B")], devices).Single().Device.Index != 2) throw new Exception("Selection failed.");
        try { Bind([new Target("RAM", "Rainbow")], devices); throw new Exception("Ambiguous selection accepted."); } catch (InvalidDataException) { }
        var red = OpenRgbSdk.RainbowFrame(1, 0);
        var green = OpenRgbSdk.RainbowFrame(1, 1d / 3);
        if (red.Length != 10 || red[6] != 255 || red[7] != 0 || green[7] != 255 || green[6] != 0) throw new Exception("Rainbow frame incorrect.");
    }
}

