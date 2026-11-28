using Godot;
using System;

namespace C9ClutchOperator.GodotGame
{
    public partial class FPSController3D : CharacterBody3D
    {
        [Export] public float WalkSpeed = 6.0f;
        [Export] public float SprintSpeed = 9.0f;
        [Export] public float JumpVelocity = 5.0f;
        [Export] public float MouseSensitivity = 0.0022f;

        private float _gravity = ProjectSettings.GetSetting("physics/3d/default_gravity").AsSingle();
        private Node3D? _head;
        private Camera3D? _camera;
        private RayCast3D? _aimRay;
        private Node3D? _weaponHolder;
        private Weapon3D? _weapon;
        private QuantumCore3D? _activeCore;

        private Vector2 _mouseInput = Vector2.Zero;
        private bool _isMouseCaptured = true;

        public override void _Ready()
        {
            _head = GetNode<Node3D>("Head");
            _camera = GetNode<Camera3D>("Head/Camera3D");
            _aimRay = GetNode<RayCast3D>("Head/Camera3D/AimRay");
            _weaponHolder = GetNode<Node3D>("Head/Camera3D/WeaponHolder");
            _weapon = GetNodeOrNull<Weapon3D>("Head/Camera3D/WeaponHolder/Weapon3D");

            CaptureMouse(true);
        }

        public void CaptureMouse(bool capture)
        {
            _isMouseCaptured = capture;
            Input.MouseMode = capture ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible;
        }

        public override void _UnhandledInput(InputEvent @event)
        {
            if (@event is InputEventMouseMotion mouseMotion && _isMouseCaptured)
            {
                _mouseInput = mouseMotion.Relative;
            }

            if (@event is InputEventKey keyEvent && keyEvent.Pressed)
            {
                if (keyEvent.Keycode == Key.Escape)
                {
                    CaptureMouse(!_isMouseCaptured);
                }
            }

            if (@event is InputEventMouseButton mouseBtn && mouseBtn.Pressed && !_isMouseCaptured)
            {
                CaptureMouse(true);
            }
        }

        public override void _PhysicsProcess(double delta)
        {
            float dt = (float)delta;
            Vector3 velocity = Velocity;

            // Apply gravity
            if (!IsOnFloor())
            {
                velocity.Y -= _gravity * dt;
            }

            // Handle Mouse Look
            if (_isMouseCaptured && _mouseInput != Vector2.Zero && _head != null && _camera != null)
            {
                RotateY(-_mouseInput.X * MouseSensitivity);
                _camera.RotateX(-_mouseInput.Y * MouseSensitivity);

                Vector3 camRot = _camera.Rotation;
                camRot.X = Mathf.Clamp(camRot.X, -Mathf.DegToRad(88.0f), Mathf.DegToRad(88.0f));
                _camera.Rotation = camRot;

                _mouseInput = Vector2.Zero;
            }

            // Handle Jump
            if (Input.IsActionJustPressed("ui_accept") && IsOnFloor())
            {
                velocity.Y = JumpVelocity;
            }

            // Handle Movement Input (WASD)
            Vector2 inputDir = Vector2.Zero;
            if (Input.IsKeyPressed(Key.W)) inputDir.Y -= 1;
            if (Input.IsKeyPressed(Key.S)) inputDir.Y += 1;
            if (Input.IsKeyPressed(Key.A)) inputDir.X -= 1;
            if (Input.IsKeyPressed(Key.D)) inputDir.X += 1;
            inputDir = inputDir.Normalized();

            float currentSpeed = Input.IsKeyPressed(Key.Shift) ? SprintSpeed : WalkSpeed;
            Vector3 direction = (Transform.Basis * new Vector3(inputDir.X, 0, inputDir.Y)).Normalized();

            if (direction != Vector3.Zero)
            {
                velocity.X = direction.X * currentSpeed;
                velocity.Z = direction.Z * currentSpeed;
            }
            else
            {
                velocity.X = Mathf.MoveToward(velocity.X, 0, currentSpeed * 10.0f * dt);
                velocity.Z = Mathf.MoveToward(velocity.Z, 0, currentSpeed * 10.0f * dt);
            }

            Velocity = velocity;
            MoveAndSlide();

            // Handle Weapon Fire
            if (_isMouseCaptured && Input.IsMouseButtonPressed(MouseButton.Left))
            {
                if (_weapon != null && _weapon.CanFire())
                {
                    FireWeapon();
                }
            }

            // Handle Interaction / Core Defusal (Hold 'E')
            bool isHoldingDefuse = Input.IsKeyPressed(Key.E) && _isMouseCaptured;
            CheckCoreInteraction(isHoldingDefuse, dt);
        }

        private void FireWeapon()
        {
            if (_weapon == null || _aimRay == null) return;

            _weapon.Fire();

            // Check what raycast hit
            if (_aimRay.IsColliding())
            {
                var hitCollider = _aimRay.GetCollider();
                Vector3 hitPoint = _aimRay.GetCollisionPoint();
                Vector3 hitNormal = _aimRay.GetCollisionNormal();

                if (hitCollider is Node hitNode)
                {
                    // Check if hit a target bot
                    var bot = FindParentBot(hitNode);
                    if (bot != null)
                    {
                        bool isHeadshot = hitNode.Name.ToString().Contains("Head", StringComparison.OrdinalIgnoreCase);
                        bot.TakeDamage(isHeadshot, hitPoint);
                        return;
                    }
                }

                // Spawn wall impact spark
                _weapon.SpawnImpactEffect(hitPoint, hitNormal);
            }
        }

        private TargetBot3D? FindParentBot(Node node)
        {
            Node? current = node;
            while (current != null)
            {
                if (current is TargetBot3D bot) return bot;
                current = current.GetParent();
            }
            return null;
        }

        private void CheckCoreInteraction(bool isHoldingDefuse, float dt)
        {
            if (_activeCore == null)
            {
                _activeCore = GetTree().Root.FindChild("QuantumCore3D", true, false) as QuantumCore3D;
            }

            if (_activeCore != null)
            {
                float dist = GlobalPosition.DistanceTo(_activeCore.GlobalPosition);
                bool inRange = dist <= 3.8f;
                _activeCore.SetPlayerInRange(inRange);

                if (inRange && isHoldingDefuse)
                {
                    _activeCore.ApplyDefusalProgress(dt);
                }
                else
                {
                    _activeCore.CancelDefusal();
                }
            }
        }
    }
}
