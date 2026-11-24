# ClickIT for Windows 10/11

Offline auto clicker. No ads, no analytics, no network code, no NuGet packages.

## Build
- **GitHub (no install):** upload this folder to a repo → Actions → "Build ClickIT for Windows" → Run workflow → download `ClickIT-windows-exe`.
- **Own PC:** install the .NET 8 SDK (or Visual Studio 2022 with ".NET desktop development"), then double-click `build.bat`. Result: `publish\ClickIT.exe` (single file, nothing else to install).

## Use
1. Open ClickIT. Add targets with F7 (at cursor) or the buttons; drag the orange circles to adjust. No targets = click at the cursor.
2. Set interval, hold, jitter, repeat, etc. Press F6 (or Start) to run; F6 stops.
3. Save setups by name; they live in %AppData%\ClickIT.

## Notes
- Windows SmartScreen may warn the first time (unsigned app): More info → Run anyway.
- To click inside programs running as Administrator, run ClickIT as Administrator too.
- Some games/anti-cheat block simulated input. Respect website/game terms of service.
- Jitter applies to fixed targets only. Intervals under ~15 ms are best-effort.
