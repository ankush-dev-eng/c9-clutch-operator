use serde::{Deserialize, Serialize};

#[derive(Debug, Clone, Copy, PartialEq, Serialize, Deserialize)]
pub struct MouseSample {
    pub x: f64,
    pub y: f64,
    pub timestamp_ms: f64,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
pub enum ReflexTier {
    LightningGod, // < 200ms
    Tier1Pro,     // 200ms - 260ms
    Challenger,   // 260ms - 340ms
    Diamond,      // 340ms - 450ms
    Rookie,       // > 450ms
}

impl ReflexTier {
    pub fn as_str(&self) -> &'static str {
        match self {
            ReflexTier::LightningGod => "⚡ CLUTCH GOD (Top 0.1% Esports Reflex)",
            ReflexTier::Tier1Pro => "🏆 Cloud9 VCT Main Roster Starter",
            ReflexTier::Challenger => "🎯 Challenger Tier 1 Operator",
            ReflexTier::Diamond => "🛡 Diamond Tactical Anchor",
            ReflexTier::Rookie => "🌱 Cloud9 Academy Recruit",
        }
    }
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct FlickBenchmarkResult {
    pub reaction_time_ms: f64,
    pub total_distance_px: f64,
    pub straight_line_distance_px: f64,
    pub peak_velocity_px_ms: f64,
    pub avg_velocity_px_ms: f64,
    pub linearity_ratio: f64, // 1.0 is perfectly straight flick, < 0.7 indicates overshooting or curved drift
    pub fitts_index_of_difficulty: f64, // log2(D/W + 1)
    pub fitts_throughput_bps: f64,      // ID / (reaction_time in seconds)
    pub tier: ReflexTier,
    pub tier_description: String,
    pub sample_count: usize,
}
