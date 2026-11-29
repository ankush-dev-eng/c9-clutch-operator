using System;
using System.Collections.Generic;

namespace C9ClutchOperator.Core.Models
{
    public enum ClutchPhaseType
    {
        TacticalCall = 1,
        ReflexAim = 2,
        UtilityLineup = 3,
        RetakeDuel = 4,
        CoreDefusal = 5
    }

    public enum OperatorRank
    {
        C = 1,          // Rookie Scout (< 3,000 pts)
        B = 2,          // Diamond Challenger (3,000 - 5,999 pts)
        A = 3,          // Tier 1 Contender (6,000 - 8,999 pts)
        S = 4,          // Cloud9 Pro Starter (9,000 - 11,999 pts)
        SPlus = 5       // Cloud9 Stage IGL & Major MVP (>= 12,000 pts)
    }

    public record TacticalAction(
        string Id,
        string Label,
        string Rationale,
        string RiskLevel, // "LOW", "MEDIUM", "HIGH", "EXTREME"
        int BasePoints,
        bool IsOptimal
    );

    public record AimTarget(
        string TargetId,
        double NormalizedX, // 0.0 to 1.0 (screen viewport ratio)
        double NormalizedY, // 0.0 to 1.0
        int HitboxRadiusPx,
        int WindowMs,       // e.g. 500ms before disappearance
        bool IsHostile
    );

    public record ClutchScenario(
        string Id,
        string Title,
        string MapName,
        ClutchPhaseType Phase,
        string Description,
        string IntelFeed,
        int TimeLimitSeconds,
        IReadOnlyList<TacticalAction> Actions,
        IReadOnlyList<AimTarget>? Targets = null
    );

    public record ReactionResult(
        string ScenarioId,
        int ResponseTimeMs,
        bool IsSuccess,
        string ActionChosenId,
        int PointsAwarded,
        double MultiplierApplied,
        string Feedback
    );

    public record SessionSummary(
        string SessionId,
        string PlayerTag,
        int TotalScore,
        int MaxStreak,
        double AccuracyPercentage,
        int AverageResponseTimeMs,
        OperatorRank FinalRank,
        string RankTitle,
        IReadOnlyList<ReactionResult> History
    );

    public record GridMatchTelemetryEvent(
        string EventType,
        string MatchId,
        int RoundNumber,
        string MapId,
        int TimeStampSeconds,
        string AttackerTeam,
        string DefenderTeam,
        string LocationCallout,
        int AttackersAlive,
        int DefendersAlive,
        bool CorePlanted
    );
}
