using Godot;
using System;

namespace C9ClutchOperator.GodotGame
{
    public partial class QuantumCore3D : Node3D
    {
        [Signal] public delegate void CoreDefusedEventHandler();
        [Signal] public delegate void CoreExplodedEventHandler();

        [Export] public float RequiredDefuseSeconds = 5.0f;
        [Export] public float TimeToDetonation = 60.0f;

        private float _currentDefuseProgress = 0.0f;
        private bool _isPlayerInRange = false;
        private bool _isDefused = false;
        private bool _isExploded = false;

        private Node3D? _ringOuter;
        private Node3D? _ringInner;
        private MeshInstance3D? _coreCylinder;
        private Label3D? _promptLabel;
        private Label3D? _timerLabel;
        private GpuParticles3D? _sparks;

        public override void _Ready()
        {
            _ringOuter = GetNodeOrNull<Node3D>("Rings/OuterRing");
            _ringInner = GetNodeOrNull<Node3D>("Rings/InnerRing");
            _coreCylinder = GetNodeOrNull<MeshInstance3D>("CoreCylinder");
            _promptLabel = GetNodeOrNull<Label3D>("PromptLabel");
            _timerLabel = GetNodeOrNull<Label3D>("TimerLabel");
            _sparks = GetNodeOrNull<GpuParticles3D>("Sparks");

            if (_promptLabel != null) _promptLabel.Visible = false;
        }

        public override void _Process(double delta)
        {
            if (_isDefused || _isExploded) return;

            float dt = (float)delta;

            // Rotate containment rings
            if (_ringOuter != null) _ringOuter.RotateY(dt * 1.5f);
            if (_ringInner != null) _ringInner.RotateX(dt * -2.2f);

            // Detonation countdown
            TimeToDetonation -= dt;
            if (TimeToDetonation <= 0)
            {
                TimeToDetonation = 0;
                _isExploded = true;
                EmitSignal(SignalName.CoreExploded);
                return;
            }

            if (_timerLabel != null)
            {
                _timerLabel.Text = $"CORE CRITICAL: {TimeToDetonation:F1}s";
                _timerLabel.Modulate = TimeToDetonation <= 10.0f ? Colors.Crimson : Colors.Gold;
            }

            // Update interaction prompt
            if (_promptLabel != null)
            {
                _promptLabel.Visible = _isPlayerInRange;
                if (_currentDefuseProgress > 0)
                {
                    int pct = (int)((_currentDefuseProgress / RequiredDefuseSeconds) * 100);
                    _promptLabel.Text = $"DISARMING... {pct}% (HOLD 'E')";
                    _promptLabel.Modulate = Colors.Cyan;
                }
                else
                {
                    _promptLabel.Text = "[HOLD 'E' TO DEFUSE CORE]";
                    _promptLabel.Modulate = Colors.White;
                }
            }
        }

        public void SetPlayerInRange(bool inRange)
        {
            _isPlayerInRange = inRange;
        }

        public void ApplyDefusalProgress(float dt)
        {
            if (_isDefused) return;

            _currentDefuseProgress += dt;
            if (_currentDefuseProgress >= RequiredDefuseSeconds)
            {
                _isDefused = true;
                _currentDefuseProgress = RequiredDefuseSeconds;
                OnDefuseComplete();
            }
        }

        public void CancelDefusal()
        {
            if (_isDefused) return;
            _currentDefuseProgress = 0.0f;
        }

        private void OnDefuseComplete()
        {
            if (_promptLabel != null)
            {
                _promptLabel.Text = "⚡ QUANTUM CORE DISARMED! CLOUD9 WINS!";
                _promptLabel.Modulate = Colors.SpringGreen;
            }

            // Turn core mesh to safe cyan
            if (_coreCylinder != null && _coreCylinder.GetActiveMaterial(0) is StandardMaterial3D mat)
            {
                mat.AlbedoColor = new Color("#00F0FF");
                mat.Emission = new Color("#00F0FF");
            }

            EmitSignal(SignalName.CoreDefused);
        }
    }
}
