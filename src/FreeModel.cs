// FreeModel：超轻量 Windows 本地模型启动器，一键启停多引擎模型服务（Strata、Basalt、llama.cpp），
// 并一键将当前模型接入 OpenCode、pi、DeepSeek Harness (dsh)。
// 仅依赖 Windows 自带 .NET Framework 4.0（C# 5）编译，见 build.ps1；模型清单在同目录的 launcher.json。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace FreeModel
{
    class ModelDef
    {
        public string Name, Model, Id, Engine, Context, Note, Exe, Args, Cwd;
        public int ReadyTimeout;
    }

    enum ServerState { Stopped, Starting, Running, Failed, PortBusy }

    class ThemedComboBox : ComboBox
    {
        public Color BorderColor = Color.FromArgb(224, 220, 214);
        public Color ArrowColor = Color.FromArgb(112, 105, 98);
        public Color HoverBackColor = Color.FromArgb(237, 233, 227);
        public Color HoverForeColor = Color.FromArgb(43, 40, 37);

        public ThemedComboBox()
        {
            FlatStyle = FlatStyle.Flat;
            DrawMode = DrawMode.OwnerDrawFixed;
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected
                         && (e.State & DrawItemState.ComboBoxEdit) != DrawItemState.ComboBoxEdit;
            Color bg = selected ? HoverBackColor : BackColor;
            Color fg = selected ? HoverForeColor : ForeColor;
            using (var b = new SolidBrush(bg)) e.Graphics.FillRectangle(b, e.Bounds);
            string text = GetItemText(Items[e.Index]);
            var rect = new Rectangle(e.Bounds.X + 4, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 6), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, text, Font, rect, fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x000F)
            {
                using (var g = Graphics.FromHwnd(Handle))
                {
                    int bw = Math.Max(18, SystemInformation.VerticalScrollBarWidth + 2);
                    using (var p = new Pen(BackColor, 2))
                        g.DrawRectangle(p, 1, 1, Width - 3, Height - 3);
                    var arrowRect = new Rectangle(Width - bw - 1, 1, bw, Height - 2);
                    using (var b = new SolidBrush(BackColor))
                        g.FillRectangle(b, arrowRect);
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    float cx = arrowRect.Left + arrowRect.Width / 2f;
                    float cy = arrowRect.Top + arrowRect.Height / 2f;
                    using (var pen = new Pen(ArrowColor, 1.5f))
                    {
                        pen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                        pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                        pen.LineJoin = System.Drawing.Drawing2D.LineJoin.Round;
                        g.DrawLines(pen, new PointF[] {
                            new PointF(cx - 4f, cy - 2f),
                            new PointF(cx, cy + 2f),
                            new PointF(cx + 4f, cy - 2f)
                        });
                    }
                    using (var border = new Pen(BorderColor))
                        g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
                }
            }
        }
    }

    static class Program
    {
        public const string Title = "FreeModel";
        public const string Version = "0.1.0";
        public const string RepoUrl = "https://github.com/TingdeLiu/FreeModel";

        [DllImport("user32.dll")] static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);

        [STAThread]
        static void Main()
        {
            bool created;
            using (var mutex = new Mutex(true, "FreeModel_SingleInstance", out created))
            {
                if (!created)
                {
                    IntPtr h = FindWindow(null, Title);
                    if (h != IntPtr.Zero) { ShowWindow(h, 9); SetForegroundWindow(h); }
                    return;
                }
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { MessageBox.Show(e.Exception.ToString(), Title + " 出错", MessageBoxButtons.OK, MessageBoxIcon.Error); };
                AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { MessageBox.Show(Convert.ToString(e.ExceptionObject), Title + " 出错", MessageBoxButtons.OK, MessageBoxIcon.Error); };
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }
    }

    class MainForm : Form
    {
        // 浅色为默认主题，颜色在切换时统一更新。
        static Color Bg = Color.FromArgb(246, 245, 242);
        static Color Card = Color.White;
        static Color Line = Color.FromArgb(224, 220, 214);
        static Color Ink = Color.FromArgb(43, 40, 37);
        static Color Muted = Color.FromArgb(112, 105, 98);
        static Color Clay = Color.FromArgb(181, 76, 43);
        static Color ButtonAccent = Color.FromArgb(229, 137, 101);
        static Color Green = Color.FromArgb(38, 132, 82);
        static Color Amber = Color.FromArgb(166, 106, 34);
        static Color Red = Color.FromArgb(190, 67, 65);
        static Color Grey = Color.FromArgb(153, 147, 139);

        // ---- 配置与状态 ----
        readonly string appDir = Path.GetDirectoryName(Application.ExecutablePath);
        readonly string stateDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FreeModel");
        string logDir;
        List<ModelDef> models = new List<ModelDef>();
        int port = 8080;
        string defaultDir = "";     // 每次打开启动器时，项目文件夹框里默认显示的目录（launcher.json 的 defaultDir）
        bool configMissing;
        bool configCreatedFromTemplate;
        Dictionary<string, object> state = new Dictionary<string, object>();
        bool darkTheme;
        bool useEnglish;

        static bool IsSystemChinese()
        {
            try { return string.Equals(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName, "zh", StringComparison.OrdinalIgnoreCase); }
            catch { return true; }
        }

        string T(string zh, string en) { return useEnglish ? en : zh; }

        // 由本启动器拉起的服务
        int launchPid;              // cmd.exe 外壳的 PID
        DateTime launchStart;       // 该进程的启动时间，用来防 PID 复用
        string launchModelId;
        string launchLog;
        bool failureShown;
        bool launchReady;           // 本次拉起的服务是否已经就绪过

        // 后台轮询结果
        volatile bool checking;
        ServerState current = ServerState.Stopped;
        string servingId;
        double vramUsed = -1, vramTotal = -1, ramUsed = -1, ramTotal = -1;
        DateTime lastResource = DateTime.MinValue;
        string portBusyInfo = "";
        DateTime lastPortCheck = DateTime.MinValue;
        volatile bool checkingUpdate;

        // ---- 控件 ----
        Label lblMainTitle, lblConfigTitle, lblModel, lblEngine, lblContext, lblWorkspace, lblWorkspaceSub, lblLog;
        Label dot, statusText, statusSub;
        ThemedComboBox cmbModel, cmbEngine, cmbContext;
        Label modelNote, modelBadge;
        bool updatingChoices;
        Button btnStart, btnStop, btnOpenAgent, btnWeb, btnBrowse, btnLogDir, btnCopyDiag, btnCopyApi, btnTheme, btnLang, btnUpdate, btnAddModel, btnEditConfig, btnReloadConfig;
        ThemedComboBox cmbDir, cmbAgent;
        Panel logPanel;
        RichTextBox txtLog;
        System.Windows.Forms.Timer timer;
        string lastLogShown = null;

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr hwnd, string pszSubAppName, string pszSubIdList);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyNativeWindowTheme();
        }

        void ApplyNativeWindowTheme()
        {
            if (IsHandleCreated)
            {
                int dark = darkTheme ? 1 : 0;
                if (DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int)) != 0)
                    DwmSetWindowAttribute(Handle, 19, ref dark, sizeof(int));
                int caption = darkTheme ? ColorTranslator.ToWin32(Bg) : unchecked((int)0xFFFFFFFF);
                DwmSetWindowAttribute(Handle, 35, ref caption, sizeof(int));
            }
            if (txtLog != null && txtLog.IsHandleCreated)
                SetWindowTheme(txtLog.Handle, darkTheme ? "DarkMode_Explorer" : "Explorer", null);
            foreach (var c in new[] { cmbModel, cmbEngine, cmbContext, cmbDir, cmbAgent })
                if (c != null && c.IsHandleCreated)
                    SetWindowTheme(c.Handle, darkTheme ? "DarkMode_CFD" : "Explorer", null);
        }

        public MainForm()
        {
            logDir = DefaultLogDir();
            LoadConfig(true);
            LoadState();
            BuildUi();
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 1000;
            timer.Tick += delegate { Tick(); };
            timer.Start();
            Tick();
        }

        // ================= 配置 =================
        static string S(IDictionary d, string k) { return d.Contains(k) && d[k] != null ? Convert.ToString(d[k]) : ""; }

        string ConfigPath { get { return Path.Combine(appDir, "launcher.json"); } }

        string DefaultLogDir()
        {
            string candidate = Path.Combine(appDir, "logs");
            try { Directory.CreateDirectory(candidate); return candidate; }
            catch { return Path.Combine(stateDir, "logs"); }
        }

        string ExpandTokens(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string s = System.Text.RegularExpressions.Regex.Replace(
                raw, "\\{ROOT\\}", appDir.Replace("$", "$$"),
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return Environment.ExpandEnvironmentVariables(s);
        }

        string ExpandPath(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            string expanded = ExpandTokens(raw.Trim());
            if (!Path.IsPathRooted(expanded))
            {
                try { return Path.GetFullPath(Path.Combine(appDir, expanded)); }
                catch { return expanded; }
            }
            return expanded;
        }

        string ExpandArgs(string raw)
        {
            return ExpandTokens(raw);
        }

        string FindTemplatePath()
        {
            string p1 = Path.Combine(appDir, "launcher.example.json");
            if (File.Exists(p1)) return p1;
            string parent = Path.GetDirectoryName(appDir);
            if (!string.IsNullOrEmpty(parent))
            {
                string p2 = Path.Combine(parent, "configs", "launcher.example.json");
                if (File.Exists(p2)) return p2;
            }
            return null;
        }

        bool EnsureConfigFile()
        {
            if (File.Exists(ConfigPath)) return true;
            string tpl = FindTemplatePath();
            if (tpl != null)
            {
                try
                {
                    File.Copy(tpl, ConfigPath, false);
                    configCreatedFromTemplate = true;
                    return true;
                }
                catch { }
            }
            try
            {
                string starter = "{\r\n  \"port\": 8080,\r\n  \"defaultDir\": \"%USERPROFILE%\",\r\n  \"logDir\": \"logs\",\r\n  \"models\": []\r\n}\r\n";
                File.WriteAllText(ConfigPath, starter, new UTF8Encoding(false));
                configCreatedFromTemplate = true;
                return true;
            }
            catch { return false; }
        }

        void LoadConfig(bool allowTemplateCopy)
        {
            models.Clear();
            port = 8080;
            defaultDir = "";
            logDir = DefaultLogDir();
            configMissing = false;

            string path = ConfigPath;
            if (!File.Exists(path) && allowTemplateCopy) EnsureConfigFile();
            if (!File.Exists(path))
            {
                configMissing = true;
                return;
            }

            try
            {
                var js = new JavaScriptSerializer();
                var root = js.Deserialize<Dictionary<string, object>>(File.ReadAllText(path, Encoding.UTF8));
                if (root == null) return;
                if (root.ContainsKey("port") && root["port"] != null) port = Convert.ToInt32(root["port"]);
                if (root.ContainsKey("defaultDir") && root["defaultDir"] != null) defaultDir = ExpandPath(Convert.ToString(root["defaultDir"]));
                if (root.ContainsKey("logDir") && root["logDir"] != null)
                {
                    string ld = ExpandPath(Convert.ToString(root["logDir"]));
                    if (ld.Length > 0) logDir = ld;
                }
                if (root.ContainsKey("models") && root["models"] is ArrayList)
                {
                    foreach (object o in (ArrayList)root["models"])
                    {
                        var d = o as IDictionary;
                        if (d == null) continue;
                        var m = new ModelDef();
                        m.Name = S(d, "name"); m.Model = S(d, "model"); m.Id = S(d, "id"); m.Engine = S(d, "engine"); m.Context = S(d, "context");
                        if (m.Model.Length == 0) m.Model = m.Name;
                        m.Note = S(d, "note");
                        m.Exe = ExpandPath(S(d, "exe"));
                        m.Args = ExpandArgs(S(d, "args"));
                        m.Cwd = ExpandPath(S(d, "cwd"));
                        string rt = S(d, "readyTimeout");
                        int parsed;
                        m.ReadyTimeout = (rt.Length > 0 && int.TryParse(rt, out parsed) && parsed > 0) ? parsed : 300;
                        models.Add(m);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(T("读不了模型清单：\n", "Failed to read launcher.json:\n") + path + "\n\n" + ex.Message, Program.Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void PopulateModelSelectors(string preferredId)
        {
            if (cmbModel == null || cmbEngine == null || cmbContext == null) return;
            updatingChoices = true;
            cmbModel.Items.Clear();
            cmbEngine.Items.Clear();
            cmbContext.Items.Clear();
            foreach (string name in DistinctValues(delegate(ModelDef m) { return m.Model; })) cmbModel.Items.Add(name);
            var target = !string.IsNullOrEmpty(preferredId) ? ModelById(preferredId) : null;
            if (target == null && models.Count > 0) target = models[0];
            if (target != null)
            {
                cmbModel.SelectedItem = target.Model;
                updatingChoices = false;
                UpdateEngineChoices(target.Engine);
                UpdateContextChoices(target.Context);
            }
            else
            {
                updatingChoices = false;
                RefreshUi();
            }
        }

        void EditConfig()
        {
            if (!EnsureConfigFile())
            {
                MessageBox.Show(this, T("无法创建配置文件：\n", "Cannot create config file:\n") + ConfigPath, Program.Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            try { Process.Start("notepad.exe", "\"" + ConfigPath + "\""); }
            catch (Exception ex) { MessageBox.Show(this, T("打不开配置文件：\n", "Cannot open config file:\n") + ex.Message, Program.Title, MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        void ReloadConfig() { ReloadConfig(null, true); }

        void ReloadConfig(string selectId, bool showFeedback)
        {
            var prev = SelectedModel();
            string targetId = !string.IsNullOrEmpty(selectId) ? selectId : (prev != null ? prev.Id : "");
            configCreatedFromTemplate = false;
            LoadConfig(false);
            PopulateModelSelectors(targetId);
            if (showFeedback && btnReloadConfig != null)
            {
                btnReloadConfig.Text = T("已重载", "Reloaded");
                var t = new System.Windows.Forms.Timer();
                t.Interval = 1200;
                t.Tick += delegate { btnReloadConfig.Text = T("重载", "Reload"); t.Stop(); t.Dispose(); };
                t.Start();
            }
        }

        string ToPortablePath(string fullPath)
        {
            if (string.IsNullOrWhiteSpace(fullPath)) return "";
            try
            {
                string root = Path.GetFullPath(appDir).TrimEnd('\\');
                string full = Path.GetFullPath(fullPath.Trim());
                if (string.Equals(full, root, StringComparison.OrdinalIgnoreCase)) return "{ROOT}";
                if (full.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase))
                    return "{ROOT}" + full.Substring(root.Length);
                return full;
            }
            catch { return fullPath; }
        }

        static string FormatJson(string json)
        {
            var sb = new StringBuilder();
            int indent = 0;
            bool inStr = false, esc = false;
            for (int i = 0; i < json.Length; i++)
            {
                char ch = json[i];
                if (inStr)
                {
                    sb.Append(ch);
                    if (esc) esc = false;
                    else if (ch == '\\') esc = true;
                    else if (ch == '"') inStr = false;
                    continue;
                }
                if (ch == '"') { inStr = true; sb.Append(ch); }
                else if (ch == '{' || ch == '[')
                {
                    sb.Append(ch);
                    if (i + 1 < json.Length && json[i + 1] != '}' && json[i + 1] != ']')
                    {
                        sb.Append("\r\n"); indent++; sb.Append(' ', indent * 2);
                    }
                }
                else if (ch == '}' || ch == ']')
                {
                    if (i > 0 && json[i - 1] != '{' && json[i - 1] != '[')
                    {
                        sb.Append("\r\n"); indent = Math.Max(0, indent - 1); sb.Append(' ', indent * 2);
                    }
                    sb.Append(ch);
                }
                else if (ch == ',')
                {
                    sb.Append(",\r\n"); sb.Append(' ', indent * 2);
                }
                else if (ch == ':') sb.Append(": ");
                else if (!char.IsWhiteSpace(ch)) sb.Append(ch);
            }
            sb.Append("\r\n");
            return sb.ToString();
        }

        void OpenAddModelDialog()
        {
            if (!EnsureConfigFile())
            {
                MessageBox.Show(this, T("无法创建配置文件：\n", "Cannot create config file:\n") + ConfigPath, Program.Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            using (var dlg = new AddModelDialog(appDir, port, darkTheme, useEnglish, Bg, Card, Line, Ink, Muted, Clay, ButtonAccent, models))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.CreatedEntry != null)
                {
                    try
                    {
                        var js = new JavaScriptSerializer();
                        Dictionary<string, object> root = null;
                        if (File.Exists(ConfigPath))
                            root = js.Deserialize<Dictionary<string, object>>(File.ReadAllText(ConfigPath, Encoding.UTF8));
                        if (root == null) root = new Dictionary<string, object>();
                        if (!root.ContainsKey("port")) root["port"] = port;
                        if (!root.ContainsKey("defaultDir")) root["defaultDir"] = "%USERPROFILE%\\Projects";
                        if (!root.ContainsKey("logDir")) root["logDir"] = "{ROOT}\\logs";
                        var list = root.ContainsKey("models") && root["models"] is ArrayList ? (ArrayList)root["models"] : new ArrayList();
                        list.Add(dlg.CreatedEntry);
                        root["models"] = list;
                        File.WriteAllText(ConfigPath, FormatJson(js.Serialize(root)), new UTF8Encoding(false));
                        ReloadConfig(Convert.ToString(dlg.CreatedEntry["id"]), false);
                        SaveState();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, T("写入 launcher.json 失败：\n", "Failed to write launcher.json:\n") + ex.Message, Program.Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        string StatePath { get { return Path.Combine(stateDir, "state.json"); } }

        void LoadState()
        {
            try
            {
                if (File.Exists(StatePath))
                    state = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(StatePath, Encoding.UTF8)) ?? new Dictionary<string, object>();
            }
            catch { state = new Dictionary<string, object>(); }
            object v;
            if (state.TryGetValue("launchPid", out v)) launchPid = Convert.ToInt32(v);
            if (state.TryGetValue("launchStart", out v)) launchStart = new DateTime(Convert.ToInt64(v));
            if (state.TryGetValue("launchModelId", out v)) launchModelId = Convert.ToString(v);
            if (state.TryGetValue("launchLog", out v)) launchLog = Convert.ToString(v);
            if (state.TryGetValue("darkTheme", out v)) bool.TryParse(Convert.ToString(v), out darkTheme);
            if (state.TryGetValue("lang", out v) && v != null)
            {
                string ls = Convert.ToString(v).Trim().ToLowerInvariant();
                if (ls == "en") useEnglish = true;
                else if (ls == "zh") useEnglish = false;
                else useEnglish = !IsSystemChinese();
            }
            else
            {
                useEnglish = !IsSystemChinese();
            }
            if (launchPid != 0 && !LaunchAlive()) { launchPid = 0; }
            launchReady = true; // 上次留在后台的服务视为已就绪过
            failureShown = true; // 上次的失败不再弹窗
        }

        void SaveState()
        {
            try
            {
                Directory.CreateDirectory(stateDir);
                state["launchPid"] = launchPid;
                state["launchStart"] = launchStart.Ticks;
                state["launchModelId"] = launchModelId ?? "";
                state["launchLog"] = launchLog ?? "";
                state["darkTheme"] = darkTheme;
                state["lang"] = useEnglish ? "en" : "zh";
                state["recentDirs"] = RecentDirs();
                state["lastModel"] = SelectedModel() != null ? SelectedModel().Id : "";
                File.WriteAllText(StatePath, new JavaScriptSerializer().Serialize(state), Encoding.UTF8);
            }
            catch { }
        }

        List<string> RecentDirs()
        {
            var list = new List<string>();
            if (cmbDir != null)
            {
                string cur = cmbDir.Text.Trim();
                if (cur.Length > 0) list.Add(cur);
                foreach (object o in cmbDir.Items)
                {
                    string s = Convert.ToString(o);
                    if (s.Length > 0 && !list.Exists(x => string.Equals(x, s, StringComparison.OrdinalIgnoreCase))) list.Add(s);
                    if (list.Count >= 10) break;
                }
            }
            else
            {
                object v;
                if (state.TryGetValue("recentDirs", out v) && v is ArrayList)
                    foreach (object o in (ArrayList)v) list.Add(Convert.ToString(o));
            }
            return list;
        }

        // ================= 界面 =================
        Label MakeLabel(string text, int x, int y, int w, int h, float size, FontStyle style, Color color)
        {
            var l = new Label();
            l.Text = text; l.Location = new Point(x, y); l.Size = new Size(w, h);
            l.UseMnemonic = false;
            l.Font = new Font("Microsoft YaHei UI", size, style); l.ForeColor = color; l.BackColor = Color.Transparent;
            Controls.Add(l);
            return l;
        }

        Button MakeButton(string text, int x, int y, int w, bool primary)
        {
            var b = new Button();
            b.Text = text; b.Location = new Point(x, y); b.Size = new Size(w, 34);
            b.Font = new Font("Microsoft YaHei UI", 9.5f, primary ? FontStyle.Bold : FontStyle.Regular);
            b.FlatStyle = FlatStyle.Flat; b.Cursor = Cursors.Hand;
            b.FlatAppearance.BorderColor = primary ? ButtonAccent : Line;
            b.BackColor = primary ? ButtonAccent : Card; b.ForeColor = Ink;
            b.UseVisualStyleBackColor = false;
            b.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(237, 154, 119) : Color.FromArgb(237, 233, 227);
            b.FlatAppearance.MouseDownBackColor = primary ? Color.FromArgb(211, 114, 77) : Color.FromArgb(228, 222, 214);
            b.Paint += delegate(object s, PaintEventArgs e)
            {
                var btn = (Button)s;
                if (btn.Enabled) return;
                using (var bg = new SolidBrush(btn.BackColor)) e.Graphics.FillRectangle(bg, btn.ClientRectangle);
                if (btn.FlatAppearance.BorderSize > 0)
                    using (var pen = new Pen(btn.FlatAppearance.BorderColor, btn.FlatAppearance.BorderSize))
                        e.Graphics.DrawRectangle(pen, 0, 0, btn.Width - 1, btn.Height - 1);
                TextRenderer.DrawText(e.Graphics, btn.Text, btn.Font, btn.ClientRectangle, btn.ForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            };
            Controls.Add(b);
            return b;
        }

        ThemedComboBox MakeSelector(string label, int x, int y, int width, out Label lbl)
        {
            lbl = MakeLabel(label, x, y, width, 18, 9f, FontStyle.Regular, Muted);
            var box = new ThemedComboBox();
            box.Location = new Point(x, y + 22); box.Size = new Size(width, 30);
            box.Font = new Font("Microsoft YaHei UI", 9.5f);
            box.ItemHeight = 22;
            box.DropDownStyle = ComboBoxStyle.DropDownList;
            box.BackColor = Card; box.ForeColor = Ink;
            Controls.Add(box);
            return box;
        }

        List<string> DistinctValues(Func<ModelDef, string> selector)
        {
            var values = new List<string>();
            foreach (var m in models)
            {
                string value = selector(m);
                if (value.Length > 0 && !values.Contains(value)) values.Add(value);
            }
            return values;
        }

        void UpdateEngineChoices() { UpdateEngineChoices(null); }

        void UpdateEngineChoices(string preferred)
        {
            if (cmbModel == null || cmbEngine == null) return;
            updatingChoices = true;
            string model = Convert.ToString(cmbModel.SelectedItem);
            cmbEngine.Items.Clear(); cmbContext.Items.Clear();
            foreach (string engine in DistinctValues(delegate(ModelDef m) { return m.Model == model ? m.Engine : ""; })) cmbEngine.Items.Add(engine);
            int index = preferred != null ? cmbEngine.Items.IndexOf(preferred) : -1;
            cmbEngine.SelectedIndex = index >= 0 ? index : (cmbEngine.Items.Count > 0 ? 0 : -1);
            updatingChoices = false;
            UpdateContextChoices(null);
        }

        void UpdateContextChoices() { UpdateContextChoices(null); }

        void UpdateContextChoices(string preferred)
        {
            if (cmbContext == null) return;
            updatingChoices = true;
            string model = Convert.ToString(cmbModel.SelectedItem);
            string engine = Convert.ToString(cmbEngine.SelectedItem);
            cmbContext.Items.Clear();
            foreach (string context in DistinctValues(delegate(ModelDef m) { return m.Model == model && m.Engine == engine ? m.Context : ""; })) cmbContext.Items.Add(context);
            int index = preferred != null ? cmbContext.Items.IndexOf(preferred) : -1;
            cmbContext.SelectedIndex = index >= 0 ? index : (cmbContext.Items.Count > 0 ? 0 : -1);
            updatingChoices = false;
            RefreshUi();
        }

        void BuildUi()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = Program.Title;
            BackColor = Bg;
            Font = new Font("Microsoft YaHei UI", 9f);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            const int L = 26, W = 600;
            int y = 18;
            MakeLabel("LOCAL MODEL WORKBENCH  ·  v" + Program.Version, L, y, 300, 18, 8.5f, FontStyle.Bold, Clay);
            lblMainTitle = MakeLabel("", L, y + 20, 300, 32, 14.5f, FontStyle.Bold, Ink);
            btnLang = MakeButton("EN", L + W - 294, y + 22, 46, false);
            btnLang.Size = new Size(46, 28);
            btnLang.Font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold);
            btnLang.Click += delegate { ToggleLanguage(); };
            btnUpdate = MakeButton("", L + W - 242, y + 22, 78, false);
            btnUpdate.Size = new Size(78, 28);
            btnUpdate.Font = new Font("Microsoft YaHei UI", 8.5f);
            btnUpdate.Click += delegate { CheckForUpdates(); };
            btnTheme = MakeButton("", L + W - 158, y + 22, 78, false);
            btnTheme.Size = new Size(78, 28);
            btnTheme.Font = new Font("Microsoft YaHei UI", 8.5f);
            btnTheme.Click += delegate { ToggleTheme(); };
            btnCopyApi = MakeButton("", L + W - 74, y + 22, 74, false);
            btnCopyApi.Size = new Size(74, 28);
            btnCopyApi.Font = new Font("Microsoft YaHei UI", 8.5f);
            btnCopyApi.Click += delegate { CopyApiAddress(); };
            y += 54;

            // 状态卡片
            var card = new Panel();
            card.Location = new Point(L, y); card.Size = new Size(W, 70); card.BackColor = Card;
            card.Paint += delegate(object s, PaintEventArgs e) { using (var p = new Pen(Line)) e.Graphics.DrawRectangle(p, 0, 0, card.Width - 1, card.Height - 1); };
            Controls.Add(card);
            dot = new Label(); dot.Text = "●"; dot.Font = new Font("Segoe UI", 18f); dot.ForeColor = Grey;
            dot.Location = new Point(14, 16); dot.Size = new Size(32, 36); dot.BackColor = Card; card.Controls.Add(dot);
            statusText = new Label(); statusText.Font = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold); statusText.ForeColor = Ink;
            statusText.Location = new Point(50, 11); statusText.Size = new Size(W - 62, 24); statusText.BackColor = Card; card.Controls.Add(statusText);
            statusSub = new Label(); statusSub.Font = new Font("Microsoft YaHei UI", 9f); statusSub.ForeColor = Muted;
            statusSub.Location = new Point(51, 39); statusSub.Size = new Size(W - 62, 20); statusSub.BackColor = Card; card.Controls.Add(statusSub);
            y += 88;

            // 依次选择模型、推理引擎和上下文，组合映射回清单中的真实启动配置。
            lblConfigTitle = MakeLabel("", L, y, 240, 24, 12f, FontStyle.Bold, Ink);
            btnAddModel = MakeButton("", L + W - 270, y - 2, 106, false);
            btnAddModel.Size = new Size(106, 26);
            btnAddModel.Font = new Font("Microsoft YaHei UI", 8.5f);
            btnAddModel.Click += delegate { OpenAddModelDialog(); };
            btnEditConfig = MakeButton("", L + W - 158, y - 2, 88, false);
            btnEditConfig.Size = new Size(88, 26);
            btnEditConfig.Font = new Font("Microsoft YaHei UI", 8.5f);
            btnEditConfig.Click += delegate { EditConfig(); };
            btnReloadConfig = MakeButton("", L + W - 64, y - 2, 64, false);
            btnReloadConfig.Size = new Size(64, 26);
            btnReloadConfig.Font = new Font("Microsoft YaHei UI", 8.5f);
            btnReloadConfig.Click += delegate { ReloadConfig(); };
            y += 32;
            int col = (W - 24) / 3;
            cmbModel = MakeSelector("", L, y, col, out lblModel);
            cmbEngine = MakeSelector("", L + col + 12, y, col, out lblEngine);
            cmbContext = MakeSelector("", L + 2 * (col + 12), y, col, out lblContext);
            cmbModel.SelectedIndexChanged += delegate { if (!updatingChoices) UpdateEngineChoices(); };
            cmbEngine.SelectedIndexChanged += delegate { if (!updatingChoices) UpdateContextChoices(); };
            cmbContext.SelectedIndexChanged += delegate { if (!updatingChoices) RefreshUi(); };
            object lastModel; state.TryGetValue("lastModel", out lastModel);
            PopulateModelSelectors(lastModel != null ? Convert.ToString(lastModel) : "");
            y += 58;

            var detail = new Panel();
            detail.Location = new Point(L, y); detail.Size = new Size(W, 76); detail.BackColor = Card;
            detail.Paint += delegate(object s, PaintEventArgs e) { using (var p = new Pen(Line)) e.Graphics.DrawRectangle(p, 0, 0, detail.Width - 1, detail.Height - 1); };
            Controls.Add(detail);
            modelBadge = new Label(); modelBadge.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold); modelBadge.ForeColor = Clay;
            modelBadge.Location = new Point(14, 10); modelBadge.Size = new Size(W - 28, 20); modelBadge.BackColor = Card; detail.Controls.Add(modelBadge);
            modelNote = new Label(); modelNote.Font = new Font("Microsoft YaHei UI", 9f); modelNote.ForeColor = Muted;
            modelNote.Location = new Point(14, 34); modelNote.Size = new Size(W - 28, 34); modelNote.BackColor = Card; modelNote.AutoEllipsis = true; detail.Controls.Add(modelNote);
            y += 88;

            btnStart = MakeButton("", L, y + 2, 158, true);
            btnStop = MakeButton("", L + 170, y + 2, 114, false);
            btnWeb = MakeButton("", L + 296, y + 2, 114, false);
            btnStart.Click += delegate { StartSelected(); };
            btnStop.Click += delegate { StopServer(true); };
            btnWeb.Click += delegate { OpenUrl("http://127.0.0.1:" + port + "/"); };
            y += 56;

            // 编程工具
            lblWorkspace = MakeLabel("", L, y, 280, 22, 11f, FontStyle.Bold, Ink);
            lblWorkspaceSub = MakeLabel("", L + 280, y + 2, W - 280, 20, 9f, FontStyle.Regular, Muted);
            lblWorkspaceSub.TextAlign = ContentAlignment.MiddleRight;
            y += 30;
            cmbDir = new ThemedComboBox();
            cmbDir.Location = new Point(L, y + 4); cmbDir.Size = new Size(W - 92, 28); cmbDir.Font = new Font("Microsoft YaHei UI", 9.5f);
            cmbDir.ItemHeight = 22;
            cmbDir.DropDownStyle = ComboBoxStyle.DropDown;
            foreach (string d in RecentDirs()) cmbDir.Items.Add(d);
            if (defaultDir.Length > 0 && Directory.Exists(defaultDir))
            {
                // 默认目录放在下拉列表第一项，最近用过的目录排在后面
                for (int i = cmbDir.Items.Count - 1; i >= 0; i--)
                    if (string.Equals(Convert.ToString(cmbDir.Items[i]).TrimEnd('\\'), defaultDir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) cmbDir.Items.RemoveAt(i);
                cmbDir.Items.Insert(0, defaultDir);
                cmbDir.Text = defaultDir;
            }
            else
                cmbDir.Text = cmbDir.Items.Count > 0 ? Convert.ToString(cmbDir.Items[0]) : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            Controls.Add(cmbDir);
            btnBrowse = MakeButton("", L + W - 84, y + 1, 84, false);
            btnBrowse.Click += delegate { BrowseDir(); };
            y += 44;
            cmbAgent = new ThemedComboBox();
            cmbAgent.Location = new Point(L, y + 2); cmbAgent.Size = new Size(W - 172, 32);
            cmbAgent.Font = new Font("Microsoft YaHei UI", 9.5f);
            cmbAgent.ItemHeight = 24;
            cmbAgent.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbAgent.BackColor = Card; cmbAgent.ForeColor = Ink;
            cmbAgent.Items.Add("OpenCode"); cmbAgent.Items.Add("pi"); cmbAgent.Items.Add("DeepSeek Harness (dsh)");
            cmbAgent.SelectedIndex = 0;
            Controls.Add(cmbAgent);
            btnOpenAgent = MakeButton("", L + W - 154, y, 154, true);
            btnOpenAgent.Click += delegate
            {
                if (cmbAgent.SelectedIndex == 0) OpenTool("opencode");
                else if (cmbAgent.SelectedIndex == 1) OpenTool("pi");
                else if (cmbAgent.SelectedIndex == 2) OpenTool("dsh");
            };
            y += 54;

            // 日志
            lblLog = MakeLabel("", L, y, 160, 22, 11f, FontStyle.Bold, Ink);
            btnCopyDiag = new Button();
            btnCopyDiag.Text = ""; btnCopyDiag.FlatStyle = FlatStyle.Flat; btnCopyDiag.FlatAppearance.BorderSize = 0;
            btnCopyDiag.ForeColor = Clay; btnCopyDiag.BackColor = Bg; btnCopyDiag.Font = new Font("Microsoft YaHei UI", 9f);
            btnCopyDiag.Location = new Point(L + W - 252, y - 3); btnCopyDiag.Size = new Size(136, 26); btnCopyDiag.TextAlign = ContentAlignment.MiddleRight;
            btnCopyDiag.Cursor = Cursors.Hand;
            btnCopyDiag.Click += delegate { CopyDiagnostics(); };
            Controls.Add(btnCopyDiag);
            btnLogDir = new Button();
            btnLogDir.Text = ""; btnLogDir.FlatStyle = FlatStyle.Flat; btnLogDir.FlatAppearance.BorderSize = 0;
            btnLogDir.ForeColor = Clay; btnLogDir.BackColor = Bg; btnLogDir.Font = new Font("Microsoft YaHei UI", 9f);
            btnLogDir.Location = new Point(L + W - 110, y - 3); btnLogDir.Size = new Size(110, 26); btnLogDir.TextAlign = ContentAlignment.MiddleRight;
            btnLogDir.Cursor = Cursors.Hand;
            btnLogDir.Click += delegate
            {
                if (!string.IsNullOrEmpty(launchLog) && File.Exists(launchLog)) Process.Start("notepad.exe", "\"" + launchLog + "\"");
                else { try { Directory.CreateDirectory(logDir); } catch { } OpenUrl(logDir); }
            };
            Controls.Add(btnLogDir);
            y += 26;
            logPanel = new Panel();
            logPanel.Location = new Point(L, y); logPanel.Size = new Size(W, 150); logPanel.BackColor = Color.FromArgb(251, 250, 248);
            logPanel.Paint += delegate(object s, PaintEventArgs e) { using (var p = new Pen(Line)) e.Graphics.DrawRectangle(p, 0, 0, logPanel.Width - 1, logPanel.Height - 1); };
            Controls.Add(logPanel);
            txtLog = new RichTextBox();
            txtLog.Multiline = true; txtLog.ReadOnly = true; txtLog.ScrollBars = RichTextBoxScrollBars.Vertical; txtLog.WordWrap = true;
            txtLog.DetectUrls = false;
            txtLog.Font = new Font("Consolas", 8.5f); txtLog.BackColor = logPanel.BackColor; txtLog.ForeColor = Color.FromArgb(65, 59, 54); txtLog.BorderStyle = BorderStyle.None;
            txtLog.Location = new Point(8, 6); txtLog.Size = new Size(W - 16, 138);
            logPanel.Controls.Add(txtLog);
            y += 150 + 20;

            ClientSize = new Size(L * 2 + W, y);
            Shown += delegate { ActiveControl = btnStart; cmbDir.SelectionLength = 0; };
            ResumeLayout(false);
            PerformLayout();
            ApplyTheme();
            ApplyLanguage();
        }

        void ToggleLanguage()
        {
            useEnglish = !useEnglish;
            SaveState();
            ApplyLanguage();
        }

        void ApplyLanguage()
        {
            if (lblMainTitle == null) return;
            lblMainTitle.Text = T("FreeModel · 本地模型启动器", "FreeModel Workbench");
            if (btnLang != null) btnLang.Text = T("EN", "中文");
            if (btnUpdate != null && !checkingUpdate) btnUpdate.Text = T("检查更新", "Update");
            if (btnTheme != null) btnTheme.Text = darkTheme ? T("浅色模式", "Light") : T("深色模式", "Dark");
            if (btnCopyApi != null) btnCopyApi.Text = T("复制 API", "Copy API");
            if (lblConfigTitle != null) lblConfigTitle.Text = T("选择运行配置", "Model Configuration");
            if (btnAddModel != null) btnAddModel.Text = T("+ 添加模型", "+ Add Model");
            if (btnEditConfig != null) btnEditConfig.Text = T("编辑配置", "Edit Config");
            if (btnReloadConfig != null) btnReloadConfig.Text = T("重载", "Reload");
            if (lblModel != null) lblModel.Text = T("模型", "Model");
            if (lblEngine != null) lblEngine.Text = T("推理引擎", "Engine");
            if (lblContext != null) lblContext.Text = T("上下文", "Context");
            if (btnStop != null) btnStop.Text = T("停止模型", "Stop Model");
            if (btnWeb != null) btnWeb.Text = T("网页聊天", "Web Chat");
            if (lblWorkspace != null) lblWorkspace.Text = T("连接到工作区", "Workspace & Coding Agents");
            if (lblWorkspaceSub != null) lblWorkspaceSub.Text = T("把本地模型交给你的代码工具", "Launch your coding tool with local model");
            if (btnBrowse != null) btnBrowse.Text = T("选择…", "Browse…");
            if (btnOpenAgent != null) btnOpenAgent.Text = T("打开工具", "Launch Tool");
            if (lblLog != null) lblLog.Text = T("运行日志", "Server Logs");
            if (btnCopyDiag != null) btnCopyDiag.Text = T("复制诊断给 AI", "Copy Diagnostics");
            if (btnLogDir != null) btnLogDir.Text = T("打开日志文件", "Open Log File");
            RefreshUi();
        }

        void ToggleTheme()
        {
            darkTheme = !darkTheme;
            SaveState();
            ApplyTheme();
        }

        void ApplyTheme()
        {
            Color oldBg = Bg, oldCard = Card, oldLine = Line, oldInk = Ink, oldMuted = Muted;
            Color oldAccent = Clay, oldButtonAccent = ButtonAccent, oldGreen = Green, oldAmber = Amber, oldRed = Red, oldGrey = Grey;
            if (darkTheme)
            {
                // 冷石板灰 + 科技蓝（Cursor / Linear / VS Code Dark 风格）
                Bg = Color.FromArgb(19, 22, 28); Card = Color.FromArgb(27, 31, 39);
                Line = Color.FromArgb(43, 49, 62); Ink = Color.FromArgb(230, 237, 247);
                Muted = Color.FromArgb(139, 150, 168); Clay = Color.FromArgb(96, 165, 250); ButtonAccent = Color.FromArgb(47, 111, 235);
                Green = Color.FromArgb(52, 211, 153); Amber = Color.FromArgb(251, 191, 36);
                Red = Color.FromArgb(248, 113, 113); Grey = Color.FromArgb(100, 116, 139);
            }
            else
            {
                Bg = Color.FromArgb(246, 245, 242); Card = Color.White;
                Line = Color.FromArgb(224, 220, 214); Ink = Color.FromArgb(43, 40, 37);
                Muted = Color.FromArgb(112, 105, 98); Clay = Color.FromArgb(181, 76, 43); ButtonAccent = Color.FromArgb(229, 137, 101);
                Green = Color.FromArgb(38, 132, 82); Amber = Color.FromArgb(166, 106, 34);
                Red = Color.FromArgb(190, 67, 65); Grey = Color.FromArgb(153, 147, 139);
            }
            BackColor = Bg;
            ApplyThemeToControls(Controls, oldBg, oldCard, oldLine, oldInk, oldMuted, oldAccent, oldButtonAccent, oldGreen, oldAmber, oldRed, oldGrey);
            if (btnTheme != null) btnTheme.Text = darkTheme ? T("浅色模式", "Light") : T("深色模式", "Dark");
            if (txtLog != null)
            {
                Color logBg = darkTheme ? Color.FromArgb(15, 18, 24) : Color.FromArgb(251, 250, 248);
                txtLog.BackColor = logBg;
                txtLog.ForeColor = darkTheme ? Color.FromArgb(203, 213, 225) : Color.FromArgb(65, 59, 54);
                if (logPanel != null) logPanel.BackColor = logBg;
            }
            ApplyNativeWindowTheme();
            RefreshUi();
            Invalidate(true);
        }

        void ApplyThemeToControls(Control.ControlCollection controls, Color oldBg, Color oldCard, Color oldLine, Color oldInk,
            Color oldMuted, Color oldAccent, Color oldButtonAccent, Color oldGreen, Color oldAmber, Color oldRed, Color oldGrey)
        {
            foreach (Control c in controls)
            {
                if (c.BackColor == oldBg) c.BackColor = Bg;
                else if (c.BackColor == oldCard) c.BackColor = Card;
                if (c.ForeColor == oldInk) c.ForeColor = Ink;
                else if (c.ForeColor == oldMuted) c.ForeColor = Muted;
                else if (c.ForeColor == oldAccent) c.ForeColor = Clay;
                else if (c.ForeColor == oldGreen) c.ForeColor = Green;
                else if (c.ForeColor == oldAmber) c.ForeColor = Amber;
                else if (c.ForeColor == oldRed) c.ForeColor = Red;
                else if (c.ForeColor == oldGrey) c.ForeColor = Grey;
                var button = c as Button;
                if (button != null)
                {
                    bool isPrimary = button == btnStart || button == btnOpenAgent;
                    button.FlatAppearance.BorderColor = isPrimary ? ButtonAccent : Line;
                    button.FlatAppearance.MouseOverBackColor = isPrimary
                        ? (darkTheme ? Color.FromArgb(59, 130, 246) : Color.FromArgb(237, 154, 119))
                        : (darkTheme ? Color.FromArgb(36, 42, 54) : Color.FromArgb(237, 233, 227));
                    button.FlatAppearance.MouseDownBackColor = isPrimary
                        ? (darkTheme ? Color.FromArgb(37, 99, 235) : Color.FromArgb(211, 114, 77))
                        : (darkTheme ? Color.FromArgb(44, 51, 66) : Color.FromArgb(228, 222, 214));
                    if (isPrimary)
                    {
                        button.BackColor = ButtonAccent;
                        button.ForeColor = darkTheme ? Color.White : Ink;
                    }
                    else if (button != btnLogDir && button != btnCopyDiag)
                    {
                        button.BackColor = Card;
                        button.ForeColor = Ink;
                    }
                }
                var panel = c as Panel;
                if (panel != null && panel != logPanel && panel.BackColor != Bg) panel.BackColor = Card;
                var combo = c as ThemedComboBox;
                if (combo != null)
                {
                    combo.BackColor = Card;
                    combo.ForeColor = Ink;
                    combo.BorderColor = Line;
                    combo.ArrowColor = Muted;
                    combo.HoverBackColor = darkTheme ? Color.FromArgb(43, 56, 82) : Color.FromArgb(237, 233, 227);
                    combo.HoverForeColor = darkTheme ? Color.White : Ink;
                    combo.Invalidate();
                }
                ApplyThemeToControls(c.Controls, oldBg, oldCard, oldLine, oldInk, oldMuted, oldAccent, oldButtonAccent, oldGreen, oldAmber, oldRed, oldGrey);
            }
        }

        void CopyApiAddress()
        {
            try
            {
                Clipboard.SetText("http://127.0.0.1:" + port + "/v1");
                btnCopyApi.Text = T("已复制", "Copied");
                var t = new System.Windows.Forms.Timer();
                t.Interval = 1200;
                t.Tick += delegate { btnCopyApi.Text = T("复制 API", "Copy API"); t.Stop(); t.Dispose(); };
                t.Start();
            }
            catch { }
        }

        string FormatResources()
        {
            var sb = new StringBuilder();
            if (vramTotal > 0) sb.AppendFormat(T("显存 {0:0.0} / {1:0.0} GB", "VRAM {0:0.0} / {1:0.0} GB"), vramUsed, vramTotal);
            if (ramTotal > 0)
            {
                if (sb.Length > 0) sb.Append("    ");
                sb.AppendFormat(T("内存 {0:0.0} / {1:0.0} GB", "RAM {0:0.0} / {1:0.0} GB"), ramUsed, ramTotal);
            }
            return sb.ToString();
        }

        void CopyDiagnostics()
        {
            try
            {
                var sel = SelectedModel();
                var sb = new StringBuilder();
                sb.AppendLine(T("### FreeModel 诊断信息", "### FreeModel Diagnostics"));
                sb.AppendLine(T("- 版本：v", "- Version: v") + Program.Version);
                sb.AppendLine(T("- 系统：", "- OS: ") + Environment.OSVersion);
                sb.AppendLine(T("- 端口：", "- Port: ") + port + T("（当前状态：", " (Status: ") + current + (portBusyInfo.Length > 0 ? T("，占用进程：", ", Owner: ") + portBusyInfo : "") + T("）", ")"));
                string resText = FormatResources();
                if (resText.Length > 0) sb.AppendLine(T("- 资源：", "- Resources: ") + resText);
                if (sel != null)
                {
                    sb.AppendLine(T("- 当前模型：", "- Model: ") + sel.Name + " (`" + sel.Id + "`)");
                    sb.AppendLine(T("- 引擎/上下文：", "- Engine / Context: ") + sel.Engine + " / " + sel.Context);
                    sb.AppendLine("- exe: `" + sel.Exe + "` (" + (File.Exists(sel.Exe) ? T("存在", "exists") : T("不存在", "missing")) + ")");
                    sb.AppendLine("- cwd: `" + sel.Cwd + "` (" + (Directory.Exists(sel.Cwd) ? T("存在", "exists") : T("不存在", "missing")) + ")");
                    sb.AppendLine("- args: `" + sel.Args + "`");
                }
                else
                {
                    sb.AppendLine(T("- 当前模型：未选中 / 无配置", "- Model: None configured"));
                }
                string logSnippet = txtLog != null ? txtLog.Text.Trim() : "";
                if (logSnippet.Length > 0)
                {
                    var lines = logSnippet.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
                    if (lines.Length > 60) logSnippet = string.Join("\r\n", lines, lines.Length - 60, 60);
                    sb.AppendLine();
                    sb.AppendLine("```text");
                    sb.AppendLine(logSnippet);
                    sb.AppendLine("```");
                }
                Clipboard.SetText(sb.ToString());
                btnCopyDiag.Text = T("已复制诊断", "Copied!");
                var t = new System.Windows.Forms.Timer();
                t.Interval = 1500;
                t.Tick += delegate { btnCopyDiag.Text = T("复制诊断给 AI", "Copy Diagnostics"); t.Stop(); t.Dispose(); };
                t.Start();
            }
            catch { }
        }

        static Version ParseSemVer(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag)) return null;
            string s = tag.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase)) s = s.Substring(1);
            int dash = s.IndexOf('-');
            if (dash > 0) s = s.Substring(0, dash);
            Version v;
            return Version.TryParse(s, out v) ? v : null;
        }

        void CheckForUpdates()
        {
            if (checkingUpdate) return;
            checkingUpdate = true;
            btnUpdate.Enabled = false;
            btnUpdate.Text = T("检查中…", "Checking…");
            ThreadPool.QueueUserWorkItem(delegate
            {
                string latestTag = null;
                string err = null;
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)12288 | SecurityProtocolType.Tls;
                    var req = (HttpWebRequest)WebRequest.Create(Program.RepoUrl + "/releases/latest");
                    req.Method = "GET";
                    req.AllowAutoRedirect = false;
                    req.UserAgent = "FreeModel/" + Program.Version;
                    req.Timeout = 8000;
                    req.ReadWriteTimeout = 8000;
                    string envProxy = Environment.GetEnvironmentVariable("HTTPS_PROXY")
                                   ?? Environment.GetEnvironmentVariable("https_proxy")
                                   ?? Environment.GetEnvironmentVariable("HTTP_PROXY")
                                   ?? Environment.GetEnvironmentVariable("http_proxy");
                    if (!string.IsNullOrWhiteSpace(envProxy))
                    {
                        try { req.Proxy = new WebProxy(envProxy.Trim()); } catch { }
                    }
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    {
                        string loc = resp.Headers["Location"] ?? "";
                        int idx = loc.IndexOf("/tag/", StringComparison.OrdinalIgnoreCase);
                        if (idx >= 0) latestTag = loc.Substring(idx + 5).TrimEnd('/');
                    }
                }
                catch (WebException ex)
                {
                    var r = ex.Response as HttpWebResponse;
                    if (r != null)
                    {
                        string loc = r.Headers["Location"] ?? "";
                        int idx = loc.IndexOf("/tag/", StringComparison.OrdinalIgnoreCase);
                        if (idx >= 0) latestTag = loc.Substring(idx + 5).TrimEnd('/');
                        else err = "HTTP " + (int)r.StatusCode;
                        r.Close();
                    }
                    else err = ex.Message;
                }
                catch (Exception ex) { err = ex.Message; }

                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        checkingUpdate = false;
                        btnUpdate.Enabled = true;
                        btnUpdate.Text = T("检查更新", "Update");
                        if (string.IsNullOrEmpty(latestTag))
                        {
                            var r = MessageBox.Show(this,
                                T("暂时无法连接 GitHub 检查更新" + (err != null ? "（" + err + "）" : "") + "。\n要手动打开 Releases 页面查看吗？",
                                  "Unable to reach GitHub for updates" + (err != null ? " (" + err + ")" : "") + ".\nOpen the Releases page in your browser?"),
                                Program.Title, MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                            if (r == DialogResult.Yes) OpenUrl(Program.RepoUrl + "/releases");
                            return;
                        }
                        var curVer = ParseSemVer(Program.Version);
                        var latVer = ParseSemVer(latestTag);
                        if (curVer != null && latVer != null && latVer > curVer)
                        {
                            var r = MessageBox.Show(this,
                                T("发现新版本：" + latestTag + "（当前 v" + Program.Version + "）。\n\n是否打开 GitHub Releases 页面下载？",
                                  "New version available: " + latestTag + " (current: v" + Program.Version + ").\n\nOpen GitHub Releases to download?"),
                                Program.Title, MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                            if (r == DialogResult.Yes) OpenUrl(Program.RepoUrl + "/releases/tag/" + latestTag);
                        }
                        else
                        {
                            MessageBox.Show(this,
                                T("当前已是最新版本（v" + Program.Version + "，远端最新：" + latestTag + "）。",
                                  "You are up to date (v" + Program.Version + ", latest: " + latestTag + ")."),
                                Program.Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }));
                }
                catch { checkingUpdate = false; }
            });
        }

        ModelDef SelectedModel()
        {
            if (cmbModel == null || cmbEngine == null || cmbContext == null) return null;
            string model = Convert.ToString(cmbModel.SelectedItem);
            string engine = Convert.ToString(cmbEngine.SelectedItem);
            string context = Convert.ToString(cmbContext.SelectedItem);
            return models.Find(m => m.Model == model && m.Engine == engine && m.Context == context);
        }

        ModelDef ModelById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return models.Find(m => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase));
        }

        // ================= 轮询 =================
        void Tick()
        {
            if (!checking)
            {
                checking = true;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    int code; string id = ProbeServer(out code);
                    double vu = -1, vt = -1, ru = -1, rt = -1;
                    bool gotRes = false;
                    if ((DateTime.Now - lastResource).TotalSeconds >= 3) { ReadResources(out vu, out vt, out ru, out rt); lastResource = DateTime.Now; gotRes = true; }
                    string busyOwner = null;
                    if (code != 0 && code != 200 && !LaunchAlive())
                    {
                        if ((DateTime.Now - lastPortCheck).TotalSeconds >= 3) { busyOwner = PortOwnerInfo(); lastPortCheck = DateTime.Now; }
                    }
                    else
                    {
                        busyOwner = "";
                    }
                    try { BeginInvoke(new Action(delegate { OnProbe(code, id, gotRes, vu, vt, ru, rt, busyOwner); })); } catch { }
                    checking = false;
                });
            }
            ShowLog();
        }

        // 返回正在服务的模型 ID；code：0 = 端口没开，200 = 就绪，其他 = 端口开着但没就绪
        string ProbeServer(out int code)
        {
            code = 0;
            try
            {
                var req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + port + "/v1/models");
                req.Timeout = 1500; req.ReadWriteTimeout = 1500; req.Proxy = null;
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    code = (int)resp.StatusCode;
                    var root = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(sr.ReadToEnd());
                    var data = root != null && root.ContainsKey("data") ? root["data"] as ArrayList : null;
                    if (data != null && data.Count > 0)
                    {
                        var first = (IDictionary)data[0];
                        var st = first.Contains("status") ? first["status"] as IDictionary : null;
                        string sv = st != null ? S(st, "value") : "";
                        if (sv.Length == 0 || sv == "loaded")
                        {
                            // 若引擎返回了清单里认识的别名（alias_of），优先显示别名对应的条目。
                            foreach (object o in data)
                            {
                                var e = o as IDictionary;
                                if (e != null && e.Contains("alias_of") && ModelById(S(e, "id")) != null) return S(e, "id");
                            }
                            return S(first, "id");
                        }
                    }
                    code = 503;
                }
            }
            catch (WebException ex)
            {
                var r = ex.Response as HttpWebResponse;
                if (r != null) code = (int)r.StatusCode;
                else if (ex.Status != WebExceptionStatus.ConnectFailure && ex.Status != WebExceptionStatus.Timeout && ListeningPid() > 0) code = -1;
                else code = 0;
            }
            catch { code = 0; }
            return null;
        }

        [StructLayout(LayoutKind.Sequential)]
        class MEMSTAT { public uint dwLength = 64; public uint dwMemoryLoad; public ulong total, avail, tpf, apf, tv, av, aev; }
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In, Out] MEMSTAT m);

        void ReadResources(out double vu, out double vt, out double ru, out double rt)
        {
            vu = -1; vt = -1; ru = -1; rt = -1;
            try
            {
                var psi = new ProcessStartInfo("nvidia-smi", "--query-gpu=memory.used,memory.total --format=csv,noheader,nounits");
                psi.UseShellExecute = false; psi.CreateNoWindow = true; psi.RedirectStandardOutput = true;
                using (var p = Process.Start(psi))
                {
                    string o = p.StandardOutput.ReadToEnd(); p.WaitForExit(3000);
                    var parts = o.Trim().Split(',');
                    if (parts.Length >= 2)
                    {
                        vu = double.Parse(parts[0].Trim(), CultureInfo.InvariantCulture) / 1024.0;
                        vt = double.Parse(parts[1].Trim(), CultureInfo.InvariantCulture) / 1024.0;
                    }
                }
            }
            catch { }
            try
            {
                var m = new MEMSTAT();
                if (GlobalMemoryStatusEx(m))
                {
                    ru = (m.total - m.avail) / 1073741824.0;
                    rt = m.total / 1073741824.0;
                }
            }
            catch { }
        }

        bool LaunchAlive()
        {
            if (launchPid == 0) return false;
            try
            {
                var p = Process.GetProcessById(launchPid);
                if (p.HasExited) return false;
                return Math.Abs((p.StartTime - launchStart).TotalSeconds) < 2;
            }
            catch { return false; }
        }

        void OnProbe(int code, string id, bool gotRes, double vu, double vt, double ru, double rt, string busyOwner)
        {
            if (gotRes) { vramUsed = vu; vramTotal = vt; ramUsed = ru; ramTotal = rt; }
            if (busyOwner != null) portBusyInfo = busyOwner;
            bool alive = LaunchAlive();
            servingId = code == 200 ? id : null;

            if (code == 200 && id != null) { current = ServerState.Running; if (alive) launchReady = true; }
            else if (alive) current = ServerState.Starting;
            else if (launchPid != 0 && launchReady)
            {
                // 就绪过、后来退出了（在别处被关掉）：当作已停止
                launchPid = 0; launchReady = false; current = ServerState.Stopped; SaveState();
            }
            else if (launchPid != 0)
            {
                // 我们拉起的进程已经退出，却从没就绪
                current = ServerState.Failed;
                launchPid = 0; SaveState();
                if (!failureShown)
                {
                    failureShown = true;
                    BeginInvoke(new Action(delegate
                    {
                        MessageBox.Show(this,
                            T("模型没能启动，进程已经退出。\n原因见窗口下方的运行日志。", "Model failed to start and exited.\nCheck the server logs below (or click Copy Diagnostics)."),
                            Program.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }));
                }
            }
            else if (code != 0) current = ServerState.PortBusy;
            else if (current != ServerState.Failed) current = ServerState.Stopped;

            // 启动超时
            if (current == ServerState.Starting)
            {
                var m = ModelById(launchModelId);
                int limit = m != null ? m.ReadyTimeout : 300;
                if ((DateTime.Now - launchStart).TotalSeconds > limit)
                {
                    failureShown = true;
                    StopServer(false);
                    current = ServerState.Failed;
                    MessageBox.Show(this,
                        T("等了 " + limit + " 秒模型还没就绪，已经停掉。\n原因见窗口下方的运行日志。", "Model did not become ready within " + limit + "s and was stopped.\nCheck the server logs below."),
                        Program.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            RefreshUi();
        }

        void RefreshUi()
        {
            if (statusText == null || btnStart == null || btnWeb == null) return;
            var sel = SelectedModel();
            if (modelBadge != null)
            {
                if (sel != null)
                {
                    modelBadge.Text = sel.Name + "    ·    " + sel.Engine + "    ·    " + sel.Context;
                    modelNote.Text = configCreatedFromTemplate
                        ? T("已从模板生成 launcher.json，请先点「编辑配置」修改本机路径，再点「重载」。", "Created launcher.json from template. Click 'Edit Config' or '+ Add Model', then click 'Reload'.")
                        : sel.Note;
                }
                else
                {
                    modelBadge.Text = configMissing ? T("未找到 launcher.json", "launcher.json not found") : T("暂无可用模型配置", "No model configured yet");
                    modelNote.Text = T("点击右侧「+ 添加模型」或「编辑配置」填写引擎与模型路径，保存后点击「重载」。", "Click '+ Add Model' or 'Edit Config' to configure your engine and model, then click 'Reload'.");
                }
            }
            string sub = FormatResources();
            switch (current)
            {
                case ServerState.Running:
                    {
                        var m = ModelById(servingId);
                        dot.ForeColor = Green;
                        statusText.Text = T("运行中：", "Running: ") + (m != null ? m.Name + " · " + m.Context : servingId);
                        sub = T("现在可以打开 OpenCode / pi / dsh 了", "Ready for OpenCode / pi / dsh") + (sub.Length > 0 ? "    " + sub : "");
                        break;
                    }
                case ServerState.Starting:
                    {
                        var m = ModelById(launchModelId);
                        int secs = (int)(DateTime.Now - launchStart).TotalSeconds;
                        dot.ForeColor = Amber;
                        statusText.Text = T("正在加载：", "Loading: ") + (m != null ? m.Name : launchModelId) + T("（" + secs + " 秒）", " (" + secs + "s)");
                        sub = T("通常要 15 到 60 秒", "Usually takes 15–60 seconds") + (sub.Length > 0 ? "    " + sub : "");
                        break;
                    }
                case ServerState.Failed:
                    dot.ForeColor = Red; statusText.Text = T("启动失败，看下方日志", "Failed to start — check logs below"); break;
                case ServerState.PortBusy:
                    dot.ForeColor = Amber;
                    statusText.Text = portBusyInfo.Length > 0
                        ? T("端口 " + port + " 被占用：", "Port " + port + " in use by ") + portBusyInfo
                        : T("端口 " + port + " 被占用，但还没有可用的模型", "Port " + port + " is busy (no ready model)");
                    sub = T("可能是别的程序，或模型正在别处加载", "Another process may be using this port") + (sub.Length > 0 ? "    " + sub : "");
                    break;
                default:
                    dot.ForeColor = Grey; statusText.Text = T("模型没有运行", "No model running"); break;
            }
            statusSub.Text = sub;

            bool busy = current == ServerState.Starting;
            bool up = current == ServerState.Running;
            bool sameAsRunning = up && sel != null && string.Equals(sel.Id, servingId, StringComparison.OrdinalIgnoreCase);
            btnStart.Enabled = sel != null && !busy && !sameAsRunning;
            btnStart.Text = up && !sameAsRunning ? T("切换到这个模型", "Switch Model") : T("启动模型", "Start Model");
            btnStart.BackColor = btnStart.Enabled ? ButtonAccent : (darkTheme ? Color.FromArgb(34, 39, 50) : Color.FromArgb(236, 232, 226));
            btnStart.ForeColor = btnStart.Enabled ? (darkTheme ? Color.White : Ink) : (darkTheme ? Grey : Color.FromArgb(136, 129, 122));
            btnStart.FlatAppearance.BorderColor = btnStart.Enabled ? ButtonAccent : Line;
            btnStop.Enabled = up || busy || current == ServerState.PortBusy && LaunchAlive();
            btnWeb.Enabled = up;
            foreach (var b in new[] { btnStop, btnWeb })
            {
                b.ForeColor = b.Enabled ? Ink : (darkTheme ? Color.FromArgb(86, 97, 117) : Grey);
                b.BackColor = b.Enabled ? Card : (darkTheme ? Color.FromArgb(23, 27, 34) : Color.FromArgb(241, 239, 235));
                b.FlatAppearance.BorderColor = b.Enabled ? Line : (darkTheme ? Color.FromArgb(36, 41, 52) : Color.FromArgb(232, 228, 222));
            }
        }

        // 资源管理器的环境变量是登录时的旧值（之后装的 node、git 不在里面），子进程一律用注册表里最新的 PATH
        public static string FreshPath()
        {
            string m = Environment.GetEnvironmentVariable("Path", EnvironmentVariableTarget.Machine) ?? "";
            string u = Environment.GetEnvironmentVariable("Path", EnvironmentVariableTarget.User) ?? "";
            return Environment.ExpandEnvironmentVariables(m.TrimEnd(';') + ";" + u);
        }

        void ShowLog()
        {
            if (string.IsNullOrEmpty(launchLog) || !File.Exists(launchLog)) return;
            try
            {
                string text;
                using (var fs = new FileStream(launchLog, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    long start = Math.Max(0, fs.Length - 24000);
                    fs.Seek(start, SeekOrigin.Begin);
                    var buf = new byte[fs.Length - start];
                    int n = fs.Read(buf, 0, buf.Length);
                    text = Encoding.UTF8.GetString(buf, 0, n);
                }
                text = System.Text.RegularExpressions.Regex.Replace(text, "\x1b\\[[0-9;]*[A-Za-z]", "");
                text = text.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "\r\n");
                var lines = text.Split(new[] { "\r\n" }, StringSplitOptions.None);
                if (lines.Length > 120) text = string.Join("\r\n", lines, lines.Length - 120, 120);
                if (text != lastLogShown)
                {
                    lastLogShown = text;
                    txtLog.Text = text;
                    txtLog.SelectionStart = txtLog.TextLength;
                    txtLog.ScrollToCaret();
                }
            }
            catch { }
        }

        // ================= 启动 / 停止 =================
        void StartSelected()
        {
            var m = SelectedModel();
            if (m == null) return;
            if (!File.Exists(m.Exe))
            {
                MessageBox.Show(this, T("找不到引擎程序：\n", "Engine executable not found:\n") + m.Exe + T("\n\n请点「编辑配置」确认 launcher.json 中的 exe 路径。", "\n\nClick 'Edit Config' to verify the exe path in launcher.json."), Program.Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            int code; string id = ProbeServer(out code);
            if (code == 200 && id != null)
            {
                if (string.Equals(id, m.Id, StringComparison.OrdinalIgnoreCase)) return;
                if (MessageBox.Show(this,
                        T("现在运行的是 " + id + "。\n要停掉它，换成 " + m.Name + " 吗？", "Currently running: " + id + ".\nStop it and switch to " + m.Name + "?"),
                        Program.Title, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
                StopServer(false);
            }
            else if (code != 0 && !LaunchAlive())
            {
                string owner = PortOwnerInfo();
                string who = owner.Length > 0 ? " " + owner + " " : T("别的程序", "another process ");
                MessageBox.Show(this,
                    T("端口 " + port + " 已被" + who + "占用，请先关闭它再启动。", "Port " + port + " is already in use by " + who.Trim() + ". Please stop it first."),
                    Program.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            else if (LaunchAlive()) StopServer(false);

            // 等端口释放
            for (int i = 0; i < 40; i++) { int c; ProbeServer(out c); if (c == 0) break; Thread.Sleep(250); }

            Directory.CreateDirectory(logDir);
            launchLog = Path.Combine(logDir, "launcher-" + m.Id + ".log");
            try { File.WriteAllText(launchLog, ""); } catch { }
            lastLogShown = null; txtLog.Text = "";

            var psi = new ProcessStartInfo("cmd.exe", "/d /s /c \"\"" + m.Exe + "\" " + m.Args + " > \"" + launchLog + "\" 2>&1\"");
            psi.UseShellExecute = false; psi.CreateNoWindow = true;
            psi.WorkingDirectory = Directory.Exists(m.Cwd) ? m.Cwd : Path.GetDirectoryName(m.Exe);
            psi.EnvironmentVariables["PATH"] = FreshPath();
            psi.EnvironmentVariables["PYTHONUNBUFFERED"] = "1";
            psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
            try
            {
                var p = Process.Start(psi);
                launchPid = p.Id; launchStart = p.StartTime; launchModelId = m.Id; failureShown = false; launchReady = false;
                current = ServerState.Starting;
                SaveState();
                RefreshUi();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, T("启动失败：", "Failed to start: ") + ex.Message, Program.Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        static string RunHidden(string exe, string args, int waitMs)
        {
            try
            {
                var psi = new ProcessStartInfo(exe, args);
                psi.UseShellExecute = false; psi.CreateNoWindow = true; psi.RedirectStandardOutput = true;
                using (var p = Process.Start(psi))
                {
                    string o = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(waitMs);
                    return o;
                }
            }
            catch { return ""; }
        }

        int ListeningPid()
        {
            string o = RunHidden("netstat.exe", "-ano -p TCP", 5000);
            var m = System.Text.RegularExpressions.Regex.Match(
                o, ":" + port + "\\s+(?:0\\.0\\.0\\.0:0|\\[::\\]:0)\\s+\\S+\\s+(\\d+)");
            int pid;
            return m.Success && int.TryParse(m.Groups[1].Value, out pid) ? pid : 0;
        }

        string PortOwnerInfo()
        {
            int pid = ListeningPid();
            if (pid <= 0) return "";
            try
            {
                var p = Process.GetProcessById(pid);
                return p.ProcessName + " (PID " + pid + ")";
            }
            catch { return "PID " + pid; }
        }

        void StopServer(bool ask)
        {
            if (ask && current == ServerState.Running && ModelById(servingId) == null && !LaunchAlive())
            {
                if (MessageBox.Show(this,
                        T("这个模型服务不是从启动器开的（" + servingId + "）。\n仍然要停掉它吗？", "This server was not started by FreeModel (" + servingId + ").\nStop it anyway?"),
                        Program.Title, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            }
            Cursor = Cursors.WaitCursor;
            try
            {
                var pids = new List<int>();
                if (LaunchAlive()) pids.Add(launchPid);
                int code; ProbeServer(out code);
                if (code != 0) { int lp = ListeningPid(); if (lp > 0 && !pids.Contains(lp)) pids.Add(lp); }
                foreach (int pid in pids) RunHidden("taskkill.exe", "/PID " + pid + " /T /F", 15000);
                for (int i = 0; i < 40; i++) { int c; ProbeServer(out c); if (c == 0) break; Thread.Sleep(250); }
                launchPid = 0; failureShown = true;
                current = ServerState.Stopped;
                SaveState();
            }
            finally { Cursor = Cursors.Default; }
            lastResource = DateTime.MinValue;
            RefreshUi();
        }

        // ================= 打开工具 =================
        void BrowseDir()
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = T("选择要让 AI 工作的项目文件夹", "Select the project folder for your AI coding tool");
                dlg.ShowNewFolderButton = true;
                if (Directory.Exists(cmbDir.Text)) dlg.SelectedPath = cmbDir.Text;
                if (dlg.ShowDialog(this) == DialogResult.OK) cmbDir.Text = dlg.SelectedPath;
            }
        }

        void RememberDir(string dir)
        {
            for (int i = cmbDir.Items.Count - 1; i >= 0; i--)
                if (string.Equals(Convert.ToString(cmbDir.Items[i]), dir, StringComparison.OrdinalIgnoreCase)) cmbDir.Items.RemoveAt(i);
            cmbDir.Items.Insert(0, dir);
            while (cmbDir.Items.Count > 10) cmbDir.Items.RemoveAt(cmbDir.Items.Count - 1);
            cmbDir.Text = dir;
            SaveState();
        }

        void OpenTool(string tool)
        {
            string dir = cmbDir.Text.Trim().Trim('"');
            if (!Directory.Exists(dir))
            {
                MessageBox.Show(this, T("文件夹不存在：\n", "Folder does not exist:\n") + dir, Program.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string id = servingId;
            if (current != ServerState.Running || id == null)
            {
                var r = MessageBox.Show(this, T("本地模型还没就绪，工具会连不上。\n仍然打开吗？", "No local model is ready yet, so the tool cannot connect.\nLaunch anyway?"), Program.Title, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes) return;
                var sel = SelectedModel();
                id = sel != null ? sel.Id : null;
            }
            dir = Path.GetFullPath(dir);
            RememberDir(dir);

            string cmd, title, extraEnv = "";
            if (tool == "dsh")
            {
                // dsh 没有选模型的命令行参数：写一个只改默认模型的 patch 叠加层，用 --patch 传进去。
                // 它的界面是网页（dsh web 会自动打开浏览器），终端窗口只是它的服务进程，关掉窗口就退出。
                title = "DeepSeek Harness";
                cmd = "dsh web";
                if (id != null)
                {
                    string patch = Path.Combine(stateDir, "dsh-model.yml");
                    try
                    {
                        Directory.CreateDirectory(stateDir);
                        File.WriteAllText(patch, "- id: agent-default-model\n  name: '@deepseek-ai/dsh-agent-default-model'\n  config:\n    provider: local\n    model: " + id + "\n", new UTF8Encoding(false));
                        cmd += " --patch '" + patch.Replace("'", "''") + "'";
                    }
                    catch (Exception ex) { MessageBox.Show(this, T("写 dsh 模型配置失败，将使用 dsh 的默认模型：\n", "Failed to write dsh model patch; using dsh default model:\n") + ex.Message, Program.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                }
                // 本地服务不校验密钥，但 dsh 要求有；关掉 dsh 的使用数据上报
                extraEnv = "$env:LOCAL_LLM_API_KEY = 'local'; $env:DSH_TELEMETRY_DISABLED = '1'; ";
            }
            else
            {
                cmd = tool == "opencode" ? "opencode" : "pi";
                title = tool == "opencode" ? "OpenCode" : "pi";
                if (id != null) cmd += (tool == "opencode" ? " -m local/" : " --model local/") + id;
            }
            // 终端里先刷新 PATH（pi、dsh 要靠它找到 node），再启动工具；用 -EncodedCommand 避开 wt 对 ; 和引号的解析
            string banner = T("本地模型：" + (id ?? "未就绪") + "    退出工具后这个窗口留着，可以继续输入命令",
                              "Local model: " + (id ?? "not ready") + "    This terminal stays open after exiting the tool");
            string script = "$env:Path = [Environment]::GetEnvironmentVariable('Path','Machine') + ';' + [Environment]::GetEnvironmentVariable('Path','User'); " + extraEnv
                          + "Write-Host '" + banner.Replace("'", "''") + "' -ForegroundColor DarkGray; " + cmd;
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));

            string wtDir = dir.TrimEnd('\\');
            if (wtDir.Length == 2) wtDir += "\\.";
            string wt = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\wt.exe");
            try
            {
                if (File.Exists(wt))
                {
                    var psi = new ProcessStartInfo(wt, "-w new -d \"" + wtDir + "\" --title \"" + title + "\" powershell.exe -NoExit -EncodedCommand " + encoded);
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                }
                else
                {
                    var psi = new ProcessStartInfo("powershell.exe", "-NoExit -EncodedCommand " + encoded);
                    psi.UseShellExecute = true; psi.WorkingDirectory = dir;
                    Process.Start(psi);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, T("打开失败：", "Failed to launch: ") + ex.Message, Program.Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void OpenUrl(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
        }

        // ================= 关闭 =================
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            SaveState();
            if (current == ServerState.Running || current == ServerState.Starting)
            {
                var r = MessageBox.Show(this,
                    T("模型还在运行，占着显存和内存。\n\n是：停掉模型再退出\n否：让模型留在后台继续跑（下次打开启动器还能看到、能停）\n取消：不退出",
                      "A model server is still running and using VRAM/RAM.\n\nYes: Stop the model and exit\nNo: Keep it running in the background\nCancel: Stay open"),
                    Program.Title, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (r == DialogResult.Cancel) { e.Cancel = true; return; }
                if (r == DialogResult.Yes) StopServer(false);
            }
            timer.Stop();
            base.OnFormClosing(e);
        }
    }

    class AddModelDialog : Form
    {
        public Dictionary<string, object> CreatedEntry;

        readonly string appDir;
        readonly int port;
        readonly bool darkTheme;
        readonly bool useEnglish;
        readonly Color cBg, cCard, cLine, cInk, cMuted, cAccent, cButtonAccent;
        readonly List<ModelDef> existing;
        readonly List<string> scannedFiles = new List<string>();

        ThemedComboBox cmbScan, cmbEngine, cmbContext;
        TextBox txtModelFile, txtMmproj, txtExe, txtModelName, txtId, txtDisplayName, txtNote;
        Label lblHint;

        string T(string zh, string en) { return useEnglish ? en : zh; }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public AddModelDialog(string appDir, int port, bool darkTheme, bool useEnglish,
            Color bg, Color card, Color line, Color ink, Color muted, Color accent, Color buttonAccent, List<ModelDef> existing)
        {
            this.appDir = appDir; this.port = port; this.darkTheme = darkTheme; this.useEnglish = useEnglish;
            cBg = bg; cCard = card; cLine = line; cInk = ink; cMuted = muted; cAccent = accent; cButtonAccent = buttonAccent;
            this.existing = existing ?? new List<ModelDef>();
            BuildDialog();
            ScanModelsDir();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int dark = darkTheme ? 1 : 0;
            if (DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int)) != 0)
                DwmSetWindowAttribute(Handle, 19, ref dark, sizeof(int));
            int caption = darkTheme ? ColorTranslator.ToWin32(cBg) : unchecked((int)0xFFFFFFFF);
            DwmSetWindowAttribute(Handle, 35, ref caption, sizeof(int));
        }

        Label AddLbl(string text, int x, int y, int w, int h, float sz, FontStyle st, Color col)
        {
            var l = new Label();
            l.Text = text; l.Location = new Point(x, y); l.Size = new Size(w, h);
            l.Font = new Font("Microsoft YaHei UI", sz, st); l.ForeColor = col; l.BackColor = Color.Transparent;
            Controls.Add(l);
            return l;
        }

        TextBox AddInput(int x, int y, int w)
        {
            var p = new Panel();
            p.Location = new Point(x, y); p.Size = new Size(w, 28); p.BackColor = cCard;
            p.Paint += delegate(object s, PaintEventArgs e) { using (var pen = new Pen(cLine)) e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1); };
            Controls.Add(p);
            var t = new TextBox();
            t.BorderStyle = BorderStyle.None; t.Font = new Font("Microsoft YaHei UI", 9f);
            t.BackColor = cCard; t.ForeColor = cInk;
            t.Location = new Point(7, 5); t.Size = new Size(w - 14, 18);
            p.Controls.Add(t);
            return t;
        }

        ThemedComboBox AddCombo(int x, int y, int w)
        {
            var c = new ThemedComboBox();
            c.Location = new Point(x, y); c.Size = new Size(w, 28);
            c.Font = new Font("Microsoft YaHei UI", 9f); c.ItemHeight = 20;
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.BackColor = cCard; c.ForeColor = cInk; c.BorderColor = cLine; c.ArrowColor = cMuted;
            c.HoverBackColor = darkTheme ? Color.FromArgb(43, 56, 82) : Color.FromArgb(237, 233, 227);
            c.HoverForeColor = darkTheme ? Color.White : cInk;
            Controls.Add(c);
            return c;
        }

        Button AddBtn(string text, int x, int y, int w, int h, bool primary)
        {
            var b = new Button();
            b.Text = text; b.Location = new Point(x, y); b.Size = new Size(w, h);
            b.Font = new Font("Microsoft YaHei UI", 9f, primary ? FontStyle.Bold : FontStyle.Regular);
            b.FlatStyle = FlatStyle.Flat; b.Cursor = Cursors.Hand; b.UseVisualStyleBackColor = false;
            b.BackColor = primary ? cButtonAccent : cCard;
            b.ForeColor = primary ? (darkTheme ? Color.White : cInk) : cInk;
            b.FlatAppearance.BorderColor = primary ? cButtonAccent : cLine;
            b.FlatAppearance.MouseOverBackColor = primary
                ? (darkTheme ? Color.FromArgb(59, 130, 246) : Color.FromArgb(237, 154, 119))
                : (darkTheme ? Color.FromArgb(36, 42, 54) : Color.FromArgb(237, 233, 227));
            b.FlatAppearance.MouseDownBackColor = primary
                ? (darkTheme ? Color.FromArgb(37, 99, 235) : Color.FromArgb(211, 114, 77))
                : (darkTheme ? Color.FromArgb(44, 51, 66) : Color.FromArgb(228, 222, 214));
            Controls.Add(b);
            return b;
        }

        void BuildDialog()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = T("添加模型配置", "Add Model Configuration");
            BackColor = cBg;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            const int L = 22, W = 500;
            int y = 16;
            AddLbl(T("扫描 models\\ 快速选择（或下方手动浏览文件）", "Quick pick from models\\ (or browse below)"), L, y, W, 18, 9f, FontStyle.Regular, cMuted);
            y += 20;
            cmbScan = AddCombo(L, y, W);
            cmbScan.SelectedIndexChanged += delegate
            {
                int idx = cmbScan.SelectedIndex;
                if (idx >= 0 && idx < scannedFiles.Count) ApplySelectedModelFile(scannedFiles[idx]);
            };
            y += 38;

            AddLbl(T("模型权重文件（.gguf / .basalt）", "Model weight file (.gguf / .basalt)"), L, y, W, 18, 9f, FontStyle.Regular, cMuted);
            y += 20;
            txtModelFile = AddInput(L, y, W - 88);
            var btnPickModel = AddBtn(T("浏览…", "Browse…"), L + W - 80, y, 80, 28, false);
            btnPickModel.Click += delegate { PickModelFile(); };
            y += 38;

            AddLbl(T("视觉模块 mmproj（可选，同目录会自动识别）", "Vision projector mmproj (optional, auto-detected)"), L, y, W, 18, 9f, FontStyle.Regular, cMuted);
            y += 20;
            txtMmproj = AddInput(L, y, W - 88);
            var btnPickMmproj = AddBtn(T("浏览…", "Browse…"), L + W - 80, y, 80, 28, false);
            btnPickMmproj.Click += delegate { PickMmprojFile(); };
            y += 36;

            lblHint = AddLbl(T("路径若位于 FreeModel 目录下，保存时会自动转为 {ROOT}\\ 便携路径。", "Paths inside the FreeModel folder are saved as portable {ROOT}\\ paths."), L, y, W, 18, 8.5f, FontStyle.Regular, cAccent);
            y += 26;

            int half = (W - 12) / 2;
            AddLbl(T("推理引擎", "Engine"), L, y, half, 18, 9f, FontStyle.Regular, cMuted);
            AddLbl(T("上下文长度", "Context"), L + half + 12, y, half, 18, 9f, FontStyle.Regular, cMuted);
            y += 20;
            cmbEngine = AddCombo(L, y, half);
            cmbEngine.Items.Add("llama.cpp"); cmbEngine.Items.Add("Basalt");
            cmbEngine.SelectedIndex = 0;
            cmbEngine.SelectedIndexChanged += delegate { AutoDetectEngineExe(); };
            cmbContext = AddCombo(L + half + 12, y, half);
            cmbContext.Items.Add("8K"); cmbContext.Items.Add("16K"); cmbContext.Items.Add("32K"); cmbContext.Items.Add("64K"); cmbContext.Items.Add("128K");
            cmbContext.SelectedIndex = 2; // 32K
            y += 38;

            AddLbl(T("引擎可执行文件（exe）", "Engine executable (.exe)"), L, y, W, 18, 9f, FontStyle.Regular, cMuted);
            y += 20;
            txtExe = AddInput(L, y, W - 88);
            var btnPickExe = AddBtn(T("浏览…", "Browse…"), L + W - 80, y, 80, 28, false);
            btnPickExe.Click += delegate { PickExeFile(); };
            y += 38;

            AddLbl(T("模型分组名（第一列下拉）", "Model Group (1st dropdown)"), L, y, half, 18, 9f, FontStyle.Regular, cMuted);
            AddLbl(T("模型 ID（对外 --alias）", "Model ID (--alias)"), L + half + 12, y, half, 18, 9f, FontStyle.Regular, cMuted);
            y += 20;
            txtModelName = AddInput(L, y, half);
            txtId = AddInput(L + half + 12, y, half);
            y += 38;

            AddLbl(T("展示名称", "Display Name"), L, y, half, 18, 9f, FontStyle.Regular, cMuted);
            AddLbl(T("备注（可选）", "Note (optional)"), L + half + 12, y, half, 18, 9f, FontStyle.Regular, cMuted);
            y += 20;
            txtDisplayName = AddInput(L, y, half);
            txtNote = AddInput(L + half + 12, y, half);
            y += 42;

            var btnSave = AddBtn(T("保存到 launcher.json", "Save to launcher.json"), L + W - 248, y, 156, 34, true);
            btnSave.Click += delegate { SaveAndClose(); };
            var btnCancel = AddBtn(T("取消", "Cancel"), L + W - 84, y, 84, 34, false);
            btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            y += 50;

            ClientSize = new Size(L * 2 + W, y);
            AutoDetectEngineExe();
            ResumeLayout(false);
            PerformLayout();
        }

        void ScanModelsDir()
        {
            scannedFiles.Clear();
            cmbScan.Items.Clear();
            string modelsDir = Path.Combine(appDir, "models");
            if (Directory.Exists(modelsDir))
            {
                try
                {
                    foreach (string file in Directory.GetFiles(modelsDir, "*.*", SearchOption.AllDirectories))
                    {
                        string ext = Path.GetExtension(file).ToLowerInvariant();
                        if (ext != ".gguf" && ext != ".basalt") continue;
                        string fn = Path.GetFileName(file);
                        if (fn.StartsWith("mmproj", StringComparison.OrdinalIgnoreCase)) continue;
                        if (System.Text.RegularExpressions.Regex.IsMatch(fn, "-000(0[2-9]|[1-9][0-9])-of-\\d{5}\\.gguf$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) continue;
                        scannedFiles.Add(file);
                        cmbScan.Items.Add(file.Substring(modelsDir.Length).TrimStart('\\'));
                    }
                }
                catch { }
            }
            if (cmbScan.Items.Count == 0)
            {
                cmbScan.Items.Add(T("（models\\ 中未扫描到 .gguf / .basalt，请点下方「浏览…」选择）", "(No .gguf / .basalt found in models\\ — click Browse below)"));
                cmbScan.SelectedIndex = 0;
            }
            else
            {
                cmbScan.SelectedIndex = 0;
            }
        }

        string ToPortable(string fullPath)
        {
            if (string.IsNullOrWhiteSpace(fullPath)) return "";
            try
            {
                string root = Path.GetFullPath(appDir).TrimEnd('\\');
                string full = Path.GetFullPath(fullPath.Trim());
                if (string.Equals(full, root, StringComparison.OrdinalIgnoreCase)) return "{ROOT}";
                if (full.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase))
                    return "{ROOT}" + full.Substring(root.Length);
                return full;
            }
            catch { return fullPath; }
        }

        void AutoDetectEngineExe()
        {
            string eng = Convert.ToString(cmbEngine.SelectedItem);
            string cand = eng == "Basalt"
                ? Path.Combine(appDir, @"engines\basalt\bin\basalt.exe")
                : Path.Combine(appDir, @"engines\llama.cpp\app\llama-server.exe");
            txtExe.Text = ToPortable(cand);
        }

        void ApplySelectedModelFile(string file)
        {
            txtModelFile.Text = ToPortable(file);
            string dir = Path.GetDirectoryName(file);
            string fileName = Path.GetFileNameWithoutExtension(file);
            string cleanName = System.Text.RegularExpressions.Regex.Replace(fileName, "-00001-of-\\d{5}$", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            string parentName = !string.IsNullOrEmpty(dir) ? Path.GetFileName(dir) : cleanName;
            string modelGroup = string.Equals(parentName, "models", StringComparison.OrdinalIgnoreCase) ? cleanName : parentName;

            txtModelName.Text = modelGroup;
            txtId.Text = cleanName;
            txtDisplayName.Text = modelGroup;

            string ext = Path.GetExtension(file).ToLowerInvariant();
            if (ext == ".basalt")
            {
                cmbEngine.SelectedItem = "Basalt";
                txtMmproj.Text = "";
                lblHint.Text = T("已识别 .basalt 权重，自动匹配 Basalt 引擎（默认带 --resident-budget-gib 6 与 --vision dynamic）。", "Detected .basalt weight — using Basalt (--resident-budget-gib 6, --vision dynamic).");
                if (string.IsNullOrWhiteSpace(txtNote.Text)) txtNote.Text = T("Basalt NVFP4 模型（--resident-budget-gib 6）。", "Basalt NVFP4 model (--resident-budget-gib 6).");
            }
            else
            {
                cmbEngine.SelectedItem = "llama.cpp";
                string foundMmproj = "";
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                {
                    try
                    {
                        var mms = Directory.GetFiles(dir, "mmproj*.gguf");
                        if (mms.Length > 0) foundMmproj = mms[0];
                    }
                    catch { }
                }
                txtMmproj.Text = foundMmproj.Length > 0 ? ToPortable(foundMmproj) : "";
                if (foundMmproj.Length > 0)
                {
                    lblHint.Text = T("已自动发现同目录视觉模块：", "Auto-detected vision projector: ") + Path.GetFileName(foundMmproj) + T("（默认放 CPU 运行省显存）", " (CPU offload)");
                    if (string.IsNullOrWhiteSpace(txtNote.Text)) txtNote.Text = T("llama.cpp VLM 模型，已启用 CPU 读图（--no-mmproj-offload）。", "llama.cpp VLM with CPU vision (--no-mmproj-offload).");
                }
                else
                {
                    lblHint.Text = T("已选中 GGUF 权重，保存后自动生成 llama.cpp 启动参数并写入 launcher.json。", "GGUF selected — llama.cpp args will be generated automatically.");
                    if (string.IsNullOrWhiteSpace(txtNote.Text)) txtNote.Text = T("llama.cpp GGUF 本地模型。", "Local GGUF model via llama.cpp.");
                }
            }
        }

        void PickModelFile()
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "选择模型权重文件（.gguf 或 .basalt）";
                dlg.Filter = "模型文件 (*.gguf;*.basalt)|*.gguf;*.basalt|所有文件 (*.*)|*.*";
                string modelsDir = Path.Combine(appDir, "models");
                dlg.InitialDirectory = Directory.Exists(modelsDir) ? modelsDir : appDir;
                if (dlg.ShowDialog(this) == DialogResult.OK) ApplySelectedModelFile(dlg.FileName);
            }
        }

        void PickMmprojFile()
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "选择视觉投影文件（mmproj*.gguf）";
                dlg.Filter = "GGUF 文件 (*.gguf)|*.gguf|所有文件 (*.*)|*.*";
                string modelsDir = Path.Combine(appDir, "models");
                dlg.InitialDirectory = Directory.Exists(modelsDir) ? modelsDir : appDir;
                if (dlg.ShowDialog(this) == DialogResult.OK) txtMmproj.Text = ToPortable(dlg.FileName);
            }
        }

        void PickExeFile()
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "选择推理引擎可执行文件";
                dlg.Filter = "可执行文件 (*.exe)|*.exe|所有文件 (*.*)|*.*";
                string engDir = Path.Combine(appDir, "engines");
                dlg.InitialDirectory = Directory.Exists(engDir) ? engDir : appDir;
                if (dlg.ShowDialog(this) == DialogResult.OK) txtExe.Text = ToPortable(dlg.FileName);
            }
        }

        static int ContextToTokens(string ctx)
        {
            if (ctx == "8K") return 8192;
            if (ctx == "16K") return 16384;
            if (ctx == "32K") return 32768;
            if (ctx == "64K") return 65536;
            return 131072;
        }

        void SaveAndClose()
        {
            string modelFile = txtModelFile.Text.Trim();
            string exe = txtExe.Text.Trim();
            string modelName = txtModelName.Text.Trim();
            string id = txtId.Text.Trim();
            string dispName = txtDisplayName.Text.Trim();
            string engine = Convert.ToString(cmbEngine.SelectedItem);
            string ctx = Convert.ToString(cmbContext.SelectedItem);
            string mmproj = txtMmproj.Text.Trim();
            string note = txtNote.Text.Trim();

            if (modelFile.Length == 0 || exe.Length == 0 || modelName.Length == 0 || id.Length == 0)
            {
                MessageBox.Show(this, T("请完整填写：模型文件、引擎 exe、模型分组名与模型 ID。", "Please fill in: model file, engine exe, model group, and model ID."), Program.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (dispName.Length == 0) dispName = modelName;

            bool dup = existing.Exists(m => m.Model == modelName && m.Engine == engine && m.Context == ctx);
            if (dup)
            {
                MessageBox.Show(this,
                    T("清单中已存在相同组合（" + modelName + " / " + engine + " / " + ctx + "）。\n请修改模型分组名或上下文标签以区分。",
                      "Duplicate combination already exists (" + modelName + " / " + engine + " / " + ctx + ").\nPlease change the model group or context."),
                    Program.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int tokens = ContextToTokens(ctx);
            string args;
            string cwd;
            if (engine == "Basalt")
            {
                args = "serve \"" + modelFile + "\" --alias " + id + " --max-context " + tokens + " --kv int8 --resident-budget-gib 6 --vision dynamic --port " + port;
                cwd = "{ROOT}\\engines\\basalt";
            }
            else
            {
                args = "-m \"" + modelFile + "\"";
                if (mmproj.Length > 0) args += " --mmproj \"" + mmproj + "\" --no-mmproj-offload";
                args += " --alias " + id + " --host 127.0.0.1 --port " + port + " --device CUDA0 --n-gpu-layers auto --ctx-size " + tokens + " --cache-type-k q8_0 --cache-type-v q8_0";
                cwd = "{ROOT}\\engines\\llama.cpp";
            }

            CreatedEntry = new Dictionary<string, object>();
            CreatedEntry["name"] = dispName;
            CreatedEntry["model"] = modelName;
            CreatedEntry["id"] = id;
            CreatedEntry["engine"] = engine;
            CreatedEntry["context"] = ctx;
            CreatedEntry["note"] = note.Length > 0 ? note : (engine + " " + ctx);
            CreatedEntry["exe"] = exe;
            CreatedEntry["args"] = args;
            CreatedEntry["cwd"] = cwd;
            CreatedEntry["readyTimeout"] = engine == "Basalt" ? 300 : 180;

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
