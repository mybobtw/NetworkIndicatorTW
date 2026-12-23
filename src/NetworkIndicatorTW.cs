// 網路活動指示器（正體中文版，重新撰寫）。編碼：UTF-8。語法限 C# 5（csc 4.0）。
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Xml;
using Microsoft.Win32;

static class Native
{
    [DllImport("iphlpapi.dll")] public static extern int GetTcpStatistics(out MIB_TCPSTATS s);
    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
    [StructLayout(LayoutKind.Sequential)]
    public struct MIB_TCPSTATS
    {
        public uint RtoAlgorithm, RtoMin, RtoMax, MaxConn, ActiveOpens, PassiveOpens, AttemptFails,
            EstabResets, CurrEstab, InSegs, OutSegs, RetransSegs, InErrs, OutRsts, NumConns;
    }
}

static class U
{
    // XP 沒有微軟正黑體，依序退回可用的中文字型
    public static readonly string FontName = PickFont();
    static string PickFont()
    {
        string[] want = { "Microsoft JhengHei UI", "Microsoft JhengHei", "PMingLiU", "MingLiU" };
        using (InstalledFontCollection fc = new InstalledFontCollection())
            foreach (string w in want)
                foreach (FontFamily ff in fc.Families) if (ff.Name == w) return w;
        return SystemFonts.MessageBoxFont.Name;
    }
    public static Color Mix(Color a, Color b, float t)
    {
        return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }
    public static string Bytes(long b)
    {
        string[] u = { "B", "KB", "MB", "GB", "TB" };
        double v = b; int i = 0;
        while (v >= 1024 && i < 4) { v /= 1024; i++; }
        return i == 0 ? b.ToString("N0") + " B" : v.ToString("0.00") + " " + u[i];
    }
    public static string Speed(long bps)
    {
        if (bps <= 0) return "—";
        if (bps >= 1000000000L) return (bps / 1e9).ToString("0.0") + " Gbit/sec";
        return (bps / 1e6).ToString("0.0") + " Mbit/sec";
    }
    public static void Run(string file, string args)
    {
        try { Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true }); } catch { }
    }
}

// 彩色按鈕：每種功能用不同底色
class CBtn : Button
{
    public CBtn(string text, Color c)
    {
        Text = text; FlatStyle = FlatStyle.Flat; UseVisualStyleBackColor = false;
        BackColor = c; ForeColor = Color.White; Cursor = Cursors.Hand;
        FlatAppearance.BorderSize = 0;
        FlatAppearance.MouseOverBackColor = U.Mix(c, Color.White, 0.2f);
        FlatAppearance.MouseDownBackColor = U.Mix(c, Color.Black, 0.25f);
        Font = new Font(U.FontName, 9.5f, FontStyle.Bold);
        Size = new Size(88, 32);
    }
}

class Cfg
{
    const string Key = @"SOFTWARE\NetworkIndicatorTW";
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string RunName = "NetworkIndicatorTW";
    public bool All = true, Tcp = true, Udp, Icmp, Gray = true;
    public int Dur = 100, Type;
    public string[] Guid = { "", "", "" };
    public int[] IDur = { 500, 500, 500 };
    public bool[] Show = new bool[3];
    public int[] IType = new int[3];

    static int GI(RegistryKey k, string n, int d) { object v = k.GetValue(n); return v is int ? (int)v : d; }

    // 設定檔：%APPDATA%\NetworkIndicatorTW\<程式主檔名>.xml（開機啟動仍須寫在 Windows 的 Run 登錄項）
    static readonly string Dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NetworkIndicatorTW");
    public static readonly string FilePath = Path.Combine(Dir, Path.GetFileNameWithoutExtension(Application.ExecutablePath) + ".xml");

    static int Cl(int v, int lo, int hi) { return Math.Max(lo, Math.Min(hi, v)); }
    static string Q(XmlNode r, string n) { XmlNode x = r.SelectSingleNode(n); return x == null ? null : x.InnerText; }
    static int XI(XmlNode r, string n, int d) { int v; return int.TryParse(Q(r, n), out v) ? v : d; }

    public static Cfg Load()
    {
        Cfg c = new Cfg();
        string old = Path.Combine(Dir, "settings.xml");   // 舊版檔名，沿用一次
        if (!File.Exists(FilePath) && File.Exists(old)) try { File.Copy(old, FilePath); } catch { }
        if (File.Exists(FilePath))
        {
            try
            {
                XmlDocument d = new XmlDocument(); d.XmlResolver = null; d.Load(FilePath);
                XmlNode r = d.DocumentElement;
                c.All = XI(r, "IndicateAll", 1) != 0; c.Tcp = XI(r, "DisplayTCP", 1) != 0;
                c.Udp = XI(r, "DisplayUDP", 0) != 0; c.Icmp = XI(r, "DisplayICMP", 0) != 0;
                c.Gray = XI(r, "UseGrayedIcon", 1) != 0;
                c.Dur = Cl(XI(r, "GlobalDuration", 100), 50, 3000);
                c.Type = Cl(XI(r, "GlobalIconType", 0), 0, 2);
                for (int i = 0; i < 3; i++)
                {
                    XmlNode x = r.SelectSingleNode("Interface[@n='" + (i + 1) + "']");
                    if (x == null) continue;
                    c.Guid[i] = (Q(x, "Guid") ?? "").Trim();
                    c.IDur[i] = Cl(XI(x, "Duration", 500), 250, 3000);
                    c.Show[i] = XI(x, "Show", 0) != 0;
                    c.IType[i] = Cl(XI(x, "IconType", 0), 0, 2);
                }
            }
            catch { return new Cfg(); }
            return c;
        }
        c = LoadReg();
        try { c.Save(); } catch { }   // 由舊版登錄檔設定移轉成 XML
        return c;
    }

