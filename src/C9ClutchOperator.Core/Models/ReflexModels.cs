using System;

namespace C9ClutchOperator.Core.Models
{
    public readonly struct MousePointerSample : IEquatable<MousePointerSample>
    {
        public double X { get; }
        public double Y { get; }
        public double TimestampMs { get; }

        public MousePointerSample(double x, double y, double timestampMs)
        {
            X = x;
            Y = y;
            TimestampMs = timestampMs;
        }

        public bool Equals(MousePointerSample other) =>
            X.Equals(other.X) && Y.Equals(other.Y) && TimestampMs.Equals(other.TimestampMs);

        public override bool Equals(object? obj) =>
            obj is MousePointerSample other && Equals(other);

        public override int GetHashCode() =>
            HashCode.Combine(X, Y, TimestampMs);
    }

    public enum ReflexTier
    {
        LightningGod = 1, // <= 200ms
        Tier1Pro = 2,     // 201ms - 260ms
        Challenger = 3,   // 261ms - 340ms
        Diamond = 4,      // 341ms - 450ms
        Rookie = 5        // > 450ms
    }

    public static class ReflexTierExtensions
    {
        public static string GetDescription(this ReflexTier tier) => tier switch
        {
            ReflexTier.LightningGod => "⚡ CLUTCH GOD (Top 0.1% Esports Reflex)",
            ReflexTier.Tier1Pro => "🏆 Cloud9 VCT Main Roster Starter",
            ReflexTier.Challenger => "🎯 Challenger Tier 1 Operator",
            ReflexTier.Diamond => "🛡 Diamond Tactical Anchor",
            _ => "🌱 Cloud9 Academy Recruit"
        };
    }

    public record FlickBenchmarkResult(
        double ReactionTimeMs,
        double TotalDistancePx,
        double StraightLineDistancePx,
        double PeakVelocityPxMs,
        double AvgVelocityPxMs,
        double LinearityRatio,             // 1.0 = perfectly straight, < 0.7 = overshooting / jitter
        double FittsIndexOfDifficulty,     // Shannon formulation: log2(D / W + 1)
        double FittsThroughputBps,         // ID / (ReactionTime in seconds)
        ReflexTier Tier,
        string TierDescription,
        int SampleCount
    );
}
