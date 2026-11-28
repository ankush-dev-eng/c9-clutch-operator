using Godot;
using System;
using System.Collections.Generic;

namespace C9ClutchOperator.GodotGame
{
    public partial class ClutchManager3D : Node
    {
        [Export] public float SessionTimeRemaining = 60.0f;
        [Export] public int TotalScore = 0;
        [Export] public float Multiplier = 1.0f;

        private Label? _timerLabel;
        private Label? _scoreLabel;
        private Label? _killFeedLabel;
        private Panel? _gameOverPanel;
        private Label? _finalScoreLabel;
        private Label? _finalRankLabel;

        private int _botsEliminated = 0;
        private int _maxStreak = 0;
        private int _currentStreak = 0;
        private bool _isGameOver = false;

        public override void _Ready()
        {
            _timerLabel = GetNodeOrNull<Label>("HUD/TopBar/TimerLabel");
            _scoreLabel = GetNodeOrNull<Label>("HUD/TopBar/ScoreLabel");
            _killFeedLabel = GetNodeOrNull<Label>("HUD/KillFeedLabel");
            _gameOverPanel = GetNodeOrNull<Panel>("HUD/GameOverPanel");
            _finalScoreLabel = GetNodeOrNull<Label>("HUD/GameOverPanel/FinalScoreLabel");
            _finalRankLabel = GetNodeOrNull<Label>("HUD/GameOverPanel/FinalRankLabel");

            if (_gameOverPanel != null) _gameOverPanel.Visible = false;
            if (_killFeedLabel != null) _killFeedLabel.Text = "";

            // Hook up target bots
            var bots = GetTree().GetNodesInGroup("TargetBots");
            foreach (var node in bots)
            {
                if (node is TargetBot3D bot)
                {
                    bot.BotEliminated += OnBotEliminated;
                }
            }

            // Hook up Quantum Core
            var core = GetNodeOrNull<QuantumCore3D>("Map/QuantumCore3D");
            if (core != null)
            {
                core.CoreDefused += OnCoreDefused;
                core.CoreExploded += OnCoreExploded;
            }

            UpdateHUD();
        }

        public override void _Process(double delta)
        {
            if (_isGameOver) return;

            float dt = (float)delta;
            SessionTimeRemaining -= dt;

            if (SessionTimeRemaining <= 0)
            {
                SessionTimeRemaining = 0;
                EndSession(false, "STAGE TIME EXPIRED");
                return;
            }

            if (_timerLabel != null)
            {
                _timerLabel.Text = $"{SessionTimeRemaining:F1}s";
                _timerLabel.Modulate = SessionTimeRemaining <= 10.0f ? Colors.Crimson : (SessionTimeRemaining <= 25.0f ? Colors.Gold : new Color("#00A3E0"));
            }
        }

        private void OnBotEliminated(bool isHeadshot, int latencyMs)
        {
            _botsEliminated++;
            _currentStreak++;
            if (_currentStreak > _maxStreak) _maxStreak = _currentStreak;

            Multiplier = _currentStreak >= 4 ? 3.0f : (_currentStreak >= 3 ? 2.5f : (_currentStreak >= 2 ? 2.0f : 1.5f));

            int basePoints = isHeadshot ? 1500 : 500;
            float speedFactor = latencyMs <= 220 ? 1.5f : (latencyMs <= 350 ? 1.2f : 1.0f);
            int pointsAwarded = (int)Math.Round(basePoints * Multiplier * speedFactor);

            TotalScore += pointsAwarded;

            if (_killFeedLabel != null)
            {
                string hitType = isHeadshot ? "⚡ HEADSHOT FLICK" : "🎯 BODY SHOT";
                _killFeedLabel.Text = $"[YOU] ⌖ {hitType} ({latencyMs}ms) -> +{pointsAwarded} PTS";
                _killFeedLabel.Modulate = isHeadshot ? Colors.Cyan : Colors.Gold;
            }

            UpdateHUD();
        }

        private void OnCoreDefused()
        {
            int defuseBonus = (int)Math.Round(3000 * Multiplier);
            TotalScore += defuseBonus;
            EndSession(true, "QUANTUM CORE DISARMED! CLOUD9 CLUTCH VICTORY!");
        }

        private void OnCoreExploded()
        {
            EndSession(false, "QUANTUM CORE DETONATED!");
        }

        private void UpdateHUD()
        {
            if (_scoreLabel != null)
            {
                _scoreLabel.Text = $"SCORE: {TotalScore} | STREAK: {Multiplier:F1}x";
            }
        }

        private void EndSession(bool isVictory, string reason)
        {
            _isGameOver = true;
            Input.MouseMode = Input.MouseModeEnum.Visible;

            string rank = "C";
            string title = "Cloud9 Academy Recruit";
            if (TotalScore >= 11000) { rank = "S+"; title = "Cloud9 Stage IGL & Major MVP"; }
            else if (TotalScore >= 8000) { rank = "S"; title = "Cloud9 VCT Main Roster Starter"; }
            else if (TotalScore >= 5000) { rank = "A"; title = "Challenger Tier 1 Operator"; }
            else if (TotalScore >= 3000) { rank = "B"; title = "Diamond Tactical Anchor"; }

            if (_gameOverPanel != null)
            {
                _gameOverPanel.Visible = true;
                if (_finalScoreLabel != null) _finalScoreLabel.Text = $"FINAL SCORE: {TotalScore} PTS ({reason})";
                if (_finalRankLabel != null) _finalRankLabel.Text = $"RANK {rank}: {title.ToUpper()}";
            }
        }
    }
}
