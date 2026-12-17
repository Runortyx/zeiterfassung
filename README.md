<p align="center">
  <img src="docs/icon.png" width="96" alt="Zeiterfassung-Icon">
</p>

<h1 align="center">Zeiterfassung</h1>

<p align="center">
  Einfache, moderne Zeiterfassung für Windows und Linux – lokal, ohne Konto, ohne Cloud.
</p>

<p align="center">
  <a href="../../releases/latest"><b>⬇ Neueste Version herunterladen</b></a>
</p>

| Hell | Dunkel |
|:---:|:---:|
| ![Tagesansicht im hellen Modus](docs/screenshot.png) | ![Tagesansicht im Dunkelmodus](docs/screenshot-dark.png) |

## Funktionen

- **Kommt und Geht per Knopf**, getrennt buchbar. Vergessene Geht-Buchungen meldet die App beim nächsten Start.
- **Mehrere Arbeitsintervalle pro Tag**, z. B. 08:00–12:00 und 12:45–17:00, auch über Mitternacht (22:00–06:00).
- **Pausen mit klarer Regel:** Jeder Arbeitstag braucht eine Pause von mindestens 30 Minuten. Fehlt sie, wird sie automatisch als *Standardpause* abgezogen und farbig markiert. Nichts wird doppelt abgezogen.
- **Netto-Arbeitszeit auf einen Blick**, je Intervall und je Tag, in Stunden und als Dezimalwert.
- **Auswertungen** für Tag, Woche (KW), Monat und Jahr.
- **CSV-Export** für Excel mit Zeitraum, Intervallen, Pausen und Summen.
- **Sicherung und Wiederherstellung** per Klick. Vor jedem Überschreiben legt die App automatisch eine Sicherheitskopie an.
- **Schnelle Eingabe:** `8` wird zu `08:00`, `1230` zu `12:30`. Ungültige Zeiten wie `25` werden direkt am Feld erklärt.
- **Hell oder dunkel:** Dunkelmodus per Schalter links unten.
- **Optional MariaDB** als zentraler Speicher. Ohne Server läuft die App komplett lokal.

## Installation

### Windows

1. Unter [Releases](../../releases/latest) die Datei **`Zeiterfassung.exe`** herunterladen.
2. In einen beliebigen Ordner legen, z. B. `Dokumente\Programme`, und doppelklicken. Eine Installation ist nicht nötig und auch keine .NET-Laufzeit.

> **Windows-SmartScreen-Hinweis:** Die EXE ist nicht digital signiert. Beim ersten Start erscheint deshalb eventuell „Der Computer wurde durch Windows geschützt“. Dann auf **Weitere Informationen → Trotzdem ausführen** klicken.

**Systemvoraussetzungen:** Windows 10 (Version 1809 oder neuer) oder Windows 11, 64 Bit.

### Linux

**Debian, Ubuntu, Linux Mint, Pop!_OS (empfohlen):** Unter [Releases](../../releases/latest) die Datei **`zeiterfassung_<Version>_amd64.deb`** herunterladen und per Doppelklick installieren, oder im Terminal:

```sh
sudo apt install ./zeiterfassung_*_amd64.deb
```

Die App erscheint danach im Anwendungsmenü als **Zeiterfassung**. Deinstallieren mit `sudo apt remove zeiterfassung`, deine Daten bleiben dabei erhalten.

**Andere Distributionen (Fedora, Arch, openSUSE …):**

1. Die Datei **`Zeiterfassung-<Version>-linux-x64.tar.gz`** herunterladen.
2. Entpacken und installieren (ohne root-Rechte, nur für deinen Benutzer):
   ```sh
   tar -xzf Zeiterfassung-*-linux-x64.tar.gz
   cd Zeiterfassung-*-linux-x64
   ./install.sh
   ```
3. Die App erscheint im Anwendungsmenü als **Zeiterfassung**. Ohne Installation geht es auch direkt mit `./Zeiterfassung`.

