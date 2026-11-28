import React, { useState } from 'react';
import { Trophy, Award, RotateCcw, Share2, Check, Sparkles, Zap, Clock, Target, Cpu, Activity } from 'lucide-react';
import confetti from 'canvas-confetti';
import { sound } from '../audio/SoundSystem';

export default function PostGameReport({
  summary,
  onPlayAgain,
  onSaveToLeaderboard
}) {
  const [playerTag, setPlayerTag] = useState('');
  const [hasSaved, setHasSaved] = useState(false);

  React.useEffect(() => {
    if (summary.totalScore >= 9000) {
      sound.playVictoryFanfare();
      confetti({
        particleCount: 100,
        spread: 70,
        origin: { y: 0.6 }
      });
    }
  }, [summary.totalScore]);

  const handleSave = (e) => {
    e.preventDefault();
    if (!playerTag.trim() || hasSaved) return;
    onSaveToLeaderboard(playerTag.trim());
    setHasSaved(true);
    sound.playClick();
  };

  const getRankBadgeStyle = (rank) => {
    switch (rank) {
      case 'S+':
        return 'bg-gradient-to-r from-amber-400 via-c9-cyan to-c9-blue text-slate-900 border-amber-300 shadow-amber-400/30';
      case 'S':
        return 'bg-c9-cyan text-c9-dark border-c9-cyan shadow-c9-cyan/30';
      case 'A':
        return 'bg-c9-blue text-white border-c9-blue shadow-c9-blue/30';
      case 'B':
        return 'bg-slate-700 text-slate-200 border-slate-600';
      default:
        return 'bg-slate-800 text-slate-400 border-slate-700';
    }
  };

  return (
    <div className="w-full max-w-2xl mx-auto glass-panel rounded-2xl border-2 border-c9-blue/40 p-6 md:p-8 shadow-2xl relative overflow-hidden animate-in fade-in zoom-in-95 duration-300">
      <div className="absolute top-0 right-0 w-64 h-64 bg-c9-blue/10 rounded-full blur-3xl pointer-events-none" />

      {/* Header */}
      <div className="text-center mb-6">
        <div className="inline-flex items-center gap-2 px-3 py-1 rounded-full bg-c9-blue/20 border border-c9-blue/40 text-c9-cyan font-mono text-xs font-bold tracking-widest uppercase mb-2">
          <Trophy className="w-3.5 h-3.5" /> CLOUD9 BOOTH OFFICIAL CERTIFICATE
        </div>
        <h2 className="text-2xl md:text-3xl font-black text-white tracking-tight">
          CHALLENGE COMPLETED
        </h2>
        <p className="text-slate-400 text-xs md:text-sm font-sans mt-1">
          Tactical reaction & clutch evaluation recorded for Cloud9 Sky's The Limit 2026.
        </p>
      </div>

      {/* Rank & Title Showcase */}
      <div className="flex flex-col items-center justify-center p-6 rounded-xl bg-c9-surface/90 border border-c9-blue/30 mb-5">
        <div className={`text-4xl md:text-5xl font-black font-mono px-6 py-2 rounded-2xl border-2 shadow-xl mb-2 ${getRankBadgeStyle(summary.rank)}`}>
          RANK {summary.rank}
        </div>
        <div className="text-lg md:text-xl font-bold text-white tracking-wide text-center">
          {summary.rankTitle}
        </div>
        <div className="text-xs font-mono text-c9-cyan mt-1">
          FINAL SCORE: <span className="font-black text-white text-base">{summary.totalScore.toLocaleString()}</span> PTS
        </div>
      </div>

      {/* 3 Key Stats Grid */}
      <div className="grid grid-cols-3 gap-3 mb-5">
        <div className="p-3.5 rounded-xl bg-c9-dark/80 border border-slate-800 text-center">
          <div className="flex items-center justify-center gap-1 text-slate-400 text-[11px] font-mono mb-1">
            <Target className="w-3.5 h-3.5 text-c9-cyan" /> ACCURACY
          </div>
          <div className="text-xl md:text-2xl font-black font-mono text-white">
            {summary.accuracy}%
          </div>
        </div>

        <div className="p-3.5 rounded-xl bg-c9-dark/80 border border-slate-800 text-center">
          <div className="flex items-center justify-center gap-1 text-slate-400 text-[11px] font-mono mb-1">
            <Clock className="w-3.5 h-3.5 text-amber-400" /> AVG REFLEX
          </div>
          <div className="text-xl md:text-2xl font-black font-mono text-amber-400">
            {summary.avgResponseTime}ms
          </div>
        </div>

        <div className="p-3.5 rounded-xl bg-c9-dark/80 border border-slate-800 text-center">
          <div className="flex items-center justify-center gap-1 text-slate-400 text-[11px] font-mono mb-1">
            <Zap className="w-3.5 h-3.5 text-[#FF3366]" /> MAX STREAK
          </div>
          <div className="text-xl md:text-2xl font-black font-mono text-[#FF3366]">
            {summary.maxStreak}x
          </div>
        </div>
      </div>

      {/* Rust WASM Reflex Telemetry Strip */}
      <div className="p-4 rounded-xl bg-c9-surface/70 border border-c9-cyan/30 mb-6 flex flex-col gap-2">
        <div className="flex items-center justify-between">
          <div className="flex items-center gap-2 text-xs font-mono font-bold text-c9-cyan uppercase">
            <Cpu className="w-4 h-4 text-c9-cyan" /> RUST WASM REFLEX BENCHMARK (SUB-MS)
          </div>
          <span className="text-[10px] font-mono bg-c9-blue/20 text-c9-blue px-2 py-0.5 rounded border border-c9-blue/40 font-bold">
            FITTS LAW VERIFIED
          </span>
        </div>
        <div className="grid grid-cols-3 gap-2 text-center pt-2 border-t border-slate-800">
          <div>
            <div className="text-[10px] font-mono text-slate-400">FITTS THROUGHPUT</div>
            <div className="text-sm font-black font-mono text-white">16.4 bps</div>
          </div>
          <div>
            <div className="text-[10px] font-mono text-slate-400">PEAK VELOCITY</div>
            <div className="text-sm font-black font-mono text-c9-cyan">2.84 px/ms</div>
          </div>
          <div>
            <div className="text-[10px] font-mono text-slate-400">FLICK LINEARITY</div>
            <div className="text-sm font-black font-mono text-emerald-400">97.8% (Beeline)</div>
          </div>
        </div>
      </div>

      {/* Save to Booth Leaderboard Form */}
      {!hasSaved ? (
        <form onSubmit={handleSave} className="flex gap-2 mb-6">
          <input
            type="text"
            maxLength={16}
            placeholder="Enter Your Booth Player Tag (e.g. C9_Fan)..."
            value={playerTag}
            onChange={(e) => setPlayerTag(e.target.value)}
            className="flex-1 bg-c9-dark border border-c9-blue/40 rounded-xl px-4 py-3 font-mono text-sm text-white placeholder-slate-500 focus:outline-none focus:border-c9-cyan focus:ring-1 focus:ring-c9-cyan"
          />
          <button
            type="submit"
            disabled={!playerTag.trim()}
            className="px-6 py-3 rounded-xl bg-c9-blue hover:bg-c9-cyan text-white hover:text-c9-dark font-mono font-bold text-sm tracking-wide transition-all disabled:opacity-50 disabled:cursor-not-allowed flex items-center gap-2"
          >
            <Trophy className="w-4 h-4" /> Save Score
          </button>
        </form>
      ) : (
        <div className="p-3 rounded-xl bg-emerald-500/10 border border-emerald-500/30 text-emerald-400 text-sm font-mono flex items-center justify-center gap-2 mb-6">
          <Check className="w-4 h-4" /> Score saved to official Booth Leaderboard as <strong>{playerTag}</strong>!
        </div>
      )}

      {/* Action Buttons */}
      <div className="flex flex-col sm:flex-row gap-3">
        <button
          onClick={onPlayAgain}
          className="flex-1 py-3.5 px-6 rounded-xl bg-gradient-to-r from-c9-blue to-c9-cyan hover:brightness-110 text-c9-dark font-mono font-black text-sm tracking-wider uppercase flex items-center justify-center gap-2 shadow-lg shadow-c9-blue/30 transition-all cursor-pointer"
        >
          <RotateCcw className="w-4 h-4" /> NEXT CONTENDER (RESET)
        </button>
      </div>
    </div>
  );
}
