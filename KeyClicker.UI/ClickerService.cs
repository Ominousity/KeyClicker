using System;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace KeyClicker.UI;

// Runs keyclicker.sh as a child process and raises events for its output.
public sealed class ClickerService : IDisposable
{
    private static readonly Regex ClickLine = new(@"^click (\d+)(?:/(\d+))?", RegexOptions.Compiled);

    private readonly object _gate = new();
    private Process? _process;
    private string? _scriptPath;

    public event Action<string>? LineReceived;
    public event Action<int, int?>? ClickReceived; // click number, total (null = forever)
    public event Action<int>? Exited;              // exit code

    public bool IsRunning
    {
        get { lock (_gate) { return _process is { HasExited: false }; } }
    }

    public void Start(string scriptPath, string key, long holdMs, long intervalMs, long count)
    {
        Stop();
        _scriptPath = scriptPath;

        var psi = new ProcessStartInfo
        {
            FileName = scriptPath,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        psi.ArgumentList.Add(key);
        psi.ArgumentList.Add(holdMs.ToString());
        psi.ArgumentList.Add(intervalMs.ToString());
        psi.ArgumentList.Add(count.ToString());

        var p = new Process { StartInfo = psi, EnableRaisingEvents = true };
        p.OutputDataReceived += (_, e) => { if (e.Data is not null) HandleLine(e.Data); };
        p.ErrorDataReceived += (_, e) => { if (e.Data is not null) HandleLine(e.Data); };
        p.Exited += (_, _) =>
        {
            int code = -1;
            try { code = p.ExitCode; } catch { /* already gone */ }
            lock (_gate) { if (ReferenceEquals(_process, p)) _process = null; }
            Exited?.Invoke(code);
        };

        lock (_gate) { _process = p; }
        p.Start();
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();
    }

    // Graceful stop: ask the script to halt via --stop, then escalate if needed
    // so the key can never be left stuck down.
    public void Stop()
    {
        Process? p;
        string? script;
        lock (_gate) { p = _process; script = _scriptPath; }
        if (p is null || p.HasExited) return;

        if (script is not null)
        {
            try
            {
                var request = new ProcessStartInfo
                {
                    FileName = script,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                request.ArgumentList.Add("--stop");
                Process.Start(request)?.WaitForExit(2000);
            }
            catch { /* fall through to signals */ }
        }

        if (!p.WaitForExit(2000))
        {
            try { Process.Start("kill", $"-TERM {p.Id}")?.WaitForExit(1000); } catch { }
            if (!p.WaitForExit(1000))
            {
                try { p.Kill(entireProcessTree: true); } catch { }
            }
        }
    }

    private void HandleLine(string line)
    {
        LineReceived?.Invoke(line);
        var m = ClickLine.Match(line);
        if (m.Success)
        {
            var n = int.Parse(m.Groups[1].Value);
            int? total = m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : null;
            ClickReceived?.Invoke(n, total);
        }
    }

    public void Dispose()
    {
        Stop();
        lock (_gate)
        {
            _process?.Dispose();
            _process = null;
        }
    }
}
