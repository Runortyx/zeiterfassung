# Änderungsprotokoll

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
