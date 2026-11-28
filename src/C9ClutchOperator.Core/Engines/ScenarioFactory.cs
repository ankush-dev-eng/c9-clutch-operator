using System;
using System.Collections.Generic;
using System.Text.Json;
using C9ClutchOperator.Core.Models;

namespace C9ClutchOperator.Core.Engines
{
    public class ScenarioFactory
    {
        public static IReadOnlyList<ClutchScenario> CreateStandardBoothRounds()
        {
            return new List<ClutchScenario>
            {
                new ClutchScenario(
                    "round-1-audio-call",
                    "A-Site Pincer Audio Detection",
                    "Apex Citadel",
                    ClutchPhaseType.TacticalCall,
                    "Sensors detect heavy foot traffic and a flash grenade bounce towards A-Main. Enemy lurker spotted near Mid-Arch 4 seconds ago. Your team has 2 anchors on A.",
                    "GRID Sensor: 3 Attackers advancing A-Main, 1 Mid-Arch, 1 Unknown. Time to plant: 14s.",
                    12,
                    new List<TacticalAction>
                    {
                        new TacticalAction("call-a-fast-rotate", "Call Immediate Fast B-Rotate", "Over-rotates leaving B-Site open for the delayed split.", "HIGH", 400, false),
                        new TacticalAction("call-a-crossfire", "Deploy Delay Smoke & Setup Crossfire", "Optimal: Stalls the push and traps entry duelist in choke with crossfire.", "LOW", 1000, true),
                        new TacticalAction("call-a-push-solo", "Solo Dry Push A-Main Choke", "Suicide push against 3 rifles with utility.", "EXTREME", 200, false)
                    }
                ),
                new ClutchScenario(
                    "round-2-reflex-flick",
                    "Mid Window Counter-Flick",
                    "Neon Rift",
                    ClutchPhaseType.ReflexAim,
                    "High-speed sniper peeks from Mid Sniper Nest. You have 350ms to snap your crosshair and neutralize the threat.",
                    "GRID Intel: Hostile sniper has 100 HP, 50 Shield. Line of sight open for 420ms.",
                    10,
                    new List<TacticalAction>
                    {
                        new TacticalAction("flick-headshot", "Micro-Flick Headshot Target", "Crisp precision headshot eliminates sniper instantly.", "MEDIUM", 1200, true),
                        new TacticalAction("flick-crouch-spray", "Crouch Spray Body", "Leaves you stationary and exposed to sniper return fire.", "HIGH", 500, false)
                    },
                    new List<AimTarget>
                    {
                        new AimTarget("target-sniper-head", 0.62, 0.38, 28, 420, true)
                    }
                ),
                new ClutchScenario(
                    "round-3-utility-lineup",
                    "Post-Plant Denial Disruption",
                    "Skyline Spire",
                    ClutchPhaseType.UtilityLineup,
                    "Quantum Core is planted on B-Site Default. 2 defenders are approaching through Catwalk. You hold an EMP suppression grenade.",
                    "GRID Timer: 22s remaining on core detonation. Enemies at 18m distance.",
                    12,
                    new List<TacticalAction>
                    {
                        new TacticalAction("utility-sky-emp", "Bank EMP Grenade off Billboard to Catwalk", "Optimal: Blinds and suppresses incoming defenders, isolating the 1v1.", "LOW", 1100, true),
                        new TacticalAction("utility-body-peek", "Dry Peek Catwalk with Rifle", "Disadvantages your position without using available utility.", "HIGH", 300, false),
                        new TacticalAction("utility-core-tap", "Fake Defuse Core Without Cover", "Catwalk defenders have direct line of sight and wallbang.", "EXTREME", 150, false)
                    }
                ),
                new ClutchScenario(
                    "round-4-retake-duel",
                    "1v2 Cloud9 Match Point Clutch",
                    "Abyssal Basin",
                    ClutchPhaseType.RetakeDuel,
                    "Round 24, 12-11 Scoreline. You are the last Cloud9 operator alive in a 1v2 on A-Site. Enemy Sentinel is in Heaven; Enemy Controller is on Site.",
                    "GRID Telemetry: Controller is tapping defusal box (half-way). Sentinel holds Heaven cross-angle.",
                    14,
                    new List<TacticalAction>
                    {
                        new TacticalAction("retake-smoke-heaven", "Smoke Heaven Line of Sight, Isolate Site Controller", "Optimal: Blocks Heaven sniper, forcing clean 1v1 duel against site.", "LOW", 1400, true),
                        new TacticalAction("retake-heaven-first", "Wide Swing Heaven Anchor Directly", "Exposes your flank to the site defuser.", "EXTREME", 350, false),
                        new TacticalAction("retake-save-weapon", "Save Weapon for Next Round", "It's Match Point! Saving concedes the game.", "EXTREME", 0, false)
                    }
                ),
                new ClutchScenario(
                    "round-5-core-defusal",
                    "Buzzer-Beater Core Defusal",
                    "Apex Citadel",
                    ClutchPhaseType.CoreDefusal,
                    "Both enemies eliminated. Quantum Core has exactly 6.8 seconds before catastrophic detonation. Defusal requires 5.0 seconds of steady hold.",
                    "GRID Siren: Core Critical! T-minus 6.8s. Vibration sequence detected.",
                    10,
                    new List<TacticalAction>
                    {
                        new TacticalAction("defuse-commit", "Instant Defuse Hold (No Hesitation)", "Optimal: Clears defusal with 1.8 seconds to spare! Cloud9 wins the round!", "LOW", 1500, true),
                        new TacticalAction("defuse-check-corners", "Check Surrounding Corners First", "Costly 2-second delay causes core detonation on 6.8s clock.", "EXTREME", 0, false)
                    }
                )
            };
        }

        public static ClutchScenario ParseFromGridTelemetry(string jsonTelemetry)
        {
            try
            {
                var evt = JsonSerializer.Deserialize<GridMatchTelemetryEvent>(jsonTelemetry);
                if (evt == null) return CreateStandardBoothRounds()[0];

                string actionTitle = $"{evt.MapId} Round {evt.RoundNumber} Macro Call";
                string desc = $"Match {evt.MatchId}: {evt.AttackerTeam} vs {evt.DefenderTeam}. " +
                             $"{evt.AttackersAlive} attackers vs {evt.DefendersAlive} defenders at {evt.LocationCallout}.";

                return new ClutchScenario(
                    $"grid-{evt.MatchId}-r{evt.RoundNumber}",
                    actionTitle,
                    evt.MapId,
                    ClutchPhaseType.TacticalCall,
                    desc,
                    $"GRID Event: Planted = {evt.CorePlanted}, Location: {evt.LocationCallout}",
                    12,
                    new List<TacticalAction>
                    {
                        new TacticalAction("grid-call-rotate", $"Rotate to {evt.LocationCallout}", "Responds dynamically to GRID position data.", "MEDIUM", 1000, true),
                        new TacticalAction("grid-call-hold", "Hold Opposite Site Blindly", "Ignores real-time radar feed.", "HIGH", 300, false)
                    }
                );
            }
            catch
            {
                return CreateStandardBoothRounds()[0];
            }
        }
    }
}
