# Änderungsprotokoll

## 1.6.1 – 2026-12-16

- Behoben: Beim Wechsel zwischen den Seiten blieb die vorherige Seite sichtbar und lag über der neuen (z. B. von „Daten & Einstellungen“ zurück zu „Erfassen“).

## 1.6.0 – 2026-12-16

- Neu: Dunkelmodus. Der Schalter „Dunkelmodus“ steht links unten, die Wahl bleibt beim nächsten Start erhalten.
- Alle Farben (Karten, Tabellen, Hinweise, Fehlermeldungen, Dialoge) haben eine dunkle Variante mit gut lesbarem Kontrast.

## 1.5.0 – 2026-12-16

- Neu: Kommt und Geht lassen sich getrennt buchen. Die Knöpfe „Kommt“ und „Geht“ über den Arbeitsintervallen stempeln mit der aktuellen Uhrzeit ein und aus. Daneben steht, ob und seit wann du anwesend bist.
- Im Formular reicht jetzt der Beginn: Bleibt „Ende“ leer, wird nur Kommt gebucht. Die offene Buchung erscheint in der Liste als „offen“ und lässt sich dort anklicken, um das Ende nachzutragen.
- Fehlt eine Geht-Buchung länger als 12 Stunden, weist die App beim nächsten Start darauf hin und öffnet den Tag zum Nachtragen.
- Eine offene Buchung zählt erst nach Geht zur Arbeitszeit. Sie ist in Sicherungen enthalten und wird beim Kopieren nach MariaDB mit übertragen.

## 1.4.0 – 2026-12-16

- Neu: Neben „Beginn“ und „Ende“ eines Arbeitsintervalls trägt der Knopf „Jetzt“ die aktuelle Uhrzeit ein.

## 1.3.0 – 2026-12-16

- Neu: Linux-Paket als `.deb` für Debian, Ubuntu, Linux Mint und Pop!_OS. Installation per Doppelklick oder `sudo apt install ./zeiterfassung_1.3.0_amd64.deb`, danach im Anwendungsmenü.
- Neu: Die App prüft beim Start auf GitHub, ob es eine neuere Version gibt, und zeigt sie links mit „Jetzt aktualisieren“ an. Vor dem Update legt sie eine Sicherung an. Unter Windows und beim Linux-tar.gz tauscht sie sich selbst aus, beim `.deb` installiert sie über den Paketmanager (fragt nach dem Passwort). Die Prüfsumme der Datei wird kontrolliert.
- Die Update-Prüfung lässt sich unter *Daten & Einstellungen → Updates* abschalten oder von Hand starten.

## 1.2.0 – 2026-12-16

- Neu: Linux-Version mit grafischer Oberfläche (x64). Download als `Zeiterfassung-1.2.0-linux-x64.tar.gz`, Installation per `./install.sh` ohne root-Rechte.
- Die Oberfläche basiert jetzt auf Avalonia statt WPF. Windows und Linux nutzen damit dieselbe App, jede Änderung gilt für beide. Layout, Farben und Funktionen bleiben gleich.
- Unter Linux wird das MariaDB-Passwort in der Einstellungsdatei gespeichert, die nur für den eigenen Benutzer lesbar ist. Unter Windows bleibt es per DPAPI verschlüsselt.

## 1.1.0 – 2026-12-16

- Die App zeigt ihre Versionsnummer unten rechts an.

## 1.0.0 – 2026-12-16

Erste Version.

- Mehrere Arbeitsintervalle pro Tag erfassen, bearbeiten und löschen, auch über Mitternacht (Nachtschicht).
- Pausen als Von–Bis. Jeder Tag braucht eine Pause von mindestens 30 Minuten (einstellbar). Kürzere Pausen sind nur zusätzlich möglich. Fehlt die Pause, wird automatisch eine Standardpause abgezogen und gekennzeichnet.
- Lücken ab 30 Minuten zwischen Intervallen zählen als Pause.
- Auswertungen für Tag, Woche, Monat und Jahr.
- CSV-Export für Excel (Semikolon, Dezimalkomma, UTF-8).
- Sicherung und Wiederherstellung als JSON. Vor dem Überschreiben legt die App automatisch eine Sicherheitskopie an.
- Lokale Speicherung (SQLite), optional MariaDB als Speicher.
- Uhrzeit-Kurzeingabe (`8` → `08:00`) und Fehlerhinweis direkt am Feld.
