import React, { useRef, useEffect, useState } from 'react';
import { sound } from '../audio/SoundSystem';
import { rustReflex } from '../services/rustReflexBridge';

export default function TacticalRadarCanvas({
  scenario,
  isAimRound,
  onAimTargetHit,
  onAimTargetMiss,
  isKiosk
}) {
  const canvasRef = useRef(null);
  const [targetHitState, setTargetHitState] = useState(null); // { x, y, latencyMs, text, rustMetrics }
  const [liveRustTelemetry, setLiveRustTelemetry] = useState(null);
  const targetStartTimeRef = useRef(null);

  useEffect(() => {
    const canvas = canvasRef.current;
    if (!canvas) return;
    const ctx = canvas.getContext('2d');
    let animationFrameId;
    let sweepAngle = 0;

    const now = performance.now();
    targetStartTimeRef.current = now;
    setTargetHitState(null);
    setLiveRustTelemetry(null);

    // Initialize Rust reflex tracking
    if (isAimRound && scenario?.aimTarget) {
      const centerX = canvas.width / 2;
      const centerY = canvas.height / 2;
      const maxRadius = Math.min(canvas.width, canvas.height) * 0.44;
      const tx = centerX + (scenario.aimTarget.normalizedX - 0.5) * maxRadius * 1.8;
      const ty = centerY + (scenario.aimTarget.normalizedY - 0.5) * maxRadius * 1.8;
      rustReflex.startStimulus(now, tx, ty, scenario.aimTarget.radiusPx || 28);
    }

    const render = () => {
      const width = canvas.width;
      const height = canvas.height;
      const centerX = width / 2;
      const centerY = height / 2;
      const maxRadius = Math.min(width, height) * 0.44;

      // 1. Clear background
      ctx.fillStyle = '#060E1A';
      ctx.fillRect(0, 0, width, height);

      // 2. Tactical grid lines
      ctx.strokeStyle = 'rgba(0, 163, 224, 0.08)';
      ctx.lineWidth = 1;
      const gridSize = 40;
      for (let x = 0; x < width; x += gridSize) {
        ctx.beginPath();
        ctx.moveTo(x, 0);
        ctx.lineTo(x, height);
        ctx.stroke();
      }
      for (let y = 0; y < height; y += gridSize) {
        ctx.beginPath();
        ctx.moveTo(0, y);
        ctx.lineTo(width, y);
        ctx.stroke();
      }

      // 3. Concentric radar rings
      const rings = [0.25, 0.5, 0.75, 1.0];
      rings.forEach((ratio, idx) => {
        ctx.beginPath();
        ctx.arc(centerX, centerY, maxRadius * ratio, 0, Math.PI * 2);
        ctx.strokeStyle = idx === 3 ? 'rgba(0, 163, 224, 0.35)' : 'rgba(0, 163, 224, 0.15)';
        ctx.lineWidth = idx === 3 ? 2 : 1;
        ctx.stroke();

        ctx.fillStyle = 'rgba(0, 163, 224, 0.4)';
        ctx.font = '10px "JetBrains Mono", monospace';
        ctx.fillText(`${idx * 25 + 25}m`, centerX + 6, centerY - maxRadius * ratio + 12);
      });

      // 4. Radar cross-axes
      ctx.beginPath();
      ctx.moveTo(centerX - maxRadius, centerY);
      ctx.lineTo(centerX + maxRadius, centerY);
      ctx.moveTo(centerX, centerY - maxRadius);
      ctx.lineTo(centerX, centerY + maxRadius);
      ctx.strokeStyle = 'rgba(0, 163, 224, 0.2)';
      ctx.stroke();

      // 5. Sweep Beam
      sweepAngle += 0.025;
      if (sweepAngle > Math.PI * 2) sweepAngle = 0;

      const sweepGradient = ctx.createRadialGradient(centerX, centerY, 5, centerX, centerY, maxRadius);
      sweepGradient.addColorStop(0, 'rgba(0, 240, 255, 0.25)');
      sweepGradient.addColorStop(1, 'rgba(0, 163, 224, 0.0)');

      ctx.save();
      ctx.beginPath();
      ctx.moveTo(centerX, centerY);
      ctx.arc(centerX, centerY, maxRadius, sweepAngle - 0.35, sweepAngle);
      ctx.closePath();
      ctx.fillStyle = sweepGradient;
      ctx.fill();
      ctx.restore();

      // 6. Draw blips
      if (scenario?.radarPings) {
        scenario.radarPings.forEach((ping) => {
          const px = centerX + (ping.x - 0.5) * maxRadius * 1.8;
          const py = centerY + (ping.y - 0.5) * maxRadius * 1.8;

          ctx.beginPath();
          ctx.arc(px, py, 14, 0, Math.PI * 2);
          ctx.fillStyle = ping.hostile ? 'rgba(255, 51, 102, 0.2)' : 'rgba(0, 240, 255, 0.2)';
          ctx.fill();

          ctx.beginPath();
          ctx.arc(px, py, 5, 0, Math.PI * 2);
          ctx.fillStyle = ping.hostile ? '#FF3366' : '#00F0FF';
          ctx.fill();

          ctx.fillStyle = ping.hostile ? '#FF8099' : '#80F8FF';
          ctx.font = '11px "Inter", sans-serif';
          ctx.fillText(ping.label, px + 8, py + 4);
        });
      }

      // 7. Interactive Aim Target
      if (isAimRound && scenario?.aimTarget && !targetHitState) {
        const target = scenario.aimTarget;
        const tx = centerX + (target.normalizedX - 0.5) * maxRadius * 1.8;
        const ty = centerY + (target.normalizedY - 0.5) * maxRadius * 1.8;
        const radius = target.radiusPx || 28;

        const pulse = Math.sin(Date.now() * 0.01) * 3;
        ctx.beginPath();
        ctx.arc(tx, ty, radius + pulse, 0, Math.PI * 2);
        ctx.strokeStyle = '#FF3366';
        ctx.lineWidth = 2.5;
        ctx.stroke();

        ctx.fillStyle = 'rgba(255, 51, 102, 0.3)';
        ctx.fill();

        ctx.strokeStyle = '#FFFFFF';
        ctx.lineWidth = 1.5;
        ctx.beginPath();
        ctx.moveTo(tx - radius * 0.7, ty);
        ctx.lineTo(tx + radius * 0.7, ty);
        ctx.moveTo(tx, ty - radius * 0.7);
        ctx.lineTo(tx, ty + radius * 0.7);
        ctx.stroke();

        ctx.beginPath();
        ctx.arc(tx, ty, 6, 0, Math.PI * 2);
        ctx.fillStyle = '#FFFFFF';
        ctx.fill();

        ctx.fillStyle = '#FF3366';
        ctx.font = 'bold 11px "JetBrains Mono", monospace';
        ctx.fillText('HEADSHOT FLICK (CLICK!)', tx - 65, ty - radius - 8);
      }

      // 8. Hit Feedback Effect
      if (targetHitState) {
        ctx.save();
        ctx.fillStyle = '#00F0FF';
        ctx.font = 'bold 22px "JetBrains Mono", monospace';
        ctx.textAlign = 'center';
        ctx.fillText(targetHitState.text, targetHitState.x, targetHitState.y - 15);

        ctx.fillStyle = '#FFFFFF';
        ctx.font = '14px "JetBrains Mono", monospace';
        ctx.fillText(`${targetHitState.latencyMs}ms REFLEX`, targetHitState.x, targetHitState.y + 12);

        if (targetHitState.rustMetrics) {
          ctx.fillStyle = '#38BDF8';
          ctx.font = '11px "JetBrains Mono", monospace';
          ctx.fillText(`RUST WASM: ${targetHitState.rustMetrics.fittsThroughputBps} bps | LINEARITY: ${(targetHitState.rustMetrics.linearityRatio * 100).toFixed(0)}%`, targetHitState.x, targetHitState.y + 32);
        }
        ctx.restore();
      }

      // 9. Overlay Map Coordinates & Rust Telemetry Engine Status
      ctx.fillStyle = 'rgba(148, 163, 184, 0.7)';
      ctx.font = '10px "JetBrains Mono", monospace';
      ctx.textAlign = 'left';
      ctx.fillText(`MAP: ${scenario?.mapName?.toUpperCase()} | RADAR 144Hz | RUST WASM ENGINE ACTIVE`, 16, 22);
      ctx.textAlign = 'right';
      ctx.fillText(`FITTS MODEL: ACTIVE | PACKET_LOSS: 0.0%`, width - 16, 22);

      animationFrameId = requestAnimationFrame(render);
    };

    render();

    return () => {
      cancelAnimationFrame(animationFrameId);
    };
  }, [scenario, isAimRound, targetHitState]);

  // Handle Mouse Move for Rust Trajectory Tracking
  const handleMouseMove = (e) => {
    if (!isAimRound || !scenario?.aimTarget || targetHitState) return;
    const canvas = canvasRef.current;
    if (!canvas) return;
    const rect = canvas.getBoundingClientRect();
    const x = (e.clientX - rect.left) * (canvas.width / rect.width);
    const y = (e.clientY - rect.top) * (canvas.height / rect.height);
    rustReflex.recordPointerMove(x, y, performance.now());
  };

  // Handle Target Click / Flick
  const handleCanvasClick = (e) => {
    if (!isAimRound || !scenario?.aimTarget || targetHitState) return;

    const canvas = canvasRef.current;
    if (!canvas) return;
    const rect = canvas.getBoundingClientRect();
    const clickX = (e.clientX - rect.left) * (canvas.width / rect.width);
    const clickY = (e.clientY - rect.top) * (canvas.height / rect.height);

    const centerX = canvas.width / 2;
    const centerY = canvas.height / 2;
    const maxRadius = Math.min(canvas.width, canvas.height) * 0.44;

    const target = scenario.aimTarget;
    const tx = centerX + (target.normalizedX - 0.5) * maxRadius * 1.8;
    const ty = centerY + (target.normalizedY - 0.5) * maxRadius * 1.8;
    const radius = target.radiusPx || 28;

    const dist = Math.hypot(clickX - tx, clickY - ty);

    const now = performance.now();
    const rustMetrics = rustReflex.evaluateFlick(now);
    const latencyMs = rustMetrics ? rustMetrics.reactionTimeMs : (targetStartTimeRef.current ? Math.round(now - targetStartTimeRef.current) : 240);

    if (dist <= radius) {
      sound.playFlickCrack();
      setTargetHitState({
        x: tx,
        y: ty,
        latencyMs,
        text: latencyMs <= 220 ? '⚡ CLUTCH GOD!' : '🎯 HEADSHOT!',
        rustMetrics
      });
      if (onAimTargetHit) {
        onAimTargetHit(latencyMs, rustMetrics);
      }
    } else {
      sound.playMiss();
      if (onAimTargetMiss) {
        onAimTargetMiss(latencyMs);
      }
    }
  };

  return (
    <div className="relative w-full h-full flex items-center justify-center overflow-hidden rounded-xl bg-c9-dark/80 border border-c9-blue/30 tactical-cursor shadow-2xl">
      <canvas
        ref={canvasRef}
        width={800}
        height={500}
        onClick={handleCanvasClick}
        onMouseMove={handleMouseMove}
        className="w-full h-full object-contain"
      />
      <div className="absolute top-2 left-2 w-4 h-4 border-t-2 border-l-2 border-c9-blue/60 pointer-events-none" />
      <div className="absolute top-2 right-2 w-4 h-4 border-t-2 border-r-2 border-c9-blue/60 pointer-events-none" />
      <div className="absolute bottom-2 left-2 w-4 h-4 border-b-2 border-l-2 border-c9-blue/60 pointer-events-none" />
      <div className="absolute bottom-2 right-2 w-4 h-4 border-b-2 border-r-2 border-c9-blue/60 pointer-events-none" />
    </div>
  );
}
