// DettaturaAutomatica.exe - Dettatura vocale automatica
// Servizio invisibile (nessuna finestra): quando clicchi con il mouse in un campo di testo
// avvia la digitazione vocale di Windows (Win+H), con il suo riquadro normale.
//  * Non scatta su password, testo di sola lettura, pagine web normali, barra delle applicazioni.
//  * Se la dettatura sta già ascoltando non fa nulla; se il riquadro era rimasto aperto ma inattivo, la riavvia.
//  * Mette in muto i suoni di inizio/fine della digitazione vocale (solo quelli, nel mixer volume).
//  * Icona nell'area di notifica: clic = attiva/disattiva; tasto destro = avvio automatico all'accesso,
//    "Disattiva per sempre" (non parte più all'accesso ed esce), Esci.
//  * Eventi ed errori in registro.txt.
using System;
using System.Diagnostics;
using System.Drawing;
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
    Application.Run(new Servizio());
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

// Nessuna finestra: solo l'icona nell'area di notifica.
class Servizio : ApplicationContext {
  readonly NotifyIcon tray;
  readonly System.Windows.Forms.Timer timerSuoni;

  public Servizio() {
    string ico = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "microfono.ico");
    var menu = new ContextMenuStrip();
    var voceAttiva = new ToolStripMenuItem("Dettatura automatica al clic") { Checked = true, CheckOnClick = true };
    voceAttiva.CheckedChanged += (s, e) => { AutoClic.Attivo = voceAttiva.Checked; AggiornaTooltip(); };
    menu.Items.Add(voceAttiva);
    var voceAvvio = new ToolStripMenuItem("Avvia automaticamente all'accesso");
    voceAvvio.Click += (s, e) => {
      if (!AvvioAutomatico.Imposta(!voceAvvio.Checked))
        MessageBox.Show("Non sono riuscito a cambiare l'avvio automatico. Dettagli in registro.txt.", "Dettatura vocale");
    };
    menu.Items.Add(voceAvvio);
    menu.Opening += (s, e) => voceAvvio.Checked = AvvioAutomatico.Attivo();
    menu.Items.Add(new ToolStripSeparator());
    menu.Items.Add("Disattiva per sempre", null, (s, e) => DisattivaPerSempre());
    menu.Items.Add("Esci", null, (s, e) => Esci());
    tray = new NotifyIcon {
      Icon = File.Exists(ico) ? new Icon(ico, 32, 32) : SystemIcons.Application,
      ContextMenuStrip = menu, Visible = true
    };
    tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) voceAttiva.Checked = !voceAttiva.Checked; };
    AggiornaTooltip();

    timerSuoni = new System.Windows.Forms.Timer { Interval = 1000 };
    timerSuoni.Tick += (s, e) => Audio.SilenziaSuoniDettatura();
    timerSuoni.Start();

    AutoClic.Avvia();
  }

  void AggiornaTooltip() {
    tray.Text = AutoClic.Attivo ? "Dettatura automatica al clic: ATTIVA" : "Dettatura automatica al clic: disattivata";
  }

  void DisattivaPerSempre() {
    var r = MessageBox.Show(
      "La dettatura automatica verrà chiusa e non partirà più all'accesso a Windows.\n\n" +
      "Per riattivarla, avvia di nuovo DettaturaAutomatica.exe e spunta \"Avvia automaticamente all'accesso\" nel menu dell'icona.\n\nContinuare?",
      "Disattiva dettatura automatica", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
    if (r != DialogResult.Yes) return;
    if (AvvioAutomatico.Attivo() && !AvvioAutomatico.Imposta(false)) {
      MessageBox.Show("Non sono riuscito a disattivare l'avvio automatico. Dettagli in registro.txt.", "Dettatura vocale");
      return;
    }
    Registro.Scrivi("Disattivata per sempre");
    Esci();
  }

  void Esci() {
    tray.Visible = false;
    AutoClic.Ferma();
    ExitThread();
  }
}

// ---------------- avvio automatico all'accesso (Utilità di pianificazione) ----------------
static class AvvioAutomatico {
  const string NOME = "DettaturaAutomatica";

  static dynamic Cartella() {
    dynamic ts = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
    ts.Connect();
    return ts.GetFolder("\\");
  }

  static dynamic Attivita() {
    try { return Cartella().GetTask(NOME); } catch { return null; }
  }

