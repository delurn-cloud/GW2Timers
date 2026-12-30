# GW2 Timers

One thin, horizontal, always-on-top strip containing **five independent, working
timers**. Each slot is simultaneously its own countdown display and its own action
control. There is no large shared display, no automatic switching and no
category-selection step.

```
[ grip ][ Food 30:00 ][ Utility 08:42 ][ Jade Off 2:15:00 ][ Jade Def +45m ][ RTTF 03:16 ][ - ][ X ]
```

This is an unofficial fan-made utility for Guild Wars 2. It is not affiliated with,
endorsed by, or associated with ArenaNet, LLC or NCSOFT.

## Timers

| Slot | Idle | Left click | Right click | On completion |
|---|---|---|---|---|
| **Food** | `30m` | start / restart **30:00** | – | `EXPIRED` |
| **Utility** | `30m` | start / restart **30:00** | – | `EXPIRED` |
| **Jade Off** | `+45m` | **add 45 minutes** to its own remaining time, capped at **3:00:00** | clear **only this** timer | `EXPIRED` |
| **Jade Def** | `+45m` | **add 45 minutes** to its own remaining time, capped at **3:00:00** | clear **only this** timer | `EXPIRED` |
| **RTTF** | `10m` | start / restart **10:00** | – | `READY` |

All five run completely independently. Starting, restarting, adding or clearing one
never touches another.

Behavioural details that are deliberate:

- **Jade is additive, not a restart.** Clicking `Jade Off` three times in a row gives
  `2:15:00`; the fourth click clamps at `3:00:00` and further clicks change nothing.
  Elapsed time is always deducted *before* time is added, so a click ten minutes into
  a `45:00` timer yields `1:20:00`, not `1:30:00`.
- **Clicking a Jade timer that has already expired** starts a fresh `45:00`.
- **RTTF stays `READY` until you restart it.** Unlike the standalone `GW2RTTFTimer`
  app, there is no 10-second auto-clear.
- **The strip never auto-hides.** A completing timer cannot hide the window.

### Display format

Under one hour: `MM:SS`. At or above one hour: `H:MM:SS`. Negative values are clamped
to `00:00` and never shown.

### Alerts (visual only, no sound yet)

| State | Appearance |
|---|---|
| Idle, or running with more than 60 s left | neutral, no underline |
| Running with **60 s or less** left | thin amber underline, bright value text |
| Food / Utility / Jade finished | steady amber underline, bold amber `EXPIRED` |
| RTTF finished | steady soft-green underline, bold green `READY` |

Finishing plays **one** gentle border-brighten-and-fade lasting about two seconds.
It never repeats on later refreshes. Restarting, adding or clearing a timer removes
its stale completion styling and cancels any leftover animation immediately.

## Controls

| Control | Behaviour |
|---|---|
| Narrow grip, far left | Left-drag to move the strip. Right-click opens the menu. |
| Five timer buttons | Start / restart / add / clear as described above. |
| `–` | Minimize. The taskbar entry is how you get it back. |
| `X` | Quit. |

The window is placed once inside the work area at startup and is **not** repositioned
when restored, so a dragged position survives minimize/restore.

> Note: the window is `Topmost` with `ShowActivated="False"`, which is intended to
> avoid stealing focus from the game. Whether a click actually leaves focus alone
> while the game is running is a **manual gameplay check**, not something this app
> can guarantee.

## Developer preview

Right-click the grip for a labelled **developer preview** section. It exists purely
to eyeball each visual state and is not needed during normal use.

- Previewing **never** starts, restarts, adds or clears a live timer.
- Live timers **keep counting down** while a preview is displayed.
- The window title shows `GW2 Timers - PREVIEW: <name>` so you always know.
- **Return to live timers** switches back.
- The app launches in **live** mode.

| Preview | Shows |
|---|---|
| 1 Normal | `Food 24:18`, `Utility 08:42`, `Jade Off 1:22:10`, `Jade Def +45m`, `RTTF 03:16` |
| 2 Near completion | `Food 00:45`, `RTTF 00:38` with a static amber underline |
| 3 Completed | `EXPIRED` ×3, `READY` on RTTF, `Jade Def` neutral; demonstrates the one-shot fade |
| 4 Long Jade | `Food 30:00`, `Utility 30:00`, `Jade Off 3:00:00`, `Jade Def 2:15:00`, `RTTF 10:00` |

## Build, run and test

```sh
# build (app + shared timer core + tests)
dotnet build GW2Timers.slnx -c Release

# run
dotnet run --project GW2Timers.csproj
# or
./bin/Release/net10.0-windows/GW2Timers.exe

# tests (deterministic; uses supplied timestamps, never waits for a real duration)
./tests/GW2Timers.Tests/bin/Release/net10.0-windows/GW2Timers.Tests.exe
```

No NuGet packages are used anywhere, including the tests.

## Layout sizing contract

