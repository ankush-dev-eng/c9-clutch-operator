/**
 * 100% Riot Developer Policy Compliant Tactical Scenarios
 * - Original Operator codenames: Zephyr, Vanguard, Shadowstep, Aegis, Volt
 * - Original Maps: Apex Citadel, Neon Rift, Skyline Spire, Abyssal Basin
 * - Original Objective: Quantum Core
 * - Simulated GRID match telemetry metadata
 */

export const TACTICAL_SCENARIOS = [
  {
    id: "round-1-audio-call",
    roundNumber: 1,
    title: "A-Site Pincer Audio Detection",
    mapName: "Apex Citadel",
    phase: "TACTICAL_CALL",
    phaseLabel: "IGL Radar Read",
    description: "Radar sensors detect heavy footsteps and a suppression charge bounce toward A-Main. Enemy lurker spotted near Mid-Arch 4 seconds ago. Your team has 2 anchors holding A.",
    intelFeed: "GRID SENSORS: 3 Attackers advancing A-Main, 1 Mid-Arch, 1 Unknown. Time to plant: 14s.",
    timeLimitSeconds: 12,
    radarPings: [
      { x: 0.28, y: 0.35, label: "A-Main (x3 Hostiles)", hostile: true },
      { x: 0.48, y: 0.52, label: "Mid-Arch Lurk", hostile: true },
      { x: 0.75, y: 0.72, label: "B-Site (Clear)", hostile: false }
    ],
    actions: [
      {
        id: "call-a-fast-rotate",
        key: "1",
        label: "Call Immediate 5-Man B-Rotate",
        risk: "HIGH",
        points: 400,
        isOptimal: false,
        rationale: "Over-rotates leaving B-Site vulnerable to a delayed fake."
      },
      {
        id: "call-a-crossfire",
        key: "2",
        label: "Deploy Choke Smoke & Setup Crossfire",
        risk: "LOW",
        points: 1000,
        isOptimal: true,
        rationale: "Optimal! Stalls incoming push and traps entry duelists in the A-choke crossfire."
      },
      {
        id: "call-a-push-solo",
        key: "3",
        label: "Solo Dry Push A-Main Choke",
        risk: "EXTREME",
        points: 200,
        isOptimal: false,
        rationale: "Suicide dry peek against 3 rifles with active suppression utility."
      },
      {
        id: "call-a-concede",
        key: "4",
        label: "Concede Site Immediately & Play Retake",
        risk: "MEDIUM",
        points: 600,
        isOptimal: false,
        rationale: "Gives up site control too early without extracting any utility from attackers."
      }
    ]
  },
  {
    id: "round-2-reflex-flick",
    roundNumber: 2,
    title: "Mid Window Counter-Flick",
    mapName: "Neon Rift",
    phase: "REFLEX_AIM",
    phaseLabel: "Aim Reflex Flick",
    description: "Hostile sniper peeks from Mid Sniper Nest with a charged railgun. You have ~400ms to snap your crosshair and click the headshot target before they fire!",
    intelFeed: "GRID INTEL: Sniper Nest active. Exposure window: 450ms. Headshot radius: 26px.",
    timeLimitSeconds: 10,
    radarPings: [
      { x: 0.50, y: 0.40, label: "Mid Sniper Nest", hostile: true }
    ],
    aimTarget: {
      id: "mid-sniper-head",
      normalizedX: 0.65,
      normalizedY: 0.38,
      radiusPx: 28,
      durationMs: 700
    },
    actions: [
      {
        id: "flick-click-action",
        key: "CLICK",
        label: "Click Target on Canvas Viewport",
        risk: "MEDIUM",
        points: 1400,
        isOptimal: true,
        rationale: "Lightning headshot flick neutralizes sniper with zero teammate damage."
      }
    ]
  },
  {
    id: "round-3-utility-lineup",
    roundNumber: 3,
    title: "Post-Plant Corridor Suppression",
    mapName: "Skyline Spire",
    phase: "TACTICAL_CALL",
    phaseLabel: "Utility Lineup",
    description: "Quantum Core planted on B-Site. Two defenders are storming Catwalk with 22s remaining. Your operator holds an EMP flash disruption grenade.",
    intelFeed: "GRID TELEMETRY: 2 Defenders rushing Catwalk at 6.2 m/s. Plant detonation in 22s.",
    radarPings: [
      { x: 0.35, y: 0.65, label: "Quantum Core (Planted)", hostile: false },
      { x: 0.70, y: 0.32, label: "Catwalk Defenders (x2)", hostile: true }
    ],
    actions: [
      {
        id: "lineup-billboard-emp",
        key: "1",
        label: "Bank EMP Grenade off Neon Billboard",
        risk: "LOW",
        points: 1200,
        isOptimal: true,
        rationale: "Optimal! Flashes and silences incoming defenders in narrow Catwalk choke."
      },
      {
        id: "lineup-dry-peek",
        key: "2",
        label: "Dry Peek Catwalk with Assault Rifle",
        risk: "HIGH",
        points: 300,
        isOptimal: false,
        rationale: "Disadvantages your crosshair against two pre-aimed rifles."
      },
      {
        id: "lineup-hide-corner",
        key: "3",
        label: "Crouch in Deep Corner Blindly",
        risk: "MEDIUM",
        points: 500,
        isOptimal: false,
        rationale: "Gives up positional initiative; easily cleared by incoming recon drone."
      },
      {
        id: "lineup-wallbang-spray",
        key: "4",
        label: "Wallbang Default Wooden Box",
        risk: "HIGH",
        points: 350,
        isOptimal: false,
        rationale: "Reveals your exact position with muzzle flash while enemies are on Catwalk."
      }
    ]
  },
  {
    id: "round-4-retake-duel",
    roundNumber: 4,
    title: "1v2 Match Point Clutch Duel",
    mapName: "Abyssal Basin",
    phase: "REFLEX_AIM",
    phaseLabel: "1v2 Clutch Isolation",
    description: "Score is 12-11 for Cloud9! You are the last survivor on A-Site. Enemy Sentinel is in Heaven while Enemy Controller is tapping the defuse. Isolate the duel!",
    intelFeed: "GRID STAGE FEED: VCT Championship Match Point! Defuse progress: 35%. Heaven sniper holding angle.",
    radarPings: [
      { x: 0.42, y: 0.45, label: "Site Defuser (Tapping)", hostile: true },
      { x: 0.68, y: 0.22, label: "Heaven Overlook Sniper", hostile: true }
    ],
    aimTarget: {
      id: "clutch-defuser-head",
      normalizedX: 0.42,
      normalizedY: 0.52,
      radiusPx: 30,
      durationMs: 650
    },
    actions: [
      {
        id: "retake-click-action",
        key: "CLICK",
        label: "Snap Aim & Eliminate Defuser First",
        risk: "HIGH",
        points: 1600,
        isOptimal: true,
        rationale: "Clutch! Drops the defuser and resets the defuse clock to secure the round."
      }
    ]
  },
  {
    id: "round-5-core-defusal",
    roundNumber: 5,
    title: "Buzzer-Beater Quantum Core Defusal",
    mapName: "Apex Citadel",
    phase: "CORE_DEFUSAL",
    phaseLabel: "Buzzer-Beater Defuse",
    description: "All hostiles eliminated! Quantum Core has exactly 6.8 seconds before explosive detonation. Defusal requires 5.0 seconds of unbroken hold. Do not let go!",
    intelFeed: "GRID CRITICAL ALERT: T-Minus 6.8s. Hold SPACE or Click & Hold to Defuse!",
    timeLimitSeconds: 8,
    requiredHoldSeconds: 5.0,
    radarPings: [
      { x: 0.50, y: 0.50, label: "QUANTUM CORE (CRITICAL)", hostile: false }
    ],
    actions: [
      {
        id: "defuse-hold-action",
        key: "HOLD",
        label: "Hold to Defuse Quantum Core",
        risk: "EXTREME",
        points: 2000,
        isOptimal: true,
        rationale: "CLUTCH GOD! Disarmed the core with 1.8s left on the clock! Cloud9 WINS!"
      }
    ]
  }
];

export const INITIAL_LEADERBOARD = [
  { tag: "C9_OXY", score: 14800, accuracy: 100, avgTime: 184, rank: "S+" },
  { tag: "C9_Xeppaa", score: 13200, accuracy: 94, avgTime: 212, rank: "S+" },
  { tag: "C9_meL", score: 12100, accuracy: 92, avgTime: 228, rank: "S" },
  { tag: "C9_vanity", score: 10500, accuracy: 88, avgTime: 260, rank: "S" },
  { tag: "C9_runi", score: 9800, accuracy: 85, avgTime: 275, rank: "A" },
  { tag: "Booth_Ace_99", score: 8900, accuracy: 80, avgTime: 290, rank: "A" },
  { tag: "Stratus_Fan", score: 7400, accuracy: 75, avgTime: 330, rank: "B" }
];