  public static bool Attivo() {
    try { dynamic t = Attivita(); return t != null && (bool)t.Enabled; } catch { return false; }
  }

  public static bool Imposta(bool attiva) {
    try {
      dynamic t = Attivita();
      if (t == null) {
        if (!attiva) return true;
        Crea();
      } else {
        t.Enabled = attiva;
      }
      Registro.Scrivi("Avvio automatico " + (attiva ? "attivato" : "disattivato"));
      return Attivo() == attiva;
    } catch (Exception e) { Registro.Scrivi("Avvio automatico, errore: " + e.Message); return false; }
  }

  static void Crea() {
    string utente = Environment.UserDomainName + "\\" + Environment.UserName;
    string exe = Application.ExecutablePath, dir = Path.GetDirectoryName(exe);
    string xml =
      "<?xml version=\"1.0\" encoding=\"UTF-16\"?>" +
      "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">" +
      "<RegistrationInfo><Description>Dettatura vocale automatica al clic</Description></RegistrationInfo>" +
      "<Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + Sicuro(utente) + "</UserId></LogonTrigger></Triggers>" +
      "<Principals><Principal id=\"Author\"><UserId>" + Sicuro(utente) + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>LeastPrivilege</RunLevel></Principal></Principals>" +
      "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>" +
      "<StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Enabled>true</Enabled></Settings>" +
      "<Actions Context=\"Author\"><Exec><Command>" + Sicuro(exe) + "</Command><WorkingDirectory>" + Sicuro(dir) + "</WorkingDirectory></Exec></Actions>" +
      "</Task>";
    // 6 = crea o aggiorna, 3 = token interattivo
    Cartella().RegisterTask(NOME, xml, 6, null, null, 3, null);
  }

  static string Sicuro(string s) { return System.Security.SecurityElement.Escape(s); }
}

// ---------------- dettatura automatica al clic in un campo di testo ----------------
static class AutoClic {
  public static volatile bool Attivo = true;
  static IntPtr hook;
  static readonly Native.HookProc proc = Cb;
  static DateTime ultimoAvvio = DateTime.MinValue;
  static int inCorso = 0;

  public static void Avvia() { hook = Native.SetWindowsHookEx(14, proc, Native.GetModuleHandle(null), 0); }
  public static void Ferma() { if (hook != IntPtr.Zero) Native.UnhookWindowsHookEx(hook); }

  static IntPtr Cb(int code, IntPtr w, IntPtr l) {
    // WM_LBUTTONUP: il controllo avviene fuori dall'hook, che deve rispondere subito
    if (code >= 0 && (int)w == 0x0202 && Attivo && Interlocked.CompareExchange(ref inCorso, 1, 0) == 0)
      ThreadPool.QueueUserWorkItem(_ => { try { Thread.Sleep(250); Controlla(); } catch { } finally { inCorso = 0; } });
    return Native.CallNextHookEx(hook, code, w, l);
  }

  static void Controlla() {
    if (Native.ÈShell(Native.GetForegroundWindow())) return;
    AutomationElement el = AutomationElement.FocusedElement;
    if (el == null || !CampoDiTesto(el)) return;
    if ((DateTime.Now - ultimoAvvio).TotalSeconds < 1.5) return;
    if (Audio.DettaturaInAscolto()) return;   // sta già ascoltando
    ultimoAvvio = DateTime.Now;
    Native.InviaWinH();
    // se il riquadro era rimasto aperto ma inattivo, Win+H lo ha chiuso: lo riapro
    for (int i = 0; i < 12 && !Audio.DettaturaInAscolto(); i++) Thread.Sleep(100);
    if (!Audio.DettaturaInAscolto()) Native.InviaWinH();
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

// ---------------- audio: stato della dettatura e suoni ----------------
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

  // mette in muto la sessione di riproduzione della digitazione vocale (i suoni di inizio/fine)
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
  [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder sb, int n);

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

  // sessioni audio dei dispositivi attivi (flow 0 = riproduzione, 1 = registrazione)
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
  public interface IMMDeviceEnumerator { int EnumAudioEndpoints(int f, int m, out IMMDeviceCollection c); }
  [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  public interface IMMDeviceCollection { int GetCount(out int n); int Item(int i, out IMMDevice d); }
  [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  public interface IMMDevice { int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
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
