using System;
using System.Collections.Generic;
using System.Linq;
using C9ClutchOperator.Core.Models;

namespace C9ClutchOperator.Core.Engines
{
    public interface IScoringEngine
    {
        ReactionResult EvaluateAction(ClutchScenario scenario, string actionId, int responseTimeMs, double currentMultiplier);
        SessionSummary FinalizeSession(string sessionId, string playerTag, IReadOnlyList<ReactionResult> history);
        double CalculateNextMultiplier(double currentMultiplier, bool wasSuccess);
    }

    public class ClutchScoringEngine : IScoringEngine
    {
        public const int PerfectReactionThresholdMs = 220;
        public const int GoodReactionThresholdMs = 400;
        public const int MaxAcceptableMs = 2500;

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
            int totalScore = history.Sum(h => h.PointsAwarded);
            int successfulCalls = history.Count(h => h.IsSuccess);
            double accuracy = history.Count > 0 ? (double)successfulCalls / history.Count * 100.0 : 0.0;
            
            int avgTime = history.Count > 0 
                ? (int)Math.Round(history.Average(h => h.ResponseTimeMs)) 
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
            if (score >= 12000 && accuracy >= 80.0 && avgTimeMs < 350)
            {
                return (OperatorRank.SPlus, "Cloud9 Stage IGL & Major MVP");
            }
            if (score >= 9000)
            {
                return (OperatorRank.S, "Cloud9 VCT Main Roster Starter");
            }
            if (score >= 6000)
            {
                return (OperatorRank.A, "Challenger Tier 1 Tactical Operator");
            }
            if (score >= 3000)
            {
                return (OperatorRank.B, "Diamond Tactical Anchor");
            }
            return (OperatorRank.C, "Cloud9 Academy Recruit");
        }
    }
}
