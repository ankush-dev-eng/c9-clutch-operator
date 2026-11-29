using System;
using System.Collections.Generic;
using C9ClutchOperator.Core.Models;

namespace C9ClutchOperator.Core.Engines
{
    /// <summary>
    /// Port of the high-frequency Rust Reflex Engine into C# Core (.NET Standard 2.1 & .NET 10.0).
    /// Computes sub-millisecond reaction latency, Fitts's law throughput (Shannon formulation),
    /// peak/average mouse velocity, and pointer trajectory linearity for esports booth telemetry.
    /// </summary>
    public class ReflexAnalyticsEngine
    {
        private readonly List<MousePointerSample> _samples = new(512);
        private (double X, double Y)? _targetPos;
        private double _targetRadiusPx = 28.0;
        private double? _stimulusTimestampMs;

        public IReadOnlyList<MousePointerSample> Samples => _samples;

        /// <summary>
        /// Reset internal trajectory buffer and record target stimulus appearance
        /// </summary>
        public void StartStimulus(double stimulusTimeMs, double targetX, double targetY, double targetRadiusPx = 28.0)
        {
            _samples.Clear();
            _stimulusTimestampMs = stimulusTimeMs;
            _targetPos = (targetX, targetY);
            _targetRadiusPx = Math.Max(targetRadiusPx, 5.0);
        }

        /// <summary>
        /// Record a continuous pointer sample during flick motion
        /// </summary>
        public void PushSample(double x, double y, double timestampMs)
        {
            _samples.Add(new MousePointerSample(x, y, timestampMs));
            // Keep rolling window bounded (last 1024 samples ~ 8 seconds of continuous 120Hz movement)
            if (_samples.Count > 1024)
            {
                _samples.RemoveRange(0, 256);
            }
        }

        /// <summary>
        /// Evaluates a flick specifically for an individual target instance using its unique spawn timestamp.
        /// Extracts the exact subset of continuous pointer samples that occurred between spawn and click.
        /// Eliminates multi-target stimulus overwrite bugs (e.g. 43ms/65ms/6ms race conditions).
        /// </summary>
        public FlickBenchmarkResult EvaluateFlickForTarget(
            double stimulusTimestampMs,
            double clickTimeMs,
            double targetX,
            double targetY,
            double targetRadiusPx,
            out List<MousePointerSample> matchedSamples)
        {
            matchedSamples = new List<MousePointerSample>();
            double reactionTimeMs = Math.Max(clickTimeMs - stimulusTimestampMs, 1.0);

            // Extract samples during this target's lifetime
            double windowStart = stimulusTimestampMs - 40.0;
            double windowEnd = clickTimeMs + 15.0;

            for (int i = 0; i < _samples.Count; i++)
            {
                var s = _samples[i];
                if (s.TimestampMs >= windowStart && s.TimestampMs <= windowEnd)
                {
                    matchedSamples.Add(s);
                }
            }

            if (matchedSamples.Count < 2)
            {
                var fallbackTier = ClassifyTier(reactionTimeMs);
                return new FlickBenchmarkResult(
                    ReactionTimeMs: Math.Round(reactionTimeMs, 1),
                    TotalDistancePx: 0.0,
                    StraightLineDistancePx: 0.0,
                    PeakVelocityPxMs: 0.0,
                    AvgVelocityPxMs: 0.0,
                    LinearityRatio: 1.0,
                    FittsIndexOfDifficulty: 1.0,
                    FittsThroughputBps: Math.Round(1.0 / (reactionTimeMs / 1000.0), 1),
                    Tier: fallbackTier,
                    TierDescription: fallbackTier.GetDescription(),
                    SampleCount: matchedSamples.Count
                );
            }

            double totalDistancePx = 0.0;
            double peakVelocity = 0.0;

            for (int i = 0; i < matchedSamples.Count - 1; i++)
            {
                var p1 = matchedSamples[i];
                var p2 = matchedSamples[i + 1];

                double dx = p2.X - p1.X;
                double dy = p2.Y - p1.Y;
                double dt = Math.Abs(p2.TimestampMs - p1.TimestampMs);

                double dist = Math.Sqrt(dx * dx + dy * dy);
                totalDistancePx += dist;

                if (dt > 0.001)
                {
                    double velocity = dist / dt;
                    if (velocity > peakVelocity)
                    {
                        peakVelocity = velocity;
                    }
                }
            }

            var first = matchedSamples[0];
            var last = matchedSamples[^1];
            double straightDx = last.X - first.X;
            double straightDy = last.Y - first.Y;
            double straightLineDistancePx = Math.Sqrt(straightDx * straightDx + straightDy * straightDy);

            double linearityRatio = totalDistancePx > 0.001
                ? Math.Clamp(straightLineDistancePx / totalDistancePx, 0.0, 1.0)
                : 1.0;

            double avgVelocity = reactionTimeMs > 0.001
                ? totalDistancePx / reactionTimeMs
                : 0.0;

            double targetWidth = Math.Max(targetRadiusPx * 2.0, 10.0);
            double distanceToTarget = Math.Sqrt(Math.Pow(targetX - first.X, 2) + Math.Pow(targetY - first.Y, 2));

            double id = Math.Log((distanceToTarget / targetWidth) + 1.0, 2.0);
            double movementTimeSec = reactionTimeMs / 1000.0;
            double fittsThroughputBps = movementTimeSec > 0.001 ? id / movementTimeSec : 0.0;

            var tier = ClassifyTier(reactionTimeMs);

            return new FlickBenchmarkResult(
                ReactionTimeMs: Math.Round(reactionTimeMs, 1),
                TotalDistancePx: Math.Round(totalDistancePx, 1),
                StraightLineDistancePx: Math.Round(straightLineDistancePx, 1),
                PeakVelocityPxMs: Math.Round(peakVelocity, 2),
                AvgVelocityPxMs: Math.Round(avgVelocity, 2),
                LinearityRatio: Math.Round(linearityRatio, 3),
                FittsIndexOfDifficulty: Math.Round(id, 2),
                FittsThroughputBps: Math.Round(fittsThroughputBps, 1),
                Tier: tier,
                TierDescription: tier.GetDescription(),
                SampleCount: matchedSamples.Count
            );
        }

