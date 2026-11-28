pub mod models;

use models::{FlickBenchmarkResult, MouseSample, ReflexTier};

pub struct ReflexEngine {
    samples: Vec<MouseSample>,
    target_pos: Option<(f64, f64)>,
    target_radius_px: f64,
    stimulus_timestamp_ms: Option<f64>,
}

impl Default for ReflexEngine {
    fn default() -> Self {
        Self::new()
    }
}

impl ReflexEngine {
    pub fn new() -> Self {
        Self {
            samples: Vec::with_capacity(512),
            target_pos: None,
            target_radius_px: 28.0,
            stimulus_timestamp_ms: None,
        }
    }

    /// Reset internal sample buffer and record stimulus appearance timestamp
    pub fn start_stimulus(&mut self, stimulus_time_ms: f64, target_x: f64, target_y: f64, target_radius: f64) {
        self.samples.clear();
        self.stimulus_timestamp_ms = Some(stimulus_time_ms);
        self.target_pos = Some((target_x, target_y));
        self.target_radius_px = target_radius.max(5.0);
    }

    /// Record a high-frequency pointer position sample
    pub fn push_sample(&mut self, x: f64, y: f64, timestamp_ms: f64) {
        self.samples.push(MouseSample {
            x,
            y,
            timestamp_ms,
        });
    }

    /// Finalize flick analysis when user clicks or eliminates target
    pub fn evaluate_flick(&self, click_time_ms: f64) -> Result<FlickBenchmarkResult, &'static str> {
        let stimulus_start = match self.stimulus_timestamp_ms {
            Some(t) => t,
            None => return Err("Stimulus was not initialized via start_stimulus"),
        };

        let reaction_time_ms = (click_time_ms - stimulus_start).max(1.0);

        if self.samples.len() < 2 {
            // Minimal single-point fallback
            let tier = Self::classify_tier(reaction_time_ms);
            return Ok(FlickBenchmarkResult {
                reaction_time_ms,
                total_distance_px: 0.0,
                straight_line_distance_px: 0.0,
                peak_velocity_px_ms: 0.0,
                avg_velocity_px_ms: 0.0,
                linearity_ratio: 1.0,
                fitts_index_of_difficulty: 1.0,
                fitts_throughput_bps: 1.0 / (reaction_time_ms / 1000.0),
                tier,
                tier_description: tier.as_str().to_string(),
                sample_count: self.samples.len(),
            });
        }

        // 1. Calculate path distances and peak velocities
        let mut total_distance_px = 0.0;
        let mut peak_velocity = 0.0;

        for window in self.samples.windows(2) {
            let p1 = window[0];
            let p2 = window[1];

            let dx = p2.x - p1.x;
            let dy = p2.y - p1.y;
            let dt = (p2.timestamp_ms - p1.timestamp_ms).abs();

            let dist = (dx * dx + dy * dy).sqrt();
            total_distance_px += dist;

            if dt > 0.001 {
                let velocity = dist / dt; // px per ms
                if velocity > peak_velocity {
                    peak_velocity = velocity;
                }
            }
        }

        let first = self.samples.first().unwrap();
        let last = self.samples.last().unwrap();
        let straight_dx = last.x - first.x;
        let straight_dy = last.y - first.y;
        let straight_line_distance_px = (straight_dx * straight_dx + straight_dy * straight_dy).sqrt();

        // 2. Linearity score: straight-line distance divided by total traversed distance
        let linearity_ratio = if total_distance_px > 0.001 {
            (straight_line_distance_px / total_distance_px).clamp(0.0, 1.0)
        } else {
            1.0
        };

        let avg_velocity = if reaction_time_ms > 0.001 {
            total_distance_px / reaction_time_ms
        } else {
            0.0
        };

        // 3. Fitts's Law Index of Difficulty (Shannon formulation):
        // ID = log2(D / W + 1)
        let target_width = self.target_radius_px * 2.0;
        let distance_to_target = if let Some((tx, ty)) = self.target_pos {
            let ddx = tx - first.x;
            let ddy = ty - first.y;
            (ddx * ddx + ddy * ddy).sqrt()
        } else {
            straight_line_distance_px
        };

        let id = (distance_to_target / target_width + 1.0).log2();
        let movement_time_sec = reaction_time_ms / 1000.0;
        let fitts_throughput_bps = id / movement_time_sec;

        let tier = Self::classify_tier(reaction_time_ms);