    static Cfg LoadReg()
    {
        Cfg c = new Cfg();
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Key))
        {
            if (k == null) return c;
            c.All = GI(k, "IndicateAll", 1) != 0; c.Tcp = GI(k, "DisplayTCP", 1) != 0;
            c.Udp = GI(k, "DisplayUDP", 0) != 0; c.Icmp = GI(k, "DisplayICMP", 0) != 0;
            c.Gray = GI(k, "UseGrayedIcon", 1) != 0;
            c.Dur = Cl(GI(k, "GlobalDuration", 100), 50, 3000);
            c.Type = Cl(GI(k, "GlobalIconType", 0), 0, 2);
            for (int i = 0; i < 3; i++)
            {
                string n = (i + 1).ToString();
                c.Guid[i] = (k.GetValue("SelectedInterfaceGUID" + n) as string) ?? "";
                c.IDur[i] = Cl(GI(k, "InterfaceDuration" + n, 500), 250, 3000);
                c.Show[i] = GI(k, "DisplayInterfaceIcon" + n, 0) != 0;
                c.IType[i] = Cl(GI(k, "DisplayInterfaceIconType" + n, 0), 0, 2);
            }
        }
        return c;
    }

    public void Save()
    {
        XmlDocument d = new XmlDocument();
        XmlElement r = d.CreateElement("Settings"); d.AppendChild(r);
        Action<XmlElement, string, string> add = delegate (XmlElement p, string n, string v)
        {
            XmlElement e = d.CreateElement(n); e.InnerText = v; p.AppendChild(e);
        };
        add(r, "IndicateAll", All ? "1" : "0"); add(r, "DisplayTCP", Tcp ? "1" : "0");
        add(r, "DisplayUDP", Udp ? "1" : "0"); add(r, "DisplayICMP", Icmp ? "1" : "0");
        add(r, "UseGrayedIcon", Gray ? "1" : "0"); add(r, "GlobalDuration", Dur.ToString());
        add(r, "GlobalIconType", Type.ToString());
        for (int i = 0; i < 3; i++)
        {
            XmlElement x = d.CreateElement("Interface"); x.SetAttribute("n", (i + 1).ToString()); r.AppendChild(x);
            add(x, "Guid", Guid[i]); add(x, "Duration", IDur[i].ToString());
            add(x, "Show", Show[i] ? "1" : "0"); add(x, "IconType", IType[i].ToString());
        }
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
        string tmp = FilePath + ".tmp";
        d.Save(tmp);
        File.Copy(tmp, FilePath, true); File.Delete(tmp);
    }

    public static bool GetStartup()
    {
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey)) { return k != null && k.GetValue(RunName) != null; }
    }
    public static void SetStartup(bool on)
    {
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
        {
            if (on) k.SetValue(RunName, "\"" + Application.ExecutablePath + "\"");
            else k.DeleteValue(RunName, false);
        }
    }
}

