# World War 2027

A fictional turn-based board-game war for Windows 11. It is not a forecast and not a military manual. Weapon names are public class labels. Combat numbers are game stats, not real performance data.

**Maritime Alliance**, led by the United States, with the United Kingdom, Japan, Australia, and South Korea.  
**Continental Axis**, led by China, with Russia and Iran.

The rest of the board is split by geography and a wartime alignment: NATO Europe and Taiwan with the Alliance; North Korea, Belarus, and Central Asia with the Axis; India, Pakistan, the Middle East, Africa, and Latin America start neutral.

## Open in Visual Studio 2026 (Windows 11)

1. Install Visual Studio 2026 with the **.NET desktop development** workload.
2. Install the .NET 10 SDK.
3. Open `SolWar2127.sln`.
4. Set **SolWar.Game** as the startup project.
5. Press **F5**.

The client is MonoGame 3.8.6.1 DesktopGL on .NET 10. DesktopGL builds on Windows and on this Linux host. WindowsDX is Windows-only.

```bat
dotnet restore
dotnet build SolWar2127.sln
dotnet test tests/SolWar.Core.Tests/SolWar.Core.Tests.csproj
dotnet run --project src/SolWar.Game/SolWar.Game.csproj
```

## Modes

- **Tutorial**: one allied turn on the world board.
- **Single Player vs AI**: pick difficulty 1 Recruit through 10 Impossible.
- **Hotseat 2 Players** or **Hotseat 4 Commanders**.
- **Online Host / Join**: 2 to 4 commanders, TCP port 21270.

## Board

The board is an original printed map whose land territories and sea zones match the game regions. Pieces are cropped from the uploaded miniature sheet. A stack of the same piece type is one sculpt with a number on it. Click a territory, sea zone, or orbit to zoom in. Esc, the World button, or the mouse wheel returns to the full board.

Rebuild those assets with `python3 tools/prepare_board.py` and `python3 tools/extract_pieces.py`.

## Domains and movement

- **Ground** (infantry, armor, artillery, combat robots, SAM batteries) move only on land.
- **Sea** (destroyers, carriers, submarines, battleships) move only in sea zones.
- **Air** (fighters, bombers, drone swarms) can cross land and sea, limited by move.
- **Space** (satellites, orbital weapons platforms, space fighters, shuttles) move only in orbital zones. A space piece in an orbit adjacent to a battle can strike or support without leaving orbit.

Click a stack to select it. Highlighted spaces are legal destinations. Drag the pieces, or click a highlighted space, and the pieces slide across the board.

Capitals: the **United States** and **China**, each as one whole-country territory.

## Superweapon R&D

During Research/Build, the lower row includes conventional tech and future programs:

- Hypersonic Glide Corps
- Directed-Energy Grid
- Collaborative Combat Aircraft
- Electromagnetic Rail Battery
- Space Sensor Mesh

These are board-game unlocks only.

## Battle cuts

Battles open with cinematic cuts: establishing shot, attacker fire, return fire, impact, hypersonic strike if researched, and aftermath. Speed and skip still work.

## Saves

`%LOCALAPPDATA%\WorldWar2027\` is not used; saves remain in `%LOCALAPPDATA%\SolWar2127\` for compatibility.
