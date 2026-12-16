// DettaturaAutomatica.exe
// Resta nell'area di notifica (icona microfono). Quando clicchi con il mouse in un campo
// di testo modificabile, avvia la digitazione vocale di Windows (Win+H).
// Non scatta su campi password, su testo di sola lettura, né se la dettatura è già in ascolto.
// Tasto destro sull'icona: attiva/disattiva oppure esci.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;

static class Program {
  // ---------- hook del mouse ----------
  delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);
  [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, HookProc cb, IntPtr mod, uint thread);
  [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
  [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);
  [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
  [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder sb, int n);
  const int WH_MOUSE_LL = 14, WM_LBUTTONUP = 0x0202;

  static IntPtr hook;
  static HookProc hookProc = HookCb;   // riferimento tenuto vivo
  static volatile bool attivo = true;
  static AutomationElement ultimoCampo;
  static DateTime ultimoAvvio = DateTime.MinValue;
  static int inCorso = 0;
  static NotifyIcon icona;

  [STAThread]
  static void Main() {
    bool nuovo; var mtx = new Mutex(true, "DettaturaAutomatica_unica", out nuovo);
    if (!nuovo) return;   // già in esecuzione

    Application.EnableVisualStyles();
    var menu = new ContextMenuStrip();
    var voceAttiva = new ToolStripMenuItem("Dettatura automatica al clic") { Checked = true, CheckOnClick = true };
    voceAttiva.CheckedChanged += (s, e) => { attivo = voceAttiva.Checked; AggiornaTooltip(); };
    menu.Items.Add(voceAttiva);
    menu.Items.Add("Avvia dettatura ora", null, (s, e) => InviaWinH());
    menu.Items.Add(new ToolStripSeparator());
    menu.Items.Add("Esci", null, (s, e) => { icona.Visible = false; Application.Exit(); });

    string ico = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "microfono.ico");
    icona = new NotifyIcon {
      Icon = File.Exists(ico) ? new Icon(ico) : SystemIcons.Application,
      ContextMenuStrip = menu, Visible = true
    };
    icona.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) voceAttiva.Checked = !voceAttiva.Checked; };
    AggiornaTooltip();

    hook = SetWindowsHookEx(WH_MOUSE_LL, hookProc, GetModuleHandle(null), 0);
    Application.Run();
    UnhookWindowsHookEx(hook);
    GC.KeepAlive(mtx);
  }

  static void AggiornaTooltip() {
    icona.Text = attivo ? "Dettatura automatica: ATTIVA (clic per disattivare)" : "Dettatura automatica: disattivata (clic per attivare)";
  }

  static IntPtr HookCb(int code, IntPtr w, IntPtr l) {
    if (code >= 0 && (int)w == WM_LBUTTONUP && attivo && Interlocked.CompareExchange(ref inCorso, 1, 0) == 0) {
      // il controllo va fatto fuori dall'hook, che deve rispondere subito
      ThreadPool.QueueUserWorkItem(_ => { try { Thread.Sleep(250); ControllaCampo(); } catch { } finally { inCorso = 0; } });
    }
    return CallNextHookEx(hook, code, w, l);
  }

  static void ControllaCampo() {
    // niente se il clic era sulla barra delle applicazioni o sul desktop
    var sb = new System.Text.StringBuilder(256); GetClassName(GetForegroundWindow(), sb, 256);
    string cls = sb.ToString();
    if (cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd" || cls == "Progman" || cls == "WorkerW") return;

    AutomationElement el = AutomationElement.FocusedElement;
    if (el == null || !CampoDiTesto(el)) return;

    // stesso campo cliccato di nuovo poco dopo: la dettatura è probabilmente già aperta
    bool stessoCampo = ultimoCampo != null && Automation.Compare(el, ultimoCampo);
    if (stessoCampo && (DateTime.Now - ultimoAvvio).TotalSeconds < 15) return;
    if ((DateTime.Now - ultimoAvvio).TotalSeconds < 2) return;
    if (MicrofonoInUso()) return;   // dettatura già in ascolto

    ultimoCampo = el; ultimoAvvio = DateTime.Now;
    InviaWinH();
  }

  static bool CampoDiTesto(AutomationElement el) {
    var c = el.Current;
    if (c.IsPassword || !c.IsEnabled || !c.IsKeyboardFocusable) return false;
    object vp;
    bool scrivibile = el.TryGetCurrentPattern(ValuePattern.Pattern, out vp) && !((ValuePattern)vp).Current.IsReadOnly;
    if (c.ControlType == ControlType.Edit) {
      // le caselle di sola lettura con ValuePattern non contano
      return !el.TryGetCurrentPattern(ValuePattern.Pattern, out vp) || scrivibile;
    }
    if (c.ControlType == ControlType.Document || c.ControlType == ControlType.Custom || c.ControlType == ControlType.Group)
      return scrivibile;   // es. Blocco note, editor web modificabili; esclude le pagine web normali
    return false;
  }

  static void InviaWinH() {
    keybd_event(0x5B, 0, 0, UIntPtr.Zero);   // Win giù
    keybd_event(0x48, 0, 0, UIntPtr.Zero);   // H giù
    keybd_event(0x48, 0, 2, UIntPtr.Zero);   // H su
    keybd_event(0x5B, 0, 2, UIntPtr.Zero);   // Win su
  }

  // ---------- c'è una registrazione attiva sul microfono predefinito? ----------
  [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IMMDeviceEnumerator { int EnumAudioEndpoints(int f, int m, out IntPtr c); int GetDefaultAudioEndpoint(int f, int r, out IMMDevice d); }
  [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IMMDevice { int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
  [Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IAudioSessionManager2 { int f1(); int f2(); int GetSessionEnumerator(out IAudioSessionEnumerator e); }
  [Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IAudioSessionEnumerator { int GetCount(out int n); int GetSession(int i, out IAudioSessionControl s); }
  [Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IAudioSessionControl {
    int GetState(out int st); int a(); int b(); int c(); int d(); int e(); int f(); int g(); int h();
    int GetSessionIdentifier(out IntPtr p); int GetSessionInstanceIdentifier(out IntPtr p); int GetProcessId(out uint pid);
  }
  [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumeratorCo { }

  static bool MicrofonoInUso() {
    try {
      var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCo(); IMMDevice d;
      if (en.GetDefaultAudioEndpoint(1, 0, out d) != 0) return false;
      Guid g = typeof(IAudioSessionManager2).GUID; object o; d.Activate(ref g, 23, IntPtr.Zero, out o);
      IAudioSessionEnumerator se; ((IAudioSessionManager2)o).GetSessionEnumerator(out se);
      int n; se.GetCount(out n);
      for (int i = 0; i < n; i++) { IAudioSessionControl s; se.GetSession(i, out s); int st; s.GetState(out st); if (st != 1) continue;
        uint pid; s.GetProcessId(out pid);
        try { if (Process.GetProcessById((int)pid).ProcessName == "TextInputHost") return true; } catch { } }
    } catch { }
    return false;
  }
}
