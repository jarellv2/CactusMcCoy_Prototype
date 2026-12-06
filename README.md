# INFR 3110U - Game Engine Design & Implementation: Final Project

**Project Title:** Cactus McCoy Prototype  
**Engine:** Unity 6 (2D Built-In Render Pipeline) & Visual Studio 2022 (C++ x64 Native DLL)  
**Repository:** https://github.com/jarellv2/CactusMcCoy_Prototype  
**Video Report:** https://youtu.be/RA74nvqvw9M

**Video report malfunction required READme update**

**Video Malfunction : https://youtu.be/4EGsvGGwUe8

**Look at readme history**
---

## 1. Group Formation & Contributions
- **Name:** Jarell Igene (Student ID: 100980195)
- **Role:** Lead Engine Programmer, Systems Architect, & Level Designer
- **Contribution Percentage:** 100%
- **Declaration:** I, Jarell Igene, confirm that I completed 100% of the code implementation, native C++ DLL integration, design pattern architecture, performance profiling, Unity scene design, and documentation for this final project submission.

### Interactive Media Scenario
This project is a 2D side scrolling action platformer prototype, designed as a combat and movement tester for modular game engine architecture. The player navigates platforms and a ramp, avoids a death pit, fights patrolling/chasing enemies using single or 3 burst fire (damage calculated with a native C++ DLL), collects a gold key, and reaches the locked exit door to complete the level.

**Controls:**
- **A / D (or Arrow Keys):** Move Left / Right
- **W / Space:** Jump
- **J / Left Click:** Shoot
- **Q:** Toggle Single / Burst Fire Mode (C++ DLL Damage Scaling)
- **Z:** Undo Last Command (Jump or Fire Mode Switch)
- **P:** Toggle Object Pooling (Optimized) vs. Instantiate/Destroy (Unoptimized)
- **T:** Run 500 Bullet Stress Test Benchmark

---

## 2. Game Design Pattern Improvements (From Assignment 1)

| System / Script | Assignment 1 Implementation | Final Project Improvement | Why It Was Made |
| :--- | :--- | :--- | :--- |
| **Native C++ Plugin (`MyPlugin.cs`)** | Imported `GetDamage`/`SetDamage` which silently failed inside a `try/catch` and fell back to a hardcoded `25`. | Updated `[DllImport("CactusPlugin")]` to bind directly to the exported `CalculateWeaponDamage(int, int)` function with live `[C++ DLL]` verification on the HUD. | Ensures native C++ cross-language marshaling actually executes at runtime when toggling fire modes (`25` vs `50` damage). |
| **Command Pattern (`PlayerController.cs`)** | Basic `ICommand` with `Execute(PlayerController)` only there's no history or rollback. | Upgraded to abstract `Command` with `Execute()` and `Undo()`, paired with a dedicated `CommandInvoker` history `Stack<Command>` bound to `[Z]`. | Decouples input invocation from execution while enabling undo/rollback of jumps and fire-mode switches. |
| **Singleton (`GameManager.cs`)** | Monolithic manager storing session state AND rendering the entire `OnGUI()` HUD directly every frame. | Converted `GameManager` into an Observer `Subject` and moved all HUD rendering out into `HUDController`. | Eliminates coupling between core game rules and UI. |
| **Factory (`ProjectileFactory.cs`)** | Called raw `Instantiate(bulletPrefab)` on every shot and `Destroy(b, 2f)` on timeout/impact. | Upgraded into a pooled Factory backed by `UnityEngine.Pool.ObjectPool<Bullet>` with runtime profiling hooks. | Prevents repetitive heap allocations and Garbage Collector spikes during burst combat. |

*(repository has screenshots for before and after visual evidence of the HUD, Enemy AI, and Unity Profiler comparisons.)*

---

## 3. Optimization Design Patterns (Object Pool & Dirty Flag)

### Object Pooling (`ProjectileFactory.cs` & `Bullet.cs`)
- **How It Was Implemented:** `ProjectileFactory` integrates Unity's `UnityEngine.Pool.ObjectPool<Bullet>` (`IObjectPool<Bullet>`) using the four lifecycle callbacks: `CreatedPooledItem`, `OnTakeFromPool`, `OnReturnedToPool`, and `OnDestroyPoolObject`. At startup (`Awake`), `PrewarmPool(500)` pre-allocates 500 bullets into an inactive container. When firing, `Pool.Get()` activates and initializes a bullet; when its `SelfDestruct()` timer expires or it hits an enemy, `Bullet.ReturnToPool()` calls `Pool.Release(this)` and resets its state in `OnDisable()`.
- **Why & Benefit:** In a side-scrolling shooter with 3-round burst fire, calling `Instantiate()` and `Destroy()` constantly fragments memory and triggers Garbage Collection frame hitches. Pre-allocating and recycling bullets keeps runtime allocations near zero and stabilizes frame pacing.

