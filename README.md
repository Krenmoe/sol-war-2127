# Sol War 2127

An original turn-based grand-strategy game for Windows 11. The year is 2127. The **Terran Concord** and the **Outer Reach Combine** fight for the solar system: buy units, move along orbital lanes, fight, and collect income.

This is not Axis & Allies. The map, factions, units, technology, and rules are original.

## Open in Visual Studio 2026 (Windows 11)

1. Install **Visual Studio 2026** with the **.NET desktop development** workload.
2. Install the **.NET 10 SDK**.
3. Optional but useful: install the **MonoGame Framework C# project templates** extension. The solution already contains the projects, so the extension is not required to open and run.
4. Clone this repository and open `SolWar2127.sln`.
5. Set **SolWar.Game** as the startup project.
6. Press **F5**.

The game targets **MonoGame 3.8.6.1 DesktopGL** (`MonoGame.Framework.DesktopGL`) on **.NET 10**. DesktopGL was chosen because it builds and runs on Windows 11, and it also builds on Linux so the content pipeline and game project can be verified off Windows. WindowsDX is Windows-only (`net10.0-windows`) and needs the DirectX June 2010 runtime. DesktopGL uses SDL, OpenGL, and OpenAL, which is enough for this 2D procedural renderer.

On first build, Visual Studio restores the local `dotnet-mgcb` tool from `src/SolWar.Game/.config/dotnet-tools.json` and compiles fonts through the MonoGame content pipeline.

From a terminal on Windows:

```bat
dotnet restore
dotnet build SolWar2127.sln
dotnet test tests/SolWar.Core.Tests/SolWar.Core.Tests.csproj
dotnet run --project src/SolWar.Game/SolWar.Game.csproj
```

## Why DesktopGL

| Backend | Package | Builds on this Linux CI host | Runs on Windows 11 |
| --- | --- | --- | --- |
| DesktopGL | `MonoGame.Framework.DesktopGL` | Yes, `net10.0` | Yes |
| WindowsDX | `MonoGame.Framework.WindowsDX` | Only with `EnableWindowsTargeting`, and it cannot run here | Yes, plus DirectX June 2010 runtime |

DesktopGL is the reliable choice for a Windows 11 deliverable that can still be compiled and smoke-tested in this environment.

## Controls

The game is mouse-driven. Default window is 1920x1080 and is resizable. The view letterboxes to keep the 1080p layout.

| Input | Action |
| --- | --- |
| Left click | Select region, queue a unit, research tech, assign a casualty, press a button |
| Right click | Cancel one queued unit of that type |
| Click and drag | Move the selected stack to an adjacent region during Deploy & Move |
| End Phase | Advance Research/Build → Deploy & Move → Combat → Income |
| 1-9, 0 | During Deploy & Move, deploy that unit type onto the selected factory |
| C | Open the Codex from the map |
| Esc | Back / quit from the menu |
| Mouse wheel | Scroll the Codex |

Battle scene: **Resolve Round**, **Auto Casualties**, **Retreat**, **Skip Battle**, **Speed x1/x2/x4**.

