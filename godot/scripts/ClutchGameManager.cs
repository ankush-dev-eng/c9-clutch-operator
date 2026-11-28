using System;
using System.Collections.Generic;
using Godot;
using C9ClutchOperator.Core.Engines;
using C9ClutchOperator.Core.Models;

namespace C9ClutchOperator.GodotGame
{
    public partial class ClutchGameManager : Node
    {
        [Export] public float SessionTimeRemaining = 60.0f;
        [Export] public int TotalScore = 0;
        [Export] public float CurrentMultiplier = 1.0f;

        private readonly ClutchScoringEngine _scoringEngine = new();
        private readonly List<ReactionResult> _sessionHistory = new();
        private IReadOnlyList<ClutchScenario> _scenarios = new List<ClutchScenario>();
        private int _currentScenarioIndex = 0;
        private ulong _roundStartTimeMs = 0;

        public override void _Ready()
        {
            GD.Print("[Cloud9 Clutch Operator] Initializing Godot C# Booth Game Loop...");
            _scenarios = ScenarioFactory.CreateStandardBoothRounds();
            StartSession();
        }

        public void StartSession()
        {
            SessionTimeRemaining = 60.0f;
            TotalScore = 0;
            CurrentMultiplier = 1.0f;
            _currentScenarioIndex = 0;
            _sessionHistory.Clear();
            _roundStartTimeMs = Time.GetTicksMsec();
            GD.Print($"[Round 1] Starting scenario: {_scenarios[0].Title} on {_scenarios[0].MapName}");
        }

        public override void _Process(double delta)
        {
            if (SessionTimeRemaining > 0)
            {
                SessionTimeRemaining -= (float)delta;
                if (SessionTimeRemaining <= 0)
                {
                    SessionTimeRemaining = 0;
                    OnSessionComplete();
                }
            }
        }

        public void SubmitAction(string actionId)
        {
            if (_currentScenarioIndex >= _scenarios.Count) return;

            ulong now = Time.GetTicksMsec();
            int latencyMs = (int)(now - _roundStartTimeMs);

            var scenario = _scenarios[_currentScenarioIndex];
            var result = _scoringEngine.EvaluateAction(scenario, actionId, latencyMs, CurrentMultiplier);

            TotalScore += result.PointsAwarded;
            CurrentMultiplier = (float)_scoringEngine.CalculateNextMultiplier(CurrentMultiplier, result.IsSuccess);
            _sessionHistory.Add(result);

            GD.Print($"[Action Submitted] {result.Feedback} -> +{result.PointsAwarded} pts (Streak: {CurrentMultiplier:F1}x)");

            // Advance scenario
            _currentScenarioIndex++;
            if (_currentScenarioIndex < _scenarios.Count)
            {
                _roundStartTimeMs = Time.GetTicksMsec();
            }
            else
            {
                OnSessionComplete();
            }
        }

        private void OnSessionComplete()
        {
            var summary = _scoringEngine.FinalizeSession(Guid.NewGuid().ToString(), "Booth_Contender", _sessionHistory);
            GD.Print($"=== SESSION FINISHED ===");
            GD.Print($"Final Score: {summary.TotalScore} | Rank: {summary.FinalRank} ({summary.RankTitle}) | Accuracy: {summary.AccuracyPercentage}%");
        }
    }
}
