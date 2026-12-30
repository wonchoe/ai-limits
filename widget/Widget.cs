// AI limits: a small window for Windows that shows what limits.py finds in WSL and Windows. Built by install.sh with the compiler that is part of Windows.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using WF = System.Windows.Forms;
using D = System.Drawing;
using Dict = System.Collections.Generic.Dictionary<string, object>;
using Path = System.IO.Path;

public class Widget : Window
{
    const int EveryMinutes = 5;
    static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AiLimits");
    static readonly string LastFile = Path.Combine(Folder, "last.json"), SettingsFile = Path.Combine(Folder, "settings.json");
    static readonly CultureInfo Uk = new CultureInfo("uk-UA");
    static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
    static readonly FontFamily Face = new FontFamily("Segoe UI");
    const double Wide = 516, CellWide = 100, ToEdge = 12;

    // The sign and the colour of every AI
    class Look { public Color Tone; public Brush Bar, Sign; public Geometry Logo; public double Size;
        public Look(string tone, string sign, string logo, double size) { Tone = C(tone); Bar = B(tone); Sign = B(sign); Logo = Geometry.Parse(logo); Logo.Freeze(); Size = size; } }
    static readonly Dictionary<string, Look> Looks = new Dictionary<string, Look> {
        { "Claude", new Look("#FFA061", "#F58A5B", "F1M4.709 15.955l4.72 -2.647 .08 -.23 -.08 -.128H9.2l-.79 -.048 -2.698 -.073 -2.339 -.097 -2.266 -.122 -.571 -.121L0 11.784l.055 -.352 .48 -.321 .686 .06 1.52 .103 2.278 .158 1.652 .097 2.449 .255h.389l.055 -.157 -.134 -.098 -.103 -.097 -2.358 -1.596 -2.552 -1.688 -1.336 -.972 -.724 -.491 -.364 -.462 -.158 -1.008 .656 -.722 .881 .06 .225 .061 .893 .686 1.908 1.476 2.491 1.833 .365 .304 .145 -.103 .019 -.073 -.164 -.274 -1.355 -2.446 -1.446 -2.49 -.644 -1.032 -.17 -.619a2.97 2.97 0 0 1 -.104 -.729L6.283 .134 6.696 0l.996 .134 .42 .364 .62 1.414 1.002 2.229 1.555 3.03 .456 .898 .243 .832 .091 .255h.158V9.01l.128 -1.706 .237 -2.095 .23 -2.695 .08 -.76 .376 -.91 .747 -.492 .584 .28 .48 .685 -.067 .444 -.286 1.851 -.559 2.903 -.364 1.942h.212l.243 -.242 .985 -1.306 1.652 -2.064 .73 -.82 .85 -.904 .547 -.431h1.033l.76 1.129 -.34 1.166 -1.064 1.347 -.881 1.142 -1.264 1.7 -.79 1.36 .073 .11 .188 -.02 2.856 -.606 1.543 -.28 1.841 -.315 .833 .388 .091 .395 -.328 .807 -1.969 .486 -2.309 .462 -3.439 .813 -.042 .03 .049 .061 1.549 .146 .662 .036h1.622l3.02 .225 .79 .522 .474 .638 -.079 .485 -1.215 .62 -1.64 -.389 -3.829 -.91 -1.312 -.329h-.182v.11l1.093 1.068 2.006 1.81 2.509 2.33 .127 .578 -.322 .455 -.34 -.049 -2.205 -1.657 -.851 -.747 -1.926 -1.62h-.128v.17l.444 .649 2.345 3.521 .122 1.08 -.17 .353 -.608 .213 -.668 -.122 -1.374 -1.925 -1.415 -2.167 -1.143 -1.943 -.14 .08 -.674 7.254 -.316 .37 -.729 .28 -.607 -.461 -.322 -.747 .322 -1.476 .389 -1.924 .315 -1.53 .286 -1.9 .17 -.632 -.012 -.042 -.14 .018 -1.434 1.967 -2.18 2.945 -1.726 1.845 -.414 .164 -.717 -.37 .067 -.662 .401 -.589 2.388 -3.036 1.44 -1.882 .93 -1.086 -.006 -.158h-.055L4.132 18.56l-1.13 .146 -.487 -.456 .061 -.746 .231 -.243 1.908 -1.312 -.006 .006z", 22) },
        { "Codex", new Look("#4FD1AE", "#F4F7F8", "F1M13.798 23.976a5.7 5.7 0 0 1 -2.26 -.456 6.1 6.1 0 0 1 -1.903 -1.27 5.7 5.7 0 0 1 -1.88 .311 5.75 5.75 0 0 1 -2.95 -.79 6.2 6.2 0 0 1 -2.188 -2.159q-.81 -1.366 -.809 -3.045 0 -.695 .19 -1.51a6.4 6.4 0 0 1 -1.475 -2.038A5.95 5.95 0 0 1 0 10.573Q0 9.278 .547 8.08q.547 -1.2 1.523 -2.062a5.5 5.5 0 0 1 2.307 -1.223A5.7 5.7 0 0 1 5.472 2.35 6.1 6.1 0 0 1 7.565 .623 5.8 5.8 0 0 1 10.206 0q1.19 0 2.26 .456a6.1 6.1 0 0 1 1.903 1.27 5.7 5.7 0 0 1 1.88 -.311q1.594 0 2.95 .79a6 6 0 0 1 2.165 2.159q.832 1.366 .832 3.045 0 .695 -.19 1.51a6.3 6.3 0 0 1 1.475 2.062q.523 1.15 .523 2.422a5.9 5.9 0 0 1 -.547 2.493q-.547 1.2 -1.546 2.086a5.4 5.4 0 0 1 -2.284 1.199 5.56 5.56 0 0 1 -1.118 2.445 5.9 5.9 0 0 1 -2.07 1.727 5.8 5.8 0 0 1 -2.64 .623m-5.876 -2.997q1.19 0 2.07 -.504l4.472 -2.589a.53 .53 0 0 0 .238 -.455v-2.062L8.945 18.7a.96 .96 0 0 1 -1.047 0l-4.496 -2.613a.7 .7 0 0 1 -.024 .168v.287q0 1.224 .571 2.254a4.24 4.24 0 0 0 1.642 1.583q1.047 .6 2.331 .599m.238 -3.908a.6 .6 0 0 0 .262 .072q.118 0 .238 -.072l1.784 -1.031 -5.734 -3.357q-.522 -.312 -.523 -.935V6.545a4.3 4.3 0 0 0 -1.903 1.63 4.25 4.25 0 0 0 -.714 2.398q0 1.176 .595 2.254 .594 1.08 1.546 1.63zm5.638 5.323q1.26 0 2.284 -.576a4.3 4.3 0 0 0 1.618 -1.582q.595 -1.008 .595 -2.254v-5.179a.47 .47 0 0 0 -.238 -.431l-1.808 -1.055v6.689q0 .624 -.524 .935l-4.496 2.613a4.3 4.3 0 0 0 2.57 .84m.904 -8.776v-3.26l-2.688 -1.535 -2.712 1.535v3.26l2.712 1.535zM7.756 5.97q0 -.623 .523 -.935l4.496 -2.613a4.3 4.3 0 0 0 -2.569 -.84q-1.26 0 -2.284 .576A4.3 4.3 0 0 0 6.304 3.74q-.57 1.008 -.57 2.254v5.155q0 .287 .237 .455l1.785 1.055zM19.84 17.43a4.16 4.16 0 0 0 1.88 -1.63 4.33 4.33 0 0 0 .713 -2.397q0 -1.176 -.595 -2.254 -.594 -1.08 -1.546 -1.63l-4.449 -2.59q-.143 -.096 -.261 -.072a.46 .46 0 0 0 -.238 .072L13.56 7.936l5.758 3.38a.9 .9 0 0 1 .38 .384q.143 .216 .143 .528zM15.059 5.25q.524 -.335 1.047 0l4.52 2.662V7.48q0 -1.15 -.57 -2.181A4.14 4.14 0 0 0 18.46 3.62q-1.023 -.623 -2.379 -.623 -1.19 0 -2.07 .503L9.54 6.09a.53 .53 0 0 0 -.238 .455v2.062z", 23) },
        { "Gemini", new Look("#6B9BFF", "#7C9BFF", "M12 0C12.9 7.2 16.8 11.1 24 12C16.8 12.9 12.9 16.8 12 24C11.1 16.8 7.2 12.9 0 12C7.2 11.1 11.1 7.2 12 0Z", 22) } };
    static readonly Look Other = new Look("#C39BF0", "#D9C2F7", "M12 3L21 12L12 21L3 12Z", 20);
    static readonly Brush White = B("#F3F6FA"), Pale = B("#A9B4C2"), Alarm = B("#FFD166");

