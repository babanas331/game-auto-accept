# Oto Kabul: auto-accept for LoL, TFT and CS2

**English** | [Türkçe](README.tr.md)

<p align="center"><img src="docs/tft-detection.png" width="640" alt="TFT accept button detected"></p>

<p align="center"><b>Queue up, go make tea, and never miss a match again.</b></p>

## Why use it?

- 🎯 **Three games, one tiny app**: League of Legends, TFT (including the new separate 2026 client) and Counter-Strike 2.
- 🪶 **Tiny and dependency-free.** A single C# file, compiled with the compiler already in Windows. No installer, no runtime, no admin rights.
- 🧠 **Smart per game.** LoL uses the official local client API (no screen clicking). TFT uses image matching that works even when the window is behind others. CS2 uses colour detection.
- 🙅 **Never double-accepts.** It acts only if you have not responded yet, so it will not override a decline.

A tiny Windows tray app that accepts the "match found" pop-up for you in **League of Legends**, **Teamfight Tactics** and **Counter-Strike 2**, so you can leave the queue running and walk away. It is a single C# file, built with the .NET Framework 4 compiler that ships with Windows, so nothing needs to be installed.

## How each game is handled

| Game | Method |
|---|---|
| **League of Legends** | Reads the client's `lockfile` (port + password), polls the local **League Client API (LCU)** `gameflow-phase`, and sends `POST /lol-matchmaking/v1/ready-check/accept` only if you have not responded yet. It does not touch the screen. |
| **Teamfight Tactics** | Since 2026, TFT is a separate Unreal client with no local API. The app captures the TFT window with `PrintWindow` (this works even when the window is behind others), scales it to 960×540 in grayscale, and finds the "KABUL ET!" (Accept) button with **normalised cross-correlation** template matching (threshold 0.8). Then it clicks the button. The template is embedded in the code. `tft_kabul_ornek.png` is a sample frame for testing. |
| **Counter-Strike 2** | Scans the centre of the CS2 window for the green accept-button colour (RGB 54,183,82 ±14) in 8 px cells, picks the widest dense blob, and clicks it, with up to 3 retries. The game must not be minimised. |

Settings are stored in `ayarlar.ini` next to the exe: each game on/off, start in tray, and click delay.

## Build

```powershell
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /out:OtoKabul.exe /r:System.Management.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll OtoKabul.cs
```

## Notes

- The UI language is Turkish, and the TFT template matches the Turkish client ("KABUL ET!"). For other languages, replace the template.
- It only accepts the match. It never plays, queues or picks for you.
- Use it at your own risk and check each game's terms of service.

## License

MIT, see [LICENSE](LICENSE). Game names and screenshots belong to their owners (Riot Games, Valve).
