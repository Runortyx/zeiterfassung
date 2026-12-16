; Inno-Setup-Skript: erzeugt Zeiterfassung-Setup.exe (Installation ohne Admin-Rechte, pro Benutzer).
; Voraussetzung: vorher "dotnet publish" ausführen (siehe README), dann:  ISCC.exe installer\Zeiterfassung.iss

#define AppVersion "1.5.0"

[Setup]
AppId={{6F1C2B7E-3A4D-4E8B-9C21-5D7A0E9B4F13}
AppName=Zeiterfassung
AppVersion={#AppVersion}
AppPublisher=Zeiterfassung
DefaultDirName={localappdata}\Programs\Zeiterfassung
DefaultGroupName=Zeiterfassung
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename=Zeiterfassung-Setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
UninstallDisplayIcon={app}\Zeiterfassung.exe

[Languages]
Name: "de"; MessagesFile: "compiler:Languages\German.isl"

[Tasks]
Name: "desktopicon"; Description: "Verknüpfung auf dem Desktop"; Flags: unchecked

[Files]
Source: "..\publish\Zeiterfassung.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\Zeiterfassung"; Filename: "{app}\Zeiterfassung.exe"
Name: "{autodesktop}\Zeiterfassung"; Filename: "{app}\Zeiterfassung.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Zeiterfassung.exe"; Description: "Zeiterfassung starten"; Flags: nowait postinstall skipifsilent

; Die Daten (%LOCALAPPDATA%\Zeiterfassung) werden bei der Deinstallation bewusst NICHT gelöscht.
