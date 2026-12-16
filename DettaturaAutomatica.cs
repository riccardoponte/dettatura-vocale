// DettaturaAutomatica.exe - Dettatura vocale
//  * Pulsante sulla barra delle applicazioni (fissabile accanto alle altre app):
//    clic = avvia/ferma la digitazione vocale di Windows nel campo dove stavi scrivendo.
//    Mentre la dettatura ascolta, l'icona mostra onde animate che seguono la voce.
//  * Dettatura automatica: clic del mouse in un campo di testo = la dettatura parte da sola.
//  * Silenzia i suoni di inizio/fine della digitazione vocale (solo quelli, nel mixer volume).
//  * Icona nell'area di notifica: attiva/disattiva la dettatura automatica, esci.
//  * Nasconde il riquadro della digitazione vocale di Windows (invisibile e trasparente ai clic).
//  * Eventi ed errori in registro.txt.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;

static class Program {
  [STAThread]
  static void Main() {
    bool nuovo; var mtx = new Mutex(true, "DettaturaAutomatica_unica", out nuovo);
    if (!nuovo) return;
    Application.EnableVisualStyles();
    Application.ThreadException += (s, e) => Registro.Scrivi("Errore: " + e.Exception);
    AppDomain.CurrentDomain.UnhandledException += (s, e) => Registro.Scrivi("Errore fatale: " + e.ExceptionObject);
    Registro.Scrivi("Avvio");
    Application.Run(new FinestraBarra());
    Registro.Scrivi("Uscita");
    GC.KeepAlive(mtx);
  }
}

static class Registro {
  static readonly string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "registro.txt");
  public static void Scrivi(string t) {
    try {
      if (File.Exists(file) && new FileInfo(file).Length > 200000) File.Delete(file);
      File.AppendAllText(file, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + t + Environment.NewLine);
    } catch { }
  }
}

// Finestra invisibile che esiste solo per avere il pulsante sulla barra delle applicazioni.
class FinestraBarra : Form {
  const int WM_SYSCOMMAND = 0x0112, SC_RESTORE = 0xF120, SC_MAXIMIZE = 0xF030;

  readonly NotifyIcon tray;
  readonly ToolStripMenuItem voceAuto;
  readonly System.Windows.Forms.Timer timerAnim, timerStato, timerFocus, timerRiquadro;
  readonly ToolStripMenuItem voceNascondi;
  IntPtr ultimaFinestra = IntPtr.Zero, hIconCorrente = IntPtr.Zero;
  bool inAscolto = false;
  float livello = 0, fase = 0;
  Native.IAudioMeterInformation meter;
  readonly Icon iconaBase;

  public FinestraBarra() {
    Text = "Dettatura vocale";
    ShowInTaskbar = true;
    StartPosition = FormStartPosition.Manual;
    Location = new Point(-32000, -32000);
    Size = new Size(1, 1);
    Opacity = 0;
    WindowState = FormWindowState.Minimized;

    string ico = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "microfono.ico");
    iconaBase = File.Exists(ico) ? new Icon(ico, 32, 32) : SystemIcons.Application;
    Icon = iconaBase;