    const string Layers = "M12.83 2.18a2 2 0 0 0 -1.66 0L2.6 6.08a1 1 0 0 0 0 1.83l8.58 3.91a2 2 0 0 0 1.66 0l8.58 -3.9a1 1 0 0 0 0 -1.83ZM22 12.5l-9.17 4.16a2 2 0 0 1 -1.66 0L2 12.5M22 17l-9.17 4.16a2 2 0 0 1 -1.66 0L2 17",
        Calendar = "M8 2v4M16 2v4M5 4h14a2 2 0 0 1 2 2v14a2 2 0 0 1 -2 2H5a2 2 0 0 1 -2 -2V6a2 2 0 0 1 2 -2ZM3 10h18",
        Clock = "M12 2a10 10 0 1 0 0 20a10 10 0 1 0 0 -20M12 6v6l4 2",
        Turn = "M21 12a9 9 0 1 1 -2.64 -6.36L21 8M21 3v5h-5",
        Again = "M3 12a9 9 0 0 1 9 -9a9.75 9.75 0 0 1 6.74 2.74L21 8M21 3v5h-5M21 12a9 9 0 0 1 -9 9a9.75 9.75 0 0 1 -6.74 -2.74L3 16M8 16H3v5",
        Gear = "M4 6h9M17 6h3M4 12h3M11 12h9M4 18h9M17 18h3M15 4a2 2 0 1 0 0 4a2 2 0 1 0 0 -4M9 10a2 2 0 1 0 0 4a2 2 0 1 0 0 -4M15 16a2 2 0 1 0 0 4a2 2 0 1 0 0 -4",
        Plus = "M12 5v14M5 12h14", Cross = "M6 6l12 12M18 6l-12 12",
        Shut = "M6 21l6 -6l6 6M6 3l6 6l6 -6";

