using System.Linq;
using C9ClutchOperator.Core.Engines;
using C9ClutchOperator.Core.Models;
using Xunit;

namespace C9ClutchOperator.Tests
{
    public class ScenarioFactoryTests
    {
        [Fact]
        public void CreateStandardBoothRounds_ReturnsFiveEscalatingRounds()
        {
            var rounds = ScenarioFactory.CreateStandardBoothRounds();

            Assert.NotNull(rounds);
            Assert.Equal(5, rounds.Count);
            
            // Verify each round has an optimal choice
            foreach (var round in rounds)
            {
                Assert.True(round.TimeLimitSeconds > 0);
                Assert.Contains(round.Actions, a => a.IsOptimal);
                Assert.False(string.IsNullOrWhiteSpace(round.MapName));
                Assert.False(string.IsNullOrWhiteSpace(round.IntelFeed));
            }

            // Verify phase diversity
            Assert.Contains(rounds, r => r.Phase == ClutchPhaseType.TacticalCall);
            Assert.Contains(rounds, r => r.Phase == ClutchPhaseType.ReflexAim);
            Assert.Contains(rounds, r => r.Phase == ClutchPhaseType.UtilityLineup);
            Assert.Contains(rounds, r => r.Phase == ClutchPhaseType.RetakeDuel);
            Assert.Contains(rounds, r => r.Phase == ClutchPhaseType.CoreDefusal);
        }

        [Fact]
        public void ParseFromGridTelemetry_GeneratesValidScenario()
        {
            string gridJson = """
            {
                "EventType": "KILL_EVENT",
                "MatchId": "GRID-VCT-2026-NA",
                "RoundNumber": 18,
                "MapId": "Neon Rift",
                "TimeStampSeconds": 85,
                "AttackerTeam": "Cloud9",
                "DefenderTeam": "Sentinels",
                "LocationCallout": "B-Site Pillar",
                "AttackersAlive": 2,
                "DefendersAlive": 1,
                "CorePlanted": true
            }
            """;

            var scenario = ScenarioFactory.ParseFromGridTelemetry(gridJson);

            Assert.NotNull(scenario);
            Assert.Equal("Neon Rift", scenario.MapName);
            Assert.Equal("grid-GRID-VCT-2026-NA-r18", scenario.Id);
            Assert.True(scenario.Actions.Count >= 2);
            Assert.Contains(scenario.Actions, a => a.IsOptimal);
        }
    }
}