static class Icons
{
    static readonly Dictionary<int, Icon> cache = new Dictionary<int, Icon>();
    public static Icon Get(int type, bool rx, bool tx, bool gray)
    {
        int key = type * 8 + (rx ? 1 : 0) + (tx ? 2 : 0) + (gray ? 4 : 0);
        Icon ic;
        if (!cache.TryGetValue(key, out ic)) { ic = Make(type, rx, tx, gray); cache[key] = ic; }
        return ic;
    }
    static Icon Make(int type, bool rx, bool tx, bool gray)
    {
        using (Bitmap bmp = Draw(type, rx, tx, gray, Math.Max(16, SystemInformation.SmallIconSize.Width)))
        {
            IntPtr h = bmp.GetHicon();
            Icon ic = (Icon)Icon.FromHandle(h).Clone();
            Native.DestroyIcon(h);
            return ic;
        }
    }
    // 繪製圖示點陣圖（系匣圖示與「關於」視窗共用；src\app.ico 亦由此繪製）
    public static Bitmap Draw(int type, bool rx, bool tx, bool gray, int s)
    {
        Color off = Color.FromArgb(80, 92, 92), body = Color.FromArgb(38, 42, 54);
        Color cr = gray ? Color.Silver : rx ? Color.FromArgb(40, 230, 70) : off;
        Color ct = gray ? Color.Silver : tx ? Color.FromArgb(255, 80, 50) : off;
        Bitmap bmp = new Bitmap(s, s, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(s / 16f, s / 16f);
            using (SolidBrush bb = new SolidBrush(body), br = new SolidBrush(cr), bt = new SolidBrush(ct))
            {
                if (type == 0)
                {   // 兩台電腦：左上接收、右下傳送
                    g.FillRectangle(bb, 0, 0, 10, 8); g.FillRectangle(br, 1, 1, 8, 6); g.FillRectangle(bb, 3.5f, 8, 3, 1.5f);
                    g.FillRectangle(bb, 6, 7, 10, 8); g.FillRectangle(bt, 7, 8, 8, 6); g.FillRectangle(bb, 9.5f, 15, 3, 1);
                }
                else if (type == 1)
                {   // 箭頭：左下箭頭＝接收，右上箭頭＝傳送
                    g.FillPolygon(br, new PointF[] { new PointF(4, 15), new PointF(0, 8), new PointF(3, 8), new PointF(3, 1), new PointF(5, 1), new PointF(5, 8), new PointF(8, 8) });
                    g.FillPolygon(bt, new PointF[] { new PointF(12, 1), new PointF(8, 8), new PointF(11, 8), new PointF(11, 15), new PointF(13, 15), new PointF(13, 8), new PointF(16, 8) });
                }
                else
                {   // 兩顆燈號
                    g.FillEllipse(bb, 0, 0, 16, 7.5f); g.FillEllipse(br, 1.5f, 1.2f, 13, 5);
                    g.FillEllipse(bb, 0, 8.5f, 16, 7.5f); g.FillEllipse(bt, 1.5f, 9.7f, 13, 5);
                }
            }
        }
        return bmp;
    }
}

// 圓弧頁籤：頁籤列與頁框自繪，頁籤左右邊緣與頁內的框對齊
class RTabs : Panel
{
    public const int H = 34, M = 12, P = 3;
    public Color[] Colors; public string[] Names; public Panel[] Pages; int sel;
    public RTabs(string[] names, Color[] colors)
    {
        Names = names; Colors = colors; Pages = new Panel[names.Length];
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        for (int i = 0; i < names.Length; i++)
        {
            Pages[i] = new Panel(); Pages[i].BackColor = U.Mix(colors[i], Color.White, 0.9f);
            Pages[i].Visible = i == 0; Controls.Add(Pages[i]);
        }
    }
    public int SelectedIndex
    {
        get { return sel; }
        set { sel = value; for (int i = 0; i < Pages.Length; i++) Pages[i].Visible = i == sel; Invalidate(); }
    }
    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (Pages == null || Pages[Pages.Length - 1] == null) return;
        foreach (Panel p in Pages) p.SetBounds(P, H + P, Width - 2 * P, Height - H - 2 * P);
    }
    static GraphicsPath Round(Rectangle r, int d, bool topOnly)
    {
        GraphicsPath p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        if (topOnly) p.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
        else { p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); }
        p.CloseFigure(); return p;
    }
    // 第一個頁籤左緣 = M、最後一個右緣 = Width - M，與頁內框同寬；頁籤間隔 2px
    int TabX(int i) { int n = Names.Length; return M + i * ((Width - 2 * M - 2 * (n - 1)) / n + 2); }
    int TabR(int i) { return i == Names.Length - 1 ? Width - M : TabX(i + 1) - 2; }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(BackColor);
        Color c = Colors[sel];
        Rectangle fr = new Rectangle(1, H - 1, Width - 3, Height - H);
        using (GraphicsPath fp = Round(fr, 14, false))
        using (SolidBrush fb = new SolidBrush(U.Mix(c, Color.White, 0.9f)))
        using (Pen fpn = new Pen(c, 2))
        { g.FillPath(fb, fp); g.DrawPath(fpn, fp); }
        for (int i = 0; i < Names.Length; i++)
        {
            bool on = i == sel;
            Rectangle r = new Rectangle(TabX(i), on ? 2 : 6, TabR(i) - TabX(i), (on ? H + 1 : H - 1) - (on ? 2 : 6));
            using (GraphicsPath tp = Round(r, 14, true))
            using (SolidBrush tb = new SolidBrush(on ? Colors[i] : U.Mix(Colors[i], Color.White, 0.6f)))
                g.FillPath(tb, tp);
            using (Font ft = new Font(U.FontName, 9.5f, on ? FontStyle.Bold : FontStyle.Regular))
                TextRenderer.DrawText(g, Names[i], ft, r, on ? Color.White : Color.FromArgb(40, 40, 40),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Y >= H || e.X < M) return;
        for (int i = 0; i < Names.Length; i++) if (e.X >= TabX(i) && e.X < TabR(i)) { SelectedIndex = i; return; }
    }
}

class NicItem
{
    public string Id, Name;
    public override string ToString() { return Name; }
}

class Slot
{
    public NotifyIcon Ni = new NotifyIcon();
    public long PRx, PTx, RxUntil, TxUntil;
    public bool Init;
    public int Key = -1;
}