    // area di notifica
    var menu = new ContextMenuStrip();
    voceAuto = new ToolStripMenuItem("Dettatura automatica al clic") { Checked = true, CheckOnClick = true };
    voceAuto.CheckedChanged += (s, e) => { AutoClic.Attivo = voceAuto.Checked; AggiornaTooltip(); };
    menu.Items.Add(voceAuto);
    voceNascondi = new ToolStripMenuItem("Nascondi riquadro di Windows") { Checked = true, CheckOnClick = true };
    voceNascondi.CheckedChanged += (s, e) => { if (!voceNascondi.Checked) Riquadro.MostraTutti(); };
    menu.Items.Add(voceNascondi);
    menu.Items.Add("Avvia / ferma dettatura", null, (s, e) => Commuta());
    menu.Items.Add(new ToolStripSeparator());
    menu.Items.Add("Esci", null, (s, e) => Close());
    tray = new NotifyIcon { Icon = iconaBase, ContextMenuStrip = menu, Visible = true };
    tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) voceAuto.Checked = !voceAuto.Checked; };
    AggiornaTooltip();

    // ricorda l'ultima finestra "vera" in primo piano (il clic sulla barra le toglie il focus)
    timerFocus = new System.Windows.Forms.Timer { Interval = 150 };
    timerFocus.Tick += (s, e) => {
      IntPtr h = Native.GetForegroundWindow();
      if (h != IntPtr.Zero && h != Handle && !Native.ÈShell(h)) ultimaFinestra = h;
    };
    timerFocus.Start();

    // stato dettatura + silenziamento suoni
    timerStato = new System.Windows.Forms.Timer { Interval = 300 };
    int giri = 0;
    timerStato.Tick += (s, e) => {
      bool ora = Audio.DettaturaInAscolto();
      if (ora && !inAscolto) meter = Audio.MeterMicrofono();
      inAscolto = ora;
      if (!ora) meter = null;
      if (giri++ % 3 == 0) Audio.SilenziaSuoniDettatura();
    };
    timerStato.Start();

    // nasconde il riquadro della dettatura appena Windows lo crea
    timerRiquadro = new System.Windows.Forms.Timer { Interval = 100 };
    timerRiquadro.Tick += (s, e) => { if (voceNascondi.Checked) Riquadro.Nascondi(); };
    timerRiquadro.Start();

    // animazione icona
    timerAnim = new System.Windows.Forms.Timer { Interval = 80 };
    timerAnim.Tick += (s, e) => Anima();
    timerAnim.Start();

    AutoClic.Avvia(Handle);
  }

  void AggiornaTooltip() {
    tray.Text = AutoClic.Attivo ? "Dettatura vocale - automatica al clic: ATTIVA" : "Dettatura vocale - automatica al clic: disattivata";
  }

  protected override void WndProc(ref Message m) {
    // clic sul pulsante della barra: invece di aprire la finestra, avvia/ferma la dettatura
    if (m.Msg == WM_SYSCOMMAND) {
      int cmd = (int)m.WParam & 0xFFF0;
      if (cmd == SC_RESTORE || cmd == SC_MAXIMIZE) { BeginInvoke(new Action(Commuta)); return; }
    }
    base.WndProc(ref m);
  }

  protected override void OnActivated(EventArgs e) {
    base.OnActivated(e);
    if (WindowState != FormWindowState.Minimized) WindowState = FormWindowState.Minimized;
  }

  void Commuta() {
    if (Audio.DettaturaInAscolto()) { Native.InviaWinH(); return; }   // sta ascoltando: ferma
    IntPtr dest = ultimaFinestra;
    ThreadPool.QueueUserWorkItem(_ => {
      if (dest != IntPtr.Zero) { Native.SetForegroundWindow(dest); Thread.Sleep(200); }
      Native.InviaWinH();
      // pannello rimasto aperto ma inattivo: il primo Win+H lo chiude, il secondo lo riavvia
      for (int i = 0; i < 12 && !Audio.DettaturaInAscolto(); i++) Thread.Sleep(100);
      if (!Audio.DettaturaInAscolto()) Native.InviaWinH();
    });
  }

  void Anima() {
    float target = 0;
    if (inAscolto && meter != null) { try { meter.GetPeakValue(out target); } catch { meter = null; } }
    livello = livello * 0.6f + Math.Min(1f, target * 2.5f) * 0.4f;
    fase += 0.55f;

    if (!inAscolto) {
      if (hIconCorrente != IntPtr.Zero) { Icon = iconaBase; Native.DestroyIcon(hIconCorrente); hIconCorrente = IntPtr.Zero; }
      return;
    }
    const int S = 32;
    using (var bmp = new Bitmap(S, S))
    using (var g = Graphics.FromImage(bmp)) {
      g.SmoothingMode = SmoothingMode.AntiAlias;
      using (var sfondo = new SolidBrush(Color.FromArgb(255, 220, 38, 90))) g.FillEllipse(sfondo, 0, 0, S - 1, S - 1);
      int barre = 5; float larg = 3.2f, spazio = 2.2f;
      float x0 = (S - (barre * larg + (barre - 1) * spazio)) / 2f;
      for (int i = 0; i < barre; i++) {
        float onda = 0.5f + 0.5f * (float)Math.Sin(fase + i * 1.1f);
        float centro = 1f - Math.Abs(i - 2) * 0.22f;
        float h = 4f + (3f + 15f * livello) * onda * centro + 3f * livello;
        h = Math.Min(h, 22f);
        float x = x0 + i * (larg + spazio), y = (S - h) / 2f;
        using (var p = new GraphicsPath()) {
          p.AddArc(x, y, larg, larg, 180, 180);
          p.AddArc(x, y + h - larg, larg, larg, 0, 180);
          p.CloseFigure();
          g.FillPath(Brushes.White, p);
        }
      }
      IntPtr nuova = bmp.GetHicon();
      Icon = Icon.FromHandle(nuova);
      if (hIconCorrente != IntPtr.Zero) Native.DestroyIcon(hIconCorrente);
      hIconCorrente = nuova;
    }
  }

  protected override void OnFormClosing(FormClosingEventArgs e) {
    Registro.Scrivi("Chiusura: " + e.CloseReason);
    Riquadro.MostraTutti();
    tray.Visible = false;
    AutoClic.Ferma();
    base.OnFormClosing(e);
  }
}

