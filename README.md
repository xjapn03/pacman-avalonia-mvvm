# PAC-MAN — Capstone Project

**Autor:** Juan Esteban Peraza Pinzon  
**Tecnologias:** .NET 10 · Avalonia UI 11.3 · C# 14

---

## Que es esto?

Una recreacion funcional de PAC-MAN construida desde cero con arquitectura MVVM, renderizado en Canvas y un stack completamente asincrono. El proyecto cubre desde la logica de movimiento de fantasmas hasta un leaderboard persistente guardado en JSON.

| Menu Principal | Gameplay | ScoreBoard |
| :---: | :---: | :---: |
| <img src="Assets/captures/MainMenu.png" width="300"> | <img src="Assets/captures/GamePlay.png" width="300"> | <img src="Assets/captures/ScoreBoard.png" width="300"> |

---

## Como ejecutar

Requisito: .NET 10 SDK instalado.

```bash
dotnet restore
dotnet build
dotnet run --project CapstoneAvaloniaPacMan.csproj
```

Controles: **WASD** o **flechas** para mover a Pac-Man.

---

## Estructura del proyecto

```
Assets/          -> Sprites y sonidos
Models/          -> Entidades del juego y logica del mapa
Services/        -> SoundService, ScoreService, GameLogger
ViewModels/      -> GameViewModel, MenuViewModel, ScoreBoardViewModel, MainWindowViewModel
Views/           -> AXAML + code-behind
```

---

## Flujo completo de la aplicacion

```mermaid
flowchart TD
    subgraph UI["Vistas"]
        MENU["MenuView"]
        GAME["GameView\n(Canvas)"]
        DIALOG["ScoreInputDialog"]
        SCORES["ScoreBoardView"]
    end

    subgraph Core["Logica del Juego"]
        GVM["GameViewModel\nGame Loop ~60fps"]
        MODELS["PacMan · Ghost x3\nGameMap · Cherry"]
    end

    subgraph Infra["Servicios"]
        SOUND["SoundService"]
        SCORE_SVC["ScoreService\n(JSON)"]
        OBSERVER["GameEventNotifier\nGameLogger"]
    end

    MENU -->|"Start Game"| GVM
    GVM <-->|"DataBinding"| GAME
    GVM --> MODELS

    GVM -->|"fire-and-forget"| SOUND
    GVM -->|"Notify"| OBSERVER
    GVM -->|"GameOver / Win"| DIALOG

    DIALOG -->|"SaveScoresAsync"| SCORE_SVC
    SCORE_SVC -->|"Top-5 cargado"| SCORES
    SCORES -->|"Back"| MENU
```

---

## Decisiones tecnicas

**MVVM** — Las vistas no tienen logica de negocio. `GameView` solo dibuja; `GameViewModel` controla todo el estado. La comunicacion usa data binding con `[ObservableProperty]` de CommunityToolkit. El toolkit genera automaticamente el codigo de `INotifyPropertyChanged`, eliminando el boilerplate repetitivo.

**Async y concurrencia** — Los sprites se cargan en background con `Task.Run()`. La vista espera con `WaitForSpritesAsync(timeout: 5s)` antes de crear entidades, evitando el race condition donde los fantasmas se creaban con imagenes vacias. El game loop y el render corren en `DispatcherTimer` sobre el hilo UI, eliminando la necesidad de locks para operaciones visuales.

**Observer pattern** — `GameEventNotifier` mantiene una lista de `IGameEventObserver`. `GameLogger` se suscribe y registra cada evento (dot comido, muerte, Game Over) en un archivo de log sin que el ViewModel lo conozca directamente. Esto permite agregar nuevos observers sin modificar el codigo existente.

**Delegados para navegacion** — `MainWindowViewModel` expone un `Action<string>` que se pasa hacia abajo. Cualquier ViewModel puede solicitar un cambio de pantalla sin conocer la implementacion concreta, logrando desacoplamiento total entre capas.

**Streams y persistencia** — `ScoreService` usa `StreamReader`/`StreamWriter` asincrónicos para leer y escribir el Top-5 en `%APPDATA%/CapstoneAvaloniaPacMan/scores.json`. Maneja `FileNotFoundException`, `IOException` y `JsonException` de forma independiente.

**LINQ** — El leaderboard se construye con `OrderByDescending(s => s.Score).Take(5)`. `GameMap` usa LINQ para consultas sobre celdas del laberinto como `GetAllCells()` y `CountRemainingDots()`.

---

## Funcionalidades finales


**Cherry y vidas extra** — La cherry aparece dinamicamente al cumplirse una condicion de puntaje. Al comerla: `Score += 200` y `Lives++` hasta un maximo de 2 extras. Se reproduce sonido y desaparece del mapa.

**Leaderboard persistente** — Al terminar el juego, si el puntaje califica para el Top-5 se muestra `ScoreInputDialog`. El nombre y puntaje se guardan en JSON y se visualizan en `ScoreBoardView`.

**Error handling robusto** — `GameOver()` y `CheckWinCondition()` usan `try/catch/finally` para garantizar la navegacion al ScoreBoard incluso si el guardado del puntaje falla.

---

## Referencias rapidas

- [`Views/GameView.axaml.cs`](Views/GameView.axaml.cs) — Renderer del Canvas
- [`ViewModels/GameViewModel.cs`](ViewModels/GameViewModel.cs) — Game loop y logica central
- [`Models/Ghost.cs`](Models/Ghost.cs) — IA de fantasmas
- [`Services/ScoreService.cs`](Services/ScoreService.cs) — Persistencia JSON
- [`Services/SoundService.cs`](Services/SoundService.cs) — Audio asincrono