Widths are fixed, not content-driven, measured with WPF's own text stack at
`FontSize 13`, worst case (Bold):

| Slot | Button width | Widest label | Label slack | Widest value |
|---|---|---|---|---|
| Food | 134 | `Food` 29.89 | 12.11 | `EXPIRED` 52.80 |
| Utility | 141 | `Utility` 35.33 | 13.67 | `EXPIRED` 52.80 |
| Jade Off | 160 | `Jade Off` 48.89 | 19.11 | `EXPIRED` 52.80 |
| Jade Def | 162 | `Jade Def` 50.81 | 19.19 | `EXPIRED` 52.80 |
| RTTF | 134 | `RTTF` 28.92 | 13.08 | `READY` 42.20 |

Each button lays out as `[* label] [10 gap] [58 fixed value]` with 24 px of chrome.
Because the value column is a **fixed** width, no timer value can squeeze the label
or resize the strip.

**Overall window: 863 x 62 DIP** (= 1510 x 109 physical px at 175% scaling).

## Project layout

```
GW2Timers.csproj            WPF app (net10.0-windows) - presentation and events only
MainWindow.xaml(.cs)        the strip window
Timers/StripPresenter.cs    the five timers, alert decisions, preview override
Timers/TimerFormat.cs       MM:SS / H:MM:SS formatting, clamped at zero
Timers/PreviewScenarios.cs  the four developer preview states
GW2TimerCore/               copied countdown + Jade state classes (net10.0)
tests/GW2Timers.Tests/      deterministic assertion harness
GW2Timers.iss               Inno Setup script for the Windows installer
Build-Installer.ps1         one-command installer build (publish + compile)
```

Timer state is deliberately kept out of the visual layer: `MainWindow` only turns a
`SlotView` (a value plus an `AlertKind`) into brushes and text.

### Timing model

The 250 ms UI tick only decides *how promptly the screen updates*; it never changes
what a timer reads, because:

- Food, Utility and RTTF use `CountdownTimerState`, which derives the remaining time
  from an absolute start timestamp.
- The Jade timers use `JadeProtocolTimerState`, which subtracts the **actual elapsed
  delta** on each tick rather than a fixed amount per tick.

A dropped tick, a sleep/wake cycle or a long stall therefore cannot make a timer
wrong - only slower to repaint. Timers also keep advancing while the window is
minimized, because WPF's dispatcher keeps running.

## Provenance of copied code

`GW2TimerCore\CountdownTimerState.cs` and `GW2TimerCore\JadeProtocolTimerState.cs` are
**copies of audited source** from `GW2RTTFTimer` and `GW2JadeProtocolTimer` (both MIT,
Copyright (c) 2026 Delurn Cloud; see `LICENSE`). Each file carries a header recording
its origin, commit and SHA-256, and `GW2TimerCore\PROVENANCE.md` lists exactly what
was changed - which is only a header comment and, for the Jade file, its namespace.
The timer bodies must not be "cleaned up"; see the provenance note for why.

## Relationship to the existing apps

`GW2BuffTimers`, `GW2JadeProtocolTimer` and `GW2RTTFTimer` are separate projects and
are untouched by this one. Nothing here references or builds them; the palette and
window chrome were copied by hand. See `GW2TimerCore/PROVENANCE.md` for exactly which
files were copied and what was changed.

## Windows installer

### Build it

Requires two tools, both needed only on the build machine:

- **.NET 10 SDK** (to publish the app)
- **Inno Setup 6** (to compile the installer; `ISCC.exe`, normally not on `PATH` -
  the script finds it via the registry or the standard install folders)

From a checkout anywhere on disk - the scripts resolve everything from their own
location, so the repository does not need to be in any particular folder and paths
containing spaces are fine:

```sh
# from PowerShell
.\Build-Installer.ps1
```

That publishes `GW2Timers.csproj` (only that project - never the solution, so the
test project is never packaged), then compiles `GW2Timers.iss`, producing:

```
GW2Timers-Setup-1.0.0-win-x64.exe     in the repository root
```

The script prints the output path, byte size and SHA-256. It publishes into a
freshly timestamped staging directory under `artifacts/` each run, so stale files
can never leak into an installer, and it refuses to report success if the setup EXE
was not actually regenerated by that run.

Useful switches: `-Configuration` (default `Release`) and `-KeepStaging`.

If your PowerShell blocks script execution, run it without permanently changing any
policy:

```sh
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-Installer.ps1
```

### What the installer contains

- **Self-contained deployment.** The app is published with `--self-contained true`, so
  the ~400-file payload includes the whole .NET 10 runtime and WPF assemblies
  (about 140 MB unpacked). The target machine needs **no .NET runtime and no Visual
  Studio** installed. This is what makes the setup EXE larger.
- **Install scope:** per user. It installs to
  `%LOCALAPPDATA%\Programs\GW2 Timers`, uses `PrivilegesRequired=lowest`, and needs no
  administrator rights. Nothing is written outside your user profile.