// ---------------- riquadro della digitazione vocale di Windows ----------------
// È una finestra ApplicationFrameWindow (di Esplora risorse) che contiene una CoreWindow di TextInputHost.
// La rendiamo completamente trasparente e "attraversabile" dai clic: la dettatura continua a funzionare.
static class Riquadro {
  const int GWL_EXSTYLE = -20, WS_EX_LAYERED = 0x80000, WS_EX_TRANSPARENT = 0x20;
  static readonly System.Collections.Generic.HashSet<IntPtr> nascosti = new System.Collections.Generic.HashSet<IntPtr>();
  static uint pidTih; static DateTime pidLetto = DateTime.MinValue;

  static uint PidTextInputHost() {
    if ((DateTime.Now - pidLetto).TotalSeconds > 5) {
      pidLetto = DateTime.Now; pidTih = 0;
      var p = Process.GetProcessesByName("TextInputHost");
      if (p.Length > 0) pidTih = (uint)p[0].Id;
    }
    return pidTih;
  }

  public static void Nascondi() {
    uint tih = PidTextInputHost(); if (tih == 0) return;
    Native.EnumWindows((h, l) => {
      if (!Native.IsWindowVisible(h) || Native.Classe(h) != "ApplicationFrameWindow") return true;
      IntPtr core = Native.FindWindowEx(h, IntPtr.Zero, "Windows.UI.Core.CoreWindow", null);
      if (core == IntPtr.Zero) return true;
      uint pid; Native.GetWindowThreadProcessId(core, out pid);
      if (pid != tih) return true;
      int ex = Native.GetWindowLong(h, GWL_EXSTYLE);
      if ((ex & WS_EX_LAYERED) == 0 || (ex & WS_EX_TRANSPARENT) == 0 || !nascosti.Contains(h)) {
        Native.SetWindowLong(h, GWL_EXSTYLE, ex | WS_EX_LAYERED | WS_EX_TRANSPARENT);
        Native.SetLayeredWindowAttributes(h, 0, 0, 2);
        if (nascosti.Add(h)) Registro.Scrivi("Riquadro dettatura nascosto");
      }
      return true;
    }, IntPtr.Zero);
  }

  public static void MostraTutti() {
    foreach (var h in nascosti) {
      int ex = Native.GetWindowLong(h, GWL_EXSTYLE);
      Native.SetLayeredWindowAttributes(h, 0, 255, 2);
      Native.SetWindowLong(h, GWL_EXSTYLE, ex & ~(WS_EX_LAYERED | WS_EX_TRANSPARENT));
    }
    nascosti.Clear();
  }
}

// ---------------- dettatura automatica al clic in un campo di testo ----------------
static class AutoClic {
  public static volatile bool Attivo = true;
  static IntPtr hook, finestraApp;
  static readonly Native.HookProc proc = Cb;
  static DateTime ultimoAvvio = DateTime.MinValue;
  static int inCorso = 0;

