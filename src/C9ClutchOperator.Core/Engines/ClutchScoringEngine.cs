using System;
using System.Collections.Generic;
using System.Linq;
using C9ClutchOperator.Core.Models;

namespace C9ClutchOperator.Core.Engines
{
    public interface IScoringEngine
    {
        ReactionResult EvaluateAction(ClutchScenario scenario, string actionId, int responseTimeMs, double currentMultiplier);
        int RegisterBonusPoints(int basePoints, string reason, bool countAsSuccess = true);
        SessionSummary FinalizeSession(string sessionId, string playerTag, IReadOnlyList<ReactionResult> history);
        double CalculateNextMultiplier(double currentMultiplier, bool wasSuccess);
    }

    public class ClutchScoringEngine : IScoringEngine
    {
        public const int PerfectReactionThresholdMs = 220;
        public const int GoodReactionThresholdMs = 400;
        public const int MaxAcceptableMs = 2500;

        private int _currentScore;
        private double _streakMultiplier = 1.0;
        private int _currentStreak;
        private int _maxStreak;
        private readonly List<ReactionResult> _history = new();

        public int CurrentScore => _currentScore;
        public double StreakMultiplier => _streakMultiplier;
        public int CurrentStreak => _currentStreak;
        public int MaxStreak => _maxStreak;
        public IReadOnlyList<ReactionResult> History => _history;

        public OperatorRank CurrentRank => DetermineRank(_currentScore, CalculateAccuracy(), CalculateAvgTime()).Rank;

        public void ResetSession()
        {
            _currentScore = 0;
            _streakMultiplier = 1.0;
            _currentStreak = 0;
            _maxStreak = 0;
            _history.Clear();
        }

        public int RegisterBonusPoints(int basePoints, string reason, bool countAsSuccess = true)
        {
            int points = (int)Math.Round(basePoints * _streakMultiplier);
            _currentScore += points;
            if (countAsSuccess)
            {
                _currentStreak++;
                if (_currentStreak > _maxStreak) _maxStreak = _currentStreak;
                _streakMultiplier = CalculateNextMultiplier(_streakMultiplier, true);
            }
            _history.Add(new ReactionResult("bonus", 0, countAsSuccess, "bonus_awarded", points, _streakMultiplier, reason));
            return points;
        }

        public int RegisterHit(double accuracyScore, double reactionTimeMs)
        {
            int points;
            if (reactionTimeMs <= PerfectReactionThresholdMs)
            {
                _currentStreak++;
                _streakMultiplier = CalculateNextMultiplier(_streakMultiplier, true);
                points = (int)Math.Round(500 * _streakMultiplier * 1.5 * Math.Clamp(accuracyScore, 0.5, 1.0));
            }
            else if (reactionTimeMs <= GoodReactionThresholdMs)
            {
                _currentStreak++;
                _streakMultiplier = CalculateNextMultiplier(_streakMultiplier, true);
                points = (int)Math.Round(500 * _streakMultiplier * 1.2 * Math.Clamp(accuracyScore, 0.5, 1.0));
            }
            else if (reactionTimeMs <= 600.0)
            {
                _currentStreak++;
                _streakMultiplier = CalculateNextMultiplier(_streakMultiplier, true);
                points = (int)Math.Round(350 * _streakMultiplier * 0.8 * Math.Clamp(accuracyScore, 0.4, 1.0));
            }
            else // Sluggish reaction (> 600ms, e.g. 1040ms)
            {
                _currentStreak = 0;
                _streakMultiplier = 1.0;
                points = (int)Math.Round(100 * Math.Clamp(accuracyScore, 0.2, 0.5));
            }

            if (_currentStreak > _maxStreak) _maxStreak = _currentStreak;
            _currentScore += points;

            _history.Add(new ReactionResult("reflex_flick", (int)reactionTimeMs, reactionTimeMs <= 600.0, "flick_hit", points, _streakMultiplier, $"Hit in {reactionTimeMs:F0}ms"));
            return points;
        }

        public void RegisterMiss()
        {
            _currentStreak = 0;
            _streakMultiplier = CalculateNextMultiplier(_streakMultiplier, false);
            _history.Add(new ReactionResult("reflex_flick", 0, false, "flick_miss", 0, 1.0, "Missed target"));
        }

        public double CalculateAccuracy() => _history.Count > 0 ? (double)_history.Count(h => h.IsSuccess) / _history.Count * 100.0 : 0.0;
        public int CalculateAvgTime() => _history.Any(h => h.IsSuccess) ? (int)Math.Round(_history.Where(h => h.IsSuccess).Average(h => h.ResponseTimeMs)) : 0;