    readonly StackPanel all = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left };
    readonly WF.NotifyIcon tray = new WF.NotifyIcon();
    bool strip, live, sweep, trial;
    WF.ToolStripMenuItem topItem, startItem, stripItem, showItem, againItem, langItem, quitItem;
    readonly WF.ContextMenuStrip menu = new WF.ContextMenuStrip();
    static bool ukrainian;
    Dict pressed; Window sheet;
    Dict data, settings;
    bool busy; string problem;

    static Color C(string c) { return (Color)ColorConverter.ConvertFromString(c); }
    static Color Thin(Color c, double a) { return Color.FromArgb((byte)(a * 255), c.R, c.G, c.B); }
    static Brush Fade(double angle, params object[] stops)
    {
        var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = angle == 0 ? new Point(1, 0) : new Point(1, 1) };
        for (int i = 0; i < stops.Length; i += 2) g.GradientStops.Add(new GradientStop((Color)stops[i], Convert.ToDouble(stops[i + 1])));
        g.Freeze(); return g;
    }
    static Brush B(string c) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(c)); b.Freeze(); return b; }
    static TextBlock T(string s, double size, Brush b, bool bold = false, bool right = false) {
        return new TextBlock { Text = s, FontSize = size, Foreground = b, FontFamily = Face, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
            VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = right ? HorizontalAlignment.Right : HorizontalAlignment.Left };
    }

    [STAThread]
    public static void Main(string[] args)
    {
        Directory.CreateDirectory(Folder);
        if (args.Length == 5 && args[0] == "--picture") { Picture(args[1], args[2], args[3], args[4]); return; }
        if (args.Length == 2 && args[0] == "--try") { Try(args[1]); return; }
        bool first;
        using (new Mutex(true, "AiLimitsWidget", out first))
        {
            if (!first) return;
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var w = new Widget();
            w.Live();
            app.Run();
        }
    }

    public Widget()
    {
        Title = "AI Limits"; SizeToContent = SizeToContent.WidthAndHeight;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ShowInTaskbar = false; ResizeMode = ResizeMode.NoResize; UseLayoutRounding = true;
        settings = Read(SettingsFile) ?? new Dict();
        data = Read(LastFile);
        strip = Flag("strip", false);
        ukrainian = (S(settings, "lang") ?? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName) == "uk";
        Content = all;
        Draw();
    }

    // ---------- the living window: place, tray, timers ----------

    void Live()
    {
        Topmost = Flag("top", true);
        var area = SystemParameters.WorkArea;
        Left = Number("left", area.Right - Wide - ToEdge); Top = Number("top_at", area.Top);
        // A place on a screen that is gone would hide the window
        if (Left < SystemParameters.VirtualScreenLeft - 20 || Left > SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 80) Left = area.Right - Wide - ToEdge;
        if (Top < SystemParameters.VirtualScreenTop - 20 || Top > SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 80) Top = area.Top;
        PreviewMouseLeftButtonDown += delegate { pressed = null; };  // a card that is hit writes itself down after this
        MouseLeftButtonDown += delegate {
            double x = Left, y = Top;
            try { DragMove(); } catch (InvalidOperationException) { }  // the button was already up again
            if (Math.Abs(Left - x) + Math.Abs(Top - y) < 3) { if (strip) Fold(false); else if (pressed != null) Open(HowTo(pressed), 440); }  // a click, not a drag
            else SavePlace();
        };
        SizeChanged += Keep;
        Closing += delegate(object s, System.ComponentModel.CancelEventArgs e) { if (live) { e.Cancel = true; Hide(); } };

        showItem = Item(delegate { Toggle(); });
        stripItem = Item(delegate { Fold(!strip); });
        againItem = Item(delegate { Refresh(true); });
        topItem = Item(delegate { Topmost = !Topmost; settings["top"] = Topmost; Save(); });
        startItem = Item(delegate { StartWithWindows(!StartsWithWindows()); });
        langItem = Item(null);
        foreach (var l in new[] { "en", "uk" })
        {
            var code = l;
            var i = new WF.ToolStripMenuItem(code == "en" ? "English" : "Українська", null, delegate { settings["lang"] = code; ukrainian = code == "uk"; Save(); Draw(); });
            i.Tag = code; langItem.DropDownItems.Add(i);
        }
        quitItem = Item(delegate { tray.Visible = false; live = false; Application.Current.Shutdown(); });
        menu.Items.AddRange(new WF.ToolStripItem[] { showItem, stripItem, againItem, new WF.ToolStripSeparator(), startItem, topItem, langItem, new WF.ToolStripSeparator(), quitItem });
        menu.Opening += delegate { Words(); };
        Words();
        MouseRightButtonUp += delegate { menu.Show(WF.Cursor.Position); };
        tray.Icon = Icon16(); tray.ContextMenuStrip = menu; tray.Visible = true; tray.Text = "AI Limits";
        tray.MouseClick += delegate(object s, WF.MouseEventArgs e) { if (e.Button == WF.MouseButtons.Left) Toggle(); };

        sweep = SystemParameters.ClientAreaAnimation; Draw(); sweep = false;
        Show(); live = true;
        var clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        clock.Tick += delegate { if (problem == "wsl") Refresh(false); else Draw(); }; clock.Start();
        var asks = new DispatcherTimer { Interval = TimeSpan.FromMinutes(EveryMinutes) };
        asks.Tick += delegate { Refresh(false); }; asks.Start();
        // accounts.py leaves this file when an account was added
        var added = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        added.Tick += delegate {
            var f = Path.Combine(Home, "changed");
            if (!busy && File.Exists(f)) { try { File.Delete(f); } catch (IOException) { return; } Refresh(false); }
        };
        added.Start();
        Refresh(false);
    }

    void Fold(bool small)
    {
        strip = small; settings["strip"] = strip;
        if (!IsVisible) Show();
        sweep = SystemParameters.ClientAreaAnimation; Draw(); sweep = false;
        Save();
    }

    // When the size changes, the corner that is nearest to a corner of the screen stays where it is
    void Keep(object o, SizeChangedEventArgs e)
    {
        if (!live || e.PreviousSize.Width == 0) return;
        var a = SystemParameters.WorkArea;
        // Only on the main screen the edges are known
        bool here = Left + e.PreviousSize.Width / 2 >= a.Left && Left + e.PreviousSize.Width / 2 <= a.Right;
        double x = Left, y = Top;
        if (x + e.PreviousSize.Width / 2 > a.Left + a.Width / 2) x -= e.NewSize.Width - e.PreviousSize.Width;
        if (y + e.PreviousSize.Height / 2 > a.Top + a.Height / 2) y -= e.NewSize.Height - e.PreviousSize.Height;
        if (here) { x = Math.Max(a.Left, Math.Min(x, a.Right - e.NewSize.Width)); y = Math.Max(a.Top, Math.Min(y, a.Bottom - e.NewSize.Height)); }
        Left = x; Top = y; SavePlace();
    }

    void SavePlace() { settings["left"] = Left; settings["top_at"] = Top; Save(); }

    static WF.ToolStripMenuItem Item(Action act)
    {
        var i = new WF.ToolStripMenuItem(); if (act != null) i.Click += delegate { act(); }; return i;
    }

    void Words()
    {
        showItem.Text = IsVisible ? X("Hide", "Сховати") : X("Show", "Показати");
        stripItem.Text = strip ? X("Expand", "Розгорнути") : X("Collapse to a strip", "Згорнути в смужку");
        againItem.Text = X("Refresh", "Оновити"); quitItem.Text = X("Quit", "Вийти");
        startItem.Text = X("Start with Windows", "Запускати разом з Windows"); startItem.Checked = StartsWithWindows();
        topItem.Text = X("Always on top", "Поверх усіх вікон"); topItem.Checked = Topmost;
        langItem.Text = X("Language", "Мова");
        foreach (WF.ToolStripMenuItem i in langItem.DropDownItems) i.Checked = (string)i.Tag == (ukrainian ? "uk" : "en");
    }

    void Toggle() { if (IsVisible) Hide(); else { Show(); Activate(); } }

    static D.Icon Icon16()
    {
        using (var b = new D.Bitmap(32, 32)) using (var g = D.Graphics.FromImage(b))
        {
            var c = new[] { D.Color.FromArgb(217, 119, 87), D.Color.FromArgb(225, 228, 230), D.Color.FromArgb(122, 165, 248) };
            var h = new[] { 28, 16, 22 };
            for (int i = 0; i < 3; i++) using (var p = new D.SolidBrush(c[i])) g.FillRectangle(p, 2 + i * 10, 30 - h[i], 8, h[i]);
            return D.Icon.FromHandle(b.GetHicon());
        }
    }

    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    static bool StartsWithWindows() { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("AiLimits") != null; }
    static void StartWithWindows(bool on)
    {
        using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey))
            if (on) k.SetValue("AiLimits", "\"" + System.Reflection.Assembly.GetExecutingAssembly().Location + "\""); else k.DeleteValue("AiLimits", false);
    }

    // ---------- asking ----------

    string Problem() { return problem == "wsl" ? X("WSL is not running", "WSL не запущено") : X("Could not refresh", "Не вдалося оновити"); }

    async void Refresh(bool wanted)
    {
        if (busy) return;
        busy = true; if (problem != "wsl" || wanted) Draw();
        try
        {
            var text = await Task.Run(() => Ask(wanted));
            if (text == null) problem = "wsl";
            else
            {
                data = Json.Deserialize<Dict>(text); problem = null;
                File.WriteAllText(LastFile, text, new UTF8Encoding(false));
            }
        }
        catch (Exception) { problem = "failed"; }
        busy = false; Draw();
    }

    static string Ask(bool wanted)
    {
        // By itself the widget never wakes WSL up, only the button does
        if (!wanted && Run("-l --running -q", Encoding.Unicode, 20).Trim('\0', ' ', '\r', '\n', '\uFEFF') == "") return null;
        var s = Run("--cd \"" + Home + "\" --exec python3 limits.py" + (wanted ? " --now" : ""), Encoding.UTF8, 200);
        if (!s.TrimStart().StartsWith("{")) throw new Exception("no answer");
        return s;
    }

    static readonly string Home = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);

    static string Run(string args, Encoding enc, int seconds)
    {
        var i = new ProcessStartInfo("wsl.exe", args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, StandardOutputEncoding = enc };
        using (var p = Process.Start(i))
        {
            var t = p.StandardOutput.ReadToEndAsync();
            if (!p.WaitForExit(seconds * 1000)) { try { p.Kill(); } catch { } throw new TimeoutException(); }
            return t.Result;
        }
    }

    // ---------- drawing ----------

    void Draw()
    {
        all.Children.Clear();
        var accounts = Items(data, "accounts").Cast<Dict>().ToList();
        var inside = new StackPanel { Orientation = strip ? Orientation.Horizontal : Orientation.Vertical };
        if (!strip) inside.Children.Add(Head());
        string before = null;
        foreach (var a in accounts)
        {
            var name = S(a, "service");
            Look k; if (!Looks.TryGetValue(name, out k)) k = Other;
            var card = strip ? Cell(a, k) : Card(a, name, k);
            double gap = before == null ? 0 : before == name ? 5 : 10;
            card.Margin = strip ? new Thickness(gap, 0, 0, 0) : new Thickness(0, gap, 0, 0);
            inside.Children.Add(card); before = name;
        }
        if (accounts.Count == 0) { var t = T(busy ? X("Looking for your accounts…", "Шукаю, де ви залогінені…") : X("No accounts found yet", "Поки немає жодного акаунта"), 13, White); t.Margin = new Thickness(14, 8, 14, 8); inside.Children.Add(t); }
        if (!strip) inside.Children.Add(Foot());
        else if (problem != null && !busy) { var t = T("!", 16, Alarm, true); t.Margin = new Thickness(10, 0, 6, 0); t.ToolTip = Problem(); inside.Children.Add(t); }

        all.Children.Add(Glass(inside, strip ? double.NaN : Wide, strip ? 15 : 22, strip ? new Thickness(5) : new Thickness(8, 0, 8, 0)));
    }

    // The glass: dark, with a cold light above on the left and a violet one below on the right
    static FrameworkElement Glass(UIElement inside, double width, double round, Thickness pad)
    {
        var g = new Grid { Width = width, Margin = new Thickness(double.IsNaN(width) ? 0 : 1) };
        g.Children.Add(new Border { CornerRadius = new CornerRadius(round), Background = Fade(1, C("#F6243F58"), 0, C("#F80F1826"), 0.34, C("#F80D1422"), 0.62, C("#F6242547"), 1) });
        g.Children.Add(new Border { CornerRadius = new CornerRadius(round), BorderThickness = new Thickness(1),
            BorderBrush = Fade(1, C("#99BBD8F2"), 0, C("#33A9C0DC"), 0.35, C("#33A9C0DC"), 0.65, C("#88A9AEEB"), 1), Padding = pad, Child = inside });
        return g;
    }

    static new FrameworkElement Icon(string path, double size, Brush b, double thick = 1.3)
    {
        return new Viewbox { Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center, Child = new Canvas { Width = 24, Height = 24, Children = {
            new System.Windows.Shapes.Path { Data = Geometry.Parse(path), Stroke = b, StrokeThickness = thick * 24 / size, StrokeLineJoin = PenLineJoin.Round,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round } } } };
    }
    static FrameworkElement Logo(Look k, double size)
    {
        return new System.Windows.Shapes.Path { Data = k.Logo, Fill = k.Sign, Stretch = Stretch.Uniform, Width = size, Height = size, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    }

    UIElement Head()
    {
        var d = new DockPanel { Height = 54, Margin = new Thickness(14, 0, 4, 0) };
        var plus = Button(null, Plus, delegate { Open(Add(), 400); }); plus.ToolTip = X("Add an account", "Додати акаунт"); plus.Margin = new Thickness(12, 0, 0, 0);
        DockPanel.SetDock(plus, Dock.Right); d.Children.Add(plus);
        var right = T("Usage & Resets", 12.5, B("#C3CCD8")); DockPanel.SetDock(right, Dock.Right); d.Children.Add(right);
        d.Children.Add(Icon(Layers, 20, White));
        var t = T("AI Accounts", 17, White); t.FontWeight = FontWeights.Light; t.Margin = new Thickness(12, 0, 0, 1); d.Children.Add(t);
        return d;
    }

    UIElement Foot()
    {
        var d = new DockPanel { Height = 59, Margin = new Thickness(12, 0, 4, 0) };
        var more = Button(null, Gear, delegate { menu.Show(WF.Cursor.Position); }); more.Margin = new Thickness(10, 0, 0, 0); more.ToolTip = X("Settings", "Налаштування");
        DockPanel.SetDock(more, Dock.Right); d.Children.Add(more);
        var fold = Button(X("Collapse", "Згорнути"), Shut, delegate { Fold(true); }); DockPanel.SetDock(fold, Dock.Right); d.Children.Add(fold);
        var again = Button(X("Refresh", "Оновити"), Again, delegate { Refresh(true); }); again.Margin = new Thickness(0, 0, 10, 0); again.Opacity = busy ? 0.45 : 1;
        DockPanel.SetDock(again, Dock.Right); d.Children.Add(again);
        bool bad = problem != null && !busy;
        var turn = Icon(Turn, 15, bad ? Alarm : Pale);
        if (busy && live && SystemParameters.ClientAreaAnimation)
        {
            var angle = new RotateTransform(); turn.RenderTransform = angle; turn.RenderTransformOrigin = new Point(0.5, 0.5);
            angle.BeginAnimation(RotateTransform.AngleProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 360, TimeSpan.FromSeconds(1.4)) { RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever });
        }
        d.Children.Add(turn);
        var t = T(busy ? X("Refreshing…", "Оновлюю…") : bad ? Problem() : data == null ? "" : X("Updated ", "Оновлено ") + Ago(L(data, "at")), 12.5, bad ? Alarm : B("#C3CCD8"));
        t.Margin = new Thickness(9, 0, 0, 1); d.Children.Add(t);
        return new Border { Child = d, Margin = new Thickness(0, 14, 0, 0), BorderThickness = new Thickness(0, 1, 0, 0), BorderBrush = B("#2EC9D6E6") };
    }

    static Border Button(string s, string icon, Action act)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        if (icon != null) row.Children.Add(Icon(icon, 14, White));
        if (s != null) { var t = T(s, 12.5, White); t.Margin = new Thickness(icon == null ? 0 : 8, 0, 0, 1); row.Children.Add(t); }
        var b = new Border { Child = row, Height = 31, Padding = s == null ? new Thickness(8, 0, 8, 0) : new Thickness(13, 0, 14, 0), CornerRadius = new CornerRadius(9), Background = B("#12FFFFFF"),
            BorderBrush = B("#30C9D6E6"), BorderThickness = new Thickness(1), Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Center };
        b.MouseEnter += delegate { b.Background = B("#2BFFFFFF"); };
        b.MouseLeave += delegate { b.Background = B("#12FFFFFF"); };
        b.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; act(); };
        return b;
    }

    // The coloured glass of one account: the light of its AI comes from the left. Nearly used up = the whole card glows
    static Border Pane(Look k, double round, bool full)
    {
        return new Border { CornerRadius = new CornerRadius(round), BorderThickness = new Thickness(1.6, 1, 1, 1),
            Background = Fade(0, Thin(k.Tone, 0.40), 0, Thin(k.Tone, full ? 0.24 : 0.14), 0.24, Thin(k.Tone, full ? 0.17 : 0.06), 0.6, Thin(k.Tone, full ? 0.10 : 0.05), 1),
            BorderBrush = Fade(0, Thin(k.Tone, 0.95), 0, Thin(k.Tone, 0.38), 0.12, C("#26C9D6E6"), 0.5, C("#26C9D6E6"), 1) };
    }

    FrameworkElement Bar(Look k, double used, double wide, double high)
    {
        var g = new Grid { Width = wide, Height = high, HorizontalAlignment = HorizontalAlignment.Left };
        g.Children.Add(new Rectangle { Fill = B("#2EDCE6F2"), RadiusX = high / 2, RadiusY = high / 2 });
        if (used >= 0.05)
        {
            var to = Math.Max(high, wide * Math.Min(100, used) / 100);
            var f = new Rectangle { Fill = k.Bar, RadiusX = high / 2, RadiusY = high / 2, Width = to, HorizontalAlignment = HorizontalAlignment.Left,
                Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = k.Tone, BlurRadius = 7, ShadowDepth = 0, Opacity = 0.55 } };
            if (sweep) f.BeginAnimation(WidthProperty, new System.Windows.Media.Animation.DoubleAnimation(high, to, TimeSpan.FromMilliseconds(450)) {
                EasingFunction = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut } });
            g.Children.Add(f);
        }
        return g;
    }

    FrameworkElement Card(Dict a, string service, Look k)
    {
        var limits = Limits(a); var x = limits.FirstOrDefault();
        bool old = x != null && Now() - L(a, "asof") > 3600;
        var g = new Grid { Height = 62 };
        foreach (var w in new[] { 59, 131, 150, 0 }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = w == 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(w) });

        Put(g, 0, new Border { Width = 35, Height = 35, CornerRadius = new CornerRadius(9), Background = B("#14FFFFFF"), BorderBrush = B("#1FFFFFFF"), BorderThickness = new Thickness(1),
            HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(12, 0, 0, 0), Child = Logo(k, k.Size) });

        var who = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 1) };
        var top = new StackPanel { Orientation = Orientation.Horizontal, Height = 21 };
        var name = T(service, 14.5, White); name.MinWidth = 54; top.Children.Add(name);
        if (!string.IsNullOrEmpty(S(a, "plan")))
        {
            var plan = T(S(a, "plan"), 10.5, new SolidColorBrush(Mix(k.Tone, 0.55)));
            top.Children.Add(new Border { Child = plan, Padding = new Thickness(6, 0, 6, 1), Height = 17, CornerRadius = new CornerRadius(5), Margin = new Thickness(6, 1, 0, 0),
                Background = new SolidColorBrush(Thin(k.Tone, 0.16)), BorderBrush = new SolidColorBrush(Thin(k.Tone, 0.5)), BorderThickness = new Thickness(1) });
        }
        who.Children.Add(top);
        var login = T(Who(a), 12.5, Pale); login.TextTrimming = TextTrimming.CharacterEllipsis; who.Children.Add(login);
        Put(g, 1, who);

        if (x == null)
        {
            var no = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            no.Children.Add(T(X("No data", "Немає даних"), 14, Alarm)); var why = T(Why(S(a, "error")) ?? "", 12, Pale); why.TextTrimming = TextTrimming.CharacterEllipsis; no.Children.Add(why);
            Put(g, 2, no); Grid.SetColumnSpan(no, 2);
        }
        else
        {
            var use = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var line = new Grid { Height = 25 };
            line.Children.Add(T(Percent(x), 17, White));
            line.Children.Add(T(old ? X("from ", "дані ") + Ago(L(a, "asof")) : x.Name, old ? 11 : 12, old ? Alarm : Pale, false, true));
            use.Children.Add(line); var bar = Bar(k, x.Used, 150, 5); bar.Margin = new Thickness(0, 3, 0, 3); use.Children.Add(bar);
            Put(g, 2, use);

            bool waits = x.Over || x.Idle || x.Resets == 0;
            var end = new Grid { Margin = new Thickness(17, 0, 6, 0) };
            end.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(37) }); end.ColumnDefinitions.Add(new ColumnDefinition());
            end.Children.Add(new Rectangle { Width = 1, Height = 36, Fill = B("#2EC9D6E6"), HorizontalAlignment = HorizontalAlignment.Left });
            var sign = Icon(waits ? Clock : Calendar, 13.5, White, 1.1); sign.HorizontalAlignment = HorizontalAlignment.Left; sign.Margin = new Thickness(15, 0, 0, 19); end.Children.Add(sign);
            var times = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 1) };
            var first = T(x.Over ? X("Already reset", "Вже скинулось") : waits ? X("Not started", "Ще не почато") : Span(x.Left), waits ? 13 : 14, White); first.Height = 21; times.Children.Add(first);
            times.Children.Add(T(waits ? string.Join(", ", limits.Where(l => l != x && l.Label == null).Select(l => l.Name)) : When(x.Resets), 12, Pale));
            Put(end, 1, times);
            Put(g, 3, end);
        }
        var card = Pane(k, 13, x != null && x.Used >= 90); card.Child = g; card.ToolTip = Tip(a, service) + "\n\n" + X("Click to see how to use it", "Натисніть, щоб побачити, як ним користуватися");
        card.Cursor = Cursors.Hand; card.PreviewMouseLeftButtonDown += delegate { pressed = a; };
        return card;
    }

    static Color Mix(Color c, double white) { Func<byte, byte> f = v => (byte)(v + (255 - v) * white); return Color.FromRgb(f(c.R), f(c.G), f(c.B)); }

    FrameworkElement Cell(Dict a, Look k)
    {
        var x = Limits(a).FirstOrDefault();
        var g = new Grid { Width = CellWide, Height = 32 };
        var row = new DockPanel { Margin = new Thickness(8, 0, 9, 5), LastChildFill = false };
        row.Children.Add(Logo(k, k.Size * 0.62));
        var pct = T(x == null ? "?" : Percent(x), 13, x == null ? Alarm : White, true); pct.Margin = new Thickness(7, 0, 0, 0); row.Children.Add(pct);
        if (x != null && !x.Idle && !x.Over && x.Resets > 0) { var t = T(Brief(x.Left), 11.5, B("#C3CCD8")); DockPanel.SetDock(t, Dock.Right); row.Children.Add(t); }
        g.Children.Add(row);
        var bar = Bar(k, x == null ? 0 : x.Used, CellWide - 19, 3); bar.VerticalAlignment = VerticalAlignment.Bottom; bar.Margin = new Thickness(9, 0, 0, 5); g.Children.Add(bar);
        var card = Pane(k, 10, x != null && x.Used >= 90); card.Child = g; card.ToolTip = Tip(a, S(a, "service"));
        return card;
    }

    // One limit, ready to be shown
    class Lim { public string Name, Label; public double Used, Gone; public long Minutes, Resets, Left; public bool Over, Idle; }

    static Lim Limit(Dict w)
    {
        var x = new Lim { Label = S(w, "label"), Minutes = L(w, "minutes"), Resets = L(w, "resets"), Used = Convert.ToDouble(w["used"]) };
        x.Left = x.Resets - Now();
        x.Over = x.Resets > 0 && x.Left <= 0;          // it has ended since the last answer
        if (x.Over) x.Used = 0;
        x.Idle = x.Used < 0.05;                        // an untouched limit has no real end yet
        if (!x.Idle && x.Resets > 0 && x.Minutes > 0) x.Gone = Math.Max(0.001, Math.Min(1, 1 - x.Left / 60.0 / x.Minutes));
        x.Name = x.Label ?? (x.Minutes == 10080 ? X("week", "тиждень") : x.Minutes > 0 && x.Minutes % 1440 == 0 ? x.Minutes / 1440 + X(" d", " дн") : x.Minutes / 60 + X(" h", " год"));
        return x;
    }

    // The fullest limit of the account comes first: it is the one that stops the work. One of a single model only comes first when it is nearly gone
    static List<Lim> Limits(Dict a)
    {
        return Items(a, "windows").Cast<Dict>().Select(Limit).OrderBy(x => x.Label != null && x.Used < 75).ThenByDescending(x => x.Used).ThenByDescending(x => x.Minutes).ToList();
    }

    static string Percent(Lim x) { return x.Used >= 0.05 && x.Used < 1 ? "<1%" : Math.Floor(x.Used) + "%"; }

    static string Who(Dict a) { var m = S(a, "email"); return m == null ? S(a, "dir") : m.Split('@')[0]; }

    static string Tip(Dict a, string service)
    {
        var s = service + " " + S(a, "plan") + "\n" + (S(a, "email") ?? S(a, "dir")) + X("\nlogin: ", "\nвхід: ") + string.Join(", ", Items(a, "where").Select(x => x.ToString())) + "\n";
        foreach (var x in Limits(a)) s += "\n" + x.Name + ": " + Percent(x) + (x.Over ? X(", already reset", ", вже скинулось") : x.Idle || x.Resets == 0 ? X(", not started", ", ще не почато")
            : X(", resets ", ", скинеться ") + When(x.Resets) + "\n    " + X("time passed: ", "минуло часу: ") + Math.Floor(x.Gone * 100) + "%");
        return s + "\n\n" + X("data from ", "дані ") + Ago(L(a, "asof")) + (S(a, "error") == null ? "" : "\n" + Why(S(a, "error")));
    }

    static void Put(Grid g, int col, UIElement e) { Grid.SetColumn(e, col); g.Children.Add(e); }

    static string Brief(long s) { return s >= 86400 ? s / 86400 + X(" d", " д") : s >= 3600 ? s / 3600 + X(" h", " год") : Math.Max(1, s / 60) + X(" min", " хв"); }
    static long Now() { return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds; }
    static string Span(long s)
    {
        long m = Math.Max(1, s / 60);
        string d = X(" d ", " д "), h = X(" h", " год"), min = X(" min", " хв");
        return m >= 1440 ? m / 1440 + d + m % 1440 / 60 + h : m >= 60 ? m / 60 + h + " " + m % 60 + min : m + min;
    }
    static string Ago(long at) { var s = Now() - at; return at == 0 ? X("an unknown time", "невідомо коли") : s < 60 ? X("just now", "щойно") : Span(s) + X(" ago", " тому"); }
    static string When(long at)
    {
        var t = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(at + 30).ToLocalTime();
        var days = (t.Date - DateTime.Today).Days;
        return (days == 0 ? X("today", "сьогодні") : days == 1 ? X("tomorrow", "завтра") : (ukrainian ? (t.ToString("ddd d", Uk) + " " + t.ToString("MMM", Uk).TrimEnd((char)46)).ToLower(Uk) : t.ToString("ddd, MMM d", CultureInfo.InvariantCulture))) + " " + t.ToString("HH:mm");
    }

    // ---------- sheets: small windows over the widget ----------

    void Open(FrameworkElement inside, double width)
    {
        if (sheet != null) sheet.Close();
        var w = new Window { Title = "AI Limits", WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false, Topmost = Topmost,
            ResizeMode = ResizeMode.NoResize, SizeToContent = SizeToContent.WidthAndHeight, UseLayoutRounding = true, Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = Glass(inside, width, 18, new Thickness(20, 16, 20, 18)) };
        w.PreviewKeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Escape) w.Close(); };
        w.MouseLeftButtonDown += delegate { try { w.DragMove(); } catch (InvalidOperationException) { } };
        w.Closed += delegate { if (sheet == w) sheet = null; };
        sheet = w; w.Show(); w.Activate();
    }

    void Close(object nothing) { if (sheet != null) sheet.Close(); }

    UIElement TitleRow(string s, string small, Look k)
    {
        var d = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
        var x = Button(null, Cross, delegate { Close(null); }); x.ToolTip = X("Close", "Закрити"); DockPanel.SetDock(x, Dock.Right); d.Children.Add(x);
        if (k != null) { var l = Logo(k, k.Size); l.Margin = new Thickness(0, 0, 11, 0); d.Children.Add(l); }
        var t = T(s, 17, White); d.Children.Add(t);
        var n = T(small, 13, Pale); n.Margin = new Thickness(9, 3, 10, 0); n.TextTrimming = TextTrimming.CharacterEllipsis; d.Children.Add(n);
        return d;
    }

    static TextBlock Words(string s, double top)
    {
        var t = T(s, 12.5, B("#C3CCD8")); t.TextWrapping = TextWrapping.Wrap; t.LineHeight = 18; t.Margin = new Thickness(0, top, 0, 0); return t;
    }

    // A command that can be copied
    static UIElement Command(string label, string text, string button, Action<TextBlock> act)
    {
        var all = new StackPanel { Margin = new Thickness(0, 0, 0, 11) };
        var l = T(label, 12, Pale); l.Margin = new Thickness(1, 0, 0, 5); all.Children.Add(l);
        var d = new DockPanel { Margin = new Thickness(12, 0, 4, 0), Height = 38 };
        TextBlock word = null;
        var b = Button(button, null, delegate { act(word); }); word = (TextBlock)((StackPanel)((Border)b).Child).Children[0]; DockPanel.SetDock(b, Dock.Right); d.Children.Add(b);
        var t = T(text, 13, White); t.FontFamily = new FontFamily("Cascadia Mono, Consolas"); t.TextTrimming = TextTrimming.CharacterEllipsis; t.ToolTip = text; t.Margin = new Thickness(0, 0, 10, 0); d.Children.Add(t);
        all.Children.Add(new Border { Child = d, CornerRadius = new CornerRadius(10), Background = B("#66050A12"), BorderBrush = B("#26C9D6E6"), BorderThickness = new Thickness(1) });
        return all;
    }

    static Action<TextBlock> Copy(string text)
    {
        return word => {
            try { Clipboard.SetDataObject(text, true); word.Text = X("Copied", "Скопійовано"); }
            catch (System.Runtime.InteropServices.COMException) { word.Text = X("Try again", "Ще раз"); }  // another program holds the clipboard
        };
    }

    FrameworkElement HowTo(Dict a)
    {
        string service = S(a, "service"), command = S(a, "command") ?? service.ToLower(), brief = S(a, "short"), dir = S(a, "dir");
        bool windows = S(a, "place") == "Windows", own = dir != "." + service.ToLower();
        Look k; if (!Looks.TryGetValue(service, out k)) k = Other;
        var box = new StackPanel();
        box.Children.Add(TitleRow(service, Who(a), k));
        string once = service == "Codex" ? " exec " : " -p ", question = X("your question", "ваше питання");
        if (brief != null) box.Children.Add(Command(X("Start a chat", "Почати розмову"), brief, X("Copy", "Копіювати"), Copy(brief)));
        box.Children.Add(Command(brief != null ? X("The same, in full", "Те саме повністю") : X("Start a chat", "Почати розмову"), command, X("Copy", "Копіювати"), Copy(command)));
        var ask = (brief ?? command) + once + "\"" + question + "\"";
        box.Children.Add(Command(X("Ask one question and get the answer", "Поставити одне питання й отримати відповідь"), ask, X("Copy", "Копіювати"), Copy(ask)));
        if (own && brief == null && !windows)
            box.Children.Add(Command(X("Short command instead of the long one", "Коротка команда замість довгої"), dir.TrimStart('.'), X("Create", "Створити"), word => MakeShort(a, word)));

        var note = windows ? X("Type it in PowerShell in Windows.", "Набирайте в PowerShell у Windows.") : X("Type it in a WSL terminal.", "Набирайте в терміналі WSL.");
        if (own) note += " " + X("This account has its own settings and history in ~/" + dir + ", so what you set up for another account does not apply here.",
            "Цей акаунт має власні налаштування й історію в ~/" + dir + ", тож налаштування інших акаунтів тут не діють.");
        if (own && service == "Gemini") note += " " + X("Programs that Gemini starts see this folder as the home directory.", "Програми, які запускає Gemini, бачать цю папку як домашню.");
        box.Children.Add(Words(note, 2));
        var open = Button(X("Open in a terminal", "Відкрити в терміналі"), null, delegate {
            if (windows) Start("powershell.exe", "-NoExit -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(command)));
            else Script("open " + service + " \"" + dir + "\"");
            Close(null);
        });
        open.HorizontalAlignment = HorizontalAlignment.Left; open.Margin = new Thickness(0, 15, 0, 0); box.Children.Add(open);
        return box;
    }

    async void MakeShort(Dict a, TextBlock word)
    {
        word.Text = "…";
        string name = "";
        try { name = (await Task.Run(() => Run("--cd \"" + Home + "\" --exec python3 accounts.py short " + S(a, "service") + " \"" + S(a, "dir") + "\"", Encoding.UTF8, 30))).Trim(); } catch (Exception) { }
        if (name == "") { word.Text = X("Name is taken", "Назва зайнята"); return; }
        a["short"] = name; if (sheet != null) Open(HowTo(a), 440);
    }

    static void Script(string args) { Start("wsl.exe", "--cd \"" + Home + "\" --exec python3 accounts.py " + args); }
    static void Start(string program, string args)
    {
        try { Process.Start(new ProcessStartInfo(program, args) { UseShellExecute = true, WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) }); }
        catch (System.ComponentModel.Win32Exception) { }
    }

    FrameworkElement Add()
    {
        var box = new StackPanel(); string service = "Claude";
        box.Children.Add(TitleRow(X("Add an account", "Додати акаунт"), "", null));
        var row = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Margin = new Thickness(-4, 0, -4, 14) };
        var chips = new Dictionary<string, Border>();
        var name = new TextBox { FontSize = 14, FontFamily = Face, Foreground = White, CaretBrush = White, Background = Brushes.Transparent, BorderThickness = new Thickness(0), MaxLength = 20,
            VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(9, 0, 9, 0) };
        var hint = Words("", 8); hint.MinHeight = 36;
        FrameworkElement go = null;
        Func<string> bad = () => {
            var n = name.Text.Trim().ToLower();
            if (n == "") return X("A short name for yourself, for example work.", "Коротка назва для себе, наприклад work.");
            if (!System.Text.RegularExpressions.Regex.IsMatch(n, "^[a-z0-9][a-z0-9-]*$")) return X("Only Latin letters, digits and hyphens.", "Лише латинські літери, цифри та дефіс.");
            if (System.Text.RegularExpressions.Regex.IsMatch(n, "bak|backup|old|copy|restored")) return X("Folders with this word are skipped as copies. Choose another name.", "Папки з таким словом пропускаються як копії. Виберіть іншу назву.");
            if (Items(data, "accounts").Cast<Dict>().Any(a => S(a, "dir") == "." + service.ToLower() + "-" + n)) return X("You already have this name.", "Така назва вже є.");
            return null;
        };
        Action look = () => {
            foreach (var c in chips) { bool on = c.Key == service; var tone = Looks[c.Key].Tone;
                c.Value.Background = new SolidColorBrush(Thin(tone, on ? 0.24 : 0.05)); c.Value.BorderBrush = on ? Looks[c.Key].Bar : B("#26C9D6E6"); }
            var wrong = bad(); go.Opacity = wrong == null ? 1 : 0.45;
            var made = service.ToLower() + "-" + name.Text.Trim().ToLower();
            hint.Text = wrong ?? X("Its command will be " + made + ".", "Його команда буде " + made + ".");
        };
        Action start = () => {
            if (bad() != null) return;
            Script("add " + service + " " + name.Text.Trim().ToLower() + (ukrainian ? " uk" : "")); Close(null);
        };
        foreach (var k in Looks)
        {
            var key = k.Key;
            var inside = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            inside.Children.Add(Logo(k.Value, 17)); var t = T(key, 13.5, White); t.Margin = new Thickness(8, 0, 0, 1); inside.Children.Add(t);
            var chip = new Border { Child = inside, Height = 40, CornerRadius = new CornerRadius(11), BorderThickness = new Thickness(1), Margin = new Thickness(4, 0, 4, 0), Cursor = Cursors.Hand };
            chip.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; service = key; look(); name.Focus(); };
            chips[key] = chip; row.Children.Add(chip);
        }
        box.Children.Add(row);
        var label = T(X("Name", "Назва"), 12, Pale); label.Margin = new Thickness(1, 0, 0, 5); box.Children.Add(label);
        box.Children.Add(new Border { Child = name, Height = 38, CornerRadius = new CornerRadius(10), Background = B("#66050A12"), BorderBrush = B("#40C9D6E6"), BorderThickness = new Thickness(1) });
        box.Children.Add(hint);
        box.Children.Add(Words(X("A terminal opens and then the login page in the browser. Choose the new account there: the browser may still be logged in to another one.",
            "Відкриється термінал, а потім сторінка входу в браузері. Оберіть там новий акаунт: браузер може ще пам'ятати інший."), 2));
        go = Button(X("Log in", "Увійти"), null, start); go.HorizontalAlignment = HorizontalAlignment.Left; go.Margin = new Thickness(0, 15, 0, 0); box.Children.Add(go);
        name.TextChanged += delegate { look(); };
        name.KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Enter) start(); };
        name.Loaded += delegate { name.Focus(); };
        look();
        return box;
    }

    // ---------- small things ----------

    static string X(string english, string ukrainianText) { return ukrainian ? ukrainianText : english; }

    // The words of limits.py that are known here
    static string Why(string s)
    {
        switch (s)
        {
            case "no answer": return X(s, "немає відповіді");
            case "program not found": return X(s, "програму не знайдено");
            case "limits not available": return X(s, "ліміти недоступні");
            case "no answer in time": return X(s, "не відповіла вчасно");
            default: return s;
        }
    }

    static Dict Read(string f) { try { return Json.Deserialize<Dict>(File.ReadAllText(f)); } catch { return null; } }
    void Save() { if (!trial) try { File.WriteAllText(SettingsFile, Json.Serialize(settings)); } catch { } }
    bool Flag(string k, bool d) { return settings.ContainsKey(k) ? Convert.ToBoolean(settings[k]) : d; }
    double Number(string k, double d) { return settings.ContainsKey(k) ? Convert.ToDouble(settings[k]) : d; }
    static string S(Dict d, string k) { object o; return d.TryGetValue(k, out o) && o != null ? o.ToString() : null; }
    static long L(Dict d, string k) { object o; return d != null && d.TryGetValue(k, out o) && o != null ? Convert.ToInt64(o) : 0; }
    static IEnumerable<object> Items(Dict d, string k)
    {
        object o; return d != null && d.TryGetValue(k, out o) && o is System.Collections.IEnumerable ? ((System.Collections.IEnumerable)o).Cast<object>() : new object[0];
    }

    // Folds and unfolds a real window in every corner and writes down where it stood. Nothing is saved
    static void Try(string file)
    {
        var app = new Application(); var w = new Widget { trial = true, strip = false, live = true, Topmost = true };
        w.SizeChanged += w.Keep; w.Draw(); w.Show();
        var a = SystemParameters.WorkArea; var log = new StringBuilder("area " + a + "\n");
        Action<string> note = s => { w.UpdateLayout(); w.Dispatcher.Invoke(new Action(delegate { }), DispatcherPriority.ApplicationIdle);
            log.AppendLine(s + string.Format(CultureInfo.InvariantCulture, " left {0:0} top {1:0} right {2:0} bottom {3:0}", w.Left, w.Top, w.Left + w.ActualWidth, w.Top + w.ActualHeight)); };
        foreach (var right in new[] { false, true }) foreach (var down in new[] { false, true })
        {
            w.Left = right ? a.Right - w.ActualWidth : a.Left; w.Top = down ? a.Bottom - w.ActualHeight : a.Top;
            note("open "); w.Fold(true); note("strip"); w.Fold(false); note("open ");
        }
        w.Open(w.Add(), 400); w.UpdateLayout(); log.AppendLine("add window: " + w.sheet.IsVisible + " " + w.sheet.ActualWidth + "x" + w.sheet.ActualHeight);
        foreach (Dict one in Items(w.data, "accounts")) { w.Open(w.HowTo(one), 440); log.AppendLine("how to: " + S(one, "command") + " " + w.sheet.IsVisible + " " + w.sheet.ActualHeight); }
        w.Close(null); log.AppendLine("closed: " + (w.sheet == null) + ", widget still there: " + w.IsVisible);
        bool was = StartsWithWindows();
        StartWithWindows(true); using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey)) log.AppendLine("start on: " + k.GetValue("AiLimits"));
        StartWithWindows(false); log.AppendLine("start off: " + !StartsWithWindows()); StartWithWindows(was);
        File.WriteAllText(file, log.ToString()); w.live = false; app.Shutdown();
    }

    // --picture <file.png> <cards|strip|add|howto|howto-last> <numbers.json> <en|uk>: draws the widget into a file without touching the screen
    static void Picture(string file, string what, string numbers, string language)
    {
        var w = new Widget(); w.strip = what == "strip"; w.data = Read(numbers); ukrainian = language == "uk"; w.Draw(); w.Content = null;
        FrameworkElement show = w.all;
        if (what == "add") show = Glass(w.Add(), 400, 18, new Thickness(20, 16, 20, 18));
        if (what == "howto") show = Glass(w.HowTo(Items(w.data, "accounts").Cast<Dict>().First(a => S(a, "short") != null)), 440, 18, new Thickness(20, 16, 20, 18));
        if (what == "howto-last") show = Glass(w.HowTo(Items(w.data, "accounts").Cast<Dict>().Last()), 440, 18, new Thickness(20, 16, 20, 18));
        var c = new Border { Child = show, Background = Fade(1, C("#5B7FA0"), 0, C("#0B1220"), 0.4, C("#6A5A9C"), 1), Padding = new Thickness(20) };
        c.Measure(new Size(3000, 3000)); c.Arrange(new Rect(c.DesiredSize)); c.UpdateLayout();
        var r = new RenderTargetBitmap((int)(c.ActualWidth * 2), (int)(c.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32); r.Render(c);
        var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(r)); using (var f = File.Create(file)) p.Save(f);
    }
}