  public static void Avvia(IntPtr app) { finestraApp = app; hook = Native.SetWindowsHookEx(14, proc, Native.GetModuleHandle(null), 0); }
  public static void Ferma() { if (hook != IntPtr.Zero) Native.UnhookWindowsHookEx(hook); }

  static IntPtr Cb(int code, IntPtr w, IntPtr l) {
    if (code >= 0 && (int)w == 0x0202 && Attivo && Interlocked.CompareExchange(ref inCorso, 1, 0) == 0)
      ThreadPool.QueueUserWorkItem(_ => { try { Thread.Sleep(250); Controlla(); } catch { } finally { inCorso = 0; } });
    return Native.CallNextHookEx(hook, code, w, l);
  }

  static void Controlla() {
    IntPtr fg = Native.GetForegroundWindow();
    if (fg == finestraApp || Native.ÈShell(fg)) { Registro.Scrivi("Clic: finestra di sistema, ignorato"); return; }
    AutomationElement el = AutomationElement.FocusedElement;
    if (el == null) { Registro.Scrivi("Clic: nessun elemento con focus"); return; }
    if (!CampoDiTesto(el)) { Registro.Scrivi("Clic: non è un campo di testo (" + el.Current.ControlType.ProgrammaticName + ")"); return; }
    if ((DateTime.Now - ultimoAvvio).TotalSeconds < 1.5) { Registro.Scrivi("Clic: ignorato, troppo ravvicinato"); return; }
    if (Audio.DettaturaInAscolto()) { Registro.Scrivi("Clic: dettatura già in ascolto"); return; }
    Registro.Scrivi("Clic in campo di testo: avvio dettatura");
    ultimoAvvio = DateTime.Now;
    Native.InviaWinH();
    // se il pannello era rimasto aperto (ma non in ascolto), Win+H lo ha chiuso: lo riapro
    for (int i = 0; i < 12 && !Audio.DettaturaInAscolto(); i++) Thread.Sleep(100);
    if (!Audio.DettaturaInAscolto()) { Registro.Scrivi("Riavvio dettatura (secondo Win+H)"); Native.InviaWinH(); }
    ultimoAvvio = DateTime.Now;
  }

  static bool CampoDiTesto(AutomationElement el) {
    var c = el.Current;
    if (c.IsPassword || !c.IsEnabled || !c.IsKeyboardFocusable) return false;
    object vp;
    bool haValue = el.TryGetCurrentPattern(ValuePattern.Pattern, out vp);
    bool scrivibile = haValue && !((ValuePattern)vp).Current.IsReadOnly;
    if (c.ControlType == ControlType.Edit) return !haValue || scrivibile;
    if (c.ControlType == ControlType.Document || c.ControlType == ControlType.Custom || c.ControlType == ControlType.Group) return scrivibile;
    return false;
  }
}

// ---------------- audio: stato della dettatura, livello microfono, suoni ----------------
static class Audio {
  static bool ÈDettatura(uint pid) {
    try { return Process.GetProcessById((int)pid).ProcessName == "TextInputHost"; } catch { return false; }
  }

  // la digitazione vocale sta registrando dal microfono?
  public static bool DettaturaInAscolto() {
    try {
      foreach (var s in Native.Sessioni(1))
        if (s.Stato == 1 && ÈDettatura(s.Pid)) return true;
    } catch { }
    return false;
  }

  public static Native.IAudioMeterInformation MeterMicrofono() {
    try {
      var en = (Native.IMMDeviceEnumerator)new Native.MMDeviceEnumeratorCo(); Native.IMMDevice d;
      if (en.GetDefaultAudioEndpoint(1, 0, out d) != 0) return null;
      Guid g = typeof(Native.IAudioMeterInformation).GUID; object o;
      d.Activate(ref g, 23, IntPtr.Zero, out o);
      return (Native.IAudioMeterInformation)o;
    } catch { return null; }
  }

