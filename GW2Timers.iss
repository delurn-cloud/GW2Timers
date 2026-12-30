; ============================================================================
;  GW2 Timers - Inno Setup script
;
;  Builds GW2Timers-Setup-1.0.0-win-x64.exe next to this script.
;
;  Portability rules obeyed here:
;    * every source and output path is derived from the script location ({src}),
;      so the repository can live anywhere on disk;
;    * there are NO absolute, machine-specific paths in this file;
;    * the published payload directory can be overridden with
;      /DMyPayloadDir=<dir>, which Build-Installer.ps1 does so that every build
;      compiles from a freshly created staging directory.
;
;  Target platform
;    This package contains the SELF-CONTAINED win-x64 application: the .NET 10
;    runtime and WPF assemblies travel inside the installer, so the target
;    machine needs no separately installed .NET and no Visual Studio.
;
;    Intended use is on supported Windows desktop systems. The authoritative list
;    of those is Microsoft's .NET 10 supported-OS matrix:
;      https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md
;    MinVersion below is set to the oldest build named in that matrix. This script
;    deliberately does NOT reproduce or interpret that lifecycle matrix.
;
;    What the installer actually checks:
;      * ArchitecturesAllowed - an architecture check.
;      * MinVersion           - a NUMERIC minimum build number.
;    It does not validate edition, servicing status, or any extended-update
;    enrolment, and there is no OS-edition detection anywhere in this file.
;
;    Windows Server has NOT been tested and is not claimed to be supported or
;    blocked. Note that a numeric build floor cannot by itself distinguish a server
;    SKU from a client SKU.
;
;  Installation testing status
;    The maintainer reports that this installer installed and ran successfully on a
;    second PC. That is a user-reported outcome. The .NET state of that machine was
;    not recorded, so this is NOT evidence that the package works on a machine with
;    no .NET runtime. Silent install/uninstall was tested on the maintainer PC on
;    2026-12-30 (see README); upgrade has not been tested.
; ============================================================================

#ifndef MyAppVersion
  #define MyAppVersion "1.0.0"
#endif
#ifndef MyPayloadDir
  #define MyPayloadDir "{src}\artifacts\payload"
#endif

#define MyAppName        "GW2 Timers"
#define MyAppExeName     "GW2Timers.exe"
#define MyAppPublisher   "Delurn Cloud"
#define MyAppId          "{{38A599E7-B62D-4B88-BCBC-9B84EB1FBB2F}"
#define MyAppMutexHint   "GW2Timers_SingleInstance_v1"

[Setup]
AppId={#MyAppId}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
VersionInfoVersion={#MyAppVersion}

; Per-user install: no elevation required, nothing written outside the user's
; own profile. Changing this to {autopf} would need PrivilegesRequired=admin.
DefaultDirName={localappdata}\Programs\{#MyAppName}
DefaultGroupName={#MyAppName}
PrivilegesRequired=lowest

; x64-compatible Windows only (also covers Windows 11 on Arm64 via emulation).
; This IS a genuine enforcement, but it is an architecture check, not an OS check.
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

; A numeric Windows version floor only - the Windows 10 version 1607 build number,
; which is the oldest build named in the .NET 10 supported-OS matrix linked in the
; header. This says nothing about edition or servicing status; see the header.
MinVersion=10.0.14393

; Output goes next to this script (the repository root). "OutputDir=." is
; resolved by Inno Setup against the .iss file's own directory - verified to hold
; even when ISCC is invoked from an unrelated working directory. Note that {src}
; is NOT expanded inside OutputDir by Inno Setup 6, so "." is used deliberately.
OutputDir=.
OutputBaseFilename=GW2Timers-Setup-{#MyAppVersion}-win-x64

; Same icon as the application, so the setup EXE does not show Inno Setup's
; default. Shortcuts and the uninstall entry inherit it from GW2Timers.exe.
SetupIconFile=Assets\GW2Timers.ico

; Working uninstall entry.
UninstallDisplayName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallFilesDir={app}

SetupLogging=yes
CloseApplications=yes
RestartApplications=no

WizardStyle=modern
; Relative path: resolved against this script's own directory, so the repository
; can be checked out anywhere. The licence text is embedded into the setup EXE at
; compile time, so the target machine does not need this file.
LicenseFile=LICENSE

; Surfaces in "Apps & features" / Add or Remove Programs.
AppComments=Always-on-top Guild Wars 2 timer strip. Installs for the current user only. UNSIGNED installer - Windows SmartScreen may warn before it runs. No driver, service, scheduled task or startup entry is installed.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
; The complete self-contained payload produced by:
;   dotnet publish GW2Timers.csproj -c Release -r win-x64 --self-contained true
; which bundles the .NET runtime, so the target machine needs no .NET install.
Source: "{#MyPayloadDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

; Ship the licence text alongside the application as well as showing it above.
; Source is relative to this script's directory.
Source: "LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
; Optional launch after install, never forced. Skipped in silent mode.
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Intentionally empty. Inno removes exactly the files it recorded at install
; time via its uninstall log. No wildcard deletion is used, so nothing outside
; the installed application can ever be removed.