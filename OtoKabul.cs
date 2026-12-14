// Oto Kabul - LoL / TFT / CS2 eslesmelerini otomatik kabul eder.
// LoL: Riot istemcisinin yerel API'si (LCU) uzerinden kabul eder.
// TFT (yeni ayri istemci): penceredeki KABUL ET butonunu sablonla bulup tiklar.
// CS2: ekrandaki yesil KABUL ET butonunu renginden bulup tiklar (oyuna dokunmaz).
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Management;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

class OtoKabul : Form
{
    CheckBox chkLol, chkTft, chkCs, chkTray;
    NumericUpDown numDelay;
    TextBox log;
    NotifyIcon tray;
    Label lblLol, lblTft, lblCs;
    volatile bool running = true;
    volatile bool lolOn = true, tftOn = true, csOn = true;
    volatile int delaySec = 1;
    string iniPath;

    [STAThread]
    static void Main()
    {
        bool created;
        var m = new Mutex(true, "OtoKabul_Tekil", out created);
        if (!created) { MessageBox.Show("Oto Kabul zaten açık (sağ alttaki simgeye bak).", "Oto Kabul"); return; }
        Application.EnableVisualStyles();
        Application.Run(new OtoKabul());
        GC.KeepAlive(m);
    }

    OtoKabul()
    {
        Text = "Oto Kabul - LoL / TFT / CS2";
        ClientSize = new Size(420, 358);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        Font = new Font("Segoe UI", 9.5f);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        chkLol = new CheckBox { Text = "LoL otomatik kabul", Left = 14, Top = 12, Width = 230, Checked = true };
        lblLol = new Label { Left = 250, Top = 15, Width = 160, ForeColor = Color.Gray, Text = "istemci kapalı" };
        chkTft = new CheckBox { Text = "TFT otomatik kabul", Left = 14, Top = 40, Width = 230, Checked = true };
        lblTft = new Label { Left = 250, Top = 43, Width = 160, ForeColor = Color.Gray, Text = "oyun kapalı" };
        chkCs = new CheckBox { Text = "CS2 otomatik kabul", Left = 14, Top = 68, Width = 230, Checked = true };
        lblCs = new Label { Left = 250, Top = 71, Width = 160, ForeColor = Color.Gray, Text = "oyun kapalı" };
        var lblD = new Label { Text = "Kabul etmeden önce bekle (sn):", Left = 14, Top = 100, Width = 200 };
        numDelay = new NumericUpDown { Left = 220, Top = 97, Width = 55, Minimum = 0, Maximum = 8, Value = 1 };
        chkTray = new CheckBox { Text = "Küçültünce saatin yanına gizle", Left = 14, Top = 126, Width = 300, Checked = true };
        log = new TextBox { Left = 14, Top = 156, Width = 392, Height = 190, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = Color.White };
        Controls.AddRange(new Control[] { chkLol, lblLol, chkTft, lblTft, chkCs, lblCs, lblD, numDelay, chkTray, log });

        iniPath = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "ayarlar.ini");
        LoadSettings();
        chkLol.CheckedChanged += (s, e) => { lolOn = chkLol.Checked; SaveSettings(); };
        chkTft.CheckedChanged += (s, e) => { tftOn = chkTft.Checked; SaveSettings(); };
        chkCs.CheckedChanged += (s, e) => { csOn = chkCs.Checked; SaveSettings(); };
        numDelay.ValueChanged += (s, e) => { delaySec = (int)numDelay.Value; SaveSettings(); };
        chkTray.CheckedChanged += (s, e) => SaveSettings();

        tray = new NotifyIcon { Icon = Icon ?? SystemIcons.Application, Text = "Oto Kabul (çalışıyor)", Visible = true };
        tray.DoubleClick += (s, e) => { Show(); WindowState = FormWindowState.Normal; Activate(); };
        var menu = new ContextMenuStrip();
        menu.Items.Add("Göster", null, (s, e) => { Show(); WindowState = FormWindowState.Normal; Activate(); });
        menu.Items.Add("Çıkış", null, (s, e) => { running = false; tray.Visible = false; Application.Exit(); });
        tray.ContextMenuStrip = menu;
        Resize += (s, e) => { if (WindowState == FormWindowState.Minimized && chkTray.Checked) Hide(); };
        FormClosed += (s, e) => { running = false; tray.Visible = false; };

        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        ServicePointManager.ServerCertificateValidationCallback = (a, b, c, d) => true; // LCU kendi imzalı sertifika kullanir (sadece 127.0.0.1)

