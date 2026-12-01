# PAC-MAN — Avalonia UI + MVVM

![CI](https://github.com/xjapn03/pacman-avalonia-mvvm/actions/workflows/ci.yml/badge.svg)
![License](https://img.shields.io/badge/License-MIT-green.svg)
![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![Avalonia](https://img.shields.io/badge/Avalonia-11.3-8B44AC?logo=avalonia&logoColor=white)
![C#](https://img.shields.io/badge/C%23-13-239120?logo=csharp&logoColor=white)
![MVVM](https://img.shields.io/badge/Pattern-MVVM-0f172a)

A functional PAC-MAN recreation built from scratch with **.NET 10**, **Avalonia UI 11** and the **MVVM** pattern. Canvas rendering, an asynchronous game loop, ghost AI, sound and a persistent JSON leaderboard.

## Screenshots

| Main menu | Gameplay | Scoreboard |
| :---: | :---: | :---: |
| <img src="Assets/captures/MainMenu.PNG" width="300"> | <img src="Assets/captures/GamePlay.PNG" width="300"> | <img src="Assets/captures/ScoreBoard.PNG" width="300"> |

## Features

- **MVVM architecture:** views bind to view models; no game logic in code-behind.
- **Async game loop:** ~60 FPS loop driven from the view model, decoupled from the UI thread.
- **Canvas rendering:** sprites and map drawn on an Avalonia `Canvas`.
- **Ghost AI:** three ghosts with movement and chase behaviour.
- **Persistence:** JSON-backed leaderboard through a score service.
- **Audio:** sound effects via `NetCoreAudio`.
- **Cross-platform:** runs on Windows, Linux and macOS through Avalonia.

## Architecture

```mermaid
flowchart LR
    V["Views (AXAML)"] -->|bindings| VM["ViewModels"]
    VM --> M["Models<br/>PacMan · Ghost · GameMap · Cherry"]
    VM --> S["Services<br/>Score · Sound · Logger"]
    S --> D[("leaderboard.json")]
    VM -->|game tick| L["Async game loop (~60 FPS)"]
    L --> M
```

```mermaid
sequenceDiagram
    participant U as User
    participant V as GameView
    participant VM as GameViewModel
    participant M as GameMap / Entities
    U->>V: key press (WASD / arrows)
    V->>VM: MoveCommand
    loop every tick
        VM->>M: update state
        M-->>VM: collisions / score / events
        VM-->>V: property change notifications
    end
    VM->>VM: on game over → persist score
```

## Tech stack

| Area | Technology |
|---|---|
| Runtime | .NET 10, C# 13 |
| UI | Avalonia UI 11.3 (Fluent theme) |
| Pattern | MVVM (CommunityToolkit.Mvvm) |
| Rendering | Avalonia Canvas + sprites |
| Audio | NetCoreAudio |
| Persistence | JSON leaderboard |

## Getting started

Requires the **.NET 10 SDK**.

```bash
dotnet restore
dotnet build
dotnet run --project CapstoneAvaloniaPacMan.csproj
```

**Controls:** `WASD` or arrow keys.

## Project structure

```
Assets/         sprites, sounds and screenshots
Models/         entities, map and game rules
Services/       score, sound and logging
ViewModels/     game, menu, scoreboard and window view models
Views/          AXAML views and code-behind
```

## CI/CD

- `.github/workflows/ci.yml` — restores and builds the app on every push/PR to `main` and `develop`, and uploads the build output.
- `.github/workflows/release.yml` — on `v*` tags, publishes a Linux build and attaches it to a GitHub Release.

## License

MIT — see [LICENSE](./LICENSE).
