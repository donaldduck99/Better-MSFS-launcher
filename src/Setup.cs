// MSFS Flight Launcher Setup
// Edits FlightLauncher.ini, which "MSFS Flight Launcher.bat" reads.
// Build: see build.ps1 (uses the C# compiler that ships with Windows / .NET Framework 4.x).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

[assembly: AssemblyTitle("MSFS Flight Launcher Setup")]
[assembly: AssemblyProduct("MSFS Flight Launcher")]
[assembly: AssemblyDescription("Settings editor for MSFS Flight Launcher")]
[assembly: AssemblyCompany("MSFS Flight Launcher")]
[assembly: AssemblyCopyright("Copyright (c) 2026 MSFS Flight Launcher contributors")]
[assembly: AssemblyVersion("1.3.0.0")]
[assembly: AssemblyFileVersion("1.3.0.0")]
[assembly: AssemblyInformationalVersion("1.3.0")]
[assembly: ComVisible(false)]

namespace FlightLauncherSetup
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
#if SCREENSHOT
            // developer checks: /resolve <lnk> <out.txt>, /validate <ini> <out.txt>
            if (args.Length == 3 && args[0] == "/resolve") { File.WriteAllText(args[2], MainForm.TestResolve(args[1])); return; }
            if (args.Length == 3 && args[0] == "/validate") { File.WriteAllText(args[2], MainForm.TestValidate(args[1])); return; }
#endif
            var form = new MainForm();
#if SCREENSHOT
            if (args.Length >= 1)
            {
                string resave = args.Length >= 2 && args[1] != "-" ? args[1] : null;
                form.TestMode(args[0], resave, args.Length >= 3 && args[2] == "settings");
                return;
            }
