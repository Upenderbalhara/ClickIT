using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;

namespace ClickIT;

public partial class MainWindow : Window
{
    private const int HK_TOGGLE = 1;
    private const int HK_ADD = 2;
    private const int WM_HOTKEY = 0x0312;

    private readonly ConfigStore store = new();
    private readonly List<MarkerWindow> markers = new();
    private CancellationTokenSource? cts;
    private bool running;
    private HwndSource? source;

    public MainWindow()
    {
        InitializeComponent();
        var c = store.LoadCurrent();
        LoadUi(c);
        RebuildMarkers(c.Points);
        RefreshList();
    }

    // ------------------------------------------------------------ hotkeys

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        source = HwndSource.FromHwnd(hwnd);
        source?.AddHook(WndProc);
        const uint NOREPEAT = 0x4000;
        bool ok1 = Native.RegisterHotKey(hwnd, HK_TOGGLE, NOREPEAT, 0x75); // F6
        bool ok2 = Native.RegisterHotKey(hwnd, HK_ADD, NOREPEAT, 0x76);    // F7
        if (!ok1 || !ok2)
        {
            txtStatus.Text = "F6/F7 hotkeys are used by another app – use the buttons.";
            txtStatus.Foreground = System.Windows.Media.Brushes.DarkOrange;
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY)
        {
            int id = wParam.ToInt32();
            if (id == HK_TOGGLE) Toggle();
            else if (id == HK_ADD && !running) AddAtCursor();
            handled = true;
        }
        return IntPtr.Zero;
    }

    protected override void OnClosed(EventArgs e)
    {
        cts?.Cancel();
        var hwnd = new WindowInteropHelper(this).Handle;
        Native.UnregisterHotKey(hwnd, HK_TOGGLE);
        Native.UnregisterHotKey(hwnd, HK_ADD);
        try { store.SaveCurrent(ReadUi()); } catch { }
        foreach (var m in markers) m.Close();
        base.OnClosed(e);
    }

    // ------------------------------------------------------------ UI <-> config

    private static long Num(TextBox t, long def, long min) =>
        long.TryParse(t.Text.Trim(), out var v) ? Math.Max(v, min) : Math.Max(def, min);

    private static int NumI(TextBox t, int def, int min) =>
        (int)Math.Min(Num(t, def, min), int.MaxValue);

    private ClickConfig ReadUi() => new()
    {
        IntervalMs = Num(txtInterval, 1000, 1),
        RandomMs = Num(txtRandom, 0, 0),
        HoldMs = Num(txtHold, 50, 1),
        Jitter = NumI(txtJitter, 0, 0),
        Repeat = NumI(txtRepeat, 0, 0),
        StopAfterSec = NumI(txtStop, 0, 0),
        StartDelayMs = Num(txtDelay, 0, 0),
        Button = rbRight.IsChecked == true ? "Right" : rbMiddle.IsChecked == true ? "Middle" : "Left",
        DoubleClick = chkDouble.IsChecked == true,
        Points = markers.Select(m => { var p = m.Center(); return new[] { p.x, p.y }; }).ToList()
    };

    private void LoadUi(ClickConfig c)
    {
        txtInterval.Text = c.IntervalMs.ToString();
        txtRandom.Text = c.RandomMs.ToString();
        txtHold.Text = c.HoldMs.ToString();
        txtJitter.Text = c.Jitter.ToString();
        txtRepeat.Text = c.Repeat.ToString();
        txtStop.Text = c.StopAfterSec.ToString();
        txtDelay.Text = c.StartDelayMs.ToString();
        rbLeft.IsChecked = c.Button == "Left" || (c.Button != "Right" && c.Button != "Middle");
        rbRight.IsChecked = c.Button == "Right";
        rbMiddle.IsChecked = c.Button == "Middle";
        chkDouble.IsChecked = c.DoubleClick;
    }

    private void RefreshList() => lstConfigs.ItemsSource = store.Names();

    private void UpdateCount()
    {
        txtCount.Text = markers.Count == 0
            ? "0 targets – will click at the mouse cursor"
            : markers.Count + (markers.Count == 1 ? " target" : " targets (clicked in order)");
    }

    // ------------------------------------------------------------ markers

    private void RebuildMarkers(List<int[]> points)
    {
        foreach (var m in markers) m.Close();
        markers.Clear();
        foreach (var p in points)
            if (p.Length >= 2) AddMarker(p[0], p[1]);
        UpdateCount();
    }

    private void AddMarker(int x, int y)
    {
        var m = new MarkerWindow(markers.Count + 1);
        m.PlaceCenter(x, y);
        m.Show();
        markers.Add(m);
        UpdateCount();
    }

    private void AddAtCursor()
    {
        Native.GetCursorPos(out var p);
        AddMarker(p.X, p.Y);
    }

    private void AddCursor_Click(object s, RoutedEventArgs e) { if (!running) AddAtCursor(); }

    private void AddCenter_Click(object s, RoutedEventArgs e)
    {
        if (running) return;
        int w = Native.GetSystemMetrics(0), h = Native.GetSystemMetrics(1);
        int offset = (markers.Count % 5) * 60 - 120;
        AddMarker(w / 2, h / 2 + offset);
    }

    private void RemoveLast_Click(object s, RoutedEventArgs e)
    {
        if (running || markers.Count == 0) return;
        markers[^1].Close();
        markers.RemoveAt(markers.Count - 1);
        UpdateCount();
    }

    private void ClearAll_Click(object s, RoutedEventArgs e)
    {
        if (running) return;
        RebuildMarkers(new List<int[]>());
    }

    private void Top_Click(object s, RoutedEventArgs e) => Topmost = chkTop.IsChecked == true;

    // ------------------------------------------------------------ run / stop

    private void Start_Click(object s, RoutedEventArgs e) => Toggle();

    private void Toggle()
    {
        if (running) cts?.Cancel();
        else Start();
    }

    private void Start()
    {
        var c = ReadUi();
        store.SaveCurrent(c);
        var pts = c.Points.Select(p => (x: p[0], y: p[1])).ToList();
        running = true;
        foreach (var m in markers) m.SetClickThrough(true);
        btnStart.Content = "Stop (F6)";
        txtStatus.Text = "Running… press F6 to stop";
        txtStatus.Foreground = System.Windows.Media.Brushes.DarkOrange;
        Native.timeBeginPeriod(1);
        cts = new CancellationTokenSource();
        var token = cts.Token;
        WindowState = WindowState.Minimized;
        _ = Task.Run(() => RunAsync(c, pts, token));
    }

    private void OnStopped(string why)
    {
        running = false;
        Native.timeEndPeriod(1);
        foreach (var m in markers) m.SetClickThrough(false);
        btnStart.Content = "Start (F6)";
        txtStatus.Text = why;
        txtStatus.Foreground = System.Windows.Media.Brushes.ForestGreen;
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
    }

    private async Task RunAsync(ClickConfig c, List<(int x, int y)> pts, CancellationToken ct)
    {
        string why = "Stopped";
        try
        {
            var rng = new Random();
            var btn = Enum.Parse<MouseBtn>(c.Button);
            if (c.StartDelayMs > 0) await Task.Delay((int)Math.Min(c.StartDelayMs, int.MaxValue), ct);
            var sw = Stopwatch.StartNew();
            int idx = 0;
            long cycles = 0;
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                if (c.Repeat > 0 && cycles >= c.Repeat) { why = "Finished"; break; }
                if (c.StopAfterSec > 0 && sw.Elapsed.TotalSeconds >= c.StopAfterSec) { why = "Finished (time limit)"; break; }

                if (pts.Count > 0)
                {
                    var p = pts[idx];
                    await ClickAsync(c, rng, btn, true, p.x, p.y, ct);
                    idx++;
                    if (idx >= pts.Count) { idx = 0; cycles++; }
                }
                else
                {
                    await ClickAsync(c, rng, btn, false, 0, 0, ct);
                    cycles++;
                }

                long wait = c.IntervalMs + (c.RandomMs > 0 ? rng.NextInt64(0, c.RandomMs + 1) : 0);
                await Task.Delay((int)Math.Min(wait, int.MaxValue), ct);
            }
        }
        catch (OperationCanceledException) { why = "Stopped"; }
        catch (Exception ex) { why = "Error: " + ex.Message; }
        finally
        {
            await Dispatcher.InvokeAsync(() => OnStopped(why));
        }
    }

    private static async Task ClickAsync(ClickConfig c, Random rng, MouseBtn btn, bool fixedPos, int x, int y, CancellationToken ct)
    {
        if (fixedPos)
        {
            int jx = c.Jitter > 0 ? rng.Next(-c.Jitter, c.Jitter + 1) : 0;
            int jy = c.Jitter > 0 ? rng.Next(-c.Jitter, c.Jitter + 1) : 0;
            Native.SetCursorPos(x + jx, y + jy);
        }
        int times = c.DoubleClick ? 2 : 1;
        for (int i = 0; i < times; i++)
        {
            Native.MouseButton(btn, true);
            try { await Task.Delay((int)Math.Min(Math.Max(c.HoldMs, 1), int.MaxValue), ct); }
            finally { Native.MouseButton(btn, false); }   // always release the button
            if (i < times - 1) await Task.Delay(40, ct);
        }
    }

    // ------------------------------------------------------------ saved setups

    private void Save_Click(object s, RoutedEventArgs e)
    {
        var name = txtName.Text.Trim();
        if (name.Length == 0) { MessageBox.Show("Type a name first."); return; }
        store.SaveNamed(name, ReadUi());
        RefreshList();
    }

    private void Load_Click(object s, RoutedEventArgs e)
    {
        if (running || lstConfigs.SelectedItem is not string name) return;
        var c = store.LoadNamed(name);
        if (c == null) return;
        LoadUi(c);
        RebuildMarkers(c.Points);
        txtName.Text = name;
    }

    private void Delete_Click(object s, RoutedEventArgs e)
    {
        if (lstConfigs.SelectedItem is not string name) return;
        store.DeleteNamed(name);
        RefreshList();
    }
}
