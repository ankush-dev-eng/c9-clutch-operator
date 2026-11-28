import React, { useState, useEffect, useRef } from 'react';
import HUDHeader from './components/HUDHeader';
import TacticalRadarCanvas from './components/TacticalRadarCanvas';
import ActionControlPad from './components/ActionControlPad';
import ClutchDefusalModal from './components/ClutchDefusalModal';
import PostGameReport from './components/PostGameReport';
import BoothLeaderboardDrawer from './components/BoothLeaderboardDrawer';
import { TACTICAL_SCENARIOS, INITIAL_LEADERBOARD } from './data/scenarios';
import { sound } from './audio/SoundSystem';
import { Play, Trophy, ShieldAlert, Zap, Radio, Sparkles } from 'lucide-react';

const TOTAL_SESSION_SECONDS = 60.0;

export default function App() {
  // Game State
  const [gameState, setGameState] = useState('START'); // 'START', 'PLAYING', 'ROUND_FEEDBACK', 'GAME_OVER'
  const [currentRoundIndex, setCurrentRoundIndex] = useState(0);
  const [timeRemaining, setTimeRemaining] = useState(TOTAL_SESSION_SECONDS);
  const [score, setScore] = useState(0);
  const [streak, setStreak] = useState(0);
  const [maxStreak, setMaxStreak] = useState(0);
  const [multiplier, setMultiplier] = useState(1.0);
  const [hype, setHype] = useState(50);
  const [history, setHistory] = useState([]);
  const [isMuted, setIsMuted] = useState(false);
  const [isKiosk, setIsKiosk] = useState(false);
  const [isLeaderboardOpen, setIsLeaderboardOpen] = useState(false);
  const [leaderboard, setLeaderboard] = useState(() => {
    const saved = localStorage.getItem('c9_clutch_leaderboard');
    return saved ? JSON.parse(saved) : INITIAL_LEADERBOARD;
  });

  // Round timing
  const roundStartTimeRef = useRef(null);
  const [roundFeedback, setRoundFeedback] = useState(null); // { text, points, isSuccess }

  const currentScenario = TACTICAL_SCENARIOS[currentRoundIndex] || TACTICAL_SCENARIOS[0];

  // Global 60s Timer Loop
  useEffect(() => {
    let timerId;
    if (gameState === 'PLAYING') {
      timerId = setInterval(() => {
        setTimeRemaining((prev) => {
          const next = prev - 0.1;
          if (next <= 10 && next > 0 && Math.round(next * 10) % 10 === 0) {
            sound.playTimerTick(true);
          } else if (next > 10 && Math.round(next * 10) % 20 === 0) {
            sound.playTimerTick(false);
          }

          if (next <= 0) {
            clearInterval(timerId);
            handleGameOver();
            return 0.0;
          }
          return Math.round(next * 10) / 10;
        });
      }, 100);
    }
    return () => clearInterval(timerId);
  }, [gameState]);

  // Start New 60s Session
  const startSession = () => {
    sound.init();
    sound.playClick();
    setGameState('PLAYING');
    setCurrentRoundIndex(0);
    setTimeRemaining(TOTAL_SESSION_SECONDS);
    setScore(0);
    setStreak(0);
    setMaxStreak(0);
    setMultiplier(1.0);
    setHype(60);
    setHistory([]);
    setRoundFeedback(null);
    roundStartTimeRef.current = Date.now();
  };

  // Keyboard shortcut listener for actions 1, 2, 3, 4
  useEffect(() => {
    const handleKeyDown = (e) => {
      if (gameState === 'START' && e.code === 'Space') {
        e.preventDefault();
        startSession();
        return;
      }

      if (gameState !== 'PLAYING') return;

      const key = e.key;
      const matchedAction = currentScenario.actions?.find((a) => a.key === key);
      if (matchedAction) {
        handleActionSelected(matchedAction);
      }
    };

    window.addEventListener('keydown', handleKeyDown);
    return () => window.removeEventListener('keydown', handleKeyDown);
  }, [gameState, currentScenario, multiplier]);

  // Action Selection (Tactical Decision)
  const handleActionSelected = (action) => {
    const now = Date.now();
    const responseTimeMs = roundStartTimeRef.current ? now - roundStartTimeRef.current : 350;

    let points = action.points;
    let isSuccess = action.isOptimal;

    // Reaction speed bonus
    let speedBonus = 1.0;
    if (responseTimeMs <= 250) speedBonus = 1.5;
    else if (responseTimeMs <= 400) speedBonus = 1.2;

    const roundPoints = isSuccess ? Math.round(points * multiplier * speedBonus) : 50;

    if (isSuccess) {
      sound.playFlickCrack();
      const nextStreak = streak + 1;
      setStreak(nextStreak);
      if (nextStreak > maxStreak) setMaxStreak(nextStreak);

      const nextMultiplier = nextStreak >= 4 ? 3.0 : nextStreak >= 3 ? 2.5 : nextStreak >= 2 ? 2.0 : 1.5;
      setMultiplier(nextMultiplier);
      setHype((prev) => Math.min(100, prev + 12));
      if (nextMultiplier >= 2.5) {
        sound.playCrowdCheer();
      }
    } else {
      sound.playMiss();
      setStreak(0);
      setMultiplier(1.0);
      setHype((prev) => Math.max(20, prev - 15));
    }

    setScore((prev) => prev + roundPoints);

    const record = {
      round: currentScenario.roundNumber,
      scenarioId: currentScenario.id,
      actionId: action.id,
      isSuccess,
      responseTimeMs,
      points: roundPoints
    };
    setHistory((prev) => [...prev, record]);

    // Show quick feedback banner
    setRoundFeedback({
      text: isSuccess ? (responseTimeMs <= 250 ? '⚡ CLUTCH GOD!' : '✔ TACTICAL SUCCESS') : '✖ SUB-OPTIMAL CALL',
      points: roundPoints,
      isSuccess,
      responseTimeMs
    });
    setGameState('ROUND_FEEDBACK');

    setTimeout(() => {
      advanceNextRound();
    }, 700);
  };

  // Target Hit in Aim/Flick Round
  const handleAimTargetHit = (latencyMs) => {
    const action = currentScenario.actions[0];
    handleActionSelected({
      ...action,
      points: action.points
    });
  };

  const handleAimTargetMiss = (latencyMs) => {
    sound.playMiss();
    setStreak(0);
    setMultiplier(1.0);
    setHype((prev) => Math.max(20, prev - 10));
  };

  // Defuse Round 5 Handlers
  const handleDefuseComplete = () => {
    const action = currentScenario.actions[0];
    handleActionSelected(action);
  };

  const handleDefuseFailed = () => {
    sound.playMiss();
    handleGameOver();
  };

  // Advance to next round or finish session
  const advanceNextRound = () => {
    if (currentRoundIndex + 1 < TACTICAL_SCENARIOS.length) {
      setCurrentRoundIndex((prev) => prev + 1);
      setGameState('PLAYING');
      setRoundFeedback(null);
      roundStartTimeRef.current = Date.now();
    } else {
      handleGameOver();
    }
  };

  // Game Over calculation
  const handleGameOver = () => {
    setGameState('GAME_OVER');
  };

  const calculateFinalSummary = () => {
    const totalCalls = history.length;
    const successfulCalls = history.filter((h) => h.isSuccess).length;
    const accuracy = totalCalls > 0 ? Math.round((successfulCalls / totalCalls) * 100) : 0;
    const avgResponseTime = totalCalls > 0 ? Math.round(history.reduce((a, b) => a + b.responseTimeMs, 0) / totalCalls) : 0;

    let rank = 'C';
    let rankTitle = 'Cloud9 Academy Recruit';
    if (score >= 12000 && accuracy >= 80 && avgResponseTime < 350) {
      rank = 'S+';
      rankTitle = 'Cloud9 Stage IGL & Major MVP';
    } else if (score >= 9000) {
      rank = 'S';
      rankTitle = 'Cloud9 VCT Main Roster Starter';
    } else if (score >= 6000) {
      rank = 'A';
      rankTitle = 'Challenger Tier 1 Tactical Operator';
    } else if (score >= 3000) {
      rank = 'B';
      rankTitle = 'Diamond Tactical Anchor';
    }

    return {
      totalScore: score,
      accuracy,
      avgResponseTime,
      maxStreak,
      rank,
      rankTitle
    };
  };

  // Save Score to Leaderboard
  const handleSaveToLeaderboard = (tag) => {
    const summary = calculateFinalSummary();
    const newEntry = {
      tag,
      score: summary.totalScore,
      accuracy: summary.accuracy,
      avgTime: summary.avgResponseTime,
      rank: summary.rank
    };
    const updated = [newEntry, ...leaderboard]
      .sort((a, b) => b.score - a.score)
      .slice(0, 10);
    setLeaderboard(updated);
    localStorage.setItem('c9_clutch_leaderboard', JSON.stringify(updated));
  };

  const handleClearLeaderboard = () => {
    setLeaderboard([]);
    localStorage.removeItem('c9_clutch_leaderboard');
  };

  return (
    <div className={`min-h-screen w-full flex flex-col justify-between bg-[#050B14] relative overflow-hidden ${isKiosk ? 'kiosk-fullscreen p-2' : ''}`}>
      {/* Scanline CRT overlay */}
      <div className="absolute inset-0 scanlines z-30 pointer-events-none" />

      {/* Top HUD Header */}
      <HUDHeader
        timeRemaining={timeRemaining}
        score={score}
        streak={streak}
        multiplier={multiplier}
        hype={hype}
        isMuted={isMuted}
        onToggleMute={() => setIsMuted(sound.toggleMute())}
        isKiosk={isKiosk}
        onToggleKiosk={() => setIsKiosk(!isKiosk)}
        onOpenLeaderboard={() => setIsLeaderboardOpen(true)}
        currentRound={gameState === 'START' ? 0 : currentRoundIndex + 1}
        totalRounds={TACTICAL_SCENARIOS.length}
      />

      {/* Main Game Surface */}
      <main className="flex-1 max-w-7xl w-full mx-auto p-4 md:p-6 flex flex-col justify-center items-center z-10 relative">
        {/* State 1: START SCREEN */}
        {gameState === 'START' && (
          <div className="w-full max-w-3xl glass-panel rounded-2xl border-2 border-c9-blue/40 p-8 text-center shadow-2xl relative overflow-hidden animate-in fade-in zoom-in-95 duration-300">
            <div className="inline-flex items-center gap-2 px-3.5 py-1.5 rounded-full bg-c9-blue/20 border border-c9-blue/40 text-c9-cyan font-mono text-xs font-bold tracking-widest uppercase mb-4">
              <Zap className="w-4 h-4 text-c9-cyan" /> CLOUD9 x JETBRAINS HACKATHON 2026
            </div>

            <h2 className="text-3xl md:text-5xl font-black text-white tracking-tight mb-2">
              CLUTCH OPERATOR
            </h2>
            <p className="text-slate-300 text-sm md:text-base max-w-xl mx-auto mb-6 font-sans">
              Test your tactical decision-making, micro-reflex headshot flicks, and buzzer-beater defusals under the Cloud9 60-second stage clock.
            </p>

            {/* Quick Mechanics Cards */}
            <div className="grid grid-cols-1 sm:grid-cols-3 gap-3 max-w-2xl mx-auto mb-8 text-left">
              <div className="p-3.5 rounded-xl bg-c9-surface/80 border border-slate-700/80">
                <div className="text-xs font-mono font-bold text-c9-cyan mb-1">01. TACTICAL READ</div>
                <div className="text-xs text-slate-400">Read the radar pings & choose optimal IGL calls (Keys 1-4).</div>
              </div>
              <div className="p-3.5 rounded-xl bg-c9-surface/80 border border-slate-700/80">
                <div className="text-xs font-mono font-bold text-amber-400 mb-1">02. REFLEX FLICK</div>
                <div className="text-xs text-slate-400">Snap your crosshair & click target within &lt;300ms window.</div>
              </div>
              <div className="p-3.5 rounded-xl bg-c9-surface/80 border border-slate-700/80">
                <div className="text-xs font-mono font-bold text-[#FF3366] mb-1">03. CORE DEFUSAL</div>
                <div className="text-xs text-slate-400">Hold SPACE to defuse the quantum core before 6.8s buzzer!</div>
              </div>
            </div>

            {/* Play Button */}
            <div className="flex flex-col sm:flex-row items-center justify-center gap-4">
              <button
                onClick={startSession}
                className="w-full sm:w-auto px-8 py-4 rounded-xl bg-gradient-to-r from-c9-blue to-c9-cyan hover:brightness-110 text-c9-dark font-mono font-black text-base tracking-wider uppercase flex items-center justify-center gap-3 shadow-xl shadow-c9-blue/40 transition-all cursor-pointer group"
              >
                <Play className="w-5 h-5 fill-current" /> START 60S CHALLENGE
              </button>
              <button
                onClick={() => setIsLeaderboardOpen(true)}
                className="w-full sm:w-auto px-6 py-4 rounded-xl bg-c9-surface hover:bg-c9-card border border-slate-700 text-slate-200 font-mono font-bold text-sm tracking-wide flex items-center justify-center gap-2 transition-colors cursor-pointer"
              >
                <Trophy className="w-4 h-4 text-[#FFB800]" /> High Scores
              </button>
            </div>
            <div className="text-[11px] font-mono text-slate-500 mt-4">
              OR PRESS <kbd className="px-1.5 py-0.5 rounded bg-c9-surface border border-slate-700 text-slate-300">SPACEBAR</kbd> TO COMMENCE
            </div>
          </div>
        )}

        {/* State 2 & 3: PLAYING or ROUND_FEEDBACK */}
        {(gameState === 'PLAYING' || gameState === 'ROUND_FEEDBACK') && (
          <div className="w-full max-w-5xl flex flex-col gap-4">
            {/* Intel Strip */}
            <div className="glass-panel px-5 py-3 rounded-xl border border-c9-blue/30 flex flex-wrap items-center justify-between gap-3">
              <div className="flex items-center gap-3">
                <span className="w-2.5 h-2.5 rounded-full bg-emerald-400 animate-ping" />
                <div>
                  <div className="text-xs font-mono font-bold text-c9-cyan flex items-center gap-2">
                    <span>{currentScenario.phaseLabel}</span>
                    <span className="text-slate-500">•</span>
                    <span className="text-slate-300">{currentScenario.mapName}</span>
                  </div>
                  <h3 className="text-base font-bold text-white tracking-wide">
                    {currentScenario.title}
                  </h3>
                </div>
              </div>
              <div className="text-xs font-mono text-slate-400 bg-c9-dark/60 px-3 py-1.5 rounded border border-slate-800">
                {currentScenario.intelFeed}
              </div>
            </div>

            {/* Tactical Viewport (Radar or Defusal) */}
            <div className="w-full h-[320px] md:h-[400px]">
              {currentScenario.phase === 'CORE_DEFUSAL' ? (
                <ClutchDefusalModal
                  scenario={currentScenario}
                  onDefuseComplete={handleDefuseComplete}
                  onDefuseFailed={handleDefuseFailed}
                  roundTimeRemaining={timeRemaining}
                />
              ) : (
                <TacticalRadarCanvas
                  scenario={currentScenario}
                  isAimRound={currentScenario.phase === 'REFLEX_AIM'}
                  onAimTargetHit={handleAimTargetHit}
                  onAimTargetMiss={handleAimTargetMiss}
                  isKiosk={isKiosk}
                />
              )}
            </div>

            {/* Feedback Stinger Overlay */}
            {roundFeedback && (
              <div className={`p-3 rounded-xl border font-mono font-black text-center text-sm md:text-base animate-in zoom-in-95 duration-150 ${
                roundFeedback.isSuccess
                  ? 'bg-emerald-500/20 text-emerald-300 border-emerald-500/50'
                  : 'bg-rose-500/20 text-rose-300 border-rose-500/50'
              }`}>
                {roundFeedback.text} (+{roundFeedback.points} pts in {roundFeedback.responseTimeMs}ms)
              </div>
            )}

            {/* Tactical Action Pad (If decision round) */}
            {currentScenario.phase !== 'CORE_DEFUSAL' && currentScenario.phase !== 'REFLEX_AIM' && (
              <ActionControlPad
                scenario={currentScenario}
                onSelectAction={handleActionSelected}
                disabled={gameState === 'ROUND_FEEDBACK'}
              />
            )}
          </div>
        )}

        {/* State 4: GAME OVER */}
        {gameState === 'GAME_OVER' && (
          <PostGameReport
            summary={calculateFinalSummary()}
            onPlayAgain={startSession}
            onSaveToLeaderboard={handleSaveToLeaderboard}
          />
        )}
      </main>

      {/* Footer Branding Strip */}
      <footer className="w-full glass-panel border-t border-slate-800 px-6 py-2 flex items-center justify-between text-[11px] font-mono text-slate-400 z-10">
        <div>
          <span>BUILT WITH </span>
          <span className="text-white font-bold">JETBRAINS RIDER</span>
          <span className="text-slate-600"> | </span>
          <span className="text-c9-blue font-bold">CLOUD9 SKY'S THE LIMIT 2026</span>
        </div>
        <div className="hidden sm:flex items-center gap-4 text-slate-500">
          <span>ORIGINAL ASSETS & CODE</span>
          <span>100% RIOT COMPLIANT</span>
          <span>144Hz WEBGL ENGINE</span>
        </div>
      </footer>

      {/* Slide-out Leaderboard Drawer */}
      <BoothLeaderboardDrawer
        isOpen={isLeaderboardOpen}
        onClose={() => setIsLeaderboardOpen(false)}
        leaderboard={leaderboard}
        onClearLeaderboard={handleClearLeaderboard}
      />
    </div>
  );
}
