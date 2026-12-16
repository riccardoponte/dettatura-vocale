# Dettatura Vocale Automatica / Auto Voice Typing

[🇮🇹 Italiano](#italiano) · [🇬🇧 English](#english)

---

## Italiano

Piccola app portatile per Windows 10/11: quando **clicchi con il mouse in un campo di testo**, avvia da sola la **digitazione vocale di Windows** (Win + H), con il suo riquadro normale. Niente finestre, niente pulsanti: resta in background.

### Cosa fa
- Avvia la dettatura a ogni clic in un campo di testo modificabile (riconosciuto tramite UI Automation), anche in app basate su motore web come **WhatsApp**, in documenti **Word** e nelle caselle di ricerca dei siti (es. la casella grande di **Google** in Chrome).
- **Non** scatta su campi password, testo di sola lettura, normali pagine web, barra delle applicazioni o desktop.
- Se la dettatura sta già ascoltando non fa nulla; se il riquadro era rimasto aperto ma inattivo, la riavvia.
- **Quando smetti di parlare**, dopo 2 secondi il riquadro di Windows sparisce (resta invisibile e attraversabile dai clic); ricompare appena la dettatura riparte.
- **Mette in muto i suoni di inizio e fine** della digitazione vocale (solo quelli, nel mixer volume di Windows).
- Icona nell'area di notifica: un **clic** (sinistro o destro) apre il menu:
  - *Dettatura automatica al clic*: accende/spegne la funzione.
  - *Avvia automaticamente all'accesso*: spunta per farla partire a ogni accesso a Windows, togli la spunta per non farla più partire.
  - *Esci*: chiude l'app.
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
- Alcuni editor web particolari potrebbero non essere riconosciuti come campi di testo: in `registro.txt` trovi cosa ha rilevato l'app a ogni clic.
- Per nascondere il riquadro l'app agisce su una finestra interna di Windows: un aggiornamento di Windows potrebbe cambiarla (in quel caso il riquadro torna solo visibile).

### Disinstallazione
Clic sull'icona → togli la spunta a *Avvia automaticamente all'accesso* → *Esci*, poi elimina la cartella.
Per riattivarla in futuro: avvia di nuovo `DettaturaAutomatica.exe` e spunta *Avvia automaticamente all'accesso*.

---

## English

A small portable app for Windows 10/11: when you **click a text field with the mouse**, it starts **Windows voice typing** (Win + H) on its own, with its normal panel. No windows, no buttons: it stays in the background.

### What it does
- Starts dictation on every click in an editable text field (detected through UI Automation), including web-based apps like **WhatsApp**, **Word** documents and website search boxes (e.g. the big **Google** search box in Chrome).
- Does **not** trigger on password fields, read-only text, regular web pages, the taskbar or the desktop.
- Does nothing if voice typing is already listening; if the panel was left open but idle, it restarts dictation.
- **When you stop speaking**, after 2 seconds the Windows panel disappears (it stays invisible and click-through); it comes back as soon as dictation restarts.
- **Mutes the start and stop sounds** of voice typing (only those, in the Windows volume mixer).
- Tray icon: a **click** (left or right) opens the menu (labels are in Italian):
  - *Dettatura automatica al clic* (Auto dictation on click): turns the feature on/off.
  - *Avvia automaticamente all'accesso* (Start at sign-in): tick to start it at every Windows sign-in, untick to stop that.
  - *Esci* (Exit): closes the app.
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
- Some unusual web editors may not be recognized as text fields: `registro.txt` shows what the app detected on each click.
- To hide the panel the app acts on an internal Windows window: a Windows update could change it (in that case the panel just stays visible).

### Uninstall
Click the tray icon → untick *Avvia automaticamente all'accesso* (Start at sign-in) → *Esci* (Exit), then delete the folder.
To turn it back on later: run `DettaturaAutomatica.exe` again and tick *Avvia automaticamente all'accesso*.