        public ReactionResult EvaluateAction(ClutchScenario scenario, string actionId, int responseTimeMs, double currentMultiplier)
        {
            var chosenAction = scenario.Actions.FirstOrDefault(a => a.Id == actionId);
            if (chosenAction == null)
            {
                return new ReactionResult(
                    scenario.Id,
                    responseTimeMs,
                    false,
                    actionId,
                    0,
                    1.0,
                    "Invalid tactical selection."
                );
            }

            if (!chosenAction.IsOptimal)
            {
                return new ReactionResult(
                    scenario.Id,
                    responseTimeMs,
                    false,
                    actionId,
                    50, // Consolation pity points
                    1.0,
                    $"Sub-optimal call: {chosenAction.Rationale}"
                );
            }

            // Calculate reaction speed bonus
            double speedFactor;
            if (responseTimeMs <= PerfectReactionThresholdMs)
            {
                speedFactor = 1.5; // Lightning reflex
            }
            else if (responseTimeMs <= GoodReactionThresholdMs)
            {
                speedFactor = 1.2;
            }
            else if (responseTimeMs <= MaxAcceptableMs)
            {
                speedFactor = 1.0 - (double)(responseTimeMs - GoodReactionThresholdMs) / (MaxAcceptableMs - GoodReactionThresholdMs) * 0.4;
                if (speedFactor < 0.6) speedFactor = 0.6;
            }
            else
            {
                speedFactor = 0.5; // Delayed reaction
            }

            int finalPoints = (int)Math.Round(chosenAction.BasePoints * currentMultiplier * speedFactor);
            string feedback = responseTimeMs <= PerfectReactionThresholdMs
                ? $"⚡ CLUTCH GOD! {responseTimeMs}ms lightning response. {chosenAction.Rationale}"
                : $"✔ Tactical Success in {responseTimeMs}ms. {chosenAction.Rationale}";

            return new ReactionResult(
                scenario.Id,
                responseTimeMs,
                true,
                actionId,
                finalPoints,
                currentMultiplier,
                feedback
            );
        }

        public double CalculateNextMultiplier(double currentMultiplier, bool wasSuccess)
        {
            if (!wasSuccess)
            {
                return 1.0; // Reset streak
            }

            if (currentMultiplier < 1.5) return 1.5;
            if (currentMultiplier < 2.0) return 2.0;
            if (currentMultiplier < 2.5) return 2.5;
            return 3.0; // Cap at 3.0x CLUTCH GOD multiplier
        }

        public SessionSummary FinalizeSession(string sessionId, string playerTag, IReadOnlyList<ReactionResult> history)
        {
            int totalScore = _currentScore > 0 ? _currentScore : history.Sum(h => h.PointsAwarded);
            int successfulCalls = history.Count(h => h.IsSuccess);
            double accuracy = history.Count > 0 ? (double)successfulCalls / history.Count * 100.0 : 0.0;
            
            int avgTime = history.Any(h => h.IsSuccess && h.ResponseTimeMs > 0)
                ? (int)Math.Round(history.Where(h => h.IsSuccess && h.ResponseTimeMs > 0).Average(h => h.ResponseTimeMs)) 
                : 0;

            // Calculate max streak
            int currentStreak = 0;
            int maxStreak = 0;
            foreach (var record in history)
            {
                if (record.IsSuccess)
                {
                    currentStreak++;
                    if (currentStreak > maxStreak) maxStreak = currentStreak;
                }
                else
                {
                    currentStreak = 0;
                }
            }

            var (rank, title) = DetermineRank(totalScore, accuracy, avgTime);

            return new SessionSummary(
                sessionId,
                playerTag,
                totalScore,
                maxStreak,
                Math.Round(accuracy, 1),
                avgTime,
                rank,
                title,
                history
            );
        }

        private static (OperatorRank Rank, string Title) DetermineRank(int score, double accuracy, int avgTimeMs)
        {
            if (score >= 12000 && accuracy >= 80.0 && avgTimeMs <= 260 && avgTimeMs > 0)
            {
                return (OperatorRank.SPlus, "Cloud9 Stage IGL & Major MVP");
            }
            if (score >= 9000 && accuracy >= 70.0 && avgTimeMs <= 340 && avgTimeMs > 0)
            {
                return (OperatorRank.S, "Cloud9 Pro Roster Starter");
            }
            if (score >= 6000 && accuracy >= 55.0 && avgTimeMs <= 450 && avgTimeMs > 0)
            {
                return (OperatorRank.A, "Challenger Tier 1 Tactical Operator");
            }
            if (score >= 3500 && accuracy >= 40.0 && avgTimeMs <= 600 && avgTimeMs > 0)
            {
                return (OperatorRank.B, "Diamond Tactical Anchor");
            }
            return (OperatorRank.C, "Cloud9 Academy Recruit");
        }
    }
}
