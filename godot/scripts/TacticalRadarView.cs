using Godot;
using System;
using System.Collections.Generic;

namespace C9ClutchOperator.GodotGame
{
    public struct RadarBlip
    {
        public Vector2 Offset;
        public Color BlipColor;
        public string Label;
        public bool IsTarget;
        public float Radius;
    }

    public partial class TacticalRadarView : Node2D
    {
        [Signal] public delegate void TargetHitEventHandler(int latencyMs);
        [Signal] public delegate void TargetMissEventHandler();

        [Export] public float RadarRadius = 240.0f;
        [Export] public Color PrimaryBlue = new Color("#00A3E0");
        [Export] public Color CyanAccent = new Color("#00F0FF");
        [Export] public Color HostileRed = new Color("#FF3366");

        private float _sweepAngle = 0.0f;
        private float _pulseTimer = 0.0f;
        private readonly List<RadarBlip> _blips = new();
        private ulong _targetSpawnTimeMs = 0;
        private bool _targetActive = false;

        public override void _Ready()
        {
            SetProcessInput(true);
            LoadDefaultBlips();
        }

        public void LoadDefaultBlips()
        {
            _blips.Clear();
            _blips.Add(new RadarBlip { Offset = new Vector2(70, -110), BlipColor = HostileRed, Label = "A-Main (Hostiles x3)", IsTarget = true, Radius = 24.0f });
            _blips.Add(new RadarBlip { Offset = new Vector2(-120, -40), BlipColor = HostileRed, Label = "Mid Choke Lurk", IsTarget = false, Radius = 10.0f });
            _blips.Add(new RadarBlip { Offset = new Vector2(140, 90), BlipColor = CyanAccent, Label = "B-Site Anchor (Team)", IsTarget = false, Radius = 8.0f });
            _targetSpawnTimeMs = Time.GetTicksMsec();
            _targetActive = true;
        }

        public override void _Process(double delta)
        {
            _sweepAngle += (float)delta * 2.8f;
            if (_sweepAngle > Mathf.Tau) _sweepAngle -= Mathf.Tau;

            _pulseTimer += (float)delta * 4.0f;
            QueueRedraw();
        }

        public override void _Input(InputEvent @event)
        {
            if (@event is InputEventMouseButton mouseEvent && mouseEvent.Pressed && mouseEvent.ButtonIndex == MouseButton.Left)
            {
                Vector2 localClick = ToLocal(mouseEvent.Position);

                // Check if target was clicked
                if (_targetActive)
                {
                    foreach (var blip in _blips)
                    {
                        if (blip.IsTarget && localClick.DistanceTo(blip.Offset) <= blip.Radius + 10.0f)
                        {
                            ulong now = Time.GetTicksMsec();
                            int latency = (int)(now - _targetSpawnTimeMs);
                            _targetActive = false;
                            EmitSignal(SignalName.TargetHit, latency);
                            return;
                        }
                    }
                }
            }
        }

        public override void _Draw()
        {
            Vector2 center = Vector2.Zero;

            // 1. Radar background circle
            DrawCircle(center, RadarRadius, new Color(0.015f, 0.04f, 0.08f, 0.95f));

            // 2. Concentric range rings
            DrawArc(center, RadarRadius * 0.25f, 0, Mathf.Tau, 32, PrimaryBlue * 0.2f, 1.0f);
            DrawArc(center, RadarRadius * 0.50f, 0, Mathf.Tau, 48, PrimaryBlue * 0.25f, 1.0f);
            DrawArc(center, RadarRadius * 0.75f, 0, Mathf.Tau, 64, PrimaryBlue * 0.35f, 1.2f);
            DrawArc(center, RadarRadius, 0, Mathf.Tau, 64, PrimaryBlue * 0.85f, 2.0f);

            // Distance labels
            DrawString(ThemeDB.FallbackFont, center + new Vector2(RadarRadius * 0.25f + 4, 12), "15m", HorizontalAlignment.Left, -1, 10, PrimaryBlue * 0.5f);
            DrawString(ThemeDB.FallbackFont, center + new Vector2(RadarRadius * 0.50f + 4, 12), "30m", HorizontalAlignment.Left, -1, 10, PrimaryBlue * 0.5f);
            DrawString(ThemeDB.FallbackFont, center + new Vector2(RadarRadius * 0.75f + 4, 12), "45m", HorizontalAlignment.Left, -1, 10, PrimaryBlue * 0.5f);

            // 3. Coordinate axes
            DrawLine(new Vector2(-RadarRadius, 0), new Vector2(RadarRadius, 0), PrimaryBlue * 0.25f, 1.0f);
            DrawLine(new Vector2(0, -RadarRadius), new Vector2(0, RadarRadius), PrimaryBlue * 0.25f, 1.0f);

            // 4. Rotating sweep beam
            Vector2 sweepEnd = center + new Vector2(Mathf.Cos(_sweepAngle), Mathf.Sin(_sweepAngle)) * RadarRadius;
            DrawLine(center, sweepEnd, CyanAccent * 0.9f, 2.5f);

            // 5. Draw blips
            foreach (var blip in _blips)
            {
                float pulse = Mathf.Sin(_pulseTimer) * 3.0f;

                if (blip.IsTarget && _targetActive)
                {
                    // High-visibility flick target
                    DrawArc(blip.Offset, blip.Radius + pulse, 0, Mathf.Tau, 24, HostileRed, 2.5f);
                    DrawCircle(blip.Offset, 5.0f, Colors.White);
                    DrawString(ThemeDB.FallbackFont, blip.Offset + new Vector2(-40, -blip.Radius - 8), "FLICK TARGET (CLICK)", HorizontalAlignment.Center, -1, 11, HostileRed);
                }
                else
                {
                    DrawCircle(blip.Offset, 4.0f, blip.BlipColor);
                    DrawArc(blip.Offset, 10.0f, 0, Mathf.Tau, 16, blip.BlipColor * 0.4f, 1.2f);
                    DrawString(ThemeDB.FallbackFont, blip.Offset + new Vector2(8, 4), blip.Label, HorizontalAlignment.Left, -1, 10, blip.BlipColor * 0.8f);
                }
            }
        }
    }
}
