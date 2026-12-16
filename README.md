# Zeiterfassung – Desktop-App für Windows und Linux

Persönliche Zeiterfassung für Windows 10 (ab 1809), Windows 11 und Linux (x64).
Technik: C# / .NET 10 (LTS) / Avalonia 12, lokale SQLite-Datei, optional MariaDB. Eine Codebasis für alle Plattformen: Jede Änderung gilt für Windows und Linux.

> **Privates Quellcode-Repository.** Die öffentliche Download-Seite (ohne Code) ist das Repository `zeiterfassung`. Deren Inhalt liegt hier im Ordner `public-repo/` (eigenes Git-Repository, hier ignoriert). Neue Version veröffentlichen: siehe [Release](#release).

## Starten

`publish\Zeiterfassung.exe` doppelklicken. Die Datei ist eigenständig: Es muss keine .NET-Laufzeit installiert sein. Sie kann auch einfach in einen beliebigen Ordner kopiert werden.

## Bauen

Voraussetzung ist das .NET-10-SDK. Admin-Rechte sind nicht nötig, Installation zum Beispiel in den Benutzerordner:

```powershell
Invoke-WebRequest https://dot.net/v1/dotnet-install.ps1 -OutFile dotnet-install.ps1
.\dotnet-install.ps1 -Channel 10.0 -InstallDir "$env:USERPROFILE\.dotnet"
```

> Hinweis: Auf diesem Rechner scheiterte das Entpacken durch das Skript an einer gesperrten Datei (vermutlich Virenscanner). Funktioniert hat Folgendes: das SDK-Zip von builds.dotnet.microsoft.com laden und mit `tar -xf sdk.zip -C $env:USERPROFILE\.dotnet` entpacken.

Im Projektordner ausführen (`$dn` = Pfad zu `dotnet.exe`):

```powershell
$dn = "$env:USERPROFILE\.dotnet\dotnet.exe"
& $dn test tests\Zeiterfassung.Tests                          # Tests
& $dn run --project src\Zeiterfassung.App                     # Starten zum Entwickeln
& $dn publish src\Zeiterfassung.App -c Release -r win-x64 -o publish        # Windows -> publish\Zeiterfassung.exe
& $dn publish src\Zeiterfassung.App -c Release -r linux-x64 -o dist\linux   # Linux-Programm (Cross-Build unter Windows)
python installer\linux\package.py 1.3.0                                    # -> dist\Zeiterfassung-1.3.0-linux-x64.tar.gz und dist\zeiterfassung_1.3.0_amd64.deb
```

Die `nuget.config` im Projekt trägt nuget.org als Paketquelle ein, weil die globale NuGet-Konfiguration hier keine Quelle enthält.

### Installer (optional)

Wer statt der einzelnen EXE ein Setup möchte: [Inno Setup 6](https://jrsoftware.org/isinfo.php) installieren, dann

```powershell
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer\Zeiterfassung.iss   # -> dist\Zeiterfassung-Setup-1.3.0.exe
```

Das Setup installiert ohne Admin-Rechte pro Benutzer und legt einen Startmenü-Eintrag an. Die Daten bleiben bei der Deinstallation erhalten.
Den Pfad zu `ISCC.exe` an deine Installation anpassen.

## Release

1. Die Version in `src/Zeiterfassung.App/Zeiterfassung.App.csproj` (`<Version>`) und in `CHANGELOG.md` erhöhen, dann `CHANGELOG.md` nach `public-repo/` kopieren.
2. Windows-EXE und Linux-Paket bauen (siehe oben), committen und ein Tag setzen: `git tag v1.3.0; git push --tags`.
3. Die EXE im öffentlichen Repo veröffentlichen:
   ```powershell
   gh release create v1.3.0 publish\Zeiterfassung.exe dist\Zeiterfassung-1.3.0-linux-x64.tar.gz dist\zeiterfassung_1.3.0_amd64.deb --repo <konto>/zeiterfassung --title "Zeiterfassung 1.3.0" --notes-file public-repo\CHANGELOG.md
   ```
4. Änderungen in `public-repo/` dort committen und pushen.

## Bedienung

- **Erfassen:** Tag wählen und Intervalle mit Beginn und Ende eintragen. Eingaben wie `8`, `830`, `8.30` werden beim Verlassen des Feldes zu `08:00` bzw. `08:30` ergänzt. Mit Enter wird gespeichert. Eine Zeile anklicken = bearbeiten oder löschen (mit Rückfrage).
- **Pausen:** als Von–Bis innerhalb eines Intervalls.
- **Auswertung:** Tag, Woche (KW, Mo–So), Monat oder Jahr. Ein Doppelklick auf einen Tag öffnet ihn. Über „CSV exportieren …“ wird der gewählte Zeitraum exportiert.
- **Daten & Einstellungen:** Pausenregeln, Sicherung und Wiederherstellung, Speicherort.

## Zeitregeln

| Regel | Festlegung |
|---|---|
| Über Mitternacht | Liegt das Ende vor dem Beginn, endet das Intervall am Folgetag (z. B. 22:00–06:00 = 8:00 h). Das Intervall zählt zum Tag seines Beginns. Pausen nach Mitternacht trägt man beim Tag des Schichtbeginns ein. |
| Mindestpause | Jeder Arbeitstag braucht eine Pause von mindestens 30 min (einstellbar). Eine Lücke von mindestens 30 min zwischen zwei Intervallen zählt ebenfalls als diese Pause. |
| Kurze Pausen | Pausen unter 30 min sind nur zusätzlich zu einer Pause ab 30 min erlaubt. Sonst lehnt die App die Eingabe mit einer Meldung ab. |
| Standardpause | Fehlt die Pause ab 30 min, werden 30 min als **Standardpause** abgezogen, genau einmal pro Tag und vom längsten Intervall. In der Oberfläche ist sie gelb markiert, in Tabelle und CSV als „Standardpause“. |
| Kein Doppelabzug | Eine erfasste Pause ab 30 min ersetzt die Standardpause. Jede erfasste Pause wird nur dem Intervall abgezogen, in dem sie liegt. Lücken werden nicht abgezogen, weil sie ohnehin keine Arbeitszeit sind. |
| Schwelle (optional) | „Standardpause erst ab Brutto X min“. Voreingestellt ist 0, die Standardpause gilt dann immer. Für § 4 ArbZG wäre 360 (6 h) der passende Wert. |
| Validierung | Ungültige Uhrzeiten, Ende gleich Beginn, überschneidende Intervalle (auch mit der Nachtschicht vom Vortag), überschneidende Pausen und Pausen außerhalb der Arbeitszeit werden mit einer Meldung abgelehnt. Bei Intervallen über 12 h fragt die App nach. |

Netto = Brutto (Summe der Intervalle) − erfasste Pausen − ggf. Standardpause.

## Updates

Beim Start fragt die App `api.github.com/repos/Runortyx/zeiterfassung/releases/latest` ab (abschaltbar unter *Daten & Einstellungen → Updates*). Ist die Version neuer, erscheint links ein Hinweis. „Jetzt aktualisieren“ legt eine Sicherung an, lädt die passende Datei, prüft die SHA-256-Prüfsumme aus GitHub und installiert:

- Windows (`Zeiterfassung.exe`) und Linux-tar.gz: Die laufende Datei wird in `*.old` umbenannt, die neue an ihre Stelle gelegt und gestartet. `*.old` wird beim nächsten Start gelöscht.
- Linux-.deb (Programm liegt unter `/usr`): `pkexec apt-get install -y <datei>.deb`. Ohne pkexec oder bei Abbruch öffnet die App das Paket in der Softwareverwaltung.

Für den Updater muss jedes Release diese Dateinamen tragen: `Zeiterfassung.exe`, `Zeiterfassung-X.Y.Z-linux-x64.tar.gz`, `zeiterfassung_X.Y.Z_amd64.deb`.

## Speicherung, MariaDB, Sicherung

- **Lokal (Standard):** `%LOCALAPPDATA%\Zeiterfassung\zeiterfassung.db` (SQLite), unter Linux `~/.local/share/Zeiterfassung/zeiterfassung.db`. Dort liegen auch `settings.json` und der Ordner `Sicherungen`. Mit der Umgebungsvariable `ZEITERFASSUNG_DATA` lässt sich ein anderer Ordner verwenden (portabel oder zum Testen).
- **MariaDB (optional, ab 10.5):** Unter *Daten & Einstellungen → Speicherort* Server, Port, Datenbank, Benutzer und Passwort eintragen, dann „Verbindung testen“ und „Speicherort übernehmen“. Die Tabellen `ze_intervals` und `ze_breaks` legt die App selbst an. Die Datenbank selbst muss vorhanden sein und der Benutzer CREATE-Rechte haben.
  - **Zusammenspiel:** Es ist immer genau **ein** Speicher aktiv, es gibt keine Synchronisation und damit keine Konflikte. Die lokale Datei bleibt beim Umschalten unverändert erhalten. „Lokale Daten nach MariaDB kopieren“ überträgt den lokalen Bestand. Vorhandene MariaDB-Daten werden nach Rückfrage ersetzt, vorher legt die App eine Sicherheitskopie an.
  - Ist MariaDB beim Start nicht erreichbar, fragt die App, ob vorübergehend lokal gearbeitet werden soll. Das wird links unten deutlich angezeigt.
  - Windows: Das Passwort wird per DPAPI verschlüsselt und ist nur für den eigenen Windows-Benutzer lesbar. Linux: Es steht in `settings.json` mit Dateirechten 600 (nur der eigene Benutzer). Ein unter Windows gespeichertes Passwort muss unter Linux neu eingegeben werden.
- **Sicherung:** eine JSON-Datei mit allen Intervallen, Pausen und Regeln, unabhängig davon, welcher Speicher aktiv ist.
- **Wiederherstellen:** Die App zeigt zuerst den Inhalt der Sicherung und den aktuellen Bestand und warnt, dass alles ersetzt wird. Danach legt sie automatisch eine Sicherheitskopie an (`Sicherungen\vor-Wiederherstellung_….json`) und ersetzt die Daten in einer Transaktion (alles oder nichts).

## CSV-Format

Die Datei ist semikolongetrennt, in UTF-8 mit BOM und nutzt das Dezimalkomma, damit Excel sie direkt öffnen kann. Inhalt:

- Zeile 1: Zeitraum (von, bis, Bezeichnung)
- je Tag: Zeilen „Arbeit“ (Beginn, Ende mit `(+1)` bei Folgetag, Brutto, Pause, Netto, Netto in Std., Pausenart, Notiz), Zeilen „Pause“ und eine „Tagessumme“ mit Pausenart und Hinweisen
- am Ende: „Gesamt“ mit der Zahl der Arbeitstage

## Projektstruktur

```
src/Zeiterfassung.Core   Rechenregeln, Validierung, Zeiträume, CSV, Sicherung, SqlStore (SQLite/MariaDB)
src/Zeiterfassung.App    Avalonia-Oberfläche (Windows + Linux), Einstellungen
tests/Zeiterfassung.Tests  xUnit-Tests (Core)
installer/               Inno-Setup-Skript (Windows), installer/linux: install.sh, Startmenü-Eintrag, Paketskript
```