        Log("Hazır. Kuyruğa girip başka işle uğraşabilirsin.");
        new Thread(LolLoop) { IsBackground = true }.Start();
        new Thread(CsLoop) { IsBackground = true }.Start();
        new Thread(TftLoop) { IsBackground = true }.Start();
    }

    void LoadSettings()
    {
        try
        {
            if (!File.Exists(iniPath)) return;
            foreach (var line in File.ReadAllLines(iniPath))
            {
                var p = line.Split('='); if (p.Length != 2) continue;
                if (p[0] == "lol") chkLol.Checked = p[1] == "1";
                if (p[0] == "tft") chkTft.Checked = p[1] == "1";
                if (p[0] == "cs") chkCs.Checked = p[1] == "1";
                if (p[0] == "tray") chkTray.Checked = p[1] == "1";
                if (p[0] == "delay") { int d; if (int.TryParse(p[1], out d) && d >= 0 && d <= 8) numDelay.Value = d; }
            }
        }
        catch { }
        lolOn = chkLol.Checked; tftOn = chkTft.Checked; csOn = chkCs.Checked; delaySec = (int)numDelay.Value;
    }

    void SaveSettings()
    {
        try
        {
            File.WriteAllText(iniPath, "lol=" + (chkLol.Checked ? 1 : 0) + "\r\ntft=" + (chkTft.Checked ? 1 : 0) + "\r\ncs=" + (chkCs.Checked ? 1 : 0) +
                "\r\ntray=" + (chkTray.Checked ? 1 : 0) + "\r\ndelay=" + numDelay.Value + "\r\n");
        }
        catch { }
    }

    void Log(string s)
    {
        if (IsDisposed) return;
        if (InvokeRequired) { try { BeginInvoke((Action)(() => Log(s))); } catch { } return; }
        log.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + s + "\r\n");
    }

    void SetStatus(Label l, string s, Color c)
    {
        if (IsDisposed) return;
        if (InvokeRequired) { try { BeginInvoke((Action)(() => SetStatus(l, s, c))); } catch { } return; }
        if (l.Text != s) { l.Text = s; l.ForeColor = c; }
    }

    void Notify(string s)
    {
        try { BeginInvoke((Action)(() => tray.ShowBalloonTip(3000, "Oto Kabul", s, ToolTipIcon.Info))); } catch { }
    }

    // ===================== LoL / TFT =====================

    static string FindLeagueDir()
    {
        try
        {
            using (var q = new ManagementObjectSearcher("SELECT ExecutablePath FROM Win32_Process WHERE Name='LeagueClientUx.exe' OR Name='LeagueClient.exe'"))
                foreach (ManagementObject o in q.Get())
                {
                    var p = o["ExecutablePath"] as string;
                    if (!string.IsNullOrEmpty(p)) return Path.GetDirectoryName(p);
                }
        }
        catch { }
        return null;
    }

    static string GetLockfile(string dir)
    {
        string[] dirs = { dir, @"C:\Riot Games\League of Legends", @"D:\Riot Games\League of Legends" };
        foreach (var d in dirs)
        {
            if (d == null) continue;
            var f = Path.Combine(d, "lockfile");
            if (!File.Exists(f)) continue;
            try
            {
                using (var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var sr = new StreamReader(fs)) return sr.ReadToEnd();
            }
            catch { }
        }
        return null;
    }

    static string Lcu(string method, string port, string pass, string path)
    {
        var req = (HttpWebRequest)WebRequest.Create("https://127.0.0.1:" + port + path);
        req.Method = method;
        req.Timeout = 3000;
        req.Headers["Authorization"] = "Basic " + Convert.ToBase64String(Encoding.ASCII.GetBytes("riot:" + pass));
        req.Accept = "application/json";
        if (method == "POST") req.ContentLength = 0;
        using (var resp = (HttpWebResponse)req.GetResponse())
        using (var sr = new StreamReader(resp.GetResponseStream())) return sr.ReadToEnd();
    }

    void LolLoop()
    {
        string lastAcceptedId = null;
        DateTime lastAccept = DateTime.MinValue;
        while (running)
        {
            Thread.Sleep(1000);
            if (!lolOn) { SetStatus(lblLol, "kapalı", Color.Gray); continue; }
            if (Process.GetProcessesByName("LeagueClientUx").Length == 0) { SetStatus(lblLol, "istemci kapalı", Color.Gray); continue; }
            var lf = GetLockfile(FindLeagueDir());
            if (lf == null) { SetStatus(lblLol, "istemci açılıyor...", Color.DarkOrange); continue; }
            var parts = lf.Split(':');
            if (parts.Length < 5) continue;
            string port = parts[2], pass = parts[3];
            try
            {
                var phase = Lcu("GET", port, pass, "/lol-gameflow/v1/gameflow-phase").Trim('"', ' ', '\r', '\n');
                SetStatus(lblLol, "bağlı (" + PhaseTr(phase) + ")", Color.Green);
                if (phase != "ReadyCheck") continue;
                var rc = Lcu("GET", port, pass, "/lol-matchmaking/v1/ready-check");
                if (!rc.Contains("\"state\":\"InProgress\"")) continue;
                if (!rc.Contains("\"playerResponse\":\"None\"")) continue; // sen zaten kabul/ret ettiysen dokunma
                if ((DateTime.Now - lastAccept).TotalSeconds < 15 && lastAcceptedId == "rc") continue;
                Log("LoL: Eşleşme bulundu!");
                for (int i = 0; i < delaySec * 10 && running; i++) Thread.Sleep(100);
                rc = Lcu("GET", port, pass, "/lol-matchmaking/v1/ready-check");
                if (!rc.Contains("\"playerResponse\":\"None\"")) { Log("LoL: Sen zaten cevap verdin, dokunmadım."); continue; }
                Lcu("POST", port, pass, "/lol-matchmaking/v1/ready-check/accept");
                lastAccept = DateTime.Now; lastAcceptedId = "rc";
                Log("LoL: KABUL EDİLDİ ✔");
                Notify("LoL eşleşmesi kabul edildi");
            }
            catch (WebException) { SetStatus(lblLol, "bağlanıyor...", Color.DarkOrange); }
            catch (Exception ex) { Log("LoL hata: " + ex.Message); }
        }
    }

    static string PhaseTr(string p)
    {
        switch (p)
        {
            case "None": return "ana menü";
            case "Lobby": return "lobide";
            case "Matchmaking": return "sırada";
            case "ReadyCheck": return "eşleşme!";
            case "ChampSelect": return "şampiyon seçimi";
            case "InProgress": return "oyunda";
            case "EndOfGame": case "PreEndOfGame": case "WaitingForStats": return "oyun bitti";
            default: return p;
        }
    }

    // ===================== CS2 =====================

    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref POINT p);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] static extern void mouse_event(uint f, int x, int y, uint d, UIntPtr e);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }

    // CS2 "KABUL ET" butonunun yesili: RGB(54,183,82)
    const int BR = 54, BG = 183, BB = 82, TOL = 14;

    void CsLoop()
    {
        try { SetProcessDPIAware(); } catch { }
        DateTime lastClick = DateTime.MinValue;
        int seen = 0;
        while (running)
        {
            Thread.Sleep(700);
            if (!csOn) { SetStatus(lblCs, "kapalı", Color.Gray); continue; }
            var ps = Process.GetProcessesByName("cs2");
            if (ps.Length == 0) { SetStatus(lblCs, "oyun kapalı", Color.Gray); seen = 0; continue; }
            IntPtr h = ps[0].MainWindowHandle;
            if (h == IntPtr.Zero) { SetStatus(lblCs, "oyun açılıyor...", Color.DarkOrange); continue; }
            if (IsIconic(h)) { SetStatus(lblCs, "oyun simge durumunda!", Color.Red); continue; }
            SetStatus(lblCs, "izleniyor", Color.Green);
            if ((DateTime.Now - lastClick).TotalSeconds < 12) continue;
            try
            {
                Point pt;
                if (!FindAcceptButton(h, out pt)) { seen = 0; continue; }
                seen++;
                if (seen < 2) continue; // iki kez ust uste gorulsun (yanlis alarm olmasin)
                Log("CS2: Eşleşme bulundu!");
                for (int i = 0; i < delaySec * 10 && running; i++) Thread.Sleep(100);
                if (!FindAcceptButton(h, out pt)) { Log("CS2: Buton kayboldu (sen kabul etmiş olabilirsin)."); seen = 0; continue; }
                // tikla; buton hala duruyorsa (tiklama tutmadiysa) 3 kereye kadar tekrar dene
                for (int t = 0; t < 3 && running; t++)
                {
                    ClickAt(h, pt);
                    Thread.Sleep(1200);
                    if (!FindAcceptButton(h, out pt)) break;
                }
                lastClick = DateTime.Now; seen = 0;
                Log("CS2: KABUL'e tıklandı ✔");
                Notify("CS2 eşleşmesi kabul edildi");
            }
            catch (Exception ex) { Log("CS2 hata: " + ex.Message); }
        }
    }

    static bool FindAcceptButton(IntPtr h, out Point center)
    {
        center = Point.Empty;
        RECT rc; if (!GetClientRect(h, out rc)) return false;
        var tl = new POINT(); if (!ClientToScreen(h, ref tl)) return false;
        int w = rc.R - rc.L, hh = rc.B - rc.T;
        if (w < 200 || hh < 200) return false;
        // Buton ekranin ortasinda cikar: ortadaki %60 x %70'lik alani tara
        int rx = tl.X + w / 5, ry = tl.Y + hh * 15 / 100, rw = w * 3 / 5, rhh = hh * 70 / 100;
        using (var bmp = new Bitmap(rw, rhh, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(bmp)) g.CopyFromScreen(rx, ry, 0, 0, bmp.Size);
            var data = bmp.LockBits(new Rectangle(0, 0, rw, rhh), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            int stride = data.Stride;
            byte[] buf = new byte[stride * rhh];
            Marshal.Copy(data.Scan0, buf, 0, buf.Length);
            bmp.UnlockBits(data);
            // Ekrani 8x8'lik hucrelere bol; hucrenin cogu buton yesiliyse "yesil hucre" say
            const int C = 8;
            int cw = rw / C, ch = rhh / C;
            var cell = new bool[cw, ch];
            for (int cy = 0; cy < ch; cy++)
                for (int cx = 0; cx < cw; cx++)
                {
                    int hit = 0;
                    for (int y = cy * C; y < cy * C + C; y += 2)
                    {
                        int row = y * stride;
                        for (int x = cx * C; x < cx * C + C; x += 2)
                        {
                            int i = row + x * 4;
                            int b = buf[i], gg = buf[i + 1], r = buf[i + 2];
                            if (Math.Abs(r - BR) <= TOL && Math.Abs(gg - BG) <= TOL && Math.Abs(b - BB) <= TOL) hit++;
                        }
                    }
                    cell[cx, cy] = hit >= 8; // 16 ornekten en az 8'i (yazilar/kenarlar icin pay)
                }
            // Birbirine bitisik yesil hucre gruplarini bul, buton gibi olani sec (genis, dolu)
            var seen = new bool[cw, ch];
            var stack = new System.Collections.Generic.Stack<int>();
            int best = 0; Point bestC = Point.Empty;
            for (int y0 = 0; y0 < ch; y0++)
                for (int x0 = 0; x0 < cw; x0++)
                {
                    if (!cell[x0, y0] || seen[x0, y0]) continue;
                    int n = 0, minX = x0, maxX = x0, minY = y0, maxY = y0;
                    stack.Push(x0 * 100000 + y0); seen[x0, y0] = true;
                    while (stack.Count > 0)
                    {
                        int v = stack.Pop(), x = v / 100000, y = v % 100000; n++;
                        if (x < minX) minX = x; if (x > maxX) maxX = x;
                        if (y < minY) minY = y; if (y > maxY) maxY = y;
                        for (int d = 0; d < 4; d++)
                        {
                            int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                            if (nx < 0 || ny < 0 || nx >= cw || ny >= ch || seen[nx, ny] || !cell[nx, ny]) continue;
                            seen[nx, ny] = true; stack.Push(nx * 100000 + ny);
                        }
                    }
                    int bw = (maxX - minX + 1) * C, bh = (maxY - minY + 1) * C;
                    double fill = n / (double)((maxX - minX + 1) * (maxY - minY + 1));
                    if (bw < w / 12 || bh < hh / 40 || bw < bh * 18 / 10 || fill < 0.6) continue; // genis, yatay, dolu bir buton olmali
                    if (n > best) { best = n; bestC = new Point(rx + (minX + maxX + 1) * C / 2, ry + (minY + maxY + 1) * C / 2); }
                }
            if (best == 0) return false;
            center = bestC;
            return true;
        }
    }

    static void ClickAt(IntPtr h, Point p)
    {
        POINT old; GetCursorPos(out old);
        if (GetForegroundWindow() != h) { ShowWindow(h, 9); SetForegroundWindow(h); Thread.Sleep(250); }
        SetCursorPos(p.X, p.Y); Thread.Sleep(30);
        SetCursorPos(p.X + 1, p.Y); Thread.Sleep(30);
        SetCursorPos(p.X, p.Y); Thread.Sleep(80);
        mouse_event(0x0002, 0, 0, 0, UIntPtr.Zero); Thread.Sleep(80);
        mouse_event(0x0004, 0, 0, 0, UIntPtr.Zero);
        Thread.Sleep(150);
        SetCursorPos(old.X, old.Y);
    }

    // ===================== TFT (yeni ayri istemci) =====================
    // Yeni TFT istemcisinde yerel API yok. Pencerenin goruntusunu alip (arkada olsa bile)
    // "KABUL ET!" butonunu sablonla ariyoruz. Sablon 960x540'a kucultulmus ekranda (415,328) 135x44.

    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint f);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);

    const int TX = 415, TY = 328, TW = 135, TH = 44;
    static readonly byte[] TftTpl = Convert.FromBase64String("GBsaFxoVFhUSFBEREQ8QDg4PDg8QDxcaNls1VE0fHxMPEAwPDQ0ODA0NDA4NDhANEhAQEw4SEQ4RDg8QDQ4NDQ4NDw8OEA4QEg4TEhATDhERDhIODw8NDw4ODw4PERAZGCQuGyAbFBgTGRkRExAREhAREhMZGSkuJ0Y9Y45om4I0NycgHBobGRoZFhcVEhQWFxcXGBYXGBYZFhcYGB8iMUwxMCgaFxMTFBMVFRQXFBYXFBgVFhcVFxUUFRMTFBMUFBMWFBYVFBkVFxcUGBYVGBQWFBQVFBQUFBUUFBcUGBcVGRYXGBYdHCAnHx8cFxcXGRsZHRsXGRcaGhohITI0LTszOlNGZGVOXTolJx4fGyAjGRsXEjeKn52dnp+fn56en56enqCgoKKhoKCfn5+fnp6fn56enp6enp6enp6enp6enp6en56enp+enp6fnp6enp6enp6enp6enp+enp6fnp6enp6enp6enp6en5+en6Cgn6Cgn5+fn6Cfn5+en56enp+fn5+foJNcMVVFfZN4mXI4MyMhJCgrHBsWF2miiX1+fXx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fX59iKOMPVVMan1bfVo+PSkiKyYkGxkWM4+GNikpKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCkpNoaXUUhRSVBNmZRwlGA2XjAwHhsebZlbIyIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiI1udg3FqUVZSmp11jWhyay0qHBg1i30zJCMpNjY2NjY2NjY2NjY2NjY2NjY3NzY3Nzc3Nzc3Nzc3Nzc3Nzc3Nzc3Nzc3Nzc3NzY3Nzc3Nzc3Nzc3Nzc2Nzc3Nzc3Nzc3Nzc3Nzc3Nzc3Nzc3Nzc3Nzc2Nzc3Njc3Nzc3Nzc3Nzc3Nzc3NyojJDN+kW5ZU1dPT1JbeHR1MSEfGRxokVIkJCxejY2NjYyMjIyMjIyMjIyMjIyNjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2Njo6Ojl8sJCRSk4l6X4d1WFxYfHYzJx0fGTSKcjIiI0GHmJiZmZiYmJiYmJiYmJiYmJiZmZmZmZiYmJiYmJmZmZmZmZiZmZmZmZmZmZmZmZmZmZmZmZmZmZmZmZmZmZmampmZmZmZmpqZmZqampqampqampqampqampqampqampqampqampqampqamolCIyIzc5OHXoZ4VVdvdjVbKBkYHWCKRiYkKmGTknhubW1sbGxsbGxsbGxsbGxsbGxsbGxsa2tra2tra2tra2tra2tra2trampqaWlpamlpaWlpaWlpaWlpaWlqamlpamlpaWlpaWlpaWlpaWlpaWlpaWlpaGhoaGhoaGhoaGhoZ2hoaGl2k5ZjKiQlRot5W3V/YHJ2NViJbSQZM4JuMCQkP4ORhElCQkFAQEBAQEBAQEA/Pz8/Pj8/Pz8/Pj09PT09PT09PT09PT08PDw8PDw7Ozs7Ozs7Ojo6Ojo6Ojk5OTk5OTo6Ojk5OTk5OTk5OTk5OTk4ODg4OTk5ODg4ODg4Nzc3NjY2NjY3NzdBhJSFQCQkL2+JaYiddXU1V4mEcl4oYH0+JSUpY42KY0JDRUZGRkZGRkVERENDQkJCQUFBQUFBQUBAPz8/Pj4+Pj49PT08PDw8Ozs7Ojo5OTk5OTo6Ojo6Ojs7Ozs7Ozs7PDw8PDw7Ozs7PDw8PT09PT09Pz9AQUJDREVGR0dJSUtMTExNTTw5YIyQZCkjJUJ9cWdqcjJbioWBJFZffGQtIyY/fYp7SEBISUpKSkpJSEdGRkVFREREQ0NDQ0FBQUFAQEA/Pz8/Pz4+PT09PDs7Ozs6Ojo6Ojk5OTk6Ojo6Ozs7Ozs8Ozw8PDw9PT08PDw9PT4/Pz9AQEBAQUJFRUdJSktMUVFTU1VWV1dWVUk3P3yOgT8mIStjfmFWK2CJhYF+DCJvezwlIipihYJfP0RISEVERERDQUFBQUBAQEBAPz8+Pz49Pj4+PT09PTw8PTw7Ozs7Ozo6Ojk5ODg4OTg4ODg4Nzc3ODk5ODg5OTo6OTk5OTk6Ojo6Ojs7Ozs7Ozs7PDw9PT9BQkNERkZHR0pLS0tOVFQ+Nl2FiWUpIiU7e28qWIiFgX58Di92WyojIkB4g3NEP0dIQzs6Ojo6Ojo6Ojo6Ojk5ODg4OTk5OTg4ODg4ODg4ODg3Nzc2NjY2Njc2NjY2NjY2NjY1NTU1NTU2NjY2NjY1NjU1NTU1NTQ0NDQ0NDQ0NDQ0NDQ0NDQ0NDQ0NDQ0NDQ0MzQ6UFJLNz5yhn5BIiMqWndgaH6Bf3x+GVxzNyUkJGOAgVo7QUdHPDo5OTk5OTk5OTk5OTk4ODg4ODg3Nzc3Njc3Nzc3Nzc2Njc3NjU2NjY2NjU2NjY2NjY1NTU1NTU1NTU1NTU1NTU1NDQzMzMzMzMzMzMzMzMzMzMzMzMzMzIyMzMzMzIyMjI0Q1JSPjNQgYRlJCQlNnR2Y2x+fH50M3dfKSMmRXqCbUA+REVAOTk5OTk5ODg4ODg4ODg3Nzc2NjY2NjY2NTY2NjY2NjY2NjY2NTU1NjU1NTU1NTU1NTU1NTQ0NDQ0NDQ0NDQ0NDQ0MzMzMzMzMzMzMzMyMjIyMjIyMjIyMjIyMjIyMjIyMjIyN01RSjY5boV8RiYiKWB8Z191fXEeXHI9JiMrZ4KAVzg/REM6ODc3Nzc3NjY2NjY2NjY2NjY2NjU1NjY2NjU2NTU1NTU1NTU0NDQ0NDQ0NDQ0NDQ0MzMzMzMzMzMzMzMzMzMzMzMzMzMyMjIyMjIyMjIyMjIyMjIyMjIyMjExMTExMTExMTExMT1PUD8yVYOEaSsjJj1zcV5kaBsrdVknIydFeoJtQDtBQj03NjY2Nzc3Nzc2NjY2NjY2NjU1NTU1NTU1NTU1NTU1NDQ0NDQzMzMzMzMzMzMzMzMzMzMyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMTExMTExMTExMTExMTExMTExMTExMTExMDJKT0g2OWyFfUYnIydZeGVGFjRybzklIyxpgn1TOT5AQDg1NTU1NjY1NTU1NTU1NTU1NVDs7Ww0R+3jdjY0NDSW7YkzMzM0ne3t7enIXTJQ7e1jMjOh7Z0zqu23NDIyMjIyMkrl7e3t7Yw07O3t7e3t7b8wq+20MDAwMDAwMDAwMDAwMDAwMDE6TU5BMFCBhmwtIyU5b2weNHRrWiQjJ0N9gmk9OkBAPDQ0NDQ0NDQ0NDQ0NDQ0NDQ0MzPb7UI0sOJbMzMzMzba7dMzMjIybe23X5Ht2DIy3+06MjJx7W8xgO2OMTExMTExMTHJ7XFddn5DlV5t7dhcZZwwfu2IMDAwMDAwMDAwMDAwMC8vLy8xRkxKODtthoFEJyMkWXZWVloiOCIkMWqCfk82PEA+NjQ0NDQzMzMzMzMzMzMzMzMzMzPX7T6b52EyMjIyMmnt1+1lMjIyaO2mMjPr6jQx3O03MTFt7WwxfO2LMTExMTExMTHF7UswMDY4MTBF7dEwMDcwb+15Ly8vLy8vLy8vLy8vLy8vLy8vN0lMQTFNgYZsMCMiOm9xRxkXJiIlRYCDZDs4QEA8NDQzMzMzMzMzMjIyMjIyMjIyMjLX7ZbrbTIyMjIyMrC/hO2xMTExaO22WY3tmjAw3O02MDBs7Wswe+2KMDAwMDAwMDDF7W9cZC8vLy9F7dAvLy8vY+1tLy8vLy8vLy8vLy8vLy8uLi4uMEJMSjg3ZYeDSCciJlN2RBMVIiIwboN+STQ7QD8/OjUyMjIyMjIyMjIyMjIyMjIyMjLX7erpXTExMTExQOl7QenqRDAwZ+3t7e3WYDAw3O02MDBs7Wswe+2KMDAwMDAwMC/F7e3ttC8vLy9F7dAvLy8uU+1dLi4uLi4uLi4uLi4uLi4uLi80P0pMTEIwR4KGcDEiIjVsYyETIyVGg4R5SDU0ODw9Pj05NTIyMjIyMTExMTExMTExMTHX7YTt2kMxMTExg+tbUcHtjTAwZ+2mMErQ6lEv3O02Ly9t7Wove+2KLy8vLy8vLy/F7UkwRS8vLy9F7dAuLi4uNNo4Li4uLi4uLi4uLi4uLi4vNUBISUtIPjMyR3uHh0cmJChPckUVJCVGfoWFfVw9NDM4PD09PTo3MzIxMDAwMDAwMDAwMDDX7Tyi7cA0MDAwyt/V1djt1zEvZu2mLy+e7YIvyO1OLy+F7Vkve+2KLy8vNC4uLi7F7UkuLjgxLi5E7dAuLi4uLkYuLi4tLS0tLi4tLS0uLzZARkdJSDwzMTthgYiIgUgmJCdMc1kbKyMmOmyChYR4WDkyMjY6PDw7Ojc0MTAwMDAwMDAwMDDa7T41xu2fMDBZ7V8vLzHd7Wsvau22W2/b7V0vku3FdYHd0zIuf+2hW118ai4uLi7J7W9bZqkuLi5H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IB4eISIjIiIhICowHx8eHh0bFxUWITZRaGljWUs2JyUkIyIiIiIkKCwyOENLUVlcW1xcW1pbW1tbW1paWlhYWFhYWFhYWlpaW1tbW1xcXF1dXFxaUk1EOTMsKCUiIiIiIyQlJzZLWWRoalA3IxgXJRsdHh4eHyAgJjghISEhISIlJSUmJyckJCMiISEhIiIhIDYfICAfHx4dHB8bExQYITlPX2VnXVBANSomJCIiIiIiIyQmJigvNj1CSU9SU1VWWFlZWVpaWlpaWlpaWVlZWFZVU1JRSkQ+NzAoJiYkIyIiIiIiJCYqNT9PXWdnXU84IRkXGBodKyseHx8fICAgIScnISIiIiMlJiYnJyglJyYkIyIhISIhJiofICAgHx4cGyojFhUVFxcWHixCVF9kYlxNRTcvKCMjIyMjIyIjIyMjIyMkKCovMTM0Nzg4Ojs6Ojo4NjQzMS8rKSUjIyMjIyMiIyMjIyMjKC83RFBbYmReU0ItHxgYFxocHh4eHzgfHyAgICEhISIiIiMjIiQmJycoKCkmJycmJCMjISEhISAgICAfHh0bGC8XFxYWFBgYFxQWGB8rOkleYF9cVlBIOzMpJyUlJSMiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIjJSUlJykzO0hQVlxeYF5NOyofGBYWGBocHR4eHh8fHywsICAhISEhIiMjJCQjIyQnJygpKSon");
    static double tplMean, tplNorm;

    static double[] Gray960(IntPtr h, out RECT wr)
    {
        if (!GetWindowRect(h, out wr)) return null;
        int w = wr.R - wr.L, hh = wr.B - wr.T;
        if (w < 400 || hh < 300) return null;
        using (var full = new Bitmap(w, hh, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(full)) { var dc = g.GetHdc(); PrintWindow(h, dc, 2); g.ReleaseHdc(dc); }
            using (var sm = new Bitmap(960, 540, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(sm)) g.DrawImage(full, 0, 0, 960, 540);
                var data = sm.LockBits(new Rectangle(0, 0, 960, 540), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                byte[] buf = new byte[data.Stride * 540];
                Marshal.Copy(data.Scan0, buf, 0, buf.Length);
                int stride = data.Stride;
                sm.UnlockBits(data);
                var gray = new double[960 * 540];
                for (int y = 0; y < 540; y++)
                    for (int x = 0; x < 960; x++)
                    {
                        int i = y * stride + x * 4;
                        gray[y * 960 + x] = 0.114 * buf[i] + 0.587 * buf[i + 1] + 0.299 * buf[i + 2];
                    }
                return gray;
            }
        }
    }

    // en iyi benzerlik (0..1) ve butonun ortasi (960x540 olceginde)
    static double MatchTft(double[] g, out int cx, out int cy)
    {
        if (tplNorm == 0)
        {
            double m = 0; foreach (var b in TftTpl) m += b; m /= TftTpl.Length;
            double n = 0; foreach (var b in TftTpl) n += (b - m) * (b - m);
            tplMean = m; tplNorm = Math.Sqrt(n);
        }
        double best = -1; cx = cy = 0;
        for (int dy = -10; dy <= 10; dy += 2)
            for (int dx = -10; dx <= 10; dx += 2)
            {
                int x0 = TX + dx, y0 = TY + dy;
                double mean = 0;
                for (int y = 0; y < TH; y++) for (int x = 0; x < TW; x++) mean += g[(y0 + y) * 960 + x0 + x];
                mean /= TW * TH;
                double s = 0, ss = 0;
                for (int y = 0; y < TH; y++)
                    for (int x = 0; x < TW; x++)
                    {
                        double v = g[(y0 + y) * 960 + x0 + x] - mean;
                        s += v * (TftTpl[y * TW + x] - tplMean); ss += v * v;
                    }
                double ncc = s / (Math.Sqrt(ss) * tplNorm + 1e-9);
                if (ncc > best) { best = ncc; cx = x0 + TW / 2; cy = y0 + TH / 2; }
            }
        return best;
    }

    static bool FindTftButton(IntPtr h, out Point screenPt)
    {
        screenPt = Point.Empty;
        RECT wr; var g = Gray960(h, out wr);
        if (g == null) return false;
        int cx, cy;
        if (MatchTft(g, out cx, out cy) < 0.8) return false;
        screenPt = new Point(wr.L + cx * (wr.R - wr.L) / 960, wr.T + cy * (wr.B - wr.T) / 540);
        return true;
    }

    void TftLoop()
    {
        DateTime lastClick = DateTime.MinValue;
        int seen = 0;
        while (running)
        {
            Thread.Sleep(700);
            if (!tftOn) { SetStatus(lblTft, "kapalı", Color.Gray); continue; }
            var ps = Process.GetProcessesByName("TFTClient-Win64-Shipping");
            if (ps.Length == 0) { SetStatus(lblTft, "oyun kapalı", Color.Gray); seen = 0; continue; }
            IntPtr h = ps[0].MainWindowHandle;
            if (h == IntPtr.Zero) { SetStatus(lblTft, "oyun açılıyor...", Color.DarkOrange); continue; }
            if (IsIconic(h)) { SetStatus(lblTft, "simge durumunda!", Color.Red); continue; }
            SetStatus(lblTft, "izleniyor", Color.Green);
            if ((DateTime.Now - lastClick).TotalSeconds < 12) continue;
            try
            {
                Point pt;
                if (!FindTftButton(h, out pt)) { seen = 0; continue; }
                seen++;
                if (seen < 2) continue;
                Log("TFT: Eşleşme bulundu!");
                for (int i = 0; i < delaySec * 10 && running; i++) Thread.Sleep(100);
                if (!FindTftButton(h, out pt)) { Log("TFT: Buton kayboldu (sen kabul etmiş olabilirsin)."); seen = 0; continue; }
                bool ok = false;
                for (int t = 0; t < 3 && running; t++)
                {
                    ClickAt(h, pt);
                    Thread.Sleep(1200);
                    if (!FindTftButton(h, out pt)) { ok = true; break; }
                }
                lastClick = DateTime.Now; seen = 0;
                if (ok) { Log("TFT: KABUL EDİLDİ ✔"); Notify("TFT eşleşmesi kabul edildi"); }
                else Log("TFT: Tıkladım ama buton hâlâ duruyor, kendin kabul et!");
            }
            catch (Exception ex) { Log("TFT hata: " + ex.Message); }
        }
    }
}
