// DettaturaWinH.exe - da fissare sulla barra delle applicazioni.
// Al clic: riporta in primo piano la finestra su cui stavi lavorando (il clic sulla
// barra le toglie il focus) e invia Win+H, così la digitazione vocale parte nel campo di testo.
using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

static class Program {
  delegate bool EnumProc(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr l);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
  [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint cmd);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder sb, int n);
  [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr h);
  [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int s);
  [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);

  const int GWL_EXSTYLE = -20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000;
  const uint GW_OWNER = 4, KEYUP = 2;
  const byte VK_LWIN = 0x5B, VK_H = 0x48;

  static void Main() {
    IntPtr target = IntPtr.Zero;
    EnumWindows((h, l) => {   // EnumWindows restituisce le finestre in ordine Z (dall'alto)
      if (!IsWindowVisible(h) || IsIconic(h) || GetWindow(h, GW_OWNER) != IntPtr.Zero) return true;
      int ex = GetWindowLong(h, GWL_EXSTYLE);
      if ((ex & (WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE)) != 0 || GetWindowTextLength(h) == 0) return true;
      int cloaked; DwmGetWindowAttribute(h, 14, out cloaked, 4);
      if (cloaked != 0) return true;
      var sb = new StringBuilder(256); GetClassName(h, sb, 256); string c = sb.ToString();
      if (c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd" || c == "Progman" || c == "WorkerW") return true;
      target = h; return false;
    }, IntPtr.Zero);

    if (target != IntPtr.Zero) { SetForegroundWindow(target); Thread.Sleep(250); }
    keybd_event(VK_LWIN, 0, 0, UIntPtr.Zero);
    keybd_event(VK_H, 0, 0, UIntPtr.Zero);
    keybd_event(VK_H, 0, KEYUP, UIntPtr.Zero);
    keybd_event(VK_LWIN, 0, KEYUP, UIntPtr.Zero);
  }
}
