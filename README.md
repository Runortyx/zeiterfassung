<p align="center">
  <img src="docs/icon.png" width="96" alt="Zeiterfassung-Icon">
</p>

<h1 align="center">Zeiterfassung</h1>

<p align="center">
  Einfache, moderne Zeiterfassung für Windows 10 und 11 – lokal, ohne Konto, ohne Cloud.
</p>

<p align="center">
  <a href="../../releases/latest"><b>⬇ Neueste Version herunterladen</b></a>
</p>

![Screenshot der Tagesansicht](docs/screenshot.png)

## Funktionen

- **Mehrere Arbeitsintervalle pro Tag**, z. B. 08:00–12:00 und 12:45–17:00, auch über Mitternacht (22:00–06:00).
- **Pausen mit klarer Regel:** Jeder Arbeitstag braucht eine Pause von mindestens 30 Minuten. Fehlt sie, wird sie automatisch als *Standardpause* abgezogen und farbig markiert. Nichts wird doppelt abgezogen.
- **Netto-Arbeitszeit auf einen Blick**, je Intervall und je Tag, in Stunden und als Dezimalwert.
- **Auswertungen** für Tag, Woche (KW), Monat und Jahr.
- **CSV-Export** für Excel mit Zeitraum, Intervallen, Pausen und Summen.
- **Sicherung und Wiederherstellung** per Klick. Vor jedem Überschreiben legt die App automatisch eine Sicherheitskopie an.
- **Schnelle Eingabe:** `8` wird zu `08:00`, `1230` zu `12:30`. Ungültige Zeiten wie `25` werden direkt am Feld erklärt.
- **Optional MariaDB** als zentraler Speicher. Ohne Server läuft die App komplett lokal.

## Installation

1. Unter [Releases](../../releases/latest) die Datei **`Zeiterfassung.exe`** herunterladen.
2. In einen beliebigen Ordner legen, z. B. `Dokumente\Programme`, und doppelklicken. Eine Installation ist nicht nötig und auch keine .NET-Laufzeit.

> **Windows-SmartScreen-Hinweis:** Die EXE ist nicht digital signiert. Beim ersten Start erscheint deshalb eventuell „Der Computer wurde durch Windows geschützt“. Dann auf **Weitere Informationen → Trotzdem ausführen** klicken.

**Systemvoraussetzungen:** Windows 10 (Version 1809 oder neuer) oder Windows 11, 64 Bit.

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

Standardmäßig lokal unter `%LOCALAPPDATA%\Zeiterfassung` (SQLite-Datei). Dort liegt auch der Ordner `Sicherungen`. Die App überträgt nichts ins Internet.

**MariaDB (optional, ab 10.5):** Unter *Daten & Einstellungen → Speicherort* die Serverdaten eintragen. Es ist immer genau ein Speicher aktiv, es gibt keine Synchronisation. Mit „Lokale Daten nach MariaDB kopieren“ ziehen deine Daten um. Das Passwort wird mit Windows-Datenschutz verschlüsselt gespeichert.

## Fragen und Fehler melden

Fehler, Ideen oder Fragen gern als [Issue](../../issues) melden.

## Lizenz

Die Anwendung ist **Freeware**: kostenlos nutzbar, privat und beruflich. Details stehen in den [Nutzungsbedingungen](LICENSE.md). Der Quellcode ist nicht öffentlich.
