# PAC‑MAN — Capstone Project

Autor: Juan Esteban Peraza Pinzon

Tecnologías: .NET 10 · Avalonia UI 11.3 · C# 14

Resumen
-------
Recreación funcional de PAC‑MAN siguiendo MVVM. Este README explica la estructura del proyecto, responsabilidades de cada `Model` y `ViewModel`, decisiones de diseño (async, Task.Run, timers, observer pattern, data binding, delegates, events, LINQ, streams) y las características finales: algoritmos de fantasmas, cherry/vidas y leaderboard persistente (Top‑5).

Capturas (añade imágenes reales en `Assets/Screenshots/`):

![Gameplay](Assets/Screenshots/gameplay1.png)

Índice
------
1. Estructura del proyecto
2. Models — responsabilidades y métodos clave
3. ViewModels — responsabilidades y métodos clave
4. Views — render y entrada
5. Implementación técnica (async, Task.Run, timers, observer, databinding, delegates, events, LINQ, streams)
6. Final Stage: fantasmas, cherry y scoreboard Top‑5
7. Cómo ejecutar

1. Estructura del proyecto
-------------------------
Carpetas principales y propósito:

- `Assets/`: sprites y sonidos
- `Models/`: entidades del juego y lógica del mapa
- `Services/`: `SoundService`, `ScoreService`, `GameLogger`
- `ViewModels/`: `GameViewModel`, `MenuViewModel`, `ScoreBoardViewModel`, `MainWindowViewModel`
- `Views/`: XAML/AXAML y code‑behind para interfaz
- `App.axaml(.cs)`, `Program.cs`, `CapstoneAvaloniaPacMan.csproj`

2. Models — qué contiene cada archivo y por qué importa
-----------------------------------------------------
- [Models/GameConstants.cs](Models/GameConstants.cs): constantes globales (tamaño de celda, velocidades, puntuaciones).
- [Models/GameEnums.cs](Models/GameEnums.cs): `Direction`, `CellType`, `GameStatus`.
- [Models/GameEntity.cs](Models/GameEntity.cs): clase base para entidades móviles; contiene posición (`X`,`Y`), `Speed`, `GetNextPosition(Direction, deltaSeconds)` que aplica distancia = velocidad × tiempo.
- [Models/PacMan.cs](Models/PacMan.cs): extiende `GameEntity`; maneja `CurrentDirection`, `NextDirection` y helpers para alineación a grilla.
- [Models/Ghost.cs](Models/Ghost.cs): lógica de comportamiento de los fantasmas; expone estado (enJaula, modo, target) y `ComputeNextMove(map, pacMan)`.
- [Models/GameMap.cs](Models/GameMap.cs): matriz del laberinto, `GetCell`, `SetCell`, `CanMoveToPosition`, `GetAllCells()`, `CountRemainingDots()`.
- [Models/ScoreEntry.cs](Models/ScoreEntry.cs): modelo para serializar puntuaciones.

3. ViewModels — responsabilidades y métodos clave
------------------------------------------------
- [ViewModels/GameViewModel.cs](ViewModels/GameViewModel.cs): controlador central. Contiene:
  - `_gameTimer` (DispatcherTimer) que ejecuta el game loop (~60 FPS).
  - `GameLoop(...)` calcula `deltaSeconds` y llama a `UpdatePacMan`, `UpdateGhosts`, `CheckCollisions`, `CheckWinCondition`.
  - `GameOver()` y `CheckWinCondition()` guardan puntaje mediante `ScoreService` y muestran `ScoreInputDialog` cuando corresponde.
  - Integración con `SoundService` y `GameEventNotifier`.
- [ViewModels/MenuViewModel.cs](ViewModels/MenuViewModel.cs): navegación y `ToggleMuteCommand`.
- [ViewModels/ScoreBoardViewModel.cs](ViewModels/ScoreBoardViewModel.cs): carga asíncrona de puntuaciones y expone `TopScores`.
- [ViewModels/MainWindowViewModel.cs](ViewModels/MainWindowViewModel.cs): navegación global usando `Action<string>` delegado.

4. Views — render y entrada
--------------------------
- [Views/GameView.axaml](Views/GameView.axaml) + [Views/GameView.axaml.cs](Views/GameView.axaml.cs): contiene `Canvas` (`GameCanvas`).
  - `DrawStaticMap()` dibuja paredes y dots una vez.
  - `CreateDynamicEntities()` crea `Image`/`Rectangle` para Pac‑Man y fantasmas.
  - `UpdateEntityPositions()` posiciona controles con `Canvas.SetLeft/SetTop` usando valores del ViewModel.
  - `OnKeyDown()` convierte teclas (WASD/flechas) a `Direction` y llama `HandleKeyDown` en el ViewModel.

5. Implementación técnica — decisiones y prácticas
-------------------------------------------------

Arquitectura concurrente y asincrónica
- Sprite loading: `Task.Run(...)` para cargar imágenes en background. La vista espera con `WaitForSpritesAsync(timeout)` antes de crear entidades (fix del race condition).
- Game loop y render: dos `DispatcherTimer` en el hilo UI: `_gameTimer` (lógica) y `_renderTimer` (render). Mantener la actualización de UI en Dispatcher evita la necesidad de locks para la mayoría de las operaciones visuales.