        /// <summary>
        /// Finalize flick trajectory analysis upon click/target elimination
        /// </summary>
        public FlickBenchmarkResult EvaluateFlick(double clickTimeMs)
        {
            if (!_stimulusTimestampMs.HasValue)
            {
                throw new InvalidOperationException("Stimulus was not initialized via StartStimulus.");
            }

            double reactionTimeMs = Math.Max(clickTimeMs - _stimulusTimestampMs.Value, 1.0);

            if (_samples.Count < 2)
            {
                var fallbackTier = ClassifyTier(reactionTimeMs);
                return new FlickBenchmarkResult(
                    ReactionTimeMs: Math.Round(reactionTimeMs, 1),
                    TotalDistancePx: 0.0,
                    StraightLineDistancePx: 0.0,
                    PeakVelocityPxMs: 0.0,
                    AvgVelocityPxMs: 0.0,
                    LinearityRatio: 1.0,
                    FittsIndexOfDifficulty: 1.0,
                    FittsThroughputBps: Math.Round(1.0 / (reactionTimeMs / 1000.0), 1),
                    Tier: fallbackTier,
                    TierDescription: fallbackTier.GetDescription(),
                    SampleCount: _samples.Count
                );
            }

            // 1. Calculate path distances and peak velocities across sequential window pairs
            double totalDistancePx = 0.0;
            double peakVelocity = 0.0;

            for (int i = 0; i < _samples.Count - 1; i++)
            {
                var p1 = _samples[i];
                var p2 = _samples[i + 1];

                double dx = p2.X - p1.X;
                double dy = p2.Y - p1.Y;
                double dt = Math.Abs(p2.TimestampMs - p1.TimestampMs);

                double dist = Math.Sqrt(dx * dx + dy * dy);
                totalDistancePx += dist;

                if (dt > 0.001)
                {
                    double velocity = dist / dt; // px per ms
                    if (velocity > peakVelocity)
                    {
                        peakVelocity = velocity;
                    }
                }
            }

            var first = _samples[0];
            var last = _samples[^1];
            double straightDx = last.X - first.X;
            double straightDy = last.Y - first.Y;
            double straightLineDistancePx = Math.Sqrt(straightDx * straightDx + straightDy * straightDy);

            // 2. Linearity ratio: straight-line distance divided by total traversed distance
            double linearityRatio = totalDistancePx > 0.001
                ? Math.Clamp(straightLineDistancePx / totalDistancePx, 0.0, 1.0)
                : 1.0;

            double avgVelocity = reactionTimeMs > 0.001
                ? totalDistancePx / reactionTimeMs
                : 0.0;

            // 3. Fitts's Law Index of Difficulty (Shannon formulation):
            // ID = log2(D / W + 1)
            double targetWidth = _targetRadiusPx * 2.0;
            double distanceToTarget = _targetPos.HasValue
                ? Math.Sqrt(Math.Pow(_targetPos.Value.X - first.X, 2) + Math.Pow(_targetPos.Value.Y - first.Y, 2))
                : straightLineDistancePx;

            double id = Math.Log((distanceToTarget / targetWidth) + 1.0, 2.0);
            double movementTimeSec = reactionTimeMs / 1000.0;
            double fittsThroughputBps = movementTimeSec > 0.001 ? id / movementTimeSec : 0.0;

            var tier = ClassifyTier(reactionTimeMs);

            return new FlickBenchmarkResult(
                ReactionTimeMs: Math.Round(reactionTimeMs, 1),
                TotalDistancePx: Math.Round(totalDistancePx, 1),
                StraightLineDistancePx: Math.Round(straightLineDistancePx, 1),
                PeakVelocityPxMs: Math.Round(peakVelocity, 2),
                AvgVelocityPxMs: Math.Round(avgVelocity, 2),
                LinearityRatio: Math.Round(linearityRatio, 3),
                FittsIndexOfDifficulty: Math.Round(id, 2),
                FittsThroughputBps: Math.Round(fittsThroughputBps, 1),
                Tier: tier,
                TierDescription: tier.GetDescription(),
                SampleCount: _samples.Count
            );
        }

        public static ReflexTier ClassifyTier(double reactionTimeMs)
        {
            if (reactionTimeMs <= 200.0) return ReflexTier.LightningGod;
            if (reactionTimeMs <= 260.0) return ReflexTier.Tier1Pro;
            if (reactionTimeMs <= 340.0) return ReflexTier.Challenger;
            if (reactionTimeMs <= 450.0) return ReflexTier.Diamond;
            return ReflexTier.Rookie;
        }
    }
}