**Systemvoraussetzungen:** 64-Bit-Linux mit grafischer Oberfläche (X11 oder XWayland), z. B. Ubuntu 22.04+, Debian 12+, Fedora, Linux Mint. Benötigt werden die üblichen Desktop-Bibliotheken `libICU` und `fontconfig`; sie sind auf Desktop-Systemen in der Regel vorhanden.

## Updates

Beim Start schaut die App auf GitHub nach, ob es eine neuere Version gibt. Wenn ja, erscheint links ein Hinweis mit **Jetzt aktualisieren**. Die App sichert vorher deine Daten, lädt die neue Version, prüft deren Prüfsumme und startet neu. Unter Linux mit `.deb` fragt das System dabei nach deinem Passwort. Die Prüfung lässt sich unter *Daten & Einstellungen → Updates* abschalten. Es werden keine persönlichen Daten übertragen.

## So funktioniert's

| Bereich | Was du tust |
|---|---|
| **Erfassen** | Tag wählen, Beginn und Ende eintragen, Enter drücken. Pausen trägst du rechts als Von–Bis ein. Eine Zeile anklicken, um sie zu bearbeiten oder zu löschen. |
| **Auswertung** | Zeitraum wählen (Tag, Woche, Monat, Jahr) und mit ◀ ▶ blättern. Ein Doppelklick auf einen Tag öffnet ihn. Über **CSV exportieren** speicherst du den Zeitraum als Datei. |
| **Daten & Einstellungen** | Pausenregeln, Sicherung und Wiederherstellung, Speicherort (lokal oder MariaDB). |

### Pausenregeln

- Eine Pause muss **mindestens 30 Minuten** dauern (einstellbar). Kürzere Pausen sind nur **zusätzlich** erlaubt.
- Eine **Lücke von mindestens 30 Minuten** zwischen zwei Intervallen zählt ebenfalls als Pause.
- Ist keine solche Pause erfasst, wird die **Standardpause** (30 min) einmal pro Tag abgezogen und gelb markiert.
- Optional: Die Standardpause gilt erst ab einer bestimmten Tagesarbeitszeit. Für § 4 ArbZG passt z. B. „ab 6 Stunden“.
- Intervalle über Mitternacht zählen zum Tag ihres Beginns.

### Wo liegen meine Daten?

Standardmäßig lokal unter `%LOCALAPPDATA%\Zeiterfassung` (Windows) bzw. `~/.local/share/Zeiterfassung` (Linux) als SQLite-Datei. Eine Sicherung aus Windows lässt sich unter Linux wiederherstellen und umgekehrt. Dort liegt auch der Ordner `Sicherungen`. Außer der Update-Abfrage bei GitHub überträgt die App nichts ins Internet.

**MariaDB (optional, ab 10.5):** Unter *Daten & Einstellungen → Speicherort* die Serverdaten eintragen. Es ist immer genau ein Speicher aktiv, es gibt keine Synchronisation. Mit „Lokale Daten nach MariaDB kopieren“ ziehen deine Daten um. Das Passwort wird unter Windows mit Windows-Datenschutz verschlüsselt gespeichert, unter Linux in einer nur für dich lesbaren Datei.

## Fragen und Fehler melden

Fehler, Ideen oder Fragen gern als [Issue](../../issues) melden.

## Quellcode

Der Quellcode liegt in diesem Repository (C# / .NET 10 / Avalonia, eine Codebasis für Windows und Linux). Wie man die App baut und testet und wie sie intern rechnet, steht in [docs/ENTWICKLUNG.md](docs/ENTWICKLUNG.md).

## Lizenz

Die Anwendung ist **Freeware**: kostenlos nutzbar, privat und beruflich. Der Quellcode ist **nur zum Einsehen** veröffentlicht: Du darfst ihn lesen und zur eigenen Prüfung bauen, aber keine veränderten Fassungen weitergeben und keinen Code in andere Software übernehmen. Details stehen in den [Nutzungsbedingungen](LICENSE.md).