Saves are JSON files in `%LOCALAPPDATA%\SolWar2127\`. **Save** writes a new campaign file. **Load Campaign** on the menu loads the newest file.

## Modes

- **Tutorial**: a guided Concord turn covering the map, build, deploy, move, combat, and income.
- **Single Player vs AI**: you command the Terran Concord. The Combine builds, moves toward weak or valuable regions, and attacks when the odds look acceptable.
- **Hotseat 2 Players**: Concord versus Combine on one machine.
- **Hotseat 4 Commanders**: two commanders per alliance. Earth and Titan stay with the senior commanders; remaining starting worlds are split.
- **Online Host / Join**: 2 to 4 commanders over TCP port 21270. The host is authoritative. Use a LAN address or a forwarded port.

## Rules

### Map

Twenty-seven regions form an orbital graph: worlds, Lagrange and moon stations, and two transfer lanes. Lines on the star map are legal moves. Each region has an income value. Gold nodes belong to the Concord, cyan to the Combine, gray to independents. Gold rings mark key worlds.

Capitals:

- Terran Concord: **Helios Spire** on Earth
- Outer Reach Combine: **Kronos Anchorage** on Titan

Key worlds (hold 6 of 9 to win): Earth, Luna, Mars, Ceres, Europa, Ganymede, Titan, Triton, Charon.

Stations and lanes cannot hold ground units. Orbital platforms never move.

### Turn phases

1. **Research/Build** — spend credits on one-time technologies and queue units.
2. **Deploy & Move** — place queued units on factories you own (capacity equals that factory's income), then move. Unplaced units are refunded when you leave this phase.
3. **Combat** — fight every contested region. Click a contested node to open the battle scene.
4. **Income** — collect credits equal to the income of regions you own, then check victory and pass the turn.

Concord acts first.

### Units

Each unit has cost, attack, defense, and move. In combat a unit rolls a d6 and hits if the roll is less than or equal to its attack (when attacking) or defense (when defending). Fire is simultaneous.

| Unit | Role | Cost | Atk | Def | Move |
| --- | --- | --- | --- | --- | --- |
| Needle Swarm | Drone swarm | 3 | 1 | 2 | 1 |
| Iron Legion | Robot legion | 4 | 2 | 3 | 1 |
| Siege Walker | Heavy robot | 6 | 3 | 3 | 1 |
| Cipher Lance | EMP / hacking | 5 | 1 | 1 | 1 |
| Rail Frigate | Railgun warship | 8 | 3 | 3 | 2 |
| Ghost Corvette | Stealth corvette | 6 | 3 | 2 | 3 |
| Ark Carrier | Fleet carrier | 12 | 1 | 3 | 2 |
| Aegis Dreadnought | AI battle dreadnought | 16 | 4 | 4 | 2 |
| Helios Lance | Orbital laser platform | 10 | 3 | 4 | 0 |
| Aegis Lattice | Point-defense station | 5 | 1 | 3 | 0 |

Special rules:

- Cipher Lances disable one enemy AI-controlled unit per lance at the start of each round. Disabled units do not fire.
- Aegis Lattices cancel one incoming hit per lattice per round.
- Ark Carriers give friendly Needle Swarms +1 defense.
- Helios Lances and Aegis Lattices cannot move.

### Technology

| Tech | Cost | Effect |
| --- | --- | --- |
| Autonomy Mesh | 8 | Swarms, legions, and walkers gain +1 attack |
| Aegis Fields | 10 | Space units gain +1 defense |
| Antimatter Tips | 12 | Frigates, corvettes, and dreadnoughts gain +1 attack |
| Ghost Protocols | 8 | Cipher Lances disable two units and gain +1 defense |
| Fusion Torches | 8 | Space units gain +1 move |
| Hardened Cores | 10 | The first EMP disable against each AI unit in a battle is ignored |

### Combat

Contested regions are fought in rounds until one side is gone or the attacker retreats. Hits are assigned by the owning player; Auto Casualties picks the cheapest units. An undefended region changes hands without dice. Retreat sends surviving attackers to a friendly adjacent region.

### Victory

You win at the end of your Income phase if you hold the enemy capital, or if you hold at least 6 key worlds.

### Starting credits

Each power begins with 18 credits plus its starting garrison. See the in-game Codex for region notes and full unit text.

## Solution layout

- `src/SolWar.Core` — rules, map, combat with injectable RNG, AI, and JSON saves. No MonoGame dependency. Targets `net10.0`.
- `src/SolWar.Game` — MonoGame DesktopGL client. Procedural drawing, battle VFX, menus.
- `tests/SolWar.Core.Tests` — xUnit coverage for costs, combat odds, phase flow, victory, AI legality, and save/load.

Fonts: Liberation Sans, SIL Open Font License 1.1. See `src/SolWar.Game/Content/Fonts/LIBERATION-FONTS-LICENSE.txt`.

Bloom uses a scene render target plus additive compositing. A custom bloom shader was left out of the content pipeline because MonoGame's effect compiler needs Wine on Linux, and DesktopGL already builds cleanly without it.

## Art

No external art assets. Ships, robots, stars, nebulae, lasers, rail tracers, missiles, shields, and explosions are drawn in code.