### Dirty Flag (`HUDController.cs`)
- **How It Was Implemented:** `HUDController` maintains a boolean `_isDirty` flag and cached HUD strings (`_cachedHealthLabel`, `_cachedWeaponLabel`, `_cachedModeLabel`, `_cachedKeyLabel`). `SetDirty()` is only triggered when `Notify(Subject)` receives an update from `GameManager`. Inside `Update()`, strings are only rebuilt when `_isDirty == true`, then cleared back to `false`.
- **Why & Benefit:** Prevents the hud from rebuilding new strings in `Update()`/`OnGUI()` when player stats haven't changed.

```mermaid
flowchart TD
    A["Player Fires or Stress Test [T]"] --> B["ProjectileFactory.CreateBullet()"]
    B --> C{"useObjectPooling?"}
    C -- "Yes (Optimized)" --> D["Pool.Get() -> OnTakeFromPool()"]
    D --> E["SetActive(true) & Bullet.Initialize()"]
    E --> F["Bullet Travels"]
    F --> G{"Hit Enemy or Lifetime <= 0?"}
    G -- "Yes" --> H["Bullet.ReturnToPool() -> Pool.Release()"]
    H --> I["OnReturnedToPool() -> SetActive(false) & ResetBullet()"]
    I --> J["Ready for Reuse in Pool"]
    C -- "No (Unoptimized)" --> K["Instantiate(bulletPrefab)"]
    K --> L["Bullet Travels -> Destroy(gameObject)"]
```

---

## 4. Observer & State Patterns

### Observer Pattern (`Subject.cs`, `Observer.cs`, `GameManager.cs`, `HUDController.cs`, `AchievementObserver.cs`)
- **How It Was Implemented:** uses a one to many Subject/Observer architecture. Abstract `Subject` maintains an `ArrayList` of observers with `Attach()`, `Detach()`, and `NotifyObservers()`. `GameManager` inherits from `Subject`, attaches two independent `Observer` components (`HUDController` and `AchievementObserver`) in `OnEnable()`, and detaches them in `OnDisable()` to prevent memory leaks. Whenever health, weapon mode, kills, key status, or win/loss state changes, `GameManager` calls `NotifyObservers()`.
- **Why & Benefit:** `GameManager` never directly calls UI or achievement methods, instead it simply announces that game state changed. Both `HUDController` (updating HUD + low health warning + event log) and `AchievementObserver` (unlocking *First Blood*, *Key Master*, and *Stage Clear*) react independently, making it easy to add audio or VFX observers later without modifying `GameManager`.

```mermaid
classDiagram
    class Subject {
        <<abstract>>
        -ArrayList _observers
        #Attach(Observer)
        #Detach(Observer)
        #NotifyObservers()
    }
    class Observer {
        <<abstract>>
        +Notify(Subject)*
    }
    class GameManager {
        +CurrentHealth : int
        +WeaponDamage : int
        +HasKey : bool
        +EnemiesDefeated : int
        +TakeDamage(int)
        +CollectKey()
        +CompleteLevel()
    }
    class HUDController {
        -bool _isDirty
        +Notify(Subject)
        -SetDirty()
        -OnGUI()
    }
    class AchievementObserver {
        -string _latestAchievement
        +Notify(Subject)
        -OnGUI()
    }

    Subject <|-- GameManager
    Observer <|-- HUDController
    Observer <|-- AchievementObserver
    Subject o-- Observer : notifies
```

