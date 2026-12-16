# Dettatura Vocale / Voice Typing Launcher

[🇮🇹 Italiano](#italiano) · [🇬🇧 English](#english)

---

## Italiano

Due piccole app portatili per Windows 10/11 che rendono più comoda la **digitazione vocale di Windows** (Win + H).

| App | Cosa fa |
|---|---|
| **DettaturaWinH.exe** | Da fissare sulla barra delle applicazioni. Al clic riporta il focus nella finestra su cui stavi lavorando e apre la digitazione vocale (come premere Win + H). |
| **DettaturaAutomatica.exe** | Resta nell'area di notifica. Quando **clicchi con il mouse in un campo di testo**, avvia subito la dettatura, senza bisogno di premere il pulsante microfono di Windows. |

### Come si comporta DettaturaAutomatica
- Scatta solo su campi di testo modificabili (riconosciuti tramite UI Automation).
- **Non** scatta su campi password, testo di sola lettura, normali pagine web, barra delle applicazioni o desktop.
- Non scatta se la dettatura sta già ascoltando, né se riclicchi nello stesso campo entro 15 secondi.
- Icona nell'area di notifica: **clic sinistro** = attiva/disattiva, **clic destro** = "Avvia dettatura ora" / "Esci".
- Un'unica istanza alla volta.

### Installazione (portatile)
1. Scarica gli `.exe` dalla pagina **Releases** (oppure compila, vedi sotto) e mettili in una cartella insieme a `microfono.ico`.
2. Fissa `DettaturaWinH.exe` sulla barra: tasto destro → *Mostra altre opzioni* → *Aggiungi alla barra delle applicazioni*.
3. Avvia `DettaturaAutomatica.exe`. Per farla partire all'accesso, crea un'attività pianificata:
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
- Se il pannello di dettatura è aperto ma non sta più ascoltando, un clic in un altro campo potrebbe chiuderlo invece di riavviarlo.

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
| **DettaturaWinH.exe** | Pin it to the taskbar. On click it returns focus to the window you were working in and opens voice typing (same as pressing Win + H). |
| **DettaturaAutomatica.exe** | Lives in the notification area. When you **click a text field with the mouse**, it starts dictation right away, with no need to press the Windows microphone button. |

### How DettaturaAutomatica behaves
- Triggers only on editable text fields (detected through UI Automation).
- Does **not** trigger on password fields, read-only text, regular web pages, the taskbar or the desktop.
- Does not trigger if voice typing is already listening, or if you click the same field again within 15 seconds.
- Tray icon: **left click** = enable/disable, **right click** = "Start dictation now" / "Exit" (menu labels are in Italian).
- Single instance only.

### Install (portable)
1. Download the `.exe` files from **Releases** (or build them, see below) and put them in a folder together with `microfono.ico`.
2. Pin `DettaturaWinH.exe` to the taskbar: right click → *Show more options* → *Pin to taskbar*.
3. Run `DettaturaAutomatica.exe`. To start it at sign-in, create a scheduled task:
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
- If the dictation panel is open but no longer listening, clicking another field may close it instead of restarting it.

### Uninstall
Right click the tray icon → *Esci* (Exit), then:
```powershell
Unregister-ScheduledTask -TaskName DettaturaAutomatica -Confirm:$false
```
and delete the folder.
