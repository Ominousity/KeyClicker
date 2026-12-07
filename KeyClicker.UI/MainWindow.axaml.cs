using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;

namespace KeyClicker.UI;

public partial class MainWindow : Window
{
    private static readonly Regex ClickProgressLine = new(@"^click \d+", RegexOptions.Compiled);
    private const int MaxLogLines = 300;
    private static readonly TimeSpan RateWindow = TimeSpan.FromSeconds(3);

    private readonly ClickerService _service = new();
    private readonly Queue<DateTime> _clickTimes = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(500) };

    private string _scriptPath = "";
    private DateTime _startedAt;
    private bool _running;

    public MainWindow()
    {
        InitializeComponent();

        _scriptPath = FindScriptPath();
        ScriptPathText.Text = _scriptPath;
        if (!File.Exists(_scriptPath))
        {
            StartButton.IsEnabled = false;
            Log($"keyclicker.sh not found at: {_scriptPath}");
        }

        _service.LineReceived += line => Dispatcher.UIThread.Post(() => OnLine(line));
        _service.ClickReceived += (n, total) => Dispatcher.UIThread.Post(() => OnClick(n, total));
        _service.Exited += code => Dispatcher.UIThread.Post(() => OnExited(code));

        _timer.Tick += (_, _) => UpdateStats();
        _timer.Start();
    }

    private void OnStartClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (_running) return;

        var key = KeyCombo.Text?.Trim();
        if (string.IsNullOrEmpty(key))
        {
            Log("Pick or type a key first.");
            return;
        }

        var hold = (long)(HoldInput.Value ?? 50);
        var interval = (long)(IntervalInput.Value ?? 100);
        var count = (long)(CountInput.Value ?? 0);

        _clickTimes.Clear();
        ClicksText.Text = count > 0 ? $"0/{count}" : "0";
        RateText.Text = "–";
        ElapsedText.Text = "00:00:00";

        _service.Start(_scriptPath, key, hold, interval, count);
        _startedAt = DateTime.Now;
        SetRunning(true);
        Log($"Started: key={key} hold={hold}ms interval={interval}ms count={(count == 0 ? "forever" : count.ToString())}");
    }

    private void OnStopClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (!_running) return;
        Log("Stop requested...");
        _service.Stop();
        if (!_service.IsRunning) SetRunning(false);
    }

    private void OnLine(string line)
    {
        if (ClickProgressLine.IsMatch(line)) return; // progress is shown via the counter
        Log(line);
    }

    private void OnClick(int n, int? total)
    {
        _clickTimes.Enqueue(DateTime.Now);
        ClicksText.Text = total is > 0 ? $"{n}/{total}" : n.ToString();
    }

    private void OnExited(int code)
    {
        SetRunning(false);
        Log(code == 0 ? "Done." : $"Stopped (exit code {code}).");
    }

    private void UpdateStats()
    {
        if (_running)
            ElapsedText.Text = (DateTime.Now - _startedAt).ToString(@"hh\:mm\:ss");

        var cutoff = DateTime.Now - RateWindow;
        while (_clickTimes.Count > 0 && _clickTimes.Peek() < cutoff)
            _clickTimes.Dequeue();
        RateText.Text = _running && _clickTimes.Count > 0
            ? $"{_clickTimes.Count / RateWindow.TotalSeconds:0.0}/s"
            : "–";
    }

    private void SetRunning(bool running)
    {
        _running = running;
        StartButton.IsEnabled = !running && File.Exists(_scriptPath);
        StopButton.IsEnabled = running;
        KeyCombo.IsEnabled = !running;
        HoldInput.IsEnabled = !running;
        IntervalInput.IsEnabled = !running;
        CountInput.IsEnabled = !running;

        StatusText.Text = running ? "Running" : "Idle";
        StatusText.Foreground = running ? Brushes.LimeGreen : Brushes.Gray;
    }

    private void Log(string line)
    {
        var current = LogBox.Text ?? "";
        var lines = current.Length == 0 ? Array.Empty<string>() : current.Split('\n');
        var kept = lines.Length >= MaxLogLines ? lines[^(MaxLogLines / 2)..] : lines;
        var all = new List<string>(kept) { line };
        LogBox.Text = string.Join('\n', all);
        LogBox.CaretIndex = LogBox.Text.Length;
    }

    private static string FindScriptPath()
    {
        var env = Environment.GetEnvironmentVariable("KEYCLICKER_SCRIPT");
        if (!string.IsNullOrEmpty(env) && File.Exists(env)) return env;

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "keyclicker.sh");
            if (File.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }

        var cwd = Path.Combine(Directory.GetCurrentDirectory(), "keyclicker.sh");
        return File.Exists(cwd) ? cwd : "keyclicker.sh";
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        _service.Dispose(); // stops a running clicker so the key is released
        base.OnClosing(e);
    }
}