Tasks / Locks
- Se usan `Task.Run` y `async/await` para I/O y operaciones pesadas. No hay uso extensivo de `lock`/`Mutex`; la sincronización se maneja evitando compartir estado mutable entre hilos y ejecutando la lógica de UI en el hilo del Dispatcher.

Observer pattern (manual)
- Implementado en `Models/IGameEventObserver.cs` y `Models/GameEventNotifier.cs` (commit `10c2a56`). `GameLogger` se suscribe y escribe logs en archivo.

Data binding (Avalonia + CommunityToolkit)
- ViewModels usan `ObservableObject`/`ViewModelBase` y `[ObservableProperty]`. XAML enlaza a propiedades (`Score`, `Lives`, `ShowScoreInputDialog`) y las actualizaciones fluyen automáticamente a la vista.

Delegados y eventos
- Navegación: `Action<string>` para cambiar pantallas (delegado pasado desde `MainWindowViewModel`).
- Eventos: se usan `PropertyChanged`, `Loaded`, `Unloaded`, `KeyDown`, `DispatcherTimer.Tick` y eventos personalizados como `DotEaten`, `LivesChanged`.

LINQ
- `ScoreService` y `ScoreBoardViewModel` usan `OrderByDescending(...).Take(n)` para Top lists. `GameMap` y utilidades usan LINQ para consultas sobre celdas.

Streams y E/S asíncrona
- `ScoreService` usa `StreamReader`/`StreamWriter` asíncronos con manejo de excepciones específicas (`FileNotFoundException`, `IOException`, `JsonException`) (commit `ce8d145`). Los datos se guardan en JSON en `%APPDATA%/CapstoneAvaloniaPacMan/scores.json`.

Sound service
- `SoundService` utiliza `NetCoreAudio` y `Player` por tipo de sonido; `PlaySoundAsync(player, file)` realiza reproducción asíncrona y los métodos públicos usan `_ = PlaySoundAsync(...)` para fire‑and‑forget.

6. Final Stage — detalles para exponer
-------------------------------------

1) Algoritmos de fantasmas
- Implementado en [Models/Ghost.cs](Models/Ghost.cs) y actualizado desde el loop en [ViewModels/GameViewModel.cs](ViewModels/GameViewModel.cs).
- Estrategia por defecto: persecución hacia Pac‑Man. Cada fantasma calcula un `targetTile` (posición objetivo) y `ComputeNextMove` elige la dirección válida que minimiza distancia hacia ese target respetando el mapa.
- Salida de la jaula: temporizador por fantasma o contador global; cada fantasma sale después de 10s (configurable en `GameConstants`).

2) Sistema de vidas y Cherry
- Cherry spawn dinámico implementado en `GameViewModel` (commits `0eae174`, `0d56b24`): se escoge una celda válida (excluye casa de fantasmas) y aparece cuando se cumple condición de puntuación o probabilidad.
- Al comerla: `Score += CherryScore` (ej. +200) y `Lives++` hasta límite (p.ej. 2 vidas extra). Se reproduce sonido y se elimina la fruta.

3) Score Board persistente (Top‑5)
- Implementado en `Services/ScoreService.cs`, `Views/ScoreBoardView.axaml` y `Views/ScoreInputDialog.axaml`.
- Flujo: al terminar, `GameViewModel` carga scores (`LoadScoresAsync()`), verifica si el score califica; si sí, muestra `ScoreInputDialog` para nombre; luego `SaveScoresAsync()` guarda `OrderByDescending(...).Take(5)`.
- Manejo de errores y logging añadido para evitar bloqueos en la navegación post‑GameOver.

Diagrama de interacción (resumen)

```mermaid
flowchart LR
  Menu["MenuView"] --> Game["GameView (Canvas)"]
  Game --> ScoreDialog["ScoreInputDialog"]
  Game -->|events| SoundService["SoundService"]
  Game -->|save| ScoreService["ScoreService (JSON)"]
  Game -->|notify| Notifier["GameEventNotifier -> GameLogger"]
```

7. Cómo ejecutar
-----------------
Requisitos: .NET 10 SDK.

```bash
dotnet restore
dotnet build
dotnet run --project CapstoneAvaloniaPacMan.csproj
```

Notas para la presentación
-------------------------
- Script breve: abrir menú → Start Game → controles (WASD/flechas) → comer dots → mostrar cherry → forzar muerte → mostrar dialogo Top‑5.
- Logs de interés: `[SpriteLoader]`, `[GameViewModel] Game Over`, `[CreateDynamicEntities] Ghost created`.

Referencias rápidas (abrir durante la defensa)
- [Views/GameView.axaml.cs](Views/GameView.axaml.cs)
- [ViewModels/GameViewModel.cs](ViewModels/GameViewModel.cs)
- [Models/Ghost.cs](Models/Ghost.cs)
- [Services/ScoreService.cs](Services/ScoreService.cs)
- [Services/SoundService.cs](Services/SoundService.cs)

Fin del README.
