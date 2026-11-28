using Godot;
using System;

namespace C9ClutchOperator.GodotGame
{
    public partial class Weapon3D : Node3D
    {
        [Export] public float FireRateMs = 140.0f;
        [Export] public float RecoilKickZ = 0.12f;
        [Export] public float RecoilTiltX = 0.08f;
        [Export] public float ReturnSpeed = 16.0f;

        private Vector3 _originalPos;
        private Vector3 _originalRot;
        private ulong _lastFireTimeMs = 0;
        private OmniLight3D? _muzzleLight;
        private Node3D? _muzzleFlashMesh;
        private float _flashTimer = 0.0f;

        public override void _Ready()
        {
            _originalPos = Position;
            _originalRot = Rotation;
            _muzzleLight = GetNodeOrNull<OmniLight3D>("MuzzleFlashLight");
            _muzzleFlashMesh = GetNodeOrNull<Node3D>("MuzzleFlashMesh");

            if (_muzzleLight != null) _muzzleLight.Visible = false;
            if (_muzzleFlashMesh != null) _muzzleFlashMesh.Visible = false;
        }

        public bool CanFire()
        {
            ulong now = Time.GetTicksMsec();
            return (now - _lastFireTimeMs) >= (ulong)FireRateMs;
        }

        public void Fire()
        {
            _lastFireTimeMs = Time.GetTicksMsec();

            // Apply recoil kick
            Position = _originalPos + new Vector3(0, 0, RecoilKickZ);
            Rotation = _originalRot + new Vector3(RecoilTiltX, 0, 0);

            // Trigger muzzle flash
            if (_muzzleLight != null) _muzzleLight.Visible = true;
            if (_muzzleFlashMesh != null) _muzzleFlashMesh.Visible = true;
            _flashTimer = 0.06f;
        }

        public override void _Process(double delta)
        {
            float dt = (float)delta;

            // Smooth return from recoil
            Position = Position.Lerp(_originalPos, dt * ReturnSpeed);
            Rotation = new Vector3(
                Mathf.Lerp(Rotation.X, _originalRot.X, dt * ReturnSpeed),
                Mathf.Lerp(Rotation.Y, _originalRot.Y, dt * ReturnSpeed),
                Mathf.Lerp(Rotation.Z, _originalRot.Z, dt * ReturnSpeed)
            );

            // Handle muzzle flash duration
            if (_flashTimer > 0)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0)
                {
                    if (_muzzleLight != null) _muzzleLight.Visible = false;
                    if (_muzzleFlashMesh != null) _muzzleFlashMesh.Visible = false;
                }
            }
        }

        public void SpawnImpactEffect(Vector3 hitPoint, Vector3 normal)
        {
            // Create a temporary spark / impact visual
            var spark = new GpuParticles3D();
            GetTree().Root.AddChild(spark);
            spark.GlobalPosition = hitPoint + normal * 0.05f;
            spark.OneShot = true;
            spark.Explosiveness = 1.0f;
            spark.Amount = 8;
            spark.Lifetime = 0.35f;

            var mat = new ParticleProcessMaterial
            {
                Direction = normal,
                Spread = 45.0f,
                InitialVelocityMin = 3.0f,
                InitialVelocityMax = 6.0f,
                Gravity = new Vector3(0, -9.8f, 0)
            };
            spark.ProcessMaterial = mat;

            var drawPass = new BoxMesh { Size = new Vector3(0.04f, 0.04f, 0.04f) };
            var passMat = new StandardMaterial3D
            {
                AlbedoColor = new Color("#00F0FF"),
                EmissionEnabled = true,
                Emission = new Color("#00F0FF"),
                EmissionEnergyMultiplier = 4.0f
            };
            drawPass.Material = passMat;
            spark.DrawPass1 = drawPass;

            spark.Emitting = true;

            // Clean up after 0.5s
            spark.GetTree().CreateTimer(0.5f).Timeout += () => spark.QueueFree();
        }
    }
}
