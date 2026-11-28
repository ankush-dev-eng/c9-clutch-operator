using Godot;
using System;

namespace C9ClutchOperator.GodotGame
{
    public partial class TacticalCrosshair : Node2D
    {
        [Export] public Color CrosshairColor = new Color("#00F0FF");
        [Export] public float Gap = 6.0f;
        [Export] public float Length = 12.0f;
        [Export] public float Thickness = 2.0f;
        [Export] public bool HasDot = true;

        private float _recoilOffset = 0.0f;

        public override void _Process(double delta)
        {
            // Follow mouse coordinates smoothly
            GlobalPosition = GetGlobalMousePosition();

            // Decay recoil smoothly
            if (_recoilOffset > 0)
            {
                _recoilOffset = Mathf.MoveToward(_recoilOffset, 0, (float)delta * 40.0f);
                QueueRedraw();
            }
        }

        public void TriggerRecoil(float amount = 8.0f)
        {
            _recoilOffset = amount;
            QueueRedraw();
        }

        public override void _Draw()
        {
            float currentGap = Gap + _recoilOffset;

            // Center dot
            if (HasDot)
            {
                DrawCircle(Vector2.Zero, 2.0f, CrosshairColor);
            }

            // Top
            DrawLine(new Vector2(0, -currentGap), new Vector2(0, -currentGap - Length), CrosshairColor, Thickness);
            // Bottom
            DrawLine(new Vector2(0, currentGap), new Vector2(0, currentGap + Length), CrosshairColor, Thickness);
            // Left
            DrawLine(new Vector2(-currentGap, 0), new Vector2(-currentGap - Length, 0), CrosshairColor, Thickness);
            // Right
            DrawLine(new Vector2(currentGap, 0), new Vector2(currentGap + Length, 0), CrosshairColor, Thickness);

            // Subtle outer targeting ring
            DrawArc(Vector2.Zero, currentGap + Length + 4.0f, 0, Mathf.Tau, 32, CrosshairColor * 0.25f, 1.0f);
        }
    }
}