### State Pattern (`EnemyPatrol.cs`, `EnemyPatrolState.cs`, `EnemyChaseState.cs`, `EnemyDeadState.cs`)
- **How It Was Implemented:** Enemies use an `IEnemyState` interface (`Handle(EnemyPatrol)`) managed by an `EnemyStateContext` (`CurrentState`, `Transition(IEnemyState)`). Each behavior (`EnemyPatrolState`, `EnemyChaseState`, `EnemyDeadState`) is encapsulated in its own `MonoBehaviour` state class attached in `Start()`. `EnemyPatrol.CanDetectPlayer()` checks both horizontal range and vertical platform height (`maxVerticalDetect`) so enemies only chase players on the same platform without clipping through walls.
- **Why & Benefit:** Eliminates messy `if/else` or `switch` blocks in `EnemyPatrol.Update()`. Each state has its own movement and color tint (default color in `Patrol`, red tint in `Chase`, deactivation + kill notification in `Dead`), making new states (Attack or Stunned) easy to add.

```mermaid
stateDiagram-v2
    [*] --> EnemyPatrolState : Start()
    EnemyPatrolState --> EnemyChaseState : Player on same level & within chaseRange
    EnemyChaseState --> EnemyPatrolState : Player leaves loseRange or platform
    EnemyPatrolState --> EnemyDeadState : Health <= 0
    EnemyChaseState --> EnemyDeadState : Health <= 0
    EnemyDeadState --> [*] : NotifyEnemyDefeated() & SetActive(false)
```

---

## 5. Performance Profiling

### Methodology (`ProjectileFactory.RunStressTest()`)
To measure the exact impact of Object Pooling, `ProjectileFactory` makes a toggle (`[P]`) between **Unoptimized (`Instantiate`/`Destroy`)** and **Optimized (`ObjectPool<Bullet>`)**, plus a stress test trigger (`[T]`) that spawns **500 bullets** in a single frame. Both paths are wrapped in `UnityEngine.Profiling.Profiler.BeginSample()` / `EndSample()` markers alongside `System.Diagnostics.Stopwatch` and `GC.GetTotalMemory()` measurements for live Unity Profiler inspection.

```mermaid
flowchart TD
    A["Open Unity Profiler (CPU + Memory)"] --> B["Press [P] to Select Spawn Mode"]
    B --> C["Press [T] -> RunStressTest(500 Bullets)"]
    C --> D["Start Stopwatch & Profiler.BeginSample()"]
    D --> E{"Mode?"}
    E -- "Unoptimized" --> F["500x Instantiate() -> Later 500x Destroy()"]
    E -- "Object Pool" --> G["500x Pool.Get() -> Later 500x Pool.Release()"]
    F --> H["Profiler.EndSample() & Record Frame ms / GC"]
    G --> H
    H --> I["Compare CPU Frame Spikes in Unity Profiler"]
```

### Benchmark Results (500-Bullet Single-Frame Stress Test)

| Metric | Unoptimized (`Instantiate` / `Destroy`) | Optimized (`UnityEngine.Pool.ObjectPool`) | Improvement |
| :--- | :--- | :--- | :--- |
| **Steady State Spawn Time (`Stopwatch`)** | **25.88 ms** | **7.85 ms** | **3.3x faster** |
| **Peak Unoptimized Spike (Cold/GC)** | **240.44 ms** | **7.85 ms** | **30x faster** |
| **60 FPS Frame Budget (`16.67 ms`)** | Exceeds budget (drops below 40 FPS) | Stays within budget (> 60 FPS) | Stops combat stutter |
| **Object Lifecycle** | Allocates & destroys 500 GameObjects | Recycles 500 prewarmed instances (`SetActive`) | No repeated object creation/destruction |

*(In game Profiler captures and live demonstration are included in the repository and video report.)*

---

## 6. References & Third-Party Acknowledgments
- Baron, D. (2021). *Game Development Patterns with Unity 2021* (2nd ed.). Packt Publishing. https://github.com/PacktPublishing/Game-Development-Patterns-with-Unity-2021-Second-Edition (Observer, State, and Object Pool Unity architectural structures adapted for this prototype).
- Nystrom, R. (2014). *Game Programming Patterns*. Genever Benning. https://gameprogrammingpatterns.com/ (Command, Observer, State, and Dirty Flag design theory).
- Refactoring.Guru. (2026). *Behavioral Design Patterns: Command, Observer, State*. https://refactoring.guru/design-patterns
- Unity Technologies. (2026). *Unity Documentation: Native Plug-ins, UnityEngine.Pool.ObjectPool<T>, and Unity Profiler*. https://docs.unity3d.com/
- Vine, M. (2026). *INFR 3110U Lectures 03, 06, 08, 09, & 11*. Ontario Tech University.
