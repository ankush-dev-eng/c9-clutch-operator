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

        private Label? _timerLabel;
        private Label? _scoreLabel;
        private Label? _roundLabel;
        private Label? _feedbackLabel;
        private TacticalCrosshair? _crosshair;
        private TacticalRadarView? _radarView;

        private readonly ClutchScoringEngine _scoringEngine = new();
        private readonly List<ReactionResult> _sessionHistory = new();
        private IReadOnlyList<ClutchScenario> _scenarios = new List<ClutchScenario>();
        private int _currentScenarioIndex = 0;
        private ulong _roundStartTimeMs = 0;

        public override void _Ready()
        {
            _timerLabel = GetNodeOrNull<Label>("TimerLabel");
            _scoreLabel = GetNodeOrNull<Label>("ScoreLabel");
            _roundLabel = GetNodeOrNull<Label>("RoundLabel");
            _feedbackLabel = GetNodeOrNull<Label>("FeedbackLabel");
            _crosshair = GetNodeOrNull<TacticalCrosshair>("TacticalCrosshair");
            _radarView = GetNodeOrNull<TacticalRadarView>("RadarCenter/TacticalRadarView");

            if (_radarView != null)
            {
                _radarView.TargetHit += OnTargetHit;
            }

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
            UpdateHUD();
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

                if (_timerLabel != null)
                {
                    _timerLabel.Text = $"{SessionTimeRemaining:F1}s";
                    _timerLabel.Modulate = SessionTimeRemaining <= 10.0f ? Colors.Crimson : (SessionTimeRemaining <= 25.0f ? Colors.Gold : new Color("#00A3E0"));
                }
            }
        }

        public override void _Input(InputEvent @event)
        {
            if (@event is InputEventKey keyEvent && keyEvent.Pressed && !keyEvent.Echo)
            {
                if (keyEvent.Keycode == Key.Key1) SubmitActionIndex(0);
                else if (keyEvent.Keycode == Key.Key2) SubmitActionIndex(1);
                else if (keyEvent.Keycode == Key.Key3) SubmitActionIndex(2);
                else if (keyEvent.Keycode == Key.Key4) SubmitActionIndex(3);
                else if (keyEvent.Keycode == Key.Space) SubmitActionIndex(0); // Quick trigger
            }
        }

        private void SubmitActionIndex(int index)
        {
            if (_currentScenarioIndex >= _scenarios.Count) return;
            var scenario = _scenarios[_currentScenarioIndex];
            if (index < scenario.Actions.Count)
            {
                SubmitAction(scenario.Actions[index].Id);
            }
        }

        private void OnTargetHit(int latencyMs)
        {
            _crosshair?.TriggerRecoil(12.0f);
            if (_currentScenarioIndex < _scenarios.Count)
            {
                var scenario = _scenarios[_currentScenarioIndex];
                SubmitAction(scenario.Actions[0].Id);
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

            if (_feedbackLabel != null)
            {
                _feedbackLabel.Text = result.Feedback;
                _feedbackLabel.Modulate = result.IsSuccess ? Colors.Cyan : Colors.Salmon;
            }

            _crosshair?.TriggerRecoil(6.0f);

            // Advance scenario
            _currentScenarioIndex++;
            if (_currentScenarioIndex < _scenarios.Count)
            {
                _roundStartTimeMs = Time.GetTicksMsec();
                _radarView?.LoadDefaultBlips();
                UpdateHUD();
            }
            else
            {
                OnSessionComplete();
            }
        }

        private void UpdateHUD()
        {
            if (_scoreLabel != null)
            {
                _scoreLabel.Text = $"SCORE: {TotalScore} | STREAK: {CurrentMultiplier:F1}x";
            }
            if (_roundLabel != null && _currentScenarioIndex < _scenarios.Count)
            {
                var s = _scenarios[_currentScenarioIndex];
                _roundLabel.Text = $"ROUND {_currentScenarioIndex + 1}/5: {s.Title.ToUpper()} ({s.MapName})";
            }
        }

        private void OnSessionComplete()
        {
            var summary = _scoringEngine.FinalizeSession(Guid.NewGuid().ToString(), "Booth_Contender", _sessionHistory);
            if (_feedbackLabel != null)
            {
                _feedbackLabel.Text = $"CHALLENGE COMPLETE! RANK {summary.FinalRank} ({summary.RankTitle}) - SCORE: {summary.TotalScore}";
                _feedbackLabel.Modulate = Colors.Gold;
            }
        }
    }
}
