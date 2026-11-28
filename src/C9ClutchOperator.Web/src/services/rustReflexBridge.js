/**
 * High-Precision Sub-Millisecond Reflex & Flick Benchmark Engine
 * Matches the Rust c9-reflex-core architecture:
 * - Linearity Ratio: Straight-line distance / Total traversed path
 * - Peak Flick Velocity: px / ms
 * - Fitts's Law Index of Difficulty: ID = log2(D / W + 1)
 * - Throughput: ID / (Reaction Time in seconds) -> bits per second (bps)
 */

export class RustReflexBridge {
  constructor() {
    this.samples = [];
    this.stimulusTimestamp = null;
    this.targetPos = null;
    this.targetRadius = 28.0;
  }

  startStimulus(timestampMs, targetX, targetY, targetRadius = 28.0) {
    this.samples = [];
    this.stimulusTimestamp = timestampMs;
    this.targetPos = { x: targetX, y: targetY };
    this.targetRadius = Math.max(5.0, targetRadius);
  }

  recordPointerMove(x, y, timestampMs) {
    this.samples.push({ x, y, timestampMs });
  }

  evaluateFlick(clickTimestampMs) {
    if (!this.stimulusTimestamp) {
      return null;
    }

    const reactionTimeMs = Math.max(1.0, clickTimestampMs - this.stimulusTimestamp);

    if (this.samples.length < 2) {
      const tier = this.classifyTier(reactionTimeMs);
      return {
        reactionTimeMs: Math.round(reactionTimeMs * 10) / 10,
        totalDistancePx: 0.0,
        straightLineDistancePx: 0.0,
        peakVelocityPxMs: 0.0,
        avgVelocityPxMs: 0.0,
        linearityRatio: 1.0,
        fittsId: 1.0,
        fittsThroughputBps: Math.round((1.0 / (reactionTimeMs / 1000.0)) * 10) / 10,
        tier: tier.name,
        tierDescription: tier.desc,
        sampleCount: this.samples.length
      };
    }

    let totalDistance = 0.0;
    let peakVelocity = 0.0;

    for (let i = 1; i < this.samples.length; i++) {
      const p1 = this.samples[i - 1];
      const p2 = this.samples[i];
      const dx = p2.x - p1.x;
      const dy = p2.y - p1.y;
      const dt = Math.abs(p2.timestampMs - p1.timestampMs);
      const dist = Math.hypot(dx, dy);
      totalDistance += dist;

      if (dt > 0.001) {
        const vel = dist / dt; // px per ms
        if (vel > peakVelocity) peakVelocity = vel;
      }
    }

    const first = this.samples[0];
    const last = this.samples[this.samples.length - 1];
    const straightLineDistance = Math.hypot(last.x - first.x, last.y - first.y);
    const linearityRatio = totalDistance > 0.001 
      ? Math.min(1.0, Math.max(0.0, straightLineDistance / totalDistance)) 
      : 1.0;

    const avgVelocity = totalDistance / reactionTimeMs;

    // Fitts's Law Shannon Formulation: ID = log2(D / W + 1)
    const targetWidth = this.targetRadius * 2.0;
    const distanceToTarget = this.targetPos 
      ? Math.hypot(this.targetPos.x - first.x, this.targetPos.y - first.y)
      : straightLineDistance;

    const id = Math.log2(distanceToTarget / targetWidth + 1.0);
    const movementTimeSec = reactionTimeMs / 1000.0;
    const throughput = movementTimeSec > 0.001 ? id / movementTimeSec : 0.0;

    const tier = this.classifyTier(reactionTimeMs);

    return {
      reactionTimeMs: Math.round(reactionTimeMs * 10) / 10,
      totalDistancePx: Math.round(totalDistance * 10) / 10,
      straightLineDistancePx: Math.round(straightLineDistance * 10) / 10,
      peakVelocityPxMs: Math.round(peakVelocity * 100) / 100,
      avgVelocityPxMs: Math.round(avgVelocity * 100) / 100,
      linearityRatio: Math.round(linearityRatio * 1000) / 1000,
      fittsId: Math.round(id * 100) / 100,
      fittsThroughputBps: Math.round(throughput * 10) / 10,
      tier: tier.name,
      tierDescription: tier.desc,
      sampleCount: this.samples.length
    };
  }

  classifyTier(reactionTimeMs) {
    if (reactionTimeMs <= 200.0) {
      return { name: "LightningGod", desc: "⚡ CLUTCH GOD (Top 0.1% Esports Reflex)" };
    }
    if (reactionTimeMs <= 260.0) {
      return { name: "Tier1Pro", desc: "🏆 Cloud9 VCT Main Roster Starter" };
    }
    if (reactionTimeMs <= 340.0) {
      return { name: "Challenger", desc: "🎯 Challenger Tier 1 Operator" };
    }
    if (reactionTimeMs <= 450.0) {
      return { name: "Diamond", desc: "🛡 Diamond Tactical Anchor" };
    }
    return { name: "Rookie", desc: "🌱 Cloud9 Academy Recruit" };
  }
}

export const rustReflex = new RustReflexBridge();
