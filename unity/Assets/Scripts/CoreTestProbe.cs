using UnityEngine;
using C9ClutchOperator.Core.Engines;
using C9ClutchOperator.Core.Models;

namespace C9ClutchOperator.Unity
{
    /// <summary>
    /// Probe script to verify C9ClutchOperator.Core integration in Unity 6 LTS.
    /// Runs a synthetic reaction test and logs scoring and Fitts's Law metrics to the Unity Console.
    /// </summary>
    public class CoreTestProbe : MonoBehaviour
    {
        private void Start()
        {
            Debug.Log("<color=#00A3E0><b>[C9 Clutch Operator]</b> Initializing Core DLL Probe...</color>");

            // 1. Test Scoring Engine
            var scoringEngine = new ClutchScoringEngine();
            scoringEngine.RegisterHit(accuracyScore: 0.95, reactionTimeMs: 185.0);
            scoringEngine.RegisterHit(accuracyScore: 1.0, reactionTimeMs: 162.0);

            Debug.Log($"<color=#00F0FF><b>[Scoring Engine]</b> Current Score: {scoringEngine.CurrentScore} | Streak Multiplier: {scoringEngine.StreakMultiplier:F1}x | Operator Rank: {scoringEngine.CurrentRank}</color>");

            // 2. Test Reflex Analytics Engine (Ported Fitts's Law & Linearity)
            var reflexEngine = new ReflexAnalyticsEngine();
            reflexEngine.StartStimulus(stimulusTimeMs: 1000.0, targetX: 600.0, targetY: 400.0, targetRadiusPx: 25.0);
            reflexEngine.PushSample(100.0, 400.0, 1020.0);
            reflexEngine.PushSample(350.0, 400.0, 1110.0);
            reflexEngine.PushSample(600.0, 400.0, 1175.0);

            var benchmark = reflexEngine.EvaluateFlick(clickTimeMs: 1175.0);

            Debug.Log($"<color=#00FF66><b>[Reflex Engine]</b> Reaction: {benchmark.ReactionTimeMs}ms | Linearity: {benchmark.LinearityRatio:F2} | Fitts Throughput: {benchmark.FittsThroughputBps:F1} bps | Tier: {benchmark.TierDescription}</color>");

            // 3. Test Scenarios
            var scenarios = ScenarioFactory.CreateStandardBoothRounds();
            Debug.Log($"<color=#FFB800><b>[Scenario Factory]</b> Loaded {scenarios.Count} scenarios for tournament booth mode.</color>");
        }
    }
}
