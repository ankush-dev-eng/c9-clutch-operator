using Godot;
using System;

namespace C9ClutchOperator.GodotGame
{
    public partial class TacticalRadarView : Node2D
    {
        [Export] public float RadarRadius = 240.0f;
        [Export] public Color PrimaryBlue = new Color("#00A3E0");
        [Export] public Color CyanAccent = new Color("#00F0FF");
        [Export] public Color HostileRed = new Color("#FF3366");

        private float _sweepAngle = 0.0f;

        public override void _Process(double delta)
        {
            _sweepAngle += (float)delta * 2.5f;
            if (_sweepAngle > Mathf.Tau) _sweepAngle -= Mathf.Tau;
            QueueRedraw();
        }

        public override void _Draw()
        {
            Vector2 center = Vector2.Zero;

            // Draw concentric range rings
            DrawArc(center, RadarRadius * 0.25f, 0, Mathf.Tau, 32, PrimaryBlue * 0.3f, 1.5f);
            DrawArc(center, RadarRadius * 0.50f, 0, Mathf.Tau, 48, PrimaryBlue * 0.3f, 1.5f);
            DrawArc(center, RadarRadius * 0.75f, 0, Mathf.Tau, 64, PrimaryBlue * 0.3f, 1.5f);
            DrawArc(center, RadarRadius, 0, Mathf.Tau, 64, PrimaryBlue * 0.8f, 2.0f);

            // Crosshair lines
            DrawLine(new Vector2(-RadarRadius, 0), new Vector2(RadarRadius, 0), PrimaryBlue * 0.4f, 1.0f);
            DrawLine(new Vector2(0, -RadarRadius), new Vector2(0, RadarRadius), PrimaryBlue * 0.4f, 1.0f);

            // Rotating sweep beam
            Vector2 sweepEnd = center + new Vector2(Mathf.Cos(_sweepAngle), Mathf.Sin(_sweepAngle)) * RadarRadius;
            DrawLine(center, sweepEnd, CyanAccent * 0.8f, 2.0f);

            // Draw simulated blip
            Vector2 blipPos = center + new Vector2(60, -90);
            DrawCircle(blipPos, 5.0f, HostileRed);
            DrawArc(blipPos, 12.0f, 0, Mathf.Tau, 16, HostileRed * 0.4f, 1.5f);
        }
    }
}
