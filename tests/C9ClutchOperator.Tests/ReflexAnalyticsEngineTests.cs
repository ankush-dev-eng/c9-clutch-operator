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
    }
}
