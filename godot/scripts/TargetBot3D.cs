using Godot;
using System;

namespace C9ClutchOperator.GodotGame
{
    public partial class TargetBot3D : Node3D
    {
        [Signal] public delegate void BotEliminatedEventHandler(bool isHeadshot, int latencyMs);

        [Export] public float Health = 100.0f;
        [Export] public bool IsPeeking = true;
        [Export] public Vector3 PeekOffset = new Vector3(2.2f, 0, 0);
        [Export] public float PeekSpeed = 3.5f;

        private Vector3 _startPos;
        private Vector3 _targetPos;
        private bool _hasPeeked = false;
        private ulong _spawnTimeMs = 0;
        private bool _isEliminated = false;
        private Node3D? _meshHolder;
        private Label3D? _statusLabel;

        public override void _Ready()
        {
            _startPos = Position;
            _targetPos = _startPos + PeekOffset;
            _meshHolder = GetNodeOrNull<Node3D>("MeshHolder");
            _statusLabel = GetNodeOrNull<Label3D>("StatusLabel");

            _spawnTimeMs = Time.GetTicksMsec();
        }

        public override void _Process(double delta)
        {
            if (_isEliminated) return;

            float dt = (float)delta;

            // Handle peeking animation
            if (IsPeeking)
            {
                Position = Position.Lerp(_targetPos, dt * PeekSpeed);
            }

            // Update floating reaction timer
            if (_statusLabel != null)
            {
                ulong elapsed = Time.GetTicksMsec() - _spawnTimeMs;
                _statusLabel.Text = $"TARGET [{elapsed}ms]";
                _statusLabel.Modulate = elapsed < 300 ? Colors.Cyan : (elapsed < 500 ? Colors.Gold : Colors.Crimson);
            }
        }

        public void TakeDamage(bool isHeadshot, Vector3 hitPoint)
        {
            if (_isEliminated) return;

            ulong now = Time.GetTicksMsec();
            int latencyMs = (int)(now - _spawnTimeMs);

            _isEliminated = true;

            // Spawn explosion particles
            SpawnEliminationParticles(isHeadshot, hitPoint);

            // Notify game manager
            EmitSignal(SignalName.BotEliminated, isHeadshot, latencyMs);

            // Floating feedback text
            if (_statusLabel != null)
            {
                _statusLabel.Text = isHeadshot ? $"⚡ HEADSHOT! +1,500 ({latencyMs}ms)" : $"✔ ELIMINATED! +500 ({latencyMs}ms)";
                _statusLabel.Modulate = isHeadshot ? Colors.Cyan : Colors.Gold;
            }

            // Hide body mesh
            if (_meshHolder != null)
            {
                _meshHolder.Visible = false;
            }

            // Despawn after 1.5s
            GetTree().CreateTimer(1.5f).Timeout += () => QueueFree();
        }

        private void SpawnEliminationParticles(bool isHeadshot, Vector3 point)
        {
            var p = new GpuParticles3D();
            GetTree().Root.AddChild(p);
            p.GlobalPosition = point;
            p.OneShot = true;
            p.Explosiveness = 1.0f;
            p.Amount = isHeadshot ? 24 : 12;
            p.Lifetime = 0.6f;

            var mat = new ParticleProcessMaterial
            {
                Spread = 180.0f,
                InitialVelocityMin = 4.0f,
                InitialVelocityMax = 9.0f,
                Gravity = new Vector3(0, -9.8f, 0)
            };
            p.ProcessMaterial = mat;

            var drawPass = new SphereMesh { Radius = 0.08f, Height = 0.16f };
            var passMat = new StandardMaterial3D
            {
                AlbedoColor = isHeadshot ? new Color("#FF3366") : new Color("#00A3E0"),
                EmissionEnabled = true,
                Emission = isHeadshot ? new Color("#FF3366") : new Color("#00F0FF"),
                EmissionEnergyMultiplier = 5.0f
            };
            drawPass.Material = passMat;
            p.DrawPass1 = drawPass;

            p.Emitting = true;
            p.GetTree().CreateTimer(0.8f).Timeout += () => p.QueueFree();
        }
    }
}