class App : ApplicationContext
{
    public Cfg C;
    public List<NetworkInterface> Nics = new List<NetworkInterface>();
    readonly Slot G = new Slot();
    readonly Slot[] S = { new Slot(), new Slot(), new Slot() };
    readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer();
    readonly Stopwatch sw = Stopwatch.StartNew();
    readonly IPGlobalProperties ipp = IPGlobalProperties.GetIPGlobalProperties();
    long lastNic = -10000, lastTip = -10000;
    Form trafficForm, statsForm;

    public App()
    {
        C = Cfg.Load();
        ContextMenuStrip m = new ContextMenuStrip();
        m.Font = new Font(U.FontName, 9f);
        m.Items.Add("關於", null, delegate { Dialogs.About(); });
        m.Items.Add("設定", null, delegate { Dialogs.Settings(this); });
        m.Items.Add(new ToolStripSeparator());
        m.Items.Add("網路流量", null, delegate { OpenTraffic(); });
        m.Items.Add("網路統計", null, delegate { OpenStats(); });
        m.Items.Add(new ToolStripSeparator());
        m.Items.Add("網路連線", null, delegate { U.Run(Environment.SystemDirectory + @"\ncpa.cpl", ""); });
        m.Items.Add(new ToolStripSeparator());
        m.Items.Add("結束", null, delegate { Quit(); });
        Slot[] all = { G, S[0], S[1], S[2] };
        foreach (Slot s in all)
        {
            s.Ni.ContextMenuStrip = m;
            s.Ni.DoubleClick += delegate { OpenTraffic(); };
        }
        RefreshNics();
        Apply();
        tick.Interval = 50;
        tick.Tick += delegate { try { Tick(); } catch { } };
        tick.Start();
    }

    void Quit()
    {
        tick.Stop();
        G.Ni.Visible = false; foreach (Slot s in S) s.Ni.Visible = false;
        G.Ni.Dispose(); foreach (Slot s in S) s.Ni.Dispose();
        ExitThread();
    }