- **AppId:** `{38A599E7-B62D-4B88-BCBC-9B84EB1FBB2F}` - unique to this project and
  distinct from the other GW2 timer apps. Keep it unchanged across future versions so
  upgrades are recognised as the same product.
- Creates: a Start Menu shortcut, an uninstall entry, and an **optional** desktop
  shortcut that is **unchecked by default**. Launching the app after install is
  optional and is skipped in silent mode.
- Creates **no** startup entry, scheduled task, service, driver, network download, or
  any registry change beyond what a normal install/uninstall needs.
- Uninstall removes exactly the files Inno recorded at install time. There is no
  wildcard deletion, so nothing outside the installed application is ever removed.

### Platform compatibility

- This package contains the **self-contained win-x64 application**: the .NET 10 runtime
  and WPF assemblies ship inside the installer, so the target machine needs no
  separately installed .NET and no Visual Studio.
- Intended use is on **supported Windows desktop systems**. The authoritative list is
  Microsoft's .NET 10 supported-OS matrix:
  <https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md>
  This README deliberately does not reproduce or interpret that matrix.
- The installer checks **architecture** (`ArchitecturesAllowed=x64compatible`) and a
  **numeric minimum build** (`MinVersion=10.0.14393`) and nothing else.
- It does **not** validate edition, servicing status, or ESU enrolment, and there is
  no OS-edition detection in `GW2Timers.iss` at all.
- **Windows Server has not been tested** and is not claimed to be supported or blocked.
  Note that a numeric build floor cannot by itself distinguish a server SKU from a
  client SKU.

#### Installation testing status

- The maintainer **reports that the installer installed and ran successfully on a second
  PC** (user-reported outcome; it was not observed or reproduced by an automated check).
- **The .NET state of that second PC was not recorded.** It is therefore *not* evidence
  that the installer works on a machine with no .NET runtime present, and no such claim
  is made here.
- **Uninstall has been tested** (2026-12-30) via a silent install, launch, then
  silent uninstall cycle on the maintainer PC: the uninstaller removed the app
  folder, Start Menu shortcut and uninstall registry entry, and a fresh silent
  reinstall afterwards succeeded. The interactive wizard clicks themselves were
  not exercised - only the silent path was.
- **Upgrade has not been tested** - there is no previous version to upgrade from yet.
- Not every compatibility case has been exercised. Still untested: non-English
  Windows, Windows Server, ARM-only machines, and upgrade over a future 1.0.1.

### Installing and uninstalling

Copy `GW2Timers-Setup-1.0.0-win-x64.exe` to the target PC and run it. Uninstall with
**Settings -> Apps -> Installed apps -> GW2 Timers**, or the *Uninstall GW2 Timers*
entry in the Start Menu.

### Code signing status

This installer is **not code-signed** (`Get-AuthenticodeSignature` reports
`NotSigned`). Windows SmartScreen will very likely show a *"Windows protected your
PC"* warning, and some antivirus software may warn as well. **No warning-free
execution is promised.** You may need to choose *More info -> Run anyway*. Signing is
listed under "still to decide" below.

## What has and has not been verified

**Verified automatically** by `tests/GW2Timers.Tests` (deterministic, supplied
timestamps - no real durations are ever waited out):

- Timer start / restart / add / clear semantics, including the Jade additive rules and
  the independent 3-hour caps.
- Completion states and the once-per-transition notification.
- The RTTF final-minute boundary (61 s vs 60 s) and its sticky `READY`.
- That the developer preview never mutates a live timer while the live timers keep
  advancing.
- That no displayed value clips at the fixed strip geometry, including `3:00:00`,
  `EXPIRED` and `READY`.

**Not verified - these are judgement calls from gameplay and manual testing, and they
may not hold in every situation:**

- Whether clicking the strip steals keyboard focus from a running game.
- Behaviour over fullscreen versus borderless GW2.
- Multi-monitor placement: the window is positioned inside the **primary** work area.
- Sleep/wake, and long periods where the machine is suspended or the session is locked.
- Whether the visual distinction between amber `EXPIRED` and green `READY` is clear
  enough on every display, and whether the amber final-minute underline is noticed
  during actual play.

No claim is made that every gameplay edge case has been exercised.

For the **installer** specifically, see "Platform compatibility" above. In short: the
second-PC install is user-reported, silent install/uninstall has been tested on the
maintainer PC, while upgrade, machines with no .NET runtime, and the remaining
compatibility cases are untested.

## Still to decide / not yet built

- Sound on completion (deliberately omitted; gameplay testing will decide).
- Single-instance mutex (`Local\GW2Timers_SingleInstance_v1` would not collide with
  the three existing apps, which each use their own name).
- Window-position persistence across restarts (position is currently remembered only
  within a session).
- Code signing of the installer.

## License

MIT.