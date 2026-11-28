# Cloud9 Clutch Operator — Design Decisions Record (DDR)
> **Cloud9 x JetBrains: Sky's The Limit Hackathon 2026**  
> *Category 3: Event Mini Game (60-Second Clutch Reaction & Tactical Call Booth Challenge)*

---

## 1. Product Purpose & Operator Archetype

### Product Purpose
Cloud9 Clutch Operator is a high-tempo, spectator-friendly 60-second esports mini-game engineered specifically for exhibition booths and live events (e.g. PAX, DreamHack, VCT Masters, and LCS Finals). It bridges tactical In-Game Leader (IGL) decision-making with micro-reflex aim reaction challenges and high-tension buzzer-beater defusals.

### Target Operator Archetypes
1. **The Booth Attendee (Casual Fan)**:
   - Walk-up physical interaction with immediate zero-learning-curve controls (Keys 1–4, mouse click, hold SPACE).
   - High visual clarity on 10-foot spectator displays (Kiosk Mode).
   - Instant reward: Shareable Cloud9 Rank Certificate (`S+`, `S`, `A`, `B`, `C`) and local leaderboard submission.
2. **The Hardcore Tactical Gamer**:
   - Analyzes real-time mini-map radar telemetry derived from tournament match scenarios.
   - Competes for sub-220ms flick reaction benchmarks and 3.0x "CLUTCH GOD" combo multipliers.
3. **The Cloud9 Booth Attendant / Event Organizer**:
   - 1-Click "Next Contender" instant reset for handling continuous queues.
   - Built-in staff drawer to review and reset daily high score leaderboards with zero external server dependencies.

---

## 2. Core Design Tokens & Visual Architecture

| Token Category | Token Name | Value | Purpose |
| :--- | :--- | :--- | :--- |
| **Primary Brand** | `c9-blue` | `#00A3E0` | Authentic Cloud9 primary blue; key borders, focal action buttons. |
| **Deep Surface** | `c9-dark` | `#050B14` | Tactical tournament stage backdrop; prevents eye strain in dark booth environments. |
| **Elevated Surface**| `c9-navy` | `#0A1128` | Elevated panel backgrounds with subtle frosted glass blur (`backdrop-blur-xl`). |
| **Cyber Accent** | `c9-cyan` | `#00F0FF` | Active radar sweep beam, optimal choice highlights, speed bonus indicators. |
| **Tactical Gold** | `c9-amber` | `#FFB800` | Warning phase timer ($T \le 25\text{s}$), top leaderboard medal badges. |
| **Emergency Red** | `c9-crimson` | `#FF3366` | Hostile blips, buzzer-beater defusal countdown ($T \le 10\text{s}$), high risk tags. |
| **Typography Body**| `font-sans` | `Inter, -apple-system` | Crisp editorial readability for tactical intel and callout descriptions. |
| **Typography Data**| `font-mono` | `JetBrains Mono` | Tournament telemetry, countdown clock, reaction times (ms), and HUD scores. |

---

## 3. Anti-Slop Craft Gate Compliance

In strict adherence to Antigravity's craft standards:
- **Zero AI Tells**:
  - No purple/indigo gradient text fills or backgrounds.
  - No decorative floating blurred gradient blobs.
  - No generic three-card unselected hero cliches.
  - No arbitrary uppercase tracked labels without semantic hierarchy.
  - No decorative sequence numbers (01/02/03) used for purely visual flair.
- **Quiet Chrome with One Dominant Focal Point**:
  - The UI maintains a dark, disciplined esports tournament HUD.
  - The dominant visual focus is strictly the **Interactive Tactical Radar Canvas (144Hz WebGL/2D)** displaying concentric distance rings, dynamic sweep beam, and real-time blip telemetry.

---

## 4. Riot Games Developer Policy Compliance

The hackathon guidelines explicitly mandate:
> *"If your game draws inspiration from a Riot Games title, it must use original names, artwork, assets and presentation rather than recreating Riot content, and must comply with Riot Games' applicable developer policies."*

### Compliance Verification Table

| Category | Recreated Riot Content (Prohibited) | Cloud9 Clutch Operator Implementation (Compliant) | Compliance Status |
| :--- | :--- | :--- | :--- |
| **Operator Names** | Jett, Sova, Viper, Cypher, Omen | **Zephyr, Vanguard, Shadowstep, Aegis, Volt** | **100% Original** |
| **Map Names** | Ascent, Bind, Haven, Split | **Apex Citadel, Neon Rift, Skyline Spire, Abyssal Basin** | **100% Original** |
| **Game Objectives** | Spike Defusal | **Quantum Core Stabilization / Disarm Pulse** | **100% Original** |
| **Audio Assets** | Extracted `.wem`/`.wav` Riot audio | **Procedural Web Audio API sound synthesis** (zero external files) | **100% Original** |
| **Artwork & Models**| Stolen 3D agent meshes or HUD icons | **Canvas-rendered 2.5D procedural radar geometry and vectors** | **100% Original** |
| **Policies** | Commercialization without approval | Strictly free exhibition booth mini-game compliant with Riot policies | **Compliant** |

---

## 5. Technology Stack & Dual Engine Architecture

```mermaid
graph TD
    subgraph Solution["JetBrains Rider Solution (.sln)"]
        Core["C9ClutchOperator.Core (.NET 10 / net8.0)"]
        Tests["C9ClutchOperator.Tests (xUnit Test Suite)"]
        Godot["C9ClutchOperator.Godot (Godot 4.x C#)"]
    end

    subgraph Web["WebGL / HTML5 Interactive Booth Client"]
        Vite["Vite 6 + React 18 Engine"]
        Canvas["144Hz TacticalRadarCanvas (Aim & Radar)"]
        Audio["Procedural Web Audio API Engine"]
        Leaderboard["Local Booth Leaderboard Storage"]
    end

    Core --> Tests
    Core --> Godot
    Core -. "Domain Logic Parity" .-> Vite
    Vite --> Canvas
    Vite --> Audio
    Vite --> Leaderboard
```

### 1. C# Core Domain (`C9ClutchOperator.Core`)
- Built for **JetBrains Rider** targeting modern .NET.
- Implements:
  - `ClutchScoringEngine`: Sub-millisecond reaction rating, streak multipliers ($1.0\times \to 3.0\times$), rank classification (`S+`, `S`, `A`, `B`, `C`).
  - `ScenarioFactory`: 5 escalating booth rounds + GRID match telemetry JSON parser.
  - `BoothLeaderboardManager`: In-memory ranking and persistent storage for convention booths.
- **12/12 xUnit unit tests** passing with 100% success rate.

### 2. High-Performance WebGL Booth Client (`C9ClutchOperator.Web`)
- 60-second real-time countdown loop with 100ms tick updates.
- 60–144 FPS responsive HTML5 Canvas rendering dynamic radar sweeps and interactive aim targets.
- Zero-dependency procedural audio synthesis using native Web Audio API oscillators and noise buffers.
- Kiosk Mode for 10-foot spectator monitors.

### 3. Godot C# Engine Scaffold (`godot/`)
- Native desktop / console engine alternative using C# scripts (`ClutchGameManager.cs`, `TacticalRadarView.cs`).
- Easily opened and debugged directly in JetBrains Rider with the Godot plugin.
