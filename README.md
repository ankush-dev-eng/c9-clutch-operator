# Cloud9 Clutch Operator — 60s Tactical Call Booth Game
> **Cloud9 x JetBrains: Sky's The Limit Hackathon 2026 Submission**  
> *Category 3: Event Mini Game | Built with JetBrains Rider, .NET 10, Godot C#, and WebGL*

[![JetBrains Rider](https://img.shields.io/badge/Engineered_With-JetBrains_Rider-red.svg?style=flat&logo=jetbrains)](https://www.jetbrains.com/rider/)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4.svg?style=flat&logo=dotnet)](https://dotnet.microsoft.com)
[![React 18](https://img.shields.io/badge/React-18.3.1-61DAFB.svg?style=flat&logo=react&logoColor=black)](https://react.dev)
[![Vite 6](https://img.shields.io/badge/Vite-6.4.6-646CFF.svg?style=flat&logo=vite)](https://vitejs.dev)
[![TailwindCSS](https://img.shields.io/badge/TailwindCSS-3.4.17-38B2AC.svg?style=flat&logo=tailwind-css)](https://tailwindcss.com)
[![Tests Passing](https://img.shields.io/badge/Tests-12%2F12%20Passed-emerald.svg)](tests/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

---

## 1. Executive Summary & Booth Game Concept

At esports events and fan expos (such as VCT Masters, LCS Finals, and PAX), convention attendees have mere minutes between stage games to visit team booths. Traditional long-form games create long queues and spectator disinterest.

**Cloud9 Clutch Operator** solves this by delivering an adrenaline-packed **60-second clutch gauntlet** designed specifically for a Cloud9 booth:
1. **60-Second Stage Countdown**: Fast-paced, high-pressure tournament loop where every second counts.
2. **Escalating 5-Round Clutch Gauntlet**:
   - **Round 1 (Tactical IGL Read)**: Mini-map radar audio ping analysis (A-Main vs Mid-Arch pincer call).
   - **Round 2 (Aim Reflex Flick)**: Micro-target flick reaction on a 144Hz canvas viewport measuring response time in milliseconds.
   - **Round 3 (Utility Trajectory)**: Post-plant corridor suppression lineup.
   - **Round 4 (1v2 Match Point Clutch)**: Split-second target prioritization to isolate a site defuser.
   - **Round 5 (Quantum Core Buzzer Defusal)**: Heart-pounding 5.0-second hold defusal under a 6.8s critical detonation clock.
3. **Spectator & Kiosk Ready**:
   - 1-click **Booth Kiosk Mode** scaling typography and telemetry for 10-foot spectator monitors.
   - Persistent **Top 10 Booth High Score Leaderboard** with player tags and staff reset controls.
   - Post-game official **Cloud9 Rank Certificate** (`S+ Stage MVP`, `S Pro Starter`, `A Contender`, `B Diamond`, `C Rookie`).
4. **100% Riot Developer Policy Compliant**:
   - Original tactical operators (*Zephyr*, *Vanguard*, *Shadowstep*, *Aegis*, *Volt*).
   - Original maps (*Apex Citadel*, *Neon Rift*, *Skyline Spire*, *Abyssal Basin*).
   - Procedural Web Audio API sound synthesis (zero ripped audio assets).

---

## 2. System Architecture

```mermaid
graph TD
    subgraph Solution["JetBrains Rider Solution (.sln)"]
        Core["C9ClutchOperator.Core (.NET 10 / net8.0)"]
        Tests["C9ClutchOperator.Tests (xUnit Test Suite)"]
        Godot["C9ClutchOperator.Godot (Godot 4.x C#)"]
    end

    subgraph WebClient["WebGL 60s Booth Client (src/C9ClutchOperator.Web)"]
        HUD["HUDHeader (60s Timer, Multiplier, Hype Bar)"]
        Radar["TacticalRadarCanvas (144Hz WebGL/2D Sweep & Flick Target)"]
        Controls["ActionControlPad (Keys 1-4 Tactical Callouts)"]
        Defusal["ClutchDefusalModal (Hold-to-Defuse Pulse)"]
        Report["PostGameReport (Certificate & Rank Badge)"]
        Audio["SoundSystem (Procedural Web Audio API)"]
    end

    Core --> Tests
    Core --> Godot
    Core -. "Domain Model Parity" .-> WebClient
    WebClient --> HUD
    WebClient --> Radar
    WebClient --> Controls
    WebClient --> Defusal
    WebClient --> Report
    WebClient --> Audio
```

---

## 3. Technology Stack

| Layer | Technologies | Role |
| :--- | :--- | :--- |
| **IDE & Tooling** | JetBrains Rider 2026 | Solution authoring, C# profiling, test runners, inspection profiles |
| **Domain Logic** | C# .NET 10, Class Library | Scoring engine, streak multipliers, GRID telemetry parser |
| **Test Suite** | xUnit 2.9, .NET VSTest | 12 automated unit tests verifying scoring, streaks, and ranks |
| **Desktop Engine**| Godot 4.3 C# (.NET) | Cross-platform desktop/booth build using native C# scripts |
| **WebGL Client** | React 18, Vite 6, TailwindCSS 3.4 | 144Hz zero-install web application for booth kiosks and laptops |
| **Audio Engine** | HTML5 Web Audio API | Zero-dependency procedural synthesis (clicks, cracks, sirens, crowd) |
| **Icons & FX** | Lucide React, Canvas-Confetti | Tournament UI icons and victory stage celebrations |

---

## 4. JetBrains Rider Developer Experience

This project was developed with **JetBrains Rider**:
- **Solution Architecture (`C9ClutchOperator.sln`)**: Multi-project solution binding `Core`, `Tests`, and `Godot` C# projects.
- **Rider Unit Test Runner**: Integrated test explorer executing 12 xUnit tests in under 3 seconds.
- **Run Configurations (`.idea/runConfigurations/`)**:
  - `Run All C# Tests`: 1-click test execution inside Rider.
  - `Launch WebGL Booth Game`: 1-click npm/Vite web game dev server launcher.
- **EditorConfig (`.editorconfig`)**: Enforced team C# coding standards, nullability, and formatting.

---

## 5. Quickstart Guide

### Option A: Launch the WebGL Booth Game (Instant Play)

```bash
cd src/C9ClutchOperator.Web
npm install
npm run dev
```
Open your browser to: `http://localhost:5174`.

### Option B: Build & Test via JetBrains Rider / .NET CLI

```bash
# Run all automated tests
dotnet test tests/C9ClutchOperator.Tests/C9ClutchOperator.Tests.csproj

# Build entire solution
dotnet build C9ClutchOperator.sln
```

### Option C: Production Web Build

```bash
cd src/C9ClutchOperator.Web
npm run build
```
Generates production-optimized standalone assets in `src/C9ClutchOperator.Web/dist/`.

---

## 6. Test Suite Results

```text
Passed!  - Failed:     0, Passed:    12, Skipped:     0, Total:    12, Duration: 263 ms - C9ClutchOperator.Tests.dll (net10.0)

✓ ScoringEngineTests.EvaluateAction_WhenOptimalAndFast_AwardsFullPointsAndSpeedBonus
✓ ScoringEngineTests.EvaluateAction_WhenSuboptimal_ResetsStreakAndGivesMinimalPoints
✓ ScoringEngineTests.CalculateNextMultiplier_BehavesAccordingToStreak (7 cases)
✓ ScoringEngineTests.FinalizeSession_CalculatesCorrectAccuracyAndSPlusRank
✓ ScenarioFactoryTests.CreateStandardBoothRounds_ReturnsFiveEscalatingRounds
✓ ScenarioFactoryTests.ParseFromGridTelemetry_GeneratesValidScenario
✓ LeaderboardTests.LeaderboardManager_SortsEntriesByScoreAndAccuracy
```

---

## 7. License & Compliance Notice

- Developed for the **Cloud9 x JetBrains: Sky's The Limit Hackathon 2026** (Category 3).
- Licensed under the [MIT License](LICENSE).
- All names, artwork, soundscapes, and gameplay mechanics are 100% original and compliant with [Riot Games' applicable developer policies](https://developer.riotgames.com/policies/general).
