# Los Santos DMV

[Download the complete 0.9.9.2 beta ZIP](https://github.com/Zuma4Life/los-santos-dmv/releases/download/v0.9.9.2/Los-Santos-DMV-0.9.9.2.zip) · [Installation and dependencies](INSTALL.md)

A first-person driving school for GTA V Enhanced Story Mode on Windows. Practise five short lessons, drive freely with an instructor or take an examination with a hidden score. English audio and captions. Open Road is available immediately.

**Download the named release ZIP.** The automatic GitHub source archives omit the compiled plugin and audio banks.

## New in this beta

- Detailed coaching remembers a junction through red lights and queues. Immediate hazard alerts still work.
- Lesson 3 shows both lane changes separately from final parking. Follow the blue marker if a training road is needed. Press U before the exercise to dismiss the route. The first change can go either way.
- Rebuild the optional fleet for integrated door graphics and the persistent buckled belt. [Follow the FleetBuilder tutorial](INSTALL.md#fleetbuilder-tutorial).

- Move the mirror glass with the arrow keys on equipped cars. The hand responds to each adjustment and settles back on the control. Manual signals trigger a brief left-hand movement toward the stalk.
- Check speed, gear, RPM, fuel and warnings in a compact instrument cluster. A tilde marks estimated RPM. The old engine-running icon has been removed.
- In Visual or Both practice mode, completed setup steps drop out of the checklist. The list collapses during seat and mirror adjustments. Exams omit the checklist.
- Stop for a seated debrief. The driver looks toward the passenger for the result before the report opens. Space skips the scene.
- Start with a white Premier using fixed factory mirrors. For independent glass adjustment and liveries, build the optional three-sedan fleet with your own game files.

The interface uses custom drawing and hand targets. Body shape, clothing, graphics settings and vehicle geometry can affect alignment. This beta has automated coverage and still needs in-game verification. Traffic and scoring are estimates.

## Controls

| Action | Keyboard and mouse |
|---|---|
| Visit City Hall | Walk to the D or use F11 on foot in free roam |
| Navigate | Mouse, arrows, Enter, Backspace |
| Seat | J, arrows, Enter |
| Mirrors and shoulders | Look with the mouse. Enter confirms a mirror. Arrows adjust supported glass. |
| Belt and ignition | B and O |
| Drive, Reverse, Neutral | When stopped hold S and press G, R or N |
| Parking brake | H |
| Signals | [ left, ] right, backslash cancels. Numpad 4, 6, 5 also work. |
| Hazards and wipers | F9 and F5 |
| Practice hints and details | F2 toggles hints. Hold F3 for details. |
| Stop, skip, retry | F10 stops Practice or cancels Examination. Space skips the briefing or debrief. R retries from the Practice report. |

## Development

Build with Visual Studio C# build tools, .NET Framework 4.8 targeting files and the [RAGE Plugin Hook SDK 1.124.0](https://www.nuget.org/packages/RagePluginHook/1.124.0). Run `./Build.ps1 -Sdk path/to/RagePluginHook.dll` in PowerShell. Extract the release assets to Plugins for runtime use. The optional builder uses the .NET 10 SDK and the project in FleetBuilder. The public tree excludes local game exports, user history and map caches.

Please report the version, vehicle, lesson and steps to reproduce. Remove private information from logs. Independent fan project for Story Mode only. This simulation is for entertainment and does not replace driving instruction.
