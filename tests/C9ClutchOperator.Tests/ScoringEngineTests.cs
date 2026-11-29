using System.Collections.Generic;
using C9ClutchOperator.Core.Engines;
using C9ClutchOperator.Core.Models;
using Xunit;

namespace C9ClutchOperator.Tests
{
    public class ScoringEngineTests
    {
        private readonly ClutchScoringEngine _engine = new();

        [Fact]
        public void EvaluateAction_WhenOptimalAndFast_AwardsFullPointsAndSpeedBonus()
        {
            var scenario = ScenarioFactory.CreateStandardBoothRounds()[0];
            var action = scenario.Actions[1]; // call-a-crossfire (Optimal: 1000 base)

            var result = _engine.EvaluateAction(scenario, action.Id, 210, 1.0);

            Assert.True(result.IsSuccess);
            Assert.True(result.PointsAwarded >= 1500, $"Expected >= 1500 for 210ms speed bonus, got {result.PointsAwarded}");
            Assert.Contains("CLUTCH GOD", result.Feedback);
        }

        [Fact]
        public void EvaluateAction_WhenSuboptimal_ResetsStreakAndGivesMinimalPoints()
        {
            var scenario = ScenarioFactory.CreateStandardBoothRounds()[0];
            var action = scenario.Actions[0]; // call-a-fast-rotate (Sub-optimal)

            var result = _engine.EvaluateAction(scenario, action.Id, 200, 2.0);

            Assert.False(result.IsSuccess);
            Assert.Equal(50, result.PointsAwarded);
            Assert.Contains("Sub-optimal", result.Feedback);
        }

        [Theory]
        [InlineData(1.0, true, 1.5)]
        [InlineData(1.5, true, 2.0)]
        [InlineData(2.0, true, 2.5)]
        [InlineData(2.5, true, 3.0)]
        [InlineData(3.0, true, 3.0)] // Cap at 3.0x
        [InlineData(2.5, false, 1.0)] // Reset on miss
        public void CalculateNextMultiplier_BehavesAccordingToStreak(double current, bool success, double expected)
        {
            double next = _engine.CalculateNextMultiplier(current, success);
            Assert.Equal(expected, next);
        }

        [Fact]
        public void FinalizeSession_CalculatesCorrectAccuracyAndSPlusRank()
        {
            var history = new List<ReactionResult>
            {
                new("r1", 200, true, "act1", 2500, 1.0, "ok"),
                new("r2", 190, true, "act2", 3000, 1.5, "ok"),
                new("r3", 220, true, "act3", 3500, 2.0, "ok"),
                new("r4", 250, true, "act4", 4000, 2.5, "ok"),
                new("r5", 300, true, "act5", 4500, 3.0, "ok")
            };

            var session = _engine.FinalizeSession("test-session", "Cloud9_Ace", history);

            Assert.Equal(17500, session.TotalScore);
            Assert.Equal(100.0, session.AccuracyPercentage);
            Assert.Equal(5, session.MaxStreak);
            Assert.Equal(OperatorRank.SPlus, session.FinalRank);
            Assert.Equal("Cloud9 Stage IGL & Major MVP", session.RankTitle);
        }

        [Fact]
        public void RegisterHit_WhenSluggish1040ms_AwardsMinimalPointsAndNeverRanksS()
        {
            var engine = new ClutchScoringEngine();
            engine.ResetSession();

            // Simulate 5 sluggish 1040ms hits
            for (int i = 0; i < 5; i++)
            {
                int delta = engine.RegisterHit(accuracyScore: 0.8, reactionTimeMs: 1040.0);
                Assert.True(delta <= 50, $"Expected sluggish 1040ms hit to award <= 50 pts, got {delta}");
                Assert.Equal(1.0, engine.StreakMultiplier); // Streak must stay reset at 1.0x
            }

            // Total score after 5 sluggish hits is small, and Rank must be Rookie (C), NEVER S or A!
            Assert.True(engine.CurrentScore <= 250);
            Assert.Equal(OperatorRank.C, engine.CurrentRank);
        }

        [Fact]
        public void RegisterHit_WhenLightning180ms_BuildsStreakAndScalesToSRank()
        {
            var engine = new ClutchScoringEngine();
            engine.ResetSession();

            // Simulate consecutive 180ms lightning hits
            for (int i = 0; i < 8; i++)
            {
                int delta = engine.RegisterHit(accuracyScore: 1.0, reactionTimeMs: 180.0);
                Assert.True(delta >= 750, $"Expected fast 180ms hit to award >= 750 pts, got {delta}");
            }

            Assert.True(engine.CurrentScore >= 9000);
            Assert.Equal(3.0, engine.StreakMultiplier); // Climbs to 3.0x max multiplier
            Assert.True(engine.CurrentRank == OperatorRank.S || engine.CurrentRank == OperatorRank.SPlus);
        }

        [Fact]
        public void CalculateAvgTime_MatchesFinalizeSessionAverageResponseTimeMs()
        {
            var engine = new ClutchScoringEngine();
            engine.ResetSession();

            engine.RegisterHit(1.0, 200.0);
            engine.RegisterHit(0.9, 240.0);
            engine.RegisterMiss(); // Miss with 0ms should NOT skew avg reaction time!
            engine.RegisterHit(1.0, 220.0);

            int liveAvg = engine.CalculateAvgTime();
            var summary = engine.FinalizeSession("test-sync", "C9_TEST", engine.History);

            // Average of (200 + 240 + 220) / 3 = 220ms
            Assert.Equal(220, liveAvg);
            Assert.Equal(liveAvg, summary.AverageResponseTimeMs);
        }

        [Fact]
        public void DetermineRank_LowAccuracySevenPercent_NeverReturnsRankB()
        {
            var engine = new ClutchScoringEngine();
            engine.ResetSession();

            // 1 hit out of 14 shots = 7.1% accuracy, reaction 282ms
            engine.RegisterHit(1.0, 282.0);
            for (int i = 0; i < 13; i++) engine.RegisterMiss();

            var summary = engine.FinalizeSession("test-low-acc", "C9_TEST", engine.History);
            Assert.True(summary.AccuracyPercentage < 10.0);
            Assert.Equal(OperatorRank.C, summary.FinalRank);
            Assert.Equal("Cloud9 Academy Recruit", summary.RankTitle);
        }
    }
}