  // silenzia la sessione audio di riproduzione della digitazione vocale (i suoni di inizio/fine)
  public static void SilenziaSuoniDettatura() {
    try {
      foreach (var s in Native.Sessioni(0)) {
        if (!ÈDettatura(s.Pid)) continue;
        var vol = (Native.ISimpleAudioVolume)s.Controllo;
        bool muto; vol.GetMute(out muto);
        if (!muto) { Guid ctx = Guid.Empty; vol.SetMute(true, ref ctx); }
      }
    } catch { }
  }
}

// ---------------- Win32 / Core Audio ----------------
static class Native {
  public delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] public static extern IntPtr SetWindowsHookEx(int id, HookProc cb, IntPtr mod, uint thread);
  [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr h);
  [DllImport("kernel32.dll")] public static extern IntPtr GetModuleHandle(string name);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
  [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder sb, int n);

  public delegate bool EnumProc(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr l);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
  [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
  [DllImport("user32.dll")] public static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);
  public static string Classe(IntPtr h) { var sb = new System.Text.StringBuilder(256); GetClassName(h, sb, 256); return sb.ToString(); }

  public static bool ÈShell(IntPtr h) {
    var sb = new System.Text.StringBuilder(256); GetClassName(h, sb, 256); string c = sb.ToString();
    return c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd" || c == "Progman" || c == "WorkerW"
        || c == "Windows.UI.Core.CoreWindow" || c == "XamlExplorerHostIslandWindow" || c == "TopLevelWindowForOverflowXamlIsland";
  }

  public static void InviaWinH() {
    keybd_event(0x5B, 0, 0, UIntPtr.Zero); keybd_event(0x48, 0, 0, UIntPtr.Zero);
    keybd_event(0x48, 0, 2, UIntPtr.Zero); keybd_event(0x5B, 0, 2, UIntPtr.Zero);
  }

  public class Sessione { public int Stato; public uint Pid; public object Controllo; }

  // tutte le sessioni audio dei dispositivi attivi (flow 0 = riproduzione, 1 = registrazione)
  public static System.Collections.Generic.List<Sessione> Sessioni(int flow) {
    var res = new System.Collections.Generic.List<Sessione>();
    var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCo(); IMMDeviceCollection col;
    en.EnumAudioEndpoints(flow, 1, out col); int n; col.GetCount(out n);
    for (int i = 0; i < n; i++) {
      IMMDevice d; col.Item(i, out d);
      Guid g = typeof(IAudioSessionManager2).GUID; object o;
      if (d.Activate(ref g, 23, IntPtr.Zero, out o) != 0) continue;
      IAudioSessionEnumerator se; ((IAudioSessionManager2)o).GetSessionEnumerator(out se);
      int k; se.GetCount(out k);
      for (int j = 0; j < k; j++) {
        IAudioSessionControl2 s; se.GetSession(j, out s);
        var x = new Sessione { Controllo = s }; s.GetState(out x.Stato); s.GetProcessId(out x.Pid);
        res.Add(x);
      }
    }
    return res;
  }

  [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  public interface IMMDeviceEnumerator { int EnumAudioEndpoints(int f, int m, out IMMDeviceCollection c); int GetDefaultAudioEndpoint(int f, int r, out IMMDevice d); }
  [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  public interface IMMDeviceCollection { int GetCount(out int n); int Item(int i, out IMMDevice d); }
  [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  public interface IMMDevice { int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
  [Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  public interface IAudioMeterInformation { int GetPeakValue(out float peak); }
  [Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  public interface IAudioSessionManager2 { int f1(); int f2(); int GetSessionEnumerator(out IAudioSessionEnumerator e); }
  [Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  public interface IAudioSessionEnumerator { int GetCount(out int n); int GetSession(int i, out IAudioSessionControl2 s); }
  [Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  public interface IAudioSessionControl2 {
    int GetState(out int st); int a(); int b(); int c(); int d(); int e(); int f(); int g(); int h();
    int GetSessionIdentifier(out IntPtr p); int GetSessionInstanceIdentifier(out IntPtr p); int GetProcessId(out uint pid);
  }
  [Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  public interface ISimpleAudioVolume {
    int SetMasterVolume(float v, ref Guid ctx); int GetMasterVolume(out float v);
    int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid ctx); int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
  }
  [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] public class MMDeviceEnumeratorCo { }
}
