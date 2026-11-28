using Godot;
using System;

namespace C9ClutchOperator.GodotGame
{
    public partial class FPSController3D : CharacterBody3D
    {
        [Export] public float WalkSpeed = 7.0f;
        [Export] public float SprintSpeed = 10.5f;
        [Export] public float JumpVelocity = 6.0f;
        [Export] public float MouseSensitivity = 0.0022f;

        private float _gravity = 14.0f;
        private Node3D? _head;
        private Camera3D? _camera;
        private RayCast3D? _aimRay;
        private Node3D? _weaponHolder;
        private Weapon3D? _weapon;
        private QuantumCore3D? _activeCore;

        private Vector2 _mouseInput = Vector2.Zero;
        private bool _isMouseCaptured = true;
        private float _bobTimer = 0.0f;
        private Vector3 _weaponInitialPos;

        public override void _Ready()
        {
            _head = GetNode<Node3D>("Head");
            _camera = GetNode<Camera3D>("Head/Camera3D");
            _aimRay = GetNode<RayCast3D>("Head/Camera3D/AimRay");
            _weaponHolder = GetNode<Node3D>("Head/Camera3D/WeaponHolder");
            _weapon = GetNodeOrNull<Weapon3D>("Head/Camera3D/WeaponHolder/Weapon3D");

            if (_weaponHolder != null)
            {
                _weaponInitialPos = _weaponHolder.Position;
            }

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

            // Safety void reset: if player somehow falls off, respawn on floor
            if (GlobalPosition.Y < -3.0f)
            {
                GlobalPosition = new Vector3(0, 1.5f, 10.0f);
                velocity = Vector3.Zero;
            }

            // Apply gravity
            if (!IsOnFloor())
            {
                velocity.Y -= _gravity * dt;
            }
            else if (velocity.Y < 0)
            {
                velocity.Y = -0.5f; // Keep firmly snapped to floor
            }

            // Handle Mouse Look
            if (_isMouseCaptured && _mouseInput != Vector2.Zero && _camera != null)
            {
                RotateY(-_mouseInput.X * MouseSensitivity);
                _camera.RotateX(-_mouseInput.Y * MouseSensitivity);

                Vector3 camRot = _camera.Rotation;
                camRot.X = Mathf.Clamp(camRot.X, -Mathf.DegToRad(88.0f), Mathf.DegToRad(88.0f));
                _camera.Rotation = camRot;

                _mouseInput = Vector2.Zero;
            }

            // Handle Jump
            if (Input.IsKeyPressed(Key.Space) && IsOnFloor())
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

                // Weapon head bob
                if (IsOnFloor())
                {
                    _bobTimer += dt * currentSpeed * 1.8f;
                    if (_weaponHolder != null)
                    {
                        float bobX = Mathf.Sin(_bobTimer) * 0.015f;
                        float bobY = Mathf.Abs(Mathf.Cos(_bobTimer)) * 0.012f;
                        _weaponHolder.Position = _weaponInitialPos + new Vector3(bobX, -bobY, 0);
                    }
                }
            }
            else
            {
                velocity.X = Mathf.MoveToward(velocity.X, 0, currentSpeed * 12.0f * dt);
                velocity.Z = Mathf.MoveToward(velocity.Z, 0, currentSpeed * 12.0f * dt);

                if (_weaponHolder != null)
                {
                    _weaponHolder.Position = _weaponHolder.Position.Lerp(_weaponInitialPos, dt * 8.0f);
                }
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

            if (_aimRay.IsColliding())
            {
                var hitCollider = _aimRay.GetCollider();
                Vector3 hitPoint = _aimRay.GetCollisionPoint();
                Vector3 hitNormal = _aimRay.GetCollisionNormal();

                if (hitCollider is Node hitNode)
                {
                    var bot = FindParentBot(hitNode);
                    if (bot != null)
                    {
                        bool isHeadshot = hitNode.Name.ToString().Contains("Head", StringComparison.OrdinalIgnoreCase);
                        bot.TakeDamage(isHeadshot, hitPoint);
                        return;
                    }
                }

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
                bool inRange = dist <= 4.2f;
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
