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
    }
}
