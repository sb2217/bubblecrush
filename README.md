# Bubble Crush (Space Match)

A space-themed 8×8 Match-3 puzzle game built with **Unity 6000.5.8f1**, featuring 6 space character tiles (`Alien`, `Astronaut`, `Comet`, `Robot`, `Star`, `Ufo`), procedural UI construction, combo/cascade effects, and EditMode/PlayMode test suites.

## Gameplay & Mechanics
- **8×8 Match-3 Board:** Swap adjacent tiles horizontally or vertically to match 3 or more identical space characters, triggering gravity refills and cascades.
- **Included Game Modes:**
  - **Basic Mode (`BasicSpaceMatch.unity`, `BasicMatchGame`, `BasicMatchBoard`):** Tap two adjacent tiles to swap and reach target scores across 3 levels (`600`, `1200`, `1800`).
  - **Full Space Match (`SpaceMatchGame`, `Match3Board`, `SpaceMatchScreen`, `SpaceMatchEffects`):** 3 missions (*First Contact*: `1800 pts / 20 moves`, *Robot Rescue*: `3600 pts / 22 moves`, *Galaxy Finale*: `5800 pts / 24 moves`) with tap or swipe controls, move hints, star ratings, sound toggle, pause menu, and automatic board shuffle when no moves remain.

## Controls
- **Swap Tiles:** Tap/click two adjacent tiles (or swipe across adjacent tiles in `SpaceMatchTile`)
- **Pause / Back:** `Esc` (in `SpaceMatchGame`)

## Project Structure
- `Assets/Scenes/` — `BasicSpaceMatch.unity`
- `Assets/BasicMatch/` — `BasicMatchBoard.cs`, `BasicMatchGame.cs`, `Editor/BasicMatchBuilder.cs`
- `Assets/Scripts/` — `Match3Board.cs`, `SpaceMatchGame.cs`, `SpaceMatchScreen.cs`, `SpaceMatchTile.cs`, `SpaceMatchEffects.cs`
- `Assets/Tests/` — `EditMode/` and `PlayMode/` unit & integration tests
- `Docs/` — `SpaceMatch-Basic-Code-Study.pdf`, `SpaceMatch-Code-Study.pdf`
- `Tools/` — `prepare_space_assets.py`

## Running in Unity
1. Clone this repository and open the folder in **Unity Hub** using **Unity 6000.5.8f1** (or compatible Unity 6 editor).
2. Open `Assets/Scenes/BasicSpaceMatch.unity` and press **Play**.