#endif
            Application.Run(form);
        }
    }

    static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(17, 20, 26);
        public static readonly Color Card = Color.FromArgb(27, 31, 39);
        public static readonly Color Input = Color.FromArgb(36, 41, 51);
        public static readonly Color InputEdit = Color.FromArgb(46, 53, 66);
        public static readonly Color Header = Color.FromArgb(32, 37, 46);
        public static readonly Color Border = Color.FromArgb(52, 59, 72);
        public static readonly Color Text = Color.FromArgb(230, 233, 239);
        public static readonly Color Muted = Color.FromArgb(150, 159, 175);
        public static readonly Color Dim = Color.FromArgb(105, 113, 128);
        public static readonly Color Accent = Color.FromArgb(56, 139, 253);
        public static readonly Color AccentHover = Color.FromArgb(88, 160, 255);
        public static readonly Color AccentDown = Color.FromArgb(40, 115, 220);
        public static readonly Color Button = Color.FromArgb(48, 55, 68);
        public static readonly Color ButtonHover = Color.FromArgb(62, 71, 87);
        public static readonly Color ButtonDown = Color.FromArgb(40, 46, 57);
        public static readonly Color Ok = Color.FromArgb(63, 185, 80);
        public static readonly Color Bad = Color.FromArgb(240, 105, 95);
        public static readonly Color Selection = Color.FromArgb(38, 66, 108);
    }

    // ------------------------------------------------------------------
    //  Settings file
    // ------------------------------------------------------------------

    class AircraftApp { public string Name = "", Keywords = "", Exe = ""; }
    class ProgramEntry { public bool On = true; public string Name = "", Exe = ""; }

    class Settings
    {
        public string Community = "", Storage = "";
        public bool EnableAirports = true, EnableAircraft = true, EnablePrograms = true, EnableCleanup = true, CleanupAll = false;
        public bool EnableMsfs = true;
        public string MsfsShortcut = "";
        public List<AircraftApp> Aircraft = new List<AircraftApp>();
        public List<ProgramEntry> Programs = new List<ProgramEntry>();

        public static Settings Load(string path)
        {
            var s = new Settings();
            if (!File.Exists(path)) return s;
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var raw in File.ReadAllLines(path, Encoding.UTF8))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith(";")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                d[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }
            s.Community = Get(d, "COMMUNITY");
            s.Storage = Get(d, "STORAGE");
            s.EnableAirports = Get(d, "ENABLE_AIRPORTS") != "0";
            s.EnableAircraft = Get(d, "ENABLE_AIRCRAFT") != "0";
            s.EnablePrograms = Get(d, "ENABLE_PROGRAMS") != "0";
            s.EnableCleanup = Get(d, "ENABLE_CLEANUP") != "0";
            s.CleanupAll = Get(d, "CLEANUP_ALL") == "1";
            s.EnableMsfs = Get(d, "ENABLE_MSFS") != "0";
            s.MsfsShortcut = Get(d, "MSFS_SHORTCUT");
            int ac = ToInt(Get(d, "AC_COUNT"));
            for (int i = 1; i <= ac; i++)
            {
                var a = new AircraftApp();
                a.Name = Get(d, "AC" + i + "_NAME");
                a.Keywords = Get(d, "AC" + i + "_KEYWORD");
                a.Exe = Get(d, "AC" + i + "_EXE");
                if (a.Name.Length + a.Keywords.Length + a.Exe.Length > 0) s.Aircraft.Add(a);
            }
            int pc = ToInt(Get(d, "PROG_COUNT"));
            for (int i = 1; i <= pc; i++)
            {
                var p = new ProgramEntry();
                p.Name = Get(d, "PROG" + i + "_NAME");
                p.Exe = Get(d, "PROG" + i + "_EXE");
                p.On = Get(d, "PROG" + i + "_ON") != "0";
                if (p.Exe.Length > 0) s.Programs.Add(p);
            }
            return s;
        }

        public void Save(string path)
        {
            var sb = new StringBuilder();
            sb.AppendLine("; MSFS Flight Launcher settings");
            sb.AppendLine("; Edit these with \"MSFS Flight Launcher Setup.exe\"");
            sb.AppendLine();
            sb.AppendLine("COMMUNITY=" + Clean(Community));
            sb.AppendLine("STORAGE=" + Clean(Storage));
            sb.AppendLine();
            sb.AppendLine("ENABLE_AIRPORTS=" + (EnableAirports ? "1" : "0"));
            sb.AppendLine("ENABLE_AIRCRAFT=" + (EnableAircraft ? "1" : "0"));
            sb.AppendLine("ENABLE_PROGRAMS=" + (EnablePrograms ? "1" : "0"));
            sb.AppendLine("ENABLE_CLEANUP=" + (EnableCleanup ? "1" : "0"));
            sb.AppendLine("CLEANUP_ALL=" + (CleanupAll ? "1" : "0"));
            sb.AppendLine("ENABLE_MSFS=" + (EnableMsfs ? "1" : "0"));
            sb.AppendLine("MSFS_SHORTCUT=" + Clean(MsfsShortcut));
            sb.AppendLine();
            sb.AppendLine("AC_COUNT=" + Aircraft.Count);
            for (int i = 0; i < Aircraft.Count; i++)
            {
                int n = i + 1;
                sb.AppendLine("AC" + n + "_NAME=" + Clean(Aircraft[i].Name));
                sb.AppendLine("AC" + n + "_KEYWORD=" + Clean(Aircraft[i].Keywords));
                sb.AppendLine("AC" + n + "_EXE=" + Clean(Aircraft[i].Exe));
            }
            sb.AppendLine();
            sb.AppendLine("PROG_COUNT=" + Programs.Count);
            for (int i = 0; i < Programs.Count; i++)
            {
                int n = i + 1;
                sb.AppendLine("PROG" + n + "_NAME=" + Clean(Programs[i].Name));
                sb.AppendLine("PROG" + n + "_EXE=" + Clean(Programs[i].Exe));
                sb.AppendLine("PROG" + n + "_ON=" + (Programs[i].On ? "1" : "0"));
            }
            string text = sb.ToString();
            foreach (char ch in text)
            {
                if (ch > 127)
                {   // tells the .bat to read the file as UTF-8
                    int at = text.IndexOf("COMMUNITY=", StringComparison.Ordinal);
                    text = text.Insert(at, "UTF8=1" + Environment.NewLine);
                    break;
                }
            }
            // Write a temporary file first and then swap it in, so a crash or a
            // full disk can't leave a half-written settings file behind.
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, text, new UTF8Encoding(false));
            if (File.Exists(path))
            {
                try { File.Replace(tmp, path, null); return; }
                catch (IOException) { }
                catch (PlatformNotSupportedException) { }
                File.Copy(tmp, path, true);
                File.Delete(tmp);
            }
            else File.Move(tmp, path);
        }

        // Characters that would break the .bat are removed.
        static string Clean(string v)
        {
            if (v == null) return "";
            return v.Replace("\r", " ").Replace("\n", " ").Replace("\"", "").Replace("^", "").Trim();
        }
        static string Get(Dictionary<string, string> d, string k) { string v; return d.TryGetValue(k, out v) ? v : ""; }
        static int ToInt(string v) { int n; return int.TryParse(v, out n) && n > 0 ? Math.Min(n, 200) : 0; }
    }

    // ------------------------------------------------------------------
    //  Small styled controls
    // ------------------------------------------------------------------

    class CardPanel : Panel
    {
        public CardPanel() { BackColor = Theme.Card; DoubleBuffered = true; ResizeRedraw = true; }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var p = new Pen(Theme.Border)) e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }
    }

    // Text box with a coloured outline: green = folder exists, red = not found.
    class PathBox : Panel
    {
        public readonly TextBox Box = new TextBox();
        readonly int padX;
        public PathBox(int padX)
        {
            this.padX = padX;
            BackColor = Theme.Input; DoubleBuffered = true; ResizeRedraw = true;
            Box.BorderStyle = BorderStyle.None; Box.BackColor = Theme.Input; Box.ForeColor = Theme.Text;
            Controls.Add(Box);
            Box.TextChanged += delegate { Invalidate(); };
            Click += delegate { Box.Focus(); };
        }
        public bool IsFile; // check for a file instead of a folder
        public string Value { get { return Box.Text.Trim(); } set { Box.Text = value ?? ""; } }
        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            Box.SetBounds(padX, (Height - Box.Height) / 2, Math.Max(10, Width - 2 * padX), Box.Height);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var t = Value;
            bool ok = IsFile ? File.Exists(t) : Directory.Exists(t);
            Color c = t.Length == 0 ? Theme.Border : (ok ? Theme.Ok : Theme.Bad);
            using (var p = new Pen(c)) e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }
    }

    // On/off switch
    class ToggleSwitch : Control
    {
        bool on;
        public event EventHandler CheckedChanged;
        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.StandardDoubleClick, false);
            Cursor = Cursors.Hand; TabStop = true; BackColor = Theme.Card;
        }
        public bool Checked
        {
            get { return on; }
            set { if (on == value) return; on = value; Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); }
        }
        protected override void OnClick(EventArgs e) { base.OnClick(e); if (Enabled) { Focus(); Checked = !Checked; } }
        protected override void OnKeyDown(KeyEventArgs e) { if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)) Checked = !Checked; base.OnKeyDown(e); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int h = Height - 1, w = Width - 1;
            Color track = !Enabled ? Theme.Input : (on ? Theme.Accent : Theme.Button);
            using (var p = new GraphicsPath())
            {
                p.AddArc(0, 0, h, h, 90, 180);
                p.AddArc(w - h, 0, h, h, 270, 180);
                p.CloseFigure();
                using (var b = new SolidBrush(track)) g.FillPath(b, p);
                if (Focused) using (var pen = new Pen(Theme.AccentHover)) g.DrawPath(pen, p);
            }
            int k = h - 6;
            int x = on ? w - h + 3 : 3;
            using (var b = new SolidBrush(!Enabled ? Theme.Dim : Color.White)) g.FillEllipse(b, x, 3, k, k);
        }
    }

    // Page tab in the header
    class TabButton : Control
    {
        bool active, hover;
        public TabButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand; BackColor = Theme.Bg;
        }
        public bool Active { get { return active; } set { active = value; Invalidate(); } }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            var c = active || hover ? Theme.Text : Theme.Muted;
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(0, 0, Width, Height - 4), c, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            if (active) using (var b = new SolidBrush(Theme.Accent)) e.Graphics.FillRectangle(b, Width / 6, Height - 3, Width - Width / 3, 3);
        }
    }

    // ------------------------------------------------------------------
    //  Main window
    // ------------------------------------------------------------------

    class MainForm : Form
    {
        const string AppTitle = "MSFS Flight Launcher Setup";
        const string IniName = "FlightLauncher.ini";
        const string BatName = "MSFS Flight Launcher.bat";

        readonly string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        string IniPath { get { return Path.Combine(baseDir, IniName); } }
        string BatPath { get { return Path.Combine(baseDir, BatName); } }

        float scale = 1f;
        int S(int v) { return (int)Math.Round(v * scale); }

        const string LastName = "LastFlight.txt";
        string LastPath { get { return Path.Combine(baseDir, LastName); } }

        PathBox communityBox, storageBox;
        DataGridView acGrid, progGrid;
        Label statusLabel;
        bool dirty, loading;

        ToggleSwitch airportsToggle, aircraftToggle, programsToggle, cleanupToggle, cleanupAllToggle, msfsToggle;
        PathBox msfsBox;
        Label pendingLabel;
        Button removeNowBtn;
        Control setupPage, settingsPage, folderCard, acCard, progCard;
        TabButton setupTab, settingsTab;

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        public MainForm()
        {
            using (var g = CreateGraphics()) scale = g.DpiX / 96f;
            Text = AppTitle;
            Font = new Font("Segoe UI", 9.75f);
            BackColor = Theme.Bg; ForeColor = Theme.Text;
            AutoScaleMode = AutoScaleMode.None;
            Size = new Size(S(960), S(940));
            MinimumSize = new Size(S(840), S(720));
            // Keep a fixed size on small screens
            var wa = Screen.PrimaryScreen.WorkingArea;
            if (Height > wa.Height) Height = Math.Max(MinimumSize.Height, wa.Height - S(20));
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            BuildUi();
            LoadSettings();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ActiveControl = null; // don't start with a path highlighted
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int on = 1; // dark title bar on Windows 10 20H1+ / 11
                if (DwmSetWindowAttribute(Handle, 20, ref on, 4) != 0) DwmSetWindowAttribute(Handle, 19, ref on, 4);
            }
            catch { }
        }

        // ---------------- layout ----------------

        void BuildUi()
        {
            SuspendLayout();

            // Header
            var header = new Panel { Dock = DockStyle.Top, Height = S(80), BackColor = Theme.Bg };
            var glyph = new Label { Text = "\u2708", Font = new Font("Segoe UI Symbol", 24f), ForeColor = Theme.Accent, AutoSize = true, Location = new Point(S(18), S(14)) };
            var title = new Label { Text = "MSFS Flight Launcher", Font = new Font("Segoe UI Semibold", 15f), ForeColor = Theme.Text, AutoSize = true, Location = new Point(S(68), S(12)) };
            var sub = new Label { Text = "Tell the launcher what to do before and after each flight.", ForeColor = Theme.Muted, AutoSize = true, Location = new Point(S(70), S(46)) };
            setupTab = new TabButton { Text = "Setup", Font = new Font("Segoe UI Semibold", 10f), Size = new Size(S(100), S(40)), Active = true };
            settingsTab = new TabButton { Text = "Settings", Font = new Font("Segoe UI Semibold", 10f), Size = new Size(S(100), S(40)) };
            var ver = Assembly.GetExecutingAssembly().GetName().Version;
            var verLabel = new Label { Text = "v" + ver.Major + "." + ver.Minor, ForeColor = Theme.Dim, AutoSize = true };
            header.Controls.AddRange(new Control[] { glyph, title, sub, setupTab, settingsTab, verLabel });
            header.Resize += delegate
            {
                verLabel.Location = new Point(title.Right + S(6), title.Top + (title.Height - verLabel.Height) / 2 + S(2));
                settingsTab.Location = new Point(header.Width - S(20) - settingsTab.Width, header.Height - settingsTab.Height);
                setupTab.Location = new Point(settingsTab.Left - setupTab.Width, settingsTab.Top);
            };
            setupTab.Click += delegate { ShowPage(false); };
            settingsTab.Click += delegate { ShowPage(true); };

            // Footer
            var footer = new Panel { Dock = DockStyle.Bottom, Height = S(64), BackColor = Theme.Card };
            footer.Paint += delegate(object s, PaintEventArgs e) { using (var p = new Pen(Theme.Border)) e.Graphics.DrawLine(p, 0, 0, footer.Width, 0); };
            var flow = new FlowLayoutPanel { Dock = DockStyle.Right, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, WrapContents = false, Padding = new Padding(0, S(14), S(14), 0), BackColor = Theme.Card };
            var launchBtn = MakeButton("Save && Launch flight", true);
            var saveBtn = MakeButton("Save", false);
            launchBtn.Margin = new Padding(S(8), 0, 0, 0); saveBtn.Margin = new Padding(S(8), 0, 0, 0);
            flow.Controls.Add(launchBtn); flow.Controls.Add(saveBtn);
            statusLabel = new Label { AutoSize = false, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Theme.Muted, Padding = new Padding(S(20), 0, 0, 0) };
            footer.Controls.Add(statusLabel); footer.Controls.Add(flow);
            saveBtn.Click += delegate { DoSave(); };
            launchBtn.Click += delegate { SaveAndLaunch(); };

            // Content
            var content = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(S(20), S(2), S(20), S(8)), ColumnCount = 1, RowCount = 3, BackColor = Theme.Bg };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, S(186)));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 55));

            // Folders card
            var folders = new TableLayoutPanel { ColumnCount = 4, RowCount = 2, BackColor = Theme.Card };
            folders.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(150)));
            folders.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            folders.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            folders.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            folders.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            folders.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            communityBox = MakePathBox();
            storageBox = MakePathBox();
            var cBrowse = MakeButton("Browse\u2026", false);
            var cAuto = MakeButton("Auto-detect", false);
            var sBrowse = MakeButton("Browse\u2026", false);
            AddFolderRow(folders, 0, "Community folder", communityBox, cBrowse, cAuto);
            AddFolderRow(folders, 1, "Airport storage", storageBox, sBrowse, null);
            cBrowse.Click += delegate { PickFolder(communityBox, "Choose your MSFS Community folder"); };
            sBrowse.Click += delegate { PickFolder(storageBox, "Choose the folder where you store airports"); };
            cAuto.Click += delegate { AutoDetect(cAuto); };
            communityBox.Box.TextChanged += delegate { MarkDirty(); };
            storageBox.Box.TextChanged += delegate { MarkDirty(); };
            folderCard = MakeCard("Folders",
                "Airports you enter are looked for in Community first, then copied over from your storage folder.",
                folders);
            content.Controls.Add(folderCard, 0, 0);

            // Aircraft card
            acGrid = MakeGrid("No aircraft apps yet \u2014 click \u201C+ Add aircraft app\u201D.");
            AddTextColumn(acGrid, "Name", "Name", 24);
            AddTextColumn(acGrid, "Keywords", "Match keywords", 24);
            AddTextColumn(acGrid, "Exe", "App .exe", 52);
            AddBrowseColumn(acGrid);
            var acAdd = MakeButton("+ Add aircraft app", false);
            var acRemove = MakeButton("Remove", false);
            acAdd.Click += delegate { AddAircraftRow(); };
            acRemove.Click += delegate { RemoveSelected(acGrid); };
            acCard = MakeCard("Aircraft that need an app",
                "If the aircraft you type contains a keyword, that app is started. Separate several keywords with spaces.",
                Framed(acGrid), acAdd, acRemove);
            content.Controls.Add(acCard, 0, 1);

            // Programs card
            progGrid = MakeGrid("No programs yet \u2014 click \u201C+ Add program\u201D or drag .exe files here.");
            var on = new DataGridViewCheckBoxColumn { Name = "On", HeaderText = "On", AutoSizeMode = DataGridViewAutoSizeColumnMode.None, Width = S(52), Resizable = DataGridViewTriState.False };
            progGrid.Columns.Add(on);
            AddTextColumn(progGrid, "Name", "Name", 30);
            AddTextColumn(progGrid, "Exe", "Program .exe", 70);
            AddBrowseColumn(progGrid);
            var pAdd = MakeButton("+ Add program", false);
            var pRemove = MakeButton("Remove", false);
            pAdd.Click += delegate { AddProgramsFromDialog(); };
            pRemove.Click += delegate { RemoveSelected(progGrid); };
            progGrid.AllowDrop = true;
            progGrid.DragEnter += delegate(object s, DragEventArgs e) { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            progGrid.DragDrop += delegate(object s, DragEventArgs e)
            {
                var files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files == null) return;
                foreach (var f in files) AddProgram(f);
            };
            progCard = MakeCard("Programs to open every flight",
                "Already-running programs are left alone. Untick one to keep it here without launching it.",
                Framed(progGrid), pAdd, pRemove);
            content.Controls.Add(progCard, 0, 2);

            setupPage = content;
            settingsPage = BuildSettingsPage();
            settingsPage.Visible = false;
            var host = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };
            host.Controls.Add(settingsPage);
            host.Controls.Add(setupPage);

            Controls.Add(host);
            Controls.Add(header);
            Controls.Add(footer);
            ResumeLayout(true);
            Activated += delegate { RefreshPending(); };
        }

        void ShowPage(bool settings)
        {
            setupPage.Visible = !settings;
            settingsPage.Visible = settings;
            setupTab.Active = !settings;
            settingsTab.Active = settings;
            if (settings) RefreshPending();
        }

        // ---------------- settings page ----------------

        Control BuildSettingsPage()
        {
            var page = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, AutoScroll = true, Padding = new Padding(S(20), S(2), S(20), S(8)) };

            var feat = NewToggleTable();
            airportsToggle = AddToggle(feat, false, "Check airports",
                "Ask for the departure and arrival airports, and copy any that are missing from your storage folder into Community.");
            aircraftToggle = AddToggle(feat, false, "Start aircraft apps",
                "Ask what aircraft you're flying and start the app it needs, like Fenix.");
            programsToggle = AddToggle(feat, false, "Start programs",
                "Open your every-flight programs. Ones that are already running are left alone.");
            var featCard = MakeAutoCard("Features", "Turn off anything you don't need. The launcher skips those steps and their questions.", feat);

            var sim = NewToggleTable();
            msfsToggle = AddToggle(sim, false, "Launch MSFS at the end",
                "When everything is ready, the launcher asks you to press any key, then starts MSFS with your shortcut and closes.");
            int sr = sim.RowCount;
            sim.RowCount += 1;
            sim.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            msfsBox = MakePathBox();
            msfsBox.IsFile = true;
            var mBrowse = MakeButton("Browse\u2026", false);
            var mFind = MakeButton("Find shortcut", false);
            var pathRow = new TableLayoutPanel { ColumnCount = 3, RowCount = 1, BackColor = Theme.Card, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, S(16)) };
            pathRow.Height = Math.Max(msfsBox.Height, S(34)) + S(2);
            pathRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            pathRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pathRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            msfsBox.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            msfsBox.Margin = new Padding(0, 0, S(8), 0);
            mBrowse.Margin = new Padding(0, 0, S(8), 0);
            mFind.Margin = new Padding(0);
            pathRow.Controls.Add(msfsBox, 0, 0);
            pathRow.Controls.Add(mBrowse, 1, 0);
            pathRow.Controls.Add(mFind, 2, 0);
            sim.Controls.Add(pathRow, 1, sr);
            sim.SetColumnSpan(pathRow, 2);
            mBrowse.Click += delegate { BrowseShortcut(); };
            mFind.Click += delegate { FindShortcut(mFind); };
            msfsBox.Box.TextChanged += delegate { MarkDirty(); UpdateCleanupText(); };
            var simCard = MakeAutoCard("Start MSFS",
                "The shortcut you normally start the sim with: a desktop, Start menu or Steam shortcut, or the .exe.", sim);

            var after = NewToggleTable();
            cleanupToggle = AddToggle(after, false, "Remove airports when you're done",
                "The launcher stays open during your flight. When you're done, press R in it to take this flight's airports out of Community. They're kept in your storage folder.");
            cleanupAllToggle = AddToggle(after, true, "Also remove airports that were already in Community",
                "Off: only airports the launcher copied in are removed. On: all of this flight's airports are removed, and copied to storage first if they aren't there yet.");
            int r = after.RowCount;
            after.RowCount += 2;
            after.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            after.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            pendingLabel = new Label { AutoSize = true, ForeColor = Theme.Muted, MaximumSize = new Size(S(760), 0), Margin = new Padding(0, S(4), 0, S(10)) };
            removeNowBtn = MakeButton("Remove last flight's airports now", false);
            removeNowBtn.Anchor = AnchorStyles.Left;
            removeNowBtn.Margin = new Padding(0, 0, 0, S(4));
            removeNowBtn.Click += delegate { RunCleanup(); };
            after.Controls.Add(pendingLabel, 0, r);
            after.SetColumnSpan(pendingLabel, 3);
            after.Controls.Add(removeNowBtn, 0, r + 1);
            after.SetColumnSpan(removeNowBtn, 3);
            var afterCard = MakeAutoCard("After your flight", "Take airports back out of Community so it stays small and MSFS loads faster.", after);

            // Dock=Top stacks bottom-up, so add in reverse order
            page.Controls.Add(afterCard);
            page.Controls.Add(new Panel { Dock = DockStyle.Top, Height = S(12), BackColor = Theme.Bg });
            page.Controls.Add(simCard);
            page.Controls.Add(new Panel { Dock = DockStyle.Top, Height = S(12), BackColor = Theme.Bg });
            page.Controls.Add(featCard);
            return page;
        }

        void BrowseShortcut()
        {
            // DereferenceLinks = false keeps the shortcut itself (needed for Steam and Store shortcuts)
            using (var d = new OpenFileDialog { Title = "Choose your MSFS shortcut", Filter = "Shortcuts and programs (*.lnk;*.url;*.exe)|*.lnk;*.url;*.exe|All files (*.*)|*.*", DereferenceLinks = false })
            {
                try
                {
                    var cur = msfsBox.Value;
                    d.InitialDirectory = cur.Length > 0 && Directory.Exists(Path.GetDirectoryName(cur))
                        ? Path.GetDirectoryName(cur)
                        : Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                }
                catch { }
                if (d.ShowDialog(this) == DialogResult.OK) msfsBox.Value = d.FileName;
            }
        }

        // Looks for "...Flight Simulator..." shortcuts on the desktop and in the Start menu
        void FindShortcut(Control anchor)
        {
            var places = new[]
            {
                new KeyValuePair<string, bool>(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), false),
                new KeyValuePair<string, bool>(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), false),
                new KeyValuePair<string, bool>(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), true),
                new KeyValuePair<string, bool>(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), true),
            };
            var found = new List<string>();
            foreach (var pl in places)
            {
                if (string.IsNullOrEmpty(pl.Key) || !Directory.Exists(pl.Key)) continue;
                foreach (var pattern in new[] { "*.lnk", "*.url" })
                {
                    try
                    {
                        foreach (var f in Directory.GetFiles(pl.Key, pattern, pl.Value ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly))
                            if (Path.GetFileNameWithoutExtension(f).IndexOf("Flight Simulator", StringComparison.OrdinalIgnoreCase) >= 0 && !found.Contains(f))
                                found.Add(f);
                    }
                    catch { }
                }
            }
            found.Sort(delegate(string a, string b)
            {
                int sa = Path.GetFileName(a).Contains("2024") ? 0 : 1, sb = Path.GetFileName(b).Contains("2024") ? 0 : 1;
                return sa != sb ? sa.CompareTo(sb) : string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
            });

            if (found.Count == 0)
            {
                MessageBox.Show(this, "Couldn't find an MSFS shortcut on your desktop or in the Start menu.\n\n" +
                    "Microsoft Store / Game Pass: drag MSFS from the Start menu onto your desktop to make a shortcut, then use Browse.",
                    AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (found.Count == 1) { msfsBox.Value = found[0]; return; }

            var menu = new ContextMenuStrip { ShowImageMargin = false, BackColor = Theme.Card, ForeColor = Theme.Text };
            foreach (var f in found)
            {
                var path = f;
                var item = new ToolStripMenuItem(Path.GetFileNameWithoutExtension(f) + "   \u2014   " + Path.GetDirectoryName(f)) { ForeColor = Theme.Text };
                item.Click += delegate { msfsBox.Value = path; };
                menu.Items.Add(item);
            }
            menu.Show(anchor, new Point(0, anchor.Height));
        }

        void UpdateCleanupText()
        {
            if (cleanupToggle == null || msfsToggle == null || msfsBox == null) return;
            var ld = ((Label[])cleanupToggle.Tag)[1];
            bool simLaunch = msfsToggle.Checked && msfsBox.Value.Length > 0;
            ld.Text = simLaunch
                ? "The launcher closes when MSFS starts. After you close MSFS, a window pops up asking to take this flight's airports out of Community. They're kept in your storage folder."
                : "The launcher stays open during your flight. When you're done, press R in it to take this flight's airports out of Community. They're kept in your storage folder.";
        }

        TableLayoutPanel NewToggleTable()
        {
            var t = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 3, RowCount = 0, BackColor = Theme.Card };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            return t;
        }

        // sub = indented option that belongs to the row above
        ToggleSwitch AddToggle(TableLayoutPanel t, bool sub, string title, string desc)
        {
            int r = t.RowCount;
            t.RowCount += 2;
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var sw = new ToggleSwitch { Size = new Size(S(44), S(24)), Margin = new Padding(0, S(1), S(14), 0) };
            var lt = new Label { Text = title, Font = new Font("Segoe UI Semibold", 10f), ForeColor = Theme.Text, AutoSize = true, Margin = new Padding(0, S(2), 0, S(2)) };
            var ld = new Label { Text = desc, ForeColor = Theme.Muted, AutoSize = true, MaximumSize = new Size(S(sub ? 640 : 700), 0), Margin = new Padding(0, 0, 0, S(16)) };
            int col = sub ? 1 : 0;
            t.Controls.Add(sw, col, r);
            t.SetRowSpan(sw, 2);
            t.Controls.Add(lt, col + 1, r);
            t.Controls.Add(ld, col + 1, r + 1);
            if (!sub) { t.SetColumnSpan(lt, 2); t.SetColumnSpan(ld, 2); }
            sw.Tag = new Label[] { lt, ld };
            lt.Click += delegate { if (sw.Enabled) sw.Checked = !sw.Checked; };
            lt.Cursor = Cursors.Hand;
            sw.CheckedChanged += delegate { MarkDirty(); UpdateFeatureState(); };
            return sw;
        }

        Control MakeAutoCard(string title, string desc, TableLayoutPanel body)
        {
            var card = new CardPanel { Dock = DockStyle.Top, Padding = new Padding(S(16), S(12), S(16), S(4)) };
            var lt = new Label { Text = title, Font = new Font("Segoe UI Semibold", 11f), ForeColor = Theme.Text, AutoSize = true, Dock = DockStyle.Top };
            var ld = new Label { Text = desc, ForeColor = Theme.Muted, AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(0, S(2), 0, S(14)) };
            card.Controls.Add(body);
            card.Controls.Add(ld);
            card.Controls.Add(lt);
            EventHandler fit = delegate { card.Height = lt.Height + ld.Height + body.Height + card.Padding.Vertical; };
            body.SizeChanged += fit; lt.SizeChanged += fit; ld.SizeChanged += fit;
            fit(null, EventArgs.Empty);
            return card;
        }

        void UpdateFeatureState()
        {
            cleanupToggle.Enabled = airportsToggle.Checked;
            cleanupAllToggle.Enabled = airportsToggle.Checked && cleanupToggle.Checked;
            UpdateCleanupText();
            foreach (var sw in new[] { airportsToggle, aircraftToggle, programsToggle, cleanupToggle, cleanupAllToggle, msfsToggle })
            {
                var labels = (Label[])sw.Tag;
                labels[0].ForeColor = sw.Enabled ? Theme.Text : Theme.Dim;
                labels[1].ForeColor = sw.Enabled ? Theme.Muted : Theme.Dim;
            }
            SetCardOff(folderCard, !airportsToggle.Checked);
            SetCardOff(acCard, !aircraftToggle.Checked);
            SetCardOff(progCard, !programsToggle.Checked);
            RefreshPending();
        }

        // Shows "off in Settings" next to a Setup card's title
        void SetCardOff(Control card, bool off)
        {
            var lt = card.Tag as Label;
            if (lt == null) return;
            var baseTitle = (string)lt.Tag;
            lt.Text = off ? baseTitle + "   \u2014   turned off in Settings" : baseTitle;
            lt.ForeColor = off ? Theme.Dim : Theme.Text;
        }

        // Airports from LastFlight.txt (written by the .bat) still in Community
        void RefreshPending()
        {
            if (pendingLabel == null) return;
            var names = new List<string>();
            try
            {
                if (File.Exists(LastPath))
                {
                    var enc = Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
                    foreach (var line in File.ReadAllLines(LastPath, enc))
                    {
                        int star = line.IndexOf('*');
                        if (star <= 0) continue;
                        string kind = line.Substring(0, star).Trim(), path = line.Substring(star + 1).Trim();
                        if (kind.Equals("FOUND", StringComparison.OrdinalIgnoreCase) && !cleanupAllToggle.Checked) continue;
                        string name = Path.GetFileName(path);
                        string parent = Path.GetDirectoryName(path) ?? "";
                        string community = communityBox.Value.TrimEnd('\\');
                        if (!parent.Equals(community, StringComparison.OrdinalIgnoreCase)) continue;
                        if (Directory.Exists(path) && !names.Contains(name)) names.Add(name);
                    }
                }
            }
            catch { }
            if (names.Count == 0)
                pendingLabel.Text = "Nothing from your last flight is waiting to be removed.";
            else
                pendingLabel.Text = "Still in Community from your last flight: " + string.Join(", ", names.ToArray());
            pendingLabel.ForeColor = names.Count == 0 ? Theme.Dim : Theme.Text;
            removeNowBtn.Enabled = names.Count > 0;
        }

        void RunCleanup()
        {
            if (dirty && !DoSave()) return;
            if (!File.Exists(BatPath))
            {
                MessageBox.Show(this, "Couldn't find \"" + BatName + "\" next to this program.\nKeep both files in the same folder.", AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            try { Process.Start(new ProcessStartInfo(BatPath, "/cleanup") { UseShellExecute = true, WorkingDirectory = baseDir }); }
            catch (Exception ex) { MessageBox.Show(this, "Couldn't start the launcher:\n" + ex.Message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        Control MakeCard(string title, string desc, Control body, params Control[] actions)
        {
            var card = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, S(12)), Padding = new Padding(S(16), S(12), S(16), S(14)) };
            var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, BackColor = Theme.Card };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var lt = new Label { Text = title, Font = new Font("Segoe UI Semibold", 11f), ForeColor = Theme.Text, AutoSize = true, Margin = new Padding(0, 0, 0, S(2)) };
            var ld = new Label { Text = desc, ForeColor = Theme.Muted, AutoSize = true, Margin = new Padding(0, 0, 0, S(10)) };
            lt.Tag = title;
            card.Tag = lt;
            t.Controls.Add(lt, 0, 0);
            t.Controls.Add(ld, 0, 1);
            if (actions.Length > 0)
            {
                var f = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = Theme.Card, Margin = new Padding(0), Anchor = AnchorStyles.Top | AnchorStyles.Right };
                foreach (var a in actions) { a.Margin = new Padding(S(8), 0, 0, 0); f.Controls.Add(a); }
                t.Controls.Add(f, 1, 0);
                t.SetRowSpan(f, 2);
            }
            body.Dock = DockStyle.Fill;
            body.Margin = new Padding(0);
            t.Controls.Add(body, 0, 2);
            t.SetColumnSpan(body, 2);
            card.Controls.Add(t);
            return card;
        }

        Control Framed(Control inner)
        {
            var p = new Panel { BackColor = Theme.Border, Padding = new Padding(1) };
            inner.Dock = DockStyle.Fill;
            p.Controls.Add(inner);
            return p;
        }

        void AddFolderRow(TableLayoutPanel t, int row, string label, PathBox box, Button b1, Button b2)
        {
            var l = new Label { Text = label, ForeColor = Theme.Text, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, S(6), S(8), S(6)) };
            box.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            box.Margin = new Padding(0, S(5), S(8), S(5));
            b1.Anchor = AnchorStyles.Left; b1.Margin = new Padding(0, S(4), S(8), S(4));
            t.Controls.Add(l, 0, row);
            t.Controls.Add(box, 1, row);
            t.Controls.Add(b1, 2, row);
            if (b2 != null) { b2.Anchor = AnchorStyles.Left; b2.Margin = new Padding(0, S(4), 0, S(4)); t.Controls.Add(b2, 3, row); }
        }

        PathBox MakePathBox()
        {
            var b = new PathBox(S(9));
            b.Box.Font = Font;
            b.Height = TextRenderer.MeasureText("Ag", Font).Height + S(16);
            return b;
        }

        Button MakeButton(string text, bool primary)
        {
            var b = new Button();
            b.Text = text;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = primary ? Theme.Accent : Theme.Button;
            b.FlatAppearance.MouseOverBackColor = primary ? Theme.AccentHover : Theme.ButtonHover;
            b.FlatAppearance.MouseDownBackColor = primary ? Theme.AccentDown : Theme.ButtonDown;
            b.ForeColor = primary ? Color.White : Theme.Text;
            if (primary) b.Font = new Font("Segoe UI Semibold", 9.75f);
            b.Cursor = Cursors.Hand;
            b.UseVisualStyleBackColor = false;
            b.AutoSize = true;
            b.AutoSizeMode = AutoSizeMode.GrowOnly;
            b.Padding = new Padding(S(10), 0, S(10), 0);
            b.MinimumSize = new Size(S(84), S(34));
            return b;
        }

        // ---------------- grids ----------------

        DataGridView MakeGrid(string emptyHint)
        {
            var g = new BufferedGrid();
            g.BackgroundColor = Theme.Input;
            g.BorderStyle = BorderStyle.None;
            g.GridColor = Theme.Border;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.ColumnHeadersDefaultCellStyle.BackColor = Theme.Header;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Theme.Muted;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Header;
            g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Theme.Muted;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9f);
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(S(4), 0, 0, 0);
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = S(32);
            g.DefaultCellStyle.BackColor = Theme.Input;
            g.DefaultCellStyle.ForeColor = Theme.Text;
            g.DefaultCellStyle.SelectionBackColor = Theme.Selection;
            g.DefaultCellStyle.SelectionForeColor = Theme.Text;
            g.DefaultCellStyle.Padding = new Padding(S(4), 0, S(4), 0);
            g.RowTemplate.Height = S(36);
            g.RowHeadersVisible = false;
            g.AllowUserToAddRows = false;
            g.AllowUserToResizeRows = false;
            g.AllowUserToResizeColumns = true;
            g.SelectionMode = DataGridViewSelectionMode.CellSelect;
            g.MultiSelect = true;
            g.EditMode = DataGridViewEditMode.EditOnEnter;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.ShowCellToolTips = true;

            g.EditingControlShowing += delegate(object s, DataGridViewEditingControlShowingEventArgs e)
            {
                e.Control.BackColor = Theme.InputEdit;
                e.Control.ForeColor = Theme.Text;
            };
            g.CurrentCellDirtyStateChanged += delegate
            {
                if (g.IsCurrentCellDirty && g.CurrentCell is DataGridViewCheckBoxCell) g.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            g.CellValueChanged += delegate { MarkDirty(); };
            g.RowsRemoved += delegate { MarkDirty(); };
            g.RowsAdded += delegate { MarkDirty(); };
            g.CellClick += delegate(object s, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && g.Columns[e.ColumnIndex].Name == "Browse") BrowseExe(g, e.RowIndex);
            };
            g.CellPainting += delegate(object s, DataGridViewCellPaintingEventArgs e) { PaintCell(g, e); };
            g.CellToolTipTextNeeded += delegate(object s, DataGridViewCellToolTipTextNeededEventArgs e)
            {
                if (e.RowIndex < 0 || g.Columns[e.ColumnIndex].Name != "Exe") return;
                var v = CellText(g.Rows[e.RowIndex], "Exe");
                e.ToolTipText = v.Length == 0 ? "Click Browse to choose the .exe" : (File.Exists(v) ? v : "File not found: " + v);
            };
            g.Paint += delegate(object s, PaintEventArgs e)
            {
                if (g.Rows.Count > 0) return;
                var r = new Rectangle(0, g.ColumnHeadersHeight, g.Width, g.Height - g.ColumnHeadersHeight);
                TextRenderer.DrawText(e.Graphics, emptyHint, g.Font, r, Theme.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            };
            g.Resize += delegate { if (g.Rows.Count == 0) g.Invalidate(); };
            return g;
        }

        void AddTextColumn(DataGridView g, string name, string header, int weight)
        {
            var c = new DataGridViewTextBoxColumn { Name = name, HeaderText = header, FillWeight = weight, SortMode = DataGridViewColumnSortMode.NotSortable };
            g.Columns.Add(c);
        }

        void AddBrowseColumn(DataGridView g)
        {
            var c = new DataGridViewButtonColumn { Name = "Browse", HeaderText = "", Text = "Browse\u2026", UseColumnTextForButtonValue = true, AutoSizeMode = DataGridViewAutoSizeColumnMode.None, Width = S(96), Resizable = DataGridViewTriState.False };
            g.Columns.Add(c);
        }

        void PaintCell(DataGridView g, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            string col = g.Columns[e.ColumnIndex].Name;
            bool editing = g.IsCurrentCellInEditMode && g.CurrentCell != null && g.CurrentCell.RowIndex == e.RowIndex && g.CurrentCell.ColumnIndex == e.ColumnIndex;
            var text = new Rectangle(e.CellBounds.X + S(8), e.CellBounds.Y, e.CellBounds.Width - S(16), e.CellBounds.Height);
            const TextFormatFlags baseFlags = TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;

            if (col == "Browse")
            {
                e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.Border);
                var r = new Rectangle(e.CellBounds.X + S(6), e.CellBounds.Y + S(5), e.CellBounds.Width - S(12), e.CellBounds.Height - S(10));
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = Rounded(r, S(4)))
                using (var b = new SolidBrush(Theme.Button)) e.Graphics.FillPath(b, path);
                TextRenderer.DrawText(e.Graphics, "Browse\u2026", g.Font, r, Theme.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                e.Handled = true;
            }
            else if (col == "Exe" && !editing)
            {
                e.Paint(e.CellBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.ContentForeground);
                string v = Convert.ToString(e.Value).Trim();
                Color c = v.Length == 0 ? Theme.Dim : (File.Exists(v) ? Theme.Text : Theme.Bad);
                TextRenderer.DrawText(e.Graphics, v.Length == 0 ? "Click Browse\u2026" : v, g.Font, text, c, baseFlags | TextFormatFlags.PathEllipsis);
                e.Handled = true;
            }
            else if (col == "Keywords" && !editing && Convert.ToString(e.Value).Trim().Length == 0)
            {
                e.Paint(e.CellBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.ContentForeground);
                TextRenderer.DrawText(e.Graphics, "type a keyword, e.g. fenix", g.Font, text, Theme.Dim, baseFlags | TextFormatFlags.EndEllipsis);
                e.Handled = true;
            }
        }

        static GraphicsPath Rounded(Rectangle r, int rad)
        {
            var p = new GraphicsPath();
            int d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        static string CellText(DataGridViewRow r, string col) { return Convert.ToString(r.Cells[col].Value).Trim(); }

        // ---------------- actions ----------------

        void AddAircraftRow()
        {
            int i = acGrid.Rows.Add("", "", "");
            acGrid.CurrentCell = acGrid.Rows[i].Cells["Name"];
            acGrid.Focus();
            acGrid.BeginEdit(true);
        }

        void AddProgramsFromDialog()
        {
            using (var d = new OpenFileDialog { Title = "Choose programs to open every flight", Filter = "Programs (*.exe)|*.exe|All files (*.*)|*.*", Multiselect = true, DereferenceLinks = true })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                foreach (var f in d.FileNames) AddProgram(f);
            }
        }

        void AddProgram(string path)
        {
            path = ResolveShortcut(path);
            if (!path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return;
            foreach (DataGridViewRow r in progGrid.Rows)
                if (string.Equals(CellText(r, "Exe"), path, StringComparison.OrdinalIgnoreCase)) return;
            progGrid.Rows.Add(true, FriendlyName(path), path);
        }

        void BrowseExe(DataGridView g, int row)
        {
            g.EndEdit();
            var current = CellText(g.Rows[row], "Exe");
            using (var d = new OpenFileDialog { Title = "Choose the program", Filter = "Programs (*.exe)|*.exe|All files (*.*)|*.*", DereferenceLinks = true })
            {
                try { if (current.Length > 0 && Directory.Exists(Path.GetDirectoryName(current))) d.InitialDirectory = Path.GetDirectoryName(current); } catch { }
                if (d.ShowDialog(this) != DialogResult.OK) return;
                g.Rows[row].Cells["Exe"].Value = d.FileName;
                if (CellText(g.Rows[row], "Name").Length == 0) g.Rows[row].Cells["Name"].Value = FriendlyName(d.FileName);
                g.InvalidateRow(row);
            }
        }

        void RemoveSelected(DataGridView g)
        {
            g.EndEdit();
            var rows = new SortedSet<int>();
            foreach (DataGridViewCell c in g.SelectedCells) rows.Add(c.RowIndex);
            if (rows.Count == 0 && g.CurrentCell != null) rows.Add(g.CurrentCell.RowIndex);
            var list = new List<int>(rows);
            list.Reverse();
            foreach (var i in list) if (i >= 0 && i < g.Rows.Count) g.Rows.RemoveAt(i);
        }

        void PickFolder(PathBox box, string title)
        {
            var p = FolderPicker.Pick(this, title, box.Value);
            if (p != null) box.Value = p;
        }

        // Reads InstalledPackagesPath from MSFS's UserCfg.opt (2020/2024, Store/Steam).
        void AutoDetect(Control anchor)
        {
            string la = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string ra = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var found = new List<KeyValuePair<string, string>>();
            TryUserCfg(found, "MSFS 2020 (Microsoft Store / Game Pass)", Path.Combine(la, @"Packages\Microsoft.FlightSimulator_8wekyb3d8bbwe\LocalCache\UserCfg.opt"));
            TryUserCfg(found, "MSFS 2020 (Steam)", Path.Combine(ra, @"Microsoft Flight Simulator\UserCfg.opt"));
            TryUserCfg(found, "MSFS 2024 (Microsoft Store / Game Pass)", Path.Combine(la, @"Packages\Microsoft.Limitless_8wekyb3d8bbwe\LocalCache\UserCfg.opt"));
            TryUserCfg(found, "MSFS 2024 (Steam)", Path.Combine(ra, @"Microsoft Flight Simulator 2024\UserCfg.opt"));

            if (found.Count == 0)
            {
                MessageBox.Show(this, "Couldn't find an MSFS install automatically.\nUse Browse to pick your Community folder.", AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (found.Count == 1) { communityBox.Value = found[0].Value; return; }

            var menu = new ContextMenuStrip { ShowImageMargin = false, BackColor = Theme.Card, ForeColor = Theme.Text };
            foreach (var kv in found)
            {
                var path = kv.Value;
                var item = new ToolStripMenuItem(kv.Key + "   \u2014   " + path) { ForeColor = Theme.Text };
                item.Click += delegate { communityBox.Value = path; };
                menu.Items.Add(item);
            }
            menu.Show(anchor, new Point(0, anchor.Height));
        }

        static void TryUserCfg(List<KeyValuePair<string, string>> found, string label, string opt)
        {
            try
            {
                if (!File.Exists(opt)) return;
                foreach (var raw in File.ReadAllLines(opt))
                {
                    var t = raw.Trim();
                    if (!t.StartsWith("InstalledPackagesPath", StringComparison.OrdinalIgnoreCase)) continue;
                    var val = t.Substring("InstalledPackagesPath".Length).Trim().Trim('"');
                    var community = Path.Combine(val, "Community");
                    if (Directory.Exists(community)) found.Add(new KeyValuePair<string, string>(label, community));
                    return;
                }
            }
            catch { }
        }

        static string FriendlyName(string exe)
        {
            try
            {
                var vi = FileVersionInfo.GetVersionInfo(exe);
                string n = (vi.ProductName ?? "").Trim();
                if (n.Length == 0 || n.Length > 40 || n.IndexOf("Windows", StringComparison.OrdinalIgnoreCase) >= 0) n = (vi.FileDescription ?? "").Trim();
                if (n.Length > 0 && n.Length <= 40) return n;
            }
            catch { }
            return Path.GetFileNameWithoutExtension(exe);
        }

        // Reads the target of a .lnk file with the Windows shell-link API
        // (IShellLinkW + IPersistFile). The shortcut is only read, never changed.
        static string ResolveShortcut(string path)
        {
            if (!path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) return path;
            object link = null;
            try
            {
                link = new ShellLinkObject();
                ((System.Runtime.InteropServices.ComTypes.IPersistFile)link).Load(path, 0 /* STGM_READ */);
                var sb = new StringBuilder(1024);
                ((IShellLinkW)link).GetPath(sb, sb.Capacity, IntPtr.Zero, 0);
                string target = sb.ToString();
                if (target.Length > 0) return target;
            }
            catch { }
            finally { if (link != null) Marshal.ReleaseComObject(link); }
            return path;
        }

        // ---------------- load / save ----------------

        void LoadSettings()
        {
            loading = true;
            bool fresh = !File.Exists(IniPath);
            Settings s;
            try { s = Settings.Load(IniPath); }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Couldn't read " + IniName + ":\n" + ex.Message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                s = new Settings();
            }
            communityBox.Value = s.Community;
            storageBox.Value = s.Storage;
            acGrid.Rows.Clear();
            foreach (var a in s.Aircraft) acGrid.Rows.Add(a.Name, a.Keywords, a.Exe);
            if (fresh) acGrid.Rows.Add("Fenix", "fenix", "");
            progGrid.Rows.Clear();
            foreach (var p in s.Programs) progGrid.Rows.Add(p.On, p.Name, p.Exe);
            acGrid.ClearSelection(); progGrid.ClearSelection();
            airportsToggle.Checked = s.EnableAirports;
            aircraftToggle.Checked = s.EnableAircraft;
            programsToggle.Checked = s.EnablePrograms;
            cleanupToggle.Checked = s.EnableCleanup;
            cleanupAllToggle.Checked = s.CleanupAll;
            msfsToggle.Checked = s.EnableMsfs;
            msfsBox.Value = s.MsfsShortcut;
            UpdateFeatureState();
            loading = false;
            SetDirty(false);
            SetStatus(fresh ? "No settings yet \u2014 fill in your folders and press Save." : "Loaded " + IniName, Theme.Muted);
        }

        Settings Collect()
        {
            acGrid.EndEdit(); progGrid.EndEdit();
            var s = new Settings();
            s.Community = communityBox.Value;
            s.Storage = storageBox.Value;
            s.EnableAirports = airportsToggle.Checked;
            s.EnableAircraft = aircraftToggle.Checked;
            s.EnablePrograms = programsToggle.Checked;
            s.EnableCleanup = cleanupToggle.Checked;
            s.CleanupAll = cleanupAllToggle.Checked;
            s.EnableMsfs = msfsToggle.Checked;
            s.MsfsShortcut = msfsBox.Value;
            foreach (DataGridViewRow r in acGrid.Rows)
            {
                var a = new AircraftApp { Name = CellText(r, "Name"), Keywords = CellText(r, "Keywords"), Exe = CellText(r, "Exe") };
                if (a.Name.Length + a.Keywords.Length + a.Exe.Length == 0) continue;
                s.Aircraft.Add(a);
            }
            foreach (DataGridViewRow r in progGrid.Rows)
            {
                var p = new ProgramEntry { Name = CellText(r, "Name"), Exe = CellText(r, "Exe") };
                object v = r.Cells["On"].Value;
                p.On = v is bool && (bool)v;
                if (p.Exe.Length == 0) continue;
                s.Programs.Add(p);
            }
            return s;
        }

        bool DoSave()
        {
            var s = Collect();
            var errors = Validate(s);
            if (errors.Count > 0)
            {
                MessageBox.Show(this, "These need fixing before the settings can be saved:\n\n\u2022 " + string.Join("\n\u2022 ", errors.ToArray()),
                    AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            var problems = new List<string>();
            if (s.EnableAirports)
            {
                if (s.Community.Length == 0) problems.Add("The Community folder is empty.");
                else if (!Directory.Exists(s.Community)) problems.Add("Community folder not found: " + s.Community);
                if (s.Storage.Length == 0) problems.Add("The airport storage folder is empty.");
                else if (!Directory.Exists(s.Storage)) problems.Add("Airport storage folder not found: " + s.Storage);
            }
            if (s.EnableAircraft) foreach (var a in s.Aircraft)
            {
                string n = a.Name.Length > 0 ? a.Name : "(unnamed)";
                if (a.Keywords.Length == 0) problems.Add("Aircraft app \"" + n + "\" has no keyword, so it will never start.");
                if (a.Exe.Length == 0) problems.Add("Aircraft app \"" + n + "\" has no .exe chosen.");
                else if (!File.Exists(a.Exe)) problems.Add("Not found: " + a.Exe);
            }
            if (s.EnableMsfs && s.MsfsShortcut.Length > 0 && !File.Exists(s.MsfsShortcut))
                problems.Add("MSFS shortcut not found: " + s.MsfsShortcut);
            if (s.EnablePrograms) foreach (var p in s.Programs)
                if (p.On && !File.Exists(p.Exe)) problems.Add("Not found: " + p.Exe);

            if (problems.Count > 0)
            {
                var r = MessageBox.Show(this, "Please check these:\n\n\u2022 " + string.Join("\n\u2022 ", problems.ToArray()) + "\n\nSave anyway?",
                    AppTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (r != DialogResult.Yes) return false;
            }
            try { s.Save(IniPath); }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Couldn't save the settings file:\n" + ex.Message +
                    "\n\nIf this folder is inside Program Files, move the launcher folder somewhere like Documents.",
                    AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            SetDirty(false);
            SetStatus("Saved " + IniName + " at " + DateTime.Now.ToString("HH:mm"), Theme.Ok);
            return true;
        }

        // Settings the launcher would refuse or that could cost data. These block saving.
        static List<string> Validate(Settings s)
        {
            var errors = new List<string>();
            string community = s.EnableAirports ? CheckFolder("Community folder", s.Community, errors) : null;
            string storage = s.EnableAirports ? CheckFolder("Airport storage folder", s.Storage, errors) : null;
            if (community != null && storage != null)
            {
                if (community.StartsWith(storage, StringComparison.OrdinalIgnoreCase) || storage.StartsWith(community, StringComparison.OrdinalIgnoreCase))
                    errors.Add("The Community and airport storage folders must be two separate folders, and neither may be inside the other. " +
                               "Otherwise removing airports from Community would delete your only copy.");
            }
            if (s.EnableAircraft) foreach (var a in s.Aircraft)
            {
                string n = a.Name.Length > 0 ? a.Name : "(unnamed)";
                foreach (char ch in a.Keywords)
                    if (!(ch < 128 && (char.IsLetterOrDigit(ch) || ch == ' ' || ch == '.' || ch == '-' || ch == '_')))
                    {
                        errors.Add("Keywords for \"" + n + "\" can only use letters, digits, spaces, dots, dashes and underscores.");
                        break;
                    }
                if (a.Exe.Length > 0) CheckFile("Aircraft app \"" + n + "\"", a.Exe, new[] { ".exe" }, errors);
            }
            if (s.EnablePrograms) foreach (var p in s.Programs)
                if (p.On) CheckFile("Program \"" + (p.Name.Length > 0 ? p.Name : p.Exe) + "\"", p.Exe, new[] { ".exe" }, errors);
            if (s.EnableMsfs && s.MsfsShortcut.Length > 0)
                CheckFile("The MSFS shortcut", s.MsfsShortcut, new[] { ".lnk", ".url", ".exe" }, errors);
            return errors;
        }

        // Returns the full folder path ending in "\" (for comparisons), or null.
        static string CheckFolder(string label, string v, List<string> errors)
        {
            if (v.Length == 0) return null;
            if (!IsFullPath(v)) { errors.Add(label + " must be a full path such as D:\\MSFS\\Community: " + v); return null; }
            string full;
            try { full = Path.GetFullPath(v); }
            catch { errors.Add(label + " is not a valid path: " + v); return null; }
            if (full.TrimEnd('\\') == Path.GetPathRoot(full).TrimEnd('\\'))
            {
                errors.Add(label + " can't be a whole drive (" + full + "). Pick a folder.");
                return null;
            }
            return full.TrimEnd('\\') + "\\";
        }

        static void CheckFile(string label, string v, string[] exts, List<string> errors)
        {
            if (!IsFullPath(v) || v.IndexOfAny(new[] { '*', '?', '<', '>', '|' }) >= 0)
            {
                errors.Add(label + " must be one full file path: " + v);
                return;
            }
            string ext = Path.GetExtension(v);
            foreach (var e in exts) if (string.Equals(ext, e, StringComparison.OrdinalIgnoreCase)) return;
            string list = exts.Length == 1 ? exts[0] : string.Join(", ", exts, 0, exts.Length - 1) + " or " + exts[exts.Length - 1];
            errors.Add(label + " must be a " + list + " file: " + v);
        }

        static bool IsFullPath(string v)
        {
            return (v.Length >= 3 && char.IsLetter(v[0]) && v[1] == ':' && v[2] == '\\') || v.StartsWith("\\\\");
        }

        void SaveAndLaunch()
        {
            if (!DoSave()) return;
            if (!File.Exists(BatPath))
            {
                MessageBox.Show(this, "Couldn't find \"" + BatName + "\" next to this program.\nKeep both files in the same folder.", AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            try { Process.Start(new ProcessStartInfo(BatPath) { UseShellExecute = true, WorkingDirectory = baseDir }); }
            catch (Exception ex) { MessageBox.Show(this, "Couldn't start the launcher:\n" + ex.Message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        void MarkDirty() { if (!loading) SetDirty(true); }

        void SetDirty(bool d)
        {
            dirty = d;
            Text = AppTitle + (d ? "  \u2022  unsaved" : "");
            if (d) SetStatus("Unsaved changes", Theme.Muted);
        }

        void SetStatus(string msg, Color c) { statusLabel.Text = msg; statusLabel.ForeColor = c; }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.S)) { DoSave(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (!dirty || e.CloseReason != CloseReason.UserClosing) return;
            var r = MessageBox.Show(this, "Save your changes before closing?", AppTitle, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (r == DialogResult.Cancel || (r == DialogResult.Yes && !DoSave())) e.Cancel = true;
        }

#if SCREENSHOT
        public static string TestResolve(string lnk) { return ResolveShortcut(lnk); }
        public static string TestValidate(string ini) { return string.Join("\r\n", Validate(Settings.Load(ini)).ToArray()); }

        public void TestMode(string png, string resave, bool settings)
        {
            if (settings) ShowPage(true);
            StartPosition = FormStartPosition.Manual;
            Location = new Point(-6000, -6000);
            ShowInTaskbar = false;
            Show();
            Application.DoEvents();
            using (var bmp = new Bitmap(Width, Height))
            {
                DrawToBitmap(bmp, new Rectangle(0, 0, Width, Height));
                bmp.Save(png, System.Drawing.Imaging.ImageFormat.Png);
            }
            if (resave != null) Collect().Save(resave);
            dirty = false;
            Close();
        }
#endif
    }

    // ------------------------------------------------------------------
    //  Modern Windows folder picker (falls back to the old one)
    // ------------------------------------------------------------------

    static class FolderPicker
    {
        public static string Pick(IWin32Window owner, string title, string initial)
        {
            try
            {
                var dlg = (IFileOpenDialog)new FileOpenDialogRCW();
                uint opts;
                dlg.GetOptions(out opts);
                dlg.SetOptions(opts | 0x20 /*PICKFOLDERS*/ | 0x40 /*FORCEFILESYSTEM*/);
                dlg.SetTitle(title);
                if (!string.IsNullOrEmpty(initial) && Directory.Exists(initial))
                {
                    IShellItem item;
                    Guid iid = typeof(IShellItem).GUID;
                    if (SHCreateItemFromParsingName(initial, IntPtr.Zero, ref iid, out item) == 0) dlg.SetFolder(item);
                }
                if (dlg.Show(owner == null ? IntPtr.Zero : owner.Handle) != 0) return null;
                IShellItem res;
                dlg.GetResult(out res);
                string path;
                res.GetDisplayName(0x80058000 /*FILESYSPATH*/, out path);
                return path;
            }
            catch
            {
                using (var f = new FolderBrowserDialog { Description = title, SelectedPath = initial ?? "" })
                    return f.ShowDialog(owner) == DialogResult.OK ? f.SelectedPath : null;
            }
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHCreateItemFromParsingName(string path, IntPtr pbc, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IShellItem item);
    }

    // A DataGridView with double buffering turned on (stops flicker while scrolling).
    class BufferedGrid : DataGridView
    {
        public BufferedGrid() { DoubleBuffered = true; }
    }

    // Windows shell-link object (CLSID_ShellLink), used only to read a .lnk target.
    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    class ShellLinkObject { }

    // First method of IShellLinkW; the rest are not needed.
    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cch, IntPtr pfd, uint fFlags);
    }

    [ComImport, Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")]
    class FileOpenDialogRCW { }

    [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileOpenDialog
    {
        [PreserveSig] int Show(IntPtr parent);
        void SetFileTypes(uint c, IntPtr spec);
        void SetFileTypeIndex(uint i);
        void GetFileTypeIndex(out uint i);
        void Advise(IntPtr sink, out uint cookie);
        void Unadvise(uint cookie);
        void SetOptions(uint fos);
        void GetOptions(out uint fos);
        void SetDefaultFolder(IShellItem si);
        void SetFolder(IShellItem si);
        void GetFolder(out IShellItem si);
        void GetCurrentSelection(out IShellItem si);
        void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
        void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string name);
        void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
        void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
        void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
        void GetResult(out IShellItem si);
        void AddPlace(IShellItem si, int fdap);
        void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string ext);
        void Close(int hr);
        void SetClientGuid(ref Guid g);
        void ClearClientData();
        void SetFilter(IntPtr filter);
        void GetResults(out IntPtr items);
        void GetSelectedItems(out IntPtr items);
    }

    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem
    {
        void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
        void GetParent(out IShellItem si);
        void GetDisplayName(uint sigdn, [MarshalAs(UnmanagedType.LPWStr)] out string name);
        void GetAttributes(uint mask, out uint attribs);
        void Compare(IShellItem si, uint hint, out int order);
    }
}