    public void RefreshNics()
    {
        Nics.Clear();
        try
        {
            foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces())
                if (n.NetworkInterfaceType != NetworkInterfaceType.Loopback && n.NetworkInterfaceType != NetworkInterfaceType.Tunnel && !Has(n, Filters))
                    Nics.Add(n);
        }
        catch { }
        lastNic = sw.ElapsedMilliseconds;
    }

    // 篩選驅動（WFP、QoS…）與實體網卡共用計數；虛擬網卡不計入「全部介面」，避免重複計算
    static readonly string[] Filters = { "-WFP ", "-QoS ", "-Npcap ", "-VirtualBox ", "LightWeight Filter", "Packet Scheduler" };
    static readonly string[] Virtuals = { "VMware", "Hyper-V", "vEthernet", "VirtualBox", "Virtual", "Bluetooth", "TAP-", "WireGuard", "Npcap" };
    static bool Has(NetworkInterface n, string[] keys)
    {
        string s = n.Name + "|" + n.Description;
        foreach (string k in keys) if (s.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    public void Apply()
    {
        bool any = false;
        for (int i = 0; i < 3; i++) { S[i].Ni.Visible = C.Show[i]; S[i].Key = -1; S[i].Init = false; any |= C.Show[i]; }
        G.Ni.Visible = C.All || !any; G.Key = -1; G.Init = false;
        lastTip = -10000;
    }

    NetworkInterface Find(string id)
    {
        foreach (NetworkInterface n in Nics) if (n.Id == id) return n;
        return null;
    }

    // 舊版 API 的位元組計數器可能是 32 位元（約 4 GB 回繞）：偵測由接近上限掉回接近 0，補上 2^32
    class Wrap { public long PR, PT, OR, OT; }
    readonly Dictionary<string, Wrap> wraps = new Dictionary<string, Wrap>();
    static bool Dropped(long p, long c) { return c < p && p > 0xC0000000L && c < 0x40000000L; }
    void Read(NetworkInterface n, out long rx, out long tx)
    {
        IPv4InterfaceStatistics st = n.GetIPv4Statistics();
        long r = st.BytesReceived, t = st.BytesSent;
        Wrap w;
        if (!wraps.TryGetValue(n.Id, out w)) { w = new Wrap(); wraps[n.Id] = w; }
        if (Dropped(w.PR, r)) w.OR += 1L << 32;
        if (Dropped(w.PT, t)) w.OT += 1L << 32;
        w.PR = r; w.PT = t;
        rx = r + w.OR; tx = t + w.OT;
    }

    // 回傳 {接收位元組, 傳送位元組, 連線速度}；id 為 null 代表全部介面
    public long[] Totals(string id)
    {
        long rx = 0, tx = 0, sp = 0;
        foreach (NetworkInterface n in Nics)
        {
            if (id != null ? n.Id != id : Has(n, Virtuals)) continue;
            try
            {
                long r, t; Read(n, out r, out t);
                rx += r; tx += t;
                if (n.OperationalStatus == OperationalStatus.Up && n.Speed > sp) sp = n.Speed;
            }
            catch { }
        }
        return new long[] { rx, tx, sp };
    }

    void Proto(out long rx, out long tx)
    {
        rx = 0; tx = 0;
        if (C.Tcp)
        {
            try { TcpStatistics t = ipp.GetTcpIPv4Statistics(); rx += t.SegmentsReceived; tx += t.SegmentsSent; } catch { }
            try { TcpStatistics t = ipp.GetTcpIPv6Statistics(); rx += t.SegmentsReceived; tx += t.SegmentsSent; } catch { }
        }
        if (C.Udp)
        {
            try { UdpStatistics u = ipp.GetUdpIPv4Statistics(); rx += u.DatagramsReceived; tx += u.DatagramsSent; } catch { }
            try { UdpStatistics u = ipp.GetUdpIPv6Statistics(); rx += u.DatagramsReceived; tx += u.DatagramsSent; } catch { }
        }
        if (C.Icmp)
        {
            try { IcmpV4Statistics v = ipp.GetIcmpV4Statistics(); rx += v.MessagesReceived; tx += v.MessagesSent; } catch { }
            try { IcmpV6Statistics v = ipp.GetIcmpV6Statistics(); rx += v.MessagesReceived; tx += v.MessagesSent; } catch { }
        }
    }

    void Upd(Slot s, long rx, long tx, int dur, int type, bool gray, long now)
    {
        if (s.Init)
        {
            if (rx != s.PRx) s.RxUntil = now + dur;
            if (tx != s.PTx) s.TxUntil = now + dur;
        }
        s.Init = true; s.PRx = rx; s.PTx = tx;
        bool a = s.RxUntil > now, b = s.TxUntil > now;
        int key = (a ? 1 : 0) | (b ? 2 : 0) | (gray ? 4 : 0) | (type << 3);
        if (key != s.Key) { s.Key = key; s.Ni.Icon = Icons.Get(type, a, b, gray); }
    }

    void Tick()
    {
        long now = sw.ElapsedMilliseconds;
        if (now - lastNic > 3000) RefreshNics();
        if (G.Ni.Visible)
        {
            long rx, tx; Proto(out rx, out tx);
            Upd(G, rx, tx, C.Dur, C.Type, false, now);
        }
        for (int i = 0; i < 3; i++)
        {
            if (!S[i].Ni.Visible) continue;
            NetworkInterface n = Find(C.Guid[i]);
            bool up = n != null && n.OperationalStatus == OperationalStatus.Up;
            long r = 0, t = 0;
            if (n != null) { try { Read(n, out r, out t); } catch { } }
            Upd(S[i], r, t, C.IDur[i], C.IType[i], C.Gray && !up, now);
        }
        if (now - lastTip > 1000) { lastTip = now; UpdateTips(); }
    }

    void SetTip(Slot s, string name, long[] t)
    {
        // NotifyIcon.Text 在 .NET 4.0 上限 63 字：統計行保留，名稱截短
        string rest = "\n速度 " + U.Speed(t[2]) + "\n已接收 " + U.Bytes(t[0]) + "\n已傳送 " + U.Bytes(t[1]);
        int room = Math.Max(0, 63 - rest.Length);
        string txt = (name.Length > room ? name.Substring(0, room) : name) + rest;
        s.Ni.Text = txt.Length > 63 ? txt.Substring(0, 63) : txt;
    }

    void UpdateTips()
    {
        if (G.Ni.Visible) SetTip(G, "全部介面", Totals(null));
        for (int i = 0; i < 3; i++)
        {
            if (!S[i].Ni.Visible) continue;
            NetworkInterface n = Find(C.Guid[i]);
            string nm = n == null ? "（未選擇介面）" : n.Name;
            SetTip(S[i], nm.Length > 40 ? nm.Substring(0, 40) : nm, n == null ? new long[3] : Totals(n.Id));
        }
    }

    void OpenTraffic()
    {
        if (trafficForm != null && !trafficForm.IsDisposed) { trafficForm.Activate(); return; }
        trafficForm = Dialogs.Traffic(this); trafficForm.Show();
    }
    void OpenStats()
    {
        if (statsForm != null && !statsForm.IsDisposed) { statsForm.Activate(); return; }
        statsForm = Dialogs.Stats(); statsForm.Show();
    }
}

static class Dialogs
{
    static readonly Color Blue = Color.FromArgb(41, 98, 200), Green = Color.FromArgb(30, 140, 80),
        Red = Color.FromArgb(200, 50, 50), Slate = Color.FromArgb(70, 100, 130);
    static readonly Color[] TabColors = {
        Color.FromArgb(41, 98, 200), Color.FromArgb(30, 140, 80), Color.FromArgb(225, 120, 20), Color.FromArgb(130, 70, 190) };

    static Form NewForm(string title, int w, int h)
    {
        Form f = new Form();
        f.Font = new Font(U.FontName, 9f);
        f.AutoScaleMode = AutoScaleMode.Dpi; f.AutoScaleDimensions = new SizeF(96f, 96f);
        f.Text = title; f.FormBorderStyle = FormBorderStyle.FixedDialog;
        f.MaximizeBox = false; f.MinimizeBox = false; f.ShowIcon = false; f.ShowInTaskbar = false;
        f.StartPosition = FormStartPosition.CenterScreen; f.ClientSize = new Size(w, h);
        return f;
    }
    static T Add<T>(Control p, T c, int x, int y, int w, int h) where T : Control
    {
        c.Location = new Point(x, y); if (w > 0) c.Size = new Size(w, h); p.Controls.Add(c); return c;
    }
    static Label Lbl(Control p, string t, int x, int y, int w)
    {
        Label l = new Label(); l.Text = t; l.AutoSize = false; l.TextAlign = ContentAlignment.MiddleLeft;
        l.BackColor = Color.Transparent; return Add(p, l, x, y, w, 24);
    }
    static CheckBox Chk(Control p, string t, int x, int y, int w)
    {
        CheckBox c = new CheckBox(); c.Text = t; c.BackColor = Color.Transparent; return Add(p, c, x, y, w, 24);
    }
    static NumericUpDown Num(Control p, int x, int y, int min, int max, int v)
    {
        NumericUpDown n = new NumericUpDown(); n.Minimum = min; n.Maximum = max; n.Increment = 50;
        n.Value = Math.Max(min, Math.Min(max, v)); return Add(p, n, x, y, 80, 24);
    }
    static ComboBox Combo(Control p, int x, int y, int w)
    {
        ComboBox c = new ComboBox(); c.DropDownStyle = ComboBoxStyle.DropDownList; return Add(p, c, x, y, w, 24);
    }
    static ComboBox IconCombo(Control p, int x, int y, int sel)
    {
        ComboBox c = Combo(p, x, y, 160);
        c.Items.AddRange(new object[] { "兩台電腦", "上下箭頭", "雙燈號" });
        c.SelectedIndex = Math.Max(0, Math.Min(2, sel)); return c;
    }

    public static void About()
    {
        using (Form f = NewForm("關於", 340, 140))
        {
            PictureBox logo = Add(f, new PictureBox(), 24, 20, 64, 64);
            logo.SizeMode = PictureBoxSizeMode.StretchImage; logo.Image = Icons.Draw(0, true, true, false, 128);
            Label t = Lbl(f, "網路活動指示器 2.0", 104, 36, 220);
            t.Font = new Font(U.FontName, 13f, FontStyle.Bold); t.ForeColor = Blue; t.Height = 32;
            CBtn ok = Add(f, new CBtn("確定", Blue), 232, 92, 0, 0);
            f.AcceptButton = ok; ok.DialogResult = DialogResult.OK;
            f.ShowDialog();
        }
    }

    public static void Settings(App app)
    {
        Cfg c = app.C; app.RefreshNics();
        using (Form f = NewForm("設定", 460, 410))
        {
            string[] names = { "全部介面", "網路介面 1", "網路介面 2", "網路介面 3" };
            RTabs tabs = Add(f, new RTabs(names, TabColors), 10, 10, 440, 345);
            Panel[] pg = tabs.Pages;
            // 頁內的框與頁籤列左右邊緣對齊
            int GX = RTabs.M - RTabs.P, GW = 440 - 2 * RTabs.M;

            // 第 1 頁：全部介面
            Panel p0 = pg[0];
            GroupBox g1 = Add(p0, new GroupBox(), GX, 10, GW, 140); g1.Text = "指示對象"; g1.BackColor = Color.Transparent;
            RadioButton rAll = Add(g1, new RadioButton(), 16, 24, 370, 24); rAll.Text = "指示所有可用介面的流量";
            CheckBox cT = Chk(g1, "TCP 封包", 38, 50, 90), cU = Chk(g1, "UDP 封包", 140, 50, 90), cI = Chk(g1, "ICMP 封包", 244, 50, 100);
            RadioButton rSel = Add(g1, new RadioButton(), 16, 80, 370, 24); rSel.Text = "指示所選介面的流量";
            CheckBox cG = Chk(g1, "所選介面未連線時顯示灰色圖示", 38, 106, 350);
            rAll.Checked = c.All; rSel.Checked = !c.All; cT.Checked = c.Tcp; cU.Checked = c.Udp; cI.Checked = c.Icmp; cG.Checked = c.Gray;
            EventHandler en = delegate { cT.Enabled = cU.Enabled = cI.Enabled = rAll.Checked; };
            rAll.CheckedChanged += en; en(null, null);
            Lbl(p0, "閃爍時間 (毫秒)：", GX + 16, 164, 130);
            NumericUpDown nD = Num(p0, GX + 150, 164, 50, 3000, c.Dur); Lbl(p0, "(50 毫秒 – 3 秒)", GX + 240, 164, 150);
            Lbl(p0, "圖示樣式：", GX + 16, 198, 130); ComboBox cbT = IconCombo(p0, GX + 150, 198, c.Type);
            CheckBox cS = Chk(p0, "隨 Windows 啟動時載入", GX + 16, 238, 350); cS.Checked = Cfg.GetStartup();

            // 第 2~4 頁：各別網路介面
            ComboBox[] cbN = new ComboBox[3]; CheckBox[] cShow = new CheckBox[3];
            NumericUpDown[] nI = new NumericUpDown[3]; ComboBox[] cbIT = new ComboBox[3];
            for (int i = 0; i < 3; i++)
            {
                Panel p = pg[i + 1];
                GroupBox g = Add(p, new GroupBox(), GX, 10, GW, 66); g.Text = " 網路介面 "; g.BackColor = Color.Transparent;
                cbN[i] = Combo(g, 14, 26, GW - 28);
                cShow[i] = Chk(p, "顯示圖示", GX + 16, 92, 200); cShow[i].Checked = c.Show[i];
                Lbl(p, "閃爍時間 (毫秒)：", GX + 16, 128, 130); nI[i] = Num(p, GX + 150, 128, 250, 3000, c.IDur[i]);
                Lbl(p, "(250 毫秒 – 3 秒)", GX + 240, 128, 150);
                Lbl(p, "圖示樣式：", GX + 16, 162, 130); cbIT[i] = IconCombo(p, GX + 150, 162, c.IType[i]);
            }

            // 已在其他分頁選過的介面卡不再列出
            Action<int, string> fill = delegate (int idx, string cur)
            {
                HashSet<string> taken = new HashSet<string>();
                for (int j = 0; j < 3; j++)
                    if (j != idx && cbN[j].SelectedItem != null) taken.Add(((NicItem)cbN[j].SelectedItem).Id);
                cbN[idx].Items.Clear();
                cbN[idx].Items.Add(new NicItem { Id = "", Name = "（未選擇）" });
                foreach (NetworkInterface n in app.Nics) if (n.Id == cur || !taken.Contains(n.Id)) cbN[idx].Items.Add(new NicItem { Id = n.Id, Name = n.Name });
                cbN[idx].SelectedIndex = 0;
                for (int k = 0; k < cbN[idx].Items.Count; k++) if (((NicItem)cbN[idx].Items[k]).Id == cur) cbN[idx].SelectedIndex = k;
            };
            for (int i = 0; i < 3; i++) { cbN[i].Items.Add(new NicItem { Id = "", Name = "（未選擇）" }); cbN[i].SelectedIndex = 0; }
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                fill(idx, c.Guid[idx]);
                cbN[idx].DropDown += delegate { fill(idx, ((NicItem)cbN[idx].SelectedItem).Id); };
            }

            CBtn ok = Add(f, new CBtn("確定", Green), 264, 366, 0, 0);
            CBtn cancel = Add(f, new CBtn("取消", Red), 362, 366, 0, 0);
            f.AcceptButton = ok; f.CancelButton = cancel; cancel.DialogResult = DialogResult.Cancel;
            ok.Click += delegate
            {
                c.All = rAll.Checked; c.Tcp = cT.Checked; c.Udp = cU.Checked; c.Icmp = cI.Checked; c.Gray = cG.Checked;
                c.Dur = (int)nD.Value; c.Type = cbT.SelectedIndex;
                for (int i = 0; i < 3; i++)
                {
                    c.Guid[i] = ((NicItem)cbN[i].SelectedItem).Id; c.Show[i] = cShow[i].Checked;
                    c.IDur[i] = (int)nI[i].Value; c.IType[i] = cbIT[i].SelectedIndex;
                }
                try { Cfg.SetStartup(cS.Checked); c.Save(); } catch (Exception ex) { MessageBox.Show(ex.Message, "儲存失敗"); }
                app.Apply(); f.DialogResult = DialogResult.OK;
            };
            f.ShowDialog();
        }
    }

    public static Form Traffic(App app)
    {
        app.RefreshNics();
        Form f = NewForm("網路流量", 420, 262);
        Lbl(f, "網路介面：", 14, 14, 90);
        ComboBox cb = Combo(f, 106, 14, 300);
        cb.Items.Add(new NicItem { Id = null, Name = "所有介面" });
        foreach (NetworkInterface n in app.Nics) cb.Items.Add(new NicItem { Id = n.Id, Name = n.Name });
        cb.SelectedIndex = 0;
        GroupBox g = Add(f, new GroupBox(), 12, 52, 396, 156); g.Text = " 網路介面流量 "; g.ForeColor = Blue;
        string[] rows = { "已接收：", "已傳送：", "接收速率：", "傳送速率：", "連線速度：" };
        Label[] val = new Label[5];
        for (int i = 0; i < 5; i++)
        {
            Label l = Lbl(g, rows[i], 16, 22 + i * 26, 100); l.ForeColor = Color.FromArgb(50, 50, 50);
            val[i] = Lbl(g, "—", 120, 22 + i * 26, 260); val[i].Font = new Font(U.FontName, 9.5f, FontStyle.Bold);
        }
        val[0].ForeColor = Color.FromArgb(20, 140, 50); val[1].ForeColor = Color.FromArgb(200, 60, 40);
        CBtn close = Add(f, new CBtn("關閉", Slate), 320, 218, 0, 0);
        f.CancelButton = close; close.Click += delegate { f.Close(); };
        long[] prev = null; long prevT = 0; Stopwatch sw = Stopwatch.StartNew();
        System.Windows.Forms.Timer t = new System.Windows.Forms.Timer(); t.Interval = 1000;
        EventHandler upd = delegate
        {
            string id = ((NicItem)cb.SelectedItem).Id; long[] cur = app.Totals(id); long now = sw.ElapsedMilliseconds;
            val[0].Text = U.Bytes(cur[0]); val[1].Text = U.Bytes(cur[1]); val[4].Text = U.Speed(cur[2]);
            if (prev != null && now > prevT && cur[0] >= prev[0] && cur[1] >= prev[1])
            {
                double dt = (now - prevT) / 1000.0;
                val[2].Text = U.Bytes((long)((cur[0] - prev[0]) / dt)) + "/s"; val[3].Text = U.Bytes((long)((cur[1] - prev[1]) / dt)) + "/s";
            }
            else { val[2].Text = "—"; val[3].Text = "—"; }
            prev = cur; prevT = now;
        };
        cb.SelectedIndexChanged += delegate { prev = null; upd(null, null); };
        t.Tick += upd; upd(null, null); t.Start();
        f.FormClosed += delegate { t.Stop(); t.Dispose(); };
        return f;
    }

    public static Form Stats()
    {
        Form f = NewForm("網路統計", 480, 520);
        ListView lv = Add(f, new ListView(), 10, 10, 460, 452);
        lv.View = View.Details; lv.FullRowSelect = true; lv.GridLines = true; lv.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        lv.Columns.Add("   參數", 290); lv.Columns.Add("   數值", 150);
        ListViewGroup gT = new ListViewGroup("TCP"), gU = new ListViewGroup("UDP"), gI = new ListViewGroup("ICMP");
        lv.Groups.AddRange(new ListViewGroup[] { gT, gU, gI });
        List<Func<string>> getters = new List<Func<string>>();
        Action<ListViewGroup, string, Func<string>> row = delegate (ListViewGroup g, string name, Func<string> fn)
        {
            ListViewItem it = new ListViewItem(name); it.Group = g; it.SubItems.Add("—"); lv.Items.Add(it); getters.Add(fn);
        };
        Native.MIB_TCPSTATS ts = new Native.MIB_TCPSTATS();
        Func<uint, string> N = delegate (uint v) { return v.ToString("N0"); };
        row(gT, "累計連線數", delegate { return N(ts.NumConns); });
        row(gT, "傳送重設旗標的區段", delegate { return N(ts.OutRsts); });
        row(gT, "接收錯誤", delegate { return N(ts.InErrs); });
        row(gT, "重傳區段", delegate { return N(ts.RetransSegs); });
        row(gT, "傳送區段", delegate { return N(ts.OutSegs); });
        row(gT, "接收區段", delegate { return N(ts.InSegs); });
        row(gT, "目前已建立的連線", delegate { return N(ts.CurrEstab); });
        row(gT, "重設的連線總數", delegate { return N(ts.EstabResets); });
        row(gT, "連線嘗試失敗", delegate { return N(ts.AttemptFails); });
        row(gT, "被動開啟的連線", delegate { return N(ts.PassiveOpens); });
        row(gT, "主動開啟的連線", delegate { return N(ts.ActiveOpens); });
        row(gT, "最大連線數", delegate { return ts.MaxConn == 0xFFFFFFFF ? "動態" : N(ts.MaxConn); });
        row(gT, "最大逾時 (毫秒)", delegate { return ts.RtoMax == 0xFFFFFFFF ? "無限制" : N(ts.RtoMax); });
        row(gT, "最小逾時 (毫秒)", delegate { return N(ts.RtoMin); });
        row(gT, "逾時演算法", delegate
        {
            switch (ts.RtoAlgorithm) { case 2: return "固定逾時"; case 3: return "MIL-STD-1778"; case 4: return "Van Jacobson 演算法"; default: return "其他"; }
        });
        IPGlobalProperties ip = IPGlobalProperties.GetIPGlobalProperties();
        row(gU, "接收資料包", delegate { try { return ip.GetUdpIPv4Statistics().DatagramsReceived.ToString("N0"); } catch { return "—"; } });
        row(gU, "傳送資料包", delegate { try { return ip.GetUdpIPv4Statistics().DatagramsSent.ToString("N0"); } catch { return "—"; } });
        row(gI, "接收封包", delegate { try { return ip.GetIcmpV4Statistics().MessagesReceived.ToString("N0"); } catch { return "—"; } });
        row(gI, "傳送封包", delegate { try { return ip.GetIcmpV4Statistics().MessagesSent.ToString("N0"); } catch { return "—"; } });
        CBtn close = Add(f, new CBtn("關閉", Slate), 382, 474, 0, 0);
        f.CancelButton = close; close.Click += delegate { f.Close(); };
        System.Windows.Forms.Timer t = new System.Windows.Forms.Timer(); t.Interval = 1000;
        EventHandler upd = delegate
        {
            Native.GetTcpStatistics(out ts);
            for (int i = 0; i < getters.Count; i++) lv.Items[i].SubItems[1].Text = getters[i]();
        };
        t.Tick += upd; upd(null, null); t.Start();
        f.FormClosed += delegate { t.Stop(); t.Dispose(); };
        return f;
    }
}

static class Program
{
    [STAThread]
    static void Main()
    {
        bool created;
        using (Mutex m = new Mutex(true, @"Local\NetworkIndicatorTW", out created))
        {
            if (!created) return;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new App());
        }
    }
}
