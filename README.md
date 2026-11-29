# Cloud9 Clutch Operator — 60s Tactical Clutch Reaction Booth Game
> **Cloud9 x JetBrains: Sky's The Limit Hackathon 2026 Submission**  
> *Category 3: Event Mini Game | Engineered with JetBrains Rider 2026, .NET 10, Unity 6 LTS (URP DX12)*

[![JetBrains Rider](https://img.shields.io/badge/Engineered_With-JetBrains_Rider-red.svg?style=flat&logo=jetbrains)](https://www.jetbrains.com/rider/)
[![Unity 6 LTS](https://img.shields.io/badge/Unity_6_LTS-6000.6.11f1-black.svg?style=flat&logo=unity)](https://unity.com)
[![.NET 10](https://img.shields.io/badge/.NET-10.0_%7C_netstandard2.1-512BD4.svg?style=flat&logo=dotnet)](https://dotnet.microsoft.com)
[![Tests Passing](https://img.shields.io/badge/Tests-22%2F22%20Passed-emerald.svg)](tests/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

---

## 1. Executive Summary & Booth Game Concept

At major esports conventions and fan expos (such as VCT Masters, LCS Finals, and PAX), attendees have mere minutes between arena matches to visit partner booths. Traditional long-form games create queue bottlenecks and lose spectator engagement.

**Cloud9 Clutch Operator** solves this by delivering an authentic, high-stakes **60-second clutch booth gauntlet** engineered for maximum spectator hype and high booth throughput:

1. **60-Second 3-Phase Match Loop**:
   - **Phase 1: Reflex Flicks (0s – 25s)**: Fast-twitch target acquisition measuring sub-millisecond reaction times, mouse trajectory linearity, and Fitts's Law throughput against flying threat drones with dynamic streak multipliers (up to 3.0x).
   - **Phase 2: Tactical IGL Calls (25s – 40s)**: Rapid macro decision-making under a 4.0-second shrinking fuse bar. 3 spatially mapped calls (Rotate / Hold / Push) testing high-pressure tactical composure.
   - **Phase 3: Clutch Core Defusal (40s – 60s)**: High-tension hold-to-defuse buzzer-beater (`Space` / `RMB`) with accelerating heartbeat audio, 10s warning siren, and hostile peeker duels.
2. **Aim DNA Scorecard & Booth Leaderboard**:
   - Instant post-match **Aim DNA Profile** with verified rank classification (`S+ Stage MVP`, `S Pro Starter`, `A Contender`, `B Diamond Anchor`, `C Recruit`).
   - **Best-Flick Telemetry Visualizer**: Plots the player's actual mouse trajectory coordinates against the ideal vector, displaying sub-millisecond latency, linearity percentage, and bits-per-second throughput.
   - **5-Axis Competency Radar**: Evaluates Speed, Precision, Consistency, Composure, and Tactical Macro.
   - **Atomic Persistent Top 5 Booth Leaderboard** with 14-second idle kiosk auto-reset.
3. **100% Policy Compliant & Permissive Assets**:
   - Zero copyrighted or Riot-trademarked assets (original lore: *Quantum Core, Apex Citadel, Zephyr, Vanguard*).
   - CC0 1.0 Universal 3D assets (Kenney Space Kit `craft_speederA`).
   - Procedural audio synthesis (laser discharge, high-pitch hit pings, bass thuds, accelerating defuse heartbeats).

---

## 2. System Architecture

```mermaid
graph TD
    subgraph Solution["JetBrains Rider Solution (C9ClutchOperator.slnx)"]
        Core["C9ClutchOperator.Core (.NET 10 / netstandard2.1)"]
        Tests["C9ClutchOperator.Tests (xUnit 22/22 Passing)"]
        Unity["Unity 6 LTS URP Client (Assets/Scripts)"]
    end

    subgraph CoreEngines["Core Domain Engines"]
        Scoring["ClutchScoringEngine (Streak Multipliers & Ranks)"]
        Reflex["ReflexAnalyticsEngine (Fitts's Law & Linearity)"]
        Leaderboard["BoothLeaderboardManager (Atomic JSON Storage)"]
    end

    subgraph UnityRuntime["Unity 6 LTS Runtime (Assets/Scripts)"]
        Director["ClutchGameDirector (60s State Machine & Kiosk Loop)"]
        Shooter["ClutchRaycastShooter (Raycast, Tracers, Post-FX Spikes)"]
        Camera["FixedClutchCameraController (Trauma-based Shake & 110° Arc)"]
        Drone["TargetDrone (EaseOutBack Pop, Hover Bob, Hit-Stop)"]
        Pulse["BackdropPulse (Streak Multiplier Emissive Pulse)"]
    end

    Core --> Tests
    Core -. "Automated MSBuild DLL Sync" .-> Unity
    Core --> CoreEngines
    Unity --> UnityRuntime
```

---

## 3. Technology Stack

| Layer | Technologies | Role |
| :--- | :--- | :--- |
| **IDE & Tooling** | JetBrains Rider 2026.3 | Solution engineering, C# inspections, xUnit test runner, profiling |
| **Game Engine** | Unity 6 LTS (`6000.6.11f1`) | DirectX 12, Universal Render Pipeline (URP), Post-Processing Volume |
| **Core Domain** | C# .NET 10 & .NET Standard 2.1 | Multi-targeted domain library shared between tests and Unity plugins |
| **Test Suite** | xUnit 2.9, .NET SDK | 22 automated tests covering scoring, Fitts throughput, ranks, and leaderboard |
| **3D Assets** | Kenney Space Kit (CC0) | Optimized modular sci-fi assets (`craft_speederA.fbx`) |
| **Post-Processing** | URP Post-FX Volume | ACES Tonemapping, Bloom, Vignette, Chromatic Aberration punch |
| **Input System** | Unity Input System + Legacy | Resilient dual-input handling with fixed 110° mouse-look turret constraint |

---

## 4. JetBrains Rider Developer Experience

- **Multi-Target Project Structure**: `C9ClutchOperator.Core.csproj` targets `net10.0;netstandard2.1` with custom MSBuild targets automatically deploying compiled DLLs and PDBs directly to `unity/Assets/Plugins/C9ClutchOperator.Core/`.
- **Rider Unit Test Runner**: Executes all 22 domain tests in milliseconds.
- **Modern Solution Format**: Uses Rider's `.slnx` solution format linking domain, tests, and Unity editor projects.

---

## 5. Quickstart Guide

### Running Automated Tests
```bash
dotnet test tests/C9ClutchOperator.Tests/C9ClutchOperator.Tests.csproj --nologo
```

### Building the Solution
```bash
dotnet build C9ClutchOperator.slnx --nologo
```

### Running in Unity
1. Open **Unity Hub** and add the `unity/` folder.
2. Select **Unity 6 LTS (`6000.6.11f1`)**.
3. Open `Assets/Scenes/SampleScene.unity`.
4. (Optional) Run **`Cloud9 > ⚡ Build Complete Booth Arena`** in the menu bar to reconstruct the arena.
5. Set the Game View resolution to **16:9 (1920x1080)** and hit **Play**.

### Running the Standalone Booth Kiosk (with Watchdog)
For event booths (PAX, VCT, LCS), launch the included watchdog supervisor:
```cmd
start_booth_kiosk.bat
```
- **Display**: Forced 1080p borderless windowed (`-popupwindow`) surviving alt-tab popups.
- **Auto-Crash Recovery**: Relaunches the game within 3 seconds if an unexpected crash occurs.
- **Operator Emergency Exit**: Hold `Ctrl + Shift + Q` for 3.0 seconds.
- **Idle Mid-Run Abort**: Aborts back to attract mode after 20 seconds of zero input.
- **Post-Game Reset**: 14-second countdown resets scorecard back to ready state.

---

## 6. Test Suite Results

```text
Passed!  - Failed: 0, Passed: 22, Skipped: 0, Total: 22, Duration: 48 ms - C9ClutchOperator.Tests.dll (net10.0)

✓ ScoringEngineTests.EvaluateAction_WhenOptimalAndFast_AwardsFullPointsAndSpeedBonus
✓ ScoringEngineTests.EvaluateAction_WhenSuboptimal_ResetsStreakAndGivesMinimalPoints
✓ ScoringEngineTests.CalculateNextMultiplier_BehavesAccordingToStreak (6 cases)
✓ ScoringEngineTests.FinalizeSession_CalculatesCorrectAccuracyAndSPlusRank
✓ ScoringEngineTests.RegisterHit_WhenSluggish1040ms_AwardsMinimalPointsAndNeverRanksS
✓ ScoringEngineTests.RegisterHit_WhenLightning180ms_BuildsStreakAndScalesToSRank
✓ ScoringEngineTests.CalculateAvgTime_MatchesFinalizeSessionAverageResponseTimeMs
✓ ReflexAnalyticsEngineTests.ReflexAnalytics_WhenLinearFlick_CalculatesHighLinearityAndThroughput
✓ ReflexAnalyticsEngineTests.ReflexAnalytics_WhenOvershooting_ReportsLowLinearity
✓ ReflexAnalyticsEngineTests.ClassifyTier_MapsCorrectlyAcrossLatencyBuckets (5 cases)
✓ LeaderboardTests.LeaderboardManager_SortsEntriesByScoreAndAccuracy
✓ LeaderboardTests.LeaderboardManager_TracksRankAndDemoLabels
```

---

## 7. License & Compliance Notice

- Developed for the **Cloud9 x JetBrains: Sky's The Limit Hackathon 2026** (Category 3).
- Licensed under the [MIT License](LICENSE).
- All characters, lore, and visual styling are 100% original. 3D models from Kenney (CC0 1.0 Universal).
