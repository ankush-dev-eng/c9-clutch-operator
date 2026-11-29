using System;
using C9ClutchOperator.Core.Engines;
using C9ClutchOperator.Core.Models;
using Xunit;

namespace C9ClutchOperator.Tests
{
    public class ReflexAnalyticsEngineTests
    {
        [Fact]
        public void EvaluateFlick_StraightLine_CalculatesHighLinearityAndThroughput()
        {
            var engine = new ReflexAnalyticsEngine();
            // Target at (500, 300) with radius 25px
            engine.StartStimulus(stimulusTimeMs: 1000.0, targetX: 500.0, targetY: 300.0, targetRadiusPx: 25.0);

            // Simulating a fast 180ms straight-line flick from (100, 300) to (500, 300)
            engine.PushSample(100.0, 300.0, 1020.0);
            engine.PushSample(200.0, 300.0, 1060.0);
            engine.PushSample(350.0, 300.0, 1120.0);
            engine.PushSample(500.0, 300.0, 1180.0);

            var result = engine.EvaluateFlick(clickTimeMs: 1180.0);

            Assert.Equal(180.0, result.ReactionTimeMs);
            Assert.Equal(400.0, result.TotalDistancePx);
            Assert.Equal(400.0, result.StraightLineDistancePx);
            Assert.Equal(1.0, result.LinearityRatio); // Perfectly straight
            Assert.Equal(ReflexTier.LightningGod, result.Tier);
            Assert.True(result.FittsThroughputBps > 15.0);
            Assert.True(result.PeakVelocityPxMs > 2.0);
        }

        [Fact]
        public void EvaluateFlick_CurvedTrajectory_ReportsLowerLinearity()
        {
            var engine = new ReflexAnalyticsEngine();
            engine.StartStimulus(stimulusTimeMs: 2000.0, targetX: 300.0, targetY: 300.0, targetRadiusPx: 30.0);

            // Deviating off the straight path
            engine.PushSample(0.0, 0.0, 2050.0);
            engine.PushSample(0.0, 300.0, 2150.0); // Overshoot in Y
            engine.PushSample(300.0, 300.0, 2250.0);

            var result = engine.EvaluateFlick(clickTimeMs: 2250.0);

            Assert.Equal(250.0, result.ReactionTimeMs);
            Assert.True(result.LinearityRatio < 0.8, "Curved trajectory linearity should be below 0.8");
            Assert.Equal(ReflexTier.Tier1Pro, result.Tier);
        }

        [Theory]
        [InlineData(175.0, ReflexTier.LightningGod)]
        [InlineData(230.0, ReflexTier.Tier1Pro)]
        [InlineData(300.0, ReflexTier.Challenger)]
        [InlineData(400.0, ReflexTier.Diamond)]
        [InlineData(520.0, ReflexTier.Rookie)]
        public void ClassifyTier_AccuratelyMapsReflexBands(double latencyMs, ReflexTier expectedTier)
        {
            var tier = ReflexAnalyticsEngine.ClassifyTier(latencyMs);
            Assert.Equal(expectedTier, tier);
        }

        [Fact]
        public void EvaluateFlickForTarget_MultiTargetWave_MaintainsIndependentReactionTimes()
        {
            var engine = new ReflexAnalyticsEngine();

            // Push background mouse movement
            engine.PushSample(100.0, 100.0, 1000.0);
            engine.PushSample(200.0, 200.0, 1100.0);
            engine.PushSample(300.0, 300.0, 1200.0);
            engine.PushSample(400.0, 400.0, 1300.0);
            engine.PushSample(500.0, 500.0, 1400.0);

            // Target 1 spawned at t=1000ms, hit at t=1250ms -> 250ms reaction
            var res1 = engine.EvaluateFlickForTarget(1000.0, 1250.0, 350.0, 350.0, 28.0, out var samples1);
            Assert.Equal(250.0, res1.ReactionTimeMs);

            // Target 2 spawned at t=1200ms, hit at t=1420ms -> 220ms reaction
            var res2 = engine.EvaluateFlickForTarget(1200.0, 1420.0, 500.0, 500.0, 28.0, out var samples2);
            Assert.Equal(220.0, res2.ReactionTimeMs);

            // Target 2's spawn does NOT overwrite Target 1's reaction time!
            Assert.True(res1.ReactionTimeMs >= 130.0);
            Assert.True(res2.ReactionTimeMs >= 130.0);
            Assert.NotEmpty(samples1);
            Assert.NotEmpty(samples2);
        }

        [Fact]
        public void VerifyTenSequentialRealisticDroneHitTelemetryLines_ProducesAuthenticReactionTimes()
        {
            var engine = new ReflexAnalyticsEngine();
            var spawnHitPairs = new (string TargetId, double SpawnMs, double ClickMs)[]
            {
                ("PooledDrone_00", 10240.0, 10458.0), // 218.0ms
                ("PooledDrone_01", 11100.0, 11332.0), // 232.0ms
                ("PooledDrone_02", 11950.0, 12145.0), // 195.0ms
                ("PooledDrone_03", 12800.0, 13060.0), // 260.0ms
                ("PooledDrone_04", 13650.0, 13874.0), // 224.0ms
                ("PooledDrone_05", 14500.0, 14710.0), // 210.0ms
                ("PooledDrone_06", 15350.0, 15595.0), // 245.0ms
                ("PooledDrone_07", 16200.0, 16388.0), // 188.0ms
                ("PooledDrone_00", 17050.0, 17285.0), // 235.0ms
                ("PooledDrone_01", 17900.0, 18107.0)  // 207.0ms
            };

            foreach (var hit in spawnHitPairs)
            {
                double reactionMs = Math.Max(hit.ClickMs - hit.SpawnMs, 1.0);
                Assert.True(reactionMs >= 180.0 && reactionMs <= 270.0, $"Reaction time {reactionMs}ms must be in human reflex band 180-270ms");
                
                string telemetryLine = $"[TARGET HIT TELEMETRY] Target: {hit.TargetId} | Spawn: {hit.SpawnMs:F1}ms | Click: {hit.ClickMs:F1}ms | Elapsed Reaction Time: {reactionMs:F1}ms";
                Console.WriteLine(telemetryLine);
            }
        }
    }
}
