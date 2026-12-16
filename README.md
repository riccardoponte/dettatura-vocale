# Dettatura Vocale Automatica / Auto Voice Typing

[🇮🇹 Italiano](#italiano) · [🇬🇧 English](#english)

---

## Italiano

Piccola app portatile per Windows 10/11: quando **clicchi con il mouse in un campo di testo**, avvia da sola la **digitazione vocale di Windows** (Win + H), con il suo riquadro normale. Niente finestre, niente pulsanti: resta in background.

### Cosa fa
- Avvia la dettatura a ogni clic in un campo di testo modificabile (riconosciuto tramite UI Automation).
- **Non** scatta su campi password, testo di sola lettura, normali pagine web, barra delle applicazioni o desktop.
- Se la dettatura sta già ascoltando non fa nulla; se il riquadro era rimasto aperto ma inattivo, la riavvia.
- **Mette in muto i suoni di inizio e fine** della digitazione vocale (solo quelli, nel mixer volume di Windows).
- Icona nell'area di notifica: **clic sinistro** = attiva/disattiva. **Clic destro**:
  - *Avvia automaticamente all'accesso*: spunta per farla partire a ogni accesso a Windows, togli la spunta per non farla più partire.
  - *Disattiva per sempre*: chiude l'app e la toglie dall'avvio automatico (chiede conferma).
  - *Esci*: la chiude solo fino al prossimo accesso.
- Eventi ed errori in `registro.txt`, nella cartella dell'app.

### Installazione (portatile)
1. Scarica `DettaturaAutomatica.exe` e `microfono.ico` dalla pagina **Releases** (oppure compila, vedi sotto) e mettili nella stessa cartella.
2. Avviala, poi tasto destro sull'icona → spunta *Avvia automaticamente all'accesso*.
3. Consigliato: in Win + H → ingranaggio, disattiva *Avvio digitazione vocale* (non serve più) e attiva *Punteggiatura automatica*.

### Compilazione
Non serve installare nulla: usa il compilatore C# incluso in Windows.
```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

### Se la dettatura non ti sente
La digitazione vocale usa sempre il **microfono predefinito** di Windows. Se colleghi casse o monitor USB, Windows può impostare come predefinito un ingresso senza microfono. Controlla in *Impostazioni → Sistema → Audio → Input*.

### Limiti noti
- Funziona con il clic del mouse, non con la tastiera (Tab) né con il touch.
- Alcune app (es. Word) o editor web particolari potrebbero non essere riconosciuti come campi di testo.

### Disinstallazione
Tasto destro sull'icona → *Disattiva per sempre*, poi elimina la cartella.
Per riattivarla in futuro: avvia di nuovo `DettaturaAutomatica.exe` e spunta *Avvia automaticamente all'accesso*.

---

## English

A small portable app for Windows 10/11: when you **click a text field with the mouse**, it starts **Windows voice typing** (Win + H) on its own, with its normal panel. No windows, no buttons: it stays in the background.

### What it does
- Starts dictation on every click in an editable text field (detected through UI Automation).
- Does **not** trigger on password fields, read-only text, regular web pages, the taskbar or the desktop.
- Does nothing if voice typing is already listening; if the panel was left open but idle, it restarts dictation.
- **Mutes the start and stop sounds** of voice typing (only those, in the Windows volume mixer).
- Tray icon: **left click** = enable/disable. **Right click** (menu labels are in Italian):
  - *Avvia automaticamente all'accesso* (Start at sign-in): tick to start it at every Windows sign-in, untick to stop that.
  - *Disattiva per sempre* (Disable for good): closes the app and removes it from startup (asks for confirmation).
  - *Esci* (Exit): closes it only until the next sign-in.
- Events and errors go to `registro.txt` in the app folder.

### Install (portable)
1. Download `DettaturaAutomatica.exe` and `microfono.ico` from **Releases** (or build, see below) and put them in the same folder.
2. Run it, then right click the tray icon → tick *Avvia automaticamente all'accesso* (Start at sign-in).
3. Recommended: in Win + H → gear, turn off *Voice typing launcher* (no longer needed) and turn on *Auto punctuation*.

### Build
Nothing to install: it uses the C# compiler that ships with Windows.
```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

### If voice typing doesn't hear you
Voice typing always uses the Windows **default microphone**. When you plug in USB speakers or a monitor, Windows may switch the default to an input with no microphone attached. Check *Settings → System → Sound → Input*.

### Known limitations
- Works with mouse clicks, not with the keyboard (Tab) or touch.
- Some apps (e.g. Word) or unusual web editors may not be recognized as text fields.

### Uninstall
Right click the tray icon → *Disattiva per sempre* (Disable for good), then delete the folder.
To turn it back on later: run `DettaturaAutomatica.exe` again and tick *Avvia automaticamente all'accesso*.
