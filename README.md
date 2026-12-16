# Dettatura Vocale / Voice Typing Launcher

[🇮🇹 Italiano](#italiano) · [🇬🇧 English](#english)

---

## Italiano

Due piccole app portatili per Windows 10/11 che rendono più comoda la **digitazione vocale di Windows** (Win + H).

| App | Cosa fa |
|---|---|
| **DettaturaAutomatica.exe** (principale) | Pulsante **"Dettatura vocale" sulla barra delle applicazioni**, accanto alle altre app: clic = avvia/ferma la dettatura nel campo dove stavi scrivendo. **Mentre la dettatura ascolta, l'icona mostra onde animate che seguono la voce.** Avvia la dettatura anche da sola quando **clicchi con il mouse in un campo di testo**. **Silenzia i suoni di inizio e fine** e **nasconde il riquadro** della digitazione vocale di Windows. |
| **DettaturaWinH.exe** (facoltativa) | Lanciatore semplice: riporta il focus nella finestra su cui stavi lavorando e apre la digitazione vocale (come premere Win + H). |

### Come si comporta DettaturaAutomatica
- Pulsante sulla barra: icona microfono blu a riposo, cerchio rosa con onde animate mentre la dettatura ascolta.
- I suoni di inizio/fine vengono disattivati mettendo in muto solo la digitazione vocale nel mixer volume di Windows (gli altri suoni non cambiano).
- Il riquadro della digitazione vocale viene reso invisibile e trasparente ai clic appena compare: la dettatura continua a funzionare, ma sullo schermo non c'è nessun box. Per riaverlo (es. per le impostazioni): togli la spunta a *Nascondi riquadro di Windows* nel menu dell'icona.
- Scatta solo su campi di testo modificabili (riconosciuti tramite UI Automation).
- **Non** scatta su campi password, testo di sola lettura, normali pagine web, barra delle applicazioni o desktop.
- Ogni clic in un campo di testo riavvia la dettatura, se in quel momento non sta già ascoltando.
- Icona nell'area di notifica: **clic sinistro** = attiva/disattiva, **clic destro** = "Nascondi riquadro di Windows" / "Avvia / ferma dettatura" / "Esci".
- Eventi ed errori vengono scritti in `registro.txt` nella cartella dell'app.
- Un'unica istanza alla volta.

### Installazione (portatile)
1. Scarica gli `.exe` dalla pagina **Releases** (oppure compila, vedi sotto) e mettili in una cartella insieme a `microfono.ico`.
2. Avvia `DettaturaAutomatica.exe`: compare il pulsante "Dettatura vocale" sulla barra. Tasto destro sul pulsante → *Aggiungi alla barra delle applicazioni* per tenerlo fisso.
3. Per farla partire all'accesso, crea un'attività pianificata:
   ```powershell
   $exe = "$PWD\DettaturaAutomatica.exe"
   Register-ScheduledTask -TaskName DettaturaAutomatica -Action (New-ScheduledTaskAction -Execute $exe) `
     -Trigger (New-ScheduledTaskTrigger -AtLogOn -User "$env:USERDOMAIN\$env:USERNAME")
   ```
4. Consigliato: disattiva il pulsante integrato di Windows per non averne due (Win + H → ingranaggio → *Avvio digitazione vocale* → Disattivato).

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
Clic destro sull'icona → *Esci*, poi:
```powershell
Unregister-ScheduledTask -TaskName DettaturaAutomatica -Confirm:$false
```
ed elimina la cartella.

---

## English

Two small portable apps for Windows 10/11 that make **Windows voice typing** (Win + H) easier to use.

| App | What it does |
|---|---|
| **DettaturaAutomatica.exe** (main) | A **"Dettatura vocale" button on the taskbar**, next to your other apps: click = start/stop dictation in the field you were typing in. **While voice typing is listening, the icon shows animated waves that follow your voice.** It also starts dictation on its own when you **click a text field with the mouse**. It **mutes the start and stop sounds** and **hides the panel** of Windows voice typing. |
| **DettaturaWinH.exe** (optional) | Simple launcher: returns focus to the window you were working in and opens voice typing (same as pressing Win + H). |

### How DettaturaAutomatica behaves
- Taskbar button: blue microphone icon when idle, pink circle with animated waves while dictation is listening.
- Start/stop sounds are silenced by muting only voice typing in the Windows volume mixer (other sounds are unchanged).
- The voice typing panel is made invisible and click-through as soon as it appears: dictation keeps working, with no box on screen. To get it back (e.g. for its settings): untick *Nascondi riquadro di Windows* (Hide Windows panel) in the tray menu.
- Triggers only on editable text fields (detected through UI Automation).
- Does **not** trigger on password fields, read-only text, regular web pages, the taskbar or the desktop.
- Every click in a text field restarts dictation, unless it is already listening.
- Tray icon: **left click** = enable/disable, **right click** = "Hide Windows panel" / "Start / stop dictation" / "Exit" (menu labels are in Italian).
- Events and errors are written to `registro.txt` in the app folder.
- Single instance only.

### Install (portable)
1. Download the `.exe` files from **Releases** (or build them, see below) and put them in a folder together with `microfono.ico`.
2. Run `DettaturaAutomatica.exe`: the "Dettatura vocale" button appears on the taskbar. Right click the button → *Pin to taskbar* to keep it there.
3. To start it at sign-in, create a scheduled task:
   ```powershell
   $exe = "$PWD\DettaturaAutomatica.exe"
   Register-ScheduledTask -TaskName DettaturaAutomatica -Action (New-ScheduledTaskAction -Execute $exe) `
     -Trigger (New-ScheduledTaskTrigger -AtLogOn -User "$env:USERDOMAIN\$env:USERNAME")
   ```
4. Recommended: turn off the built-in Windows button so you don't get both (Win + H → gear → *Voice typing launcher* → Off).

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
Right click the tray icon → *Esci* (Exit), then:
```powershell
Unregister-ScheduledTask -TaskName DettaturaAutomatica -Confirm:$false
```
and delete the folder.