        Ok(FlickBenchmarkResult {
            reaction_time_ms: (reaction_time_ms * 10.0).round() / 10.0,
            total_distance_px: (total_distance_px * 10.0).round() / 10.0,
            straight_line_distance_px: (straight_line_distance_px * 10.0).round() / 10.0,
            peak_velocity_px_ms: (peak_velocity * 100.0).round() / 100.0,
            avg_velocity_px_ms: (avg_velocity * 100.0).round() / 100.0,
            linearity_ratio: (linearity_ratio * 1000.0).round() / 1000.0,
            fitts_index_of_difficulty: (id * 100.0).round() / 100.0,
            fitts_throughput_bps: (fitts_throughput_bps * 10.0).round() / 10.0,
            tier,
            tier_description: tier.as_str().to_string(),
            sample_count: self.samples.len(),
        })
    }

    pub fn classify_tier(reaction_time_ms: f64) -> ReflexTier {
        if reaction_time_ms <= 200.0 {
            ReflexTier::LightningGod
        } else if reaction_time_ms <= 260.0 {
            ReflexTier::Tier1Pro
        } else if reaction_time_ms <= 340.0 {
            ReflexTier::Challenger
        } else if reaction_time_ms <= 450.0 {
            ReflexTier::Diamond
        } else {
            ReflexTier::Rookie
        }
    }
}

// C-ABI / WASM bridge helper function for web or C# P/Invoke integration
pub fn benchmark_flick_json(json_samples: &str, stimulus_time: f64, click_time: f64, target_x: f64, target_y: f64, target_radius: f64) -> String {
    let samples: Vec<MouseSample> = match serde_json::from_str(json_samples) {
        Ok(s) => s,
        Err(e) => return format!("{{\"error\": \"Invalid samples JSON: {}\"}}", e),
    };

    let mut engine = ReflexEngine::new();
    engine.start_stimulus(stimulus_time, target_x, target_y, target_radius);
    for sample in samples {
        engine.push_sample(sample.x, sample.y, sample.timestamp_ms);
    }

    match engine.evaluate_flick(click_time) {
        Ok(result) => serde_json::to_string(&result).unwrap_or_else(|_| "{}".to_string()),
        Err(err) => format!("{{\"error\": \"{}\"}}", err),
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn test_perfect_straight_flick() {
        let mut engine = ReflexEngine::new();
        engine.start_stimulus(1000.0, 500.0, 500.0, 25.0);

        // Linear interpolation from (100, 100) to (500, 500) over 180ms
        for i in 0..=10 {
            let progress = i as f64 / 10.0;
            let x = 100.0 + (500.0 - 100.0) * progress;
            let y = 100.0 + (500.0 - 100.0) * progress;
            let t = 1000.0 + 180.0 * progress;
            engine.push_sample(x, y, t);
        }

        let result = engine.evaluate_flick(1180.0).expect("Flick should succeed");

        assert_eq!(result.reaction_time_ms, 180.0);
        assert_eq!(result.tier, ReflexTier::LightningGod);
        assert!((result.linearity_ratio - 1.0).abs() < 0.01, "Linearity must be ~1.0 for straight line");
        assert!(result.fitts_throughput_bps > 10.0, "Throughput should be high for 180ms flick");
    }

    #[test]
    fn test_tier_classification() {
        assert_eq!(ReflexEngine::classify_tier(175.0), ReflexTier::LightningGod);
        assert_eq!(ReflexEngine::classify_tier(230.0), ReflexTier::Tier1Pro);
        assert_eq!(ReflexEngine::classify_tier(300.0), ReflexTier::Challenger);
        assert_eq!(ReflexEngine::classify_tier(400.0), ReflexTier::Diamond);
        assert_eq!(ReflexEngine::classify_tier(520.0), ReflexTier::Rookie);
    }

    #[test]
    fn test_json_bridge() {
        let json_input = r#"[
            {"x": 100.0, "y": 100.0, "timestamp_ms": 1000.0},
            {"x": 300.0, "y": 300.0, "timestamp_ms": 1100.0},
            {"x": 500.0, "y": 500.0, "timestamp_ms": 1220.0}
        ]"#;

        let output = benchmark_flick_json(json_input, 1000.0, 1220.0, 500.0, 500.0, 28.0);
        assert!(output.contains("\"reaction_time_ms\":220.0"));
        assert!(output.contains("\"tier\":\"Tier1Pro\""));
    }
}
