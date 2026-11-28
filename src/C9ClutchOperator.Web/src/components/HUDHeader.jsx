import React from 'react';
import { Volume2, VolumeX, Maximize2, Minimize2, Trophy, Flame, Zap, Clock } from 'lucide-react';
import { sound } from '../audio/SoundSystem';

export default function HUDHeader({
  timeRemaining,
  score,
  streak,
  multiplier,
  hype,
  isMuted,
  onToggleMute,
  isKiosk,
  onToggleKiosk,
  onOpenLeaderboard,
  currentRound,
  totalRounds
}) {
  const isUrgent = timeRemaining <= 10;
  const timeColor = isUrgent 
    ? 'text-[#FF3366] border-[#FF3366] bg-[#FF3366]/10 animate-pulse' 
    : timeRemaining <= 25 
      ? 'text-[#FFB800] border-[#FFB800] bg-[#FFB800]/10' 
      : 'text-[#00A3E0] border-[#00A3E0] bg-[#00A3E0]/10';

  return (
    <header className="w-full glass-panel border-b border-c9-blue/20 px-6 py-3 flex flex-wrap items-center justify-between gap-4 z-20">
      {/* Brand & Round Pill */}
      <div className="flex items-center gap-4">
        <div className="flex items-center gap-2">
          <div className="w-9 h-9 rounded-lg bg-c9-navy border border-c9-blue/40 flex items-center justify-center p-1 shadow-lg shadow-c9-blue/20">
            <svg viewBox="0 0 100 100" className="w-full h-full fill-current text-c9-blue">
              <circle cx="50" cy="50" r="38" stroke="#00A3E0" strokeWidth="6" fill="none" />
              <path d="M35 55 A15 15 0 0 1 65 55 A12 12 0 0 1 78 68 A8 8 0 0 1 70 76 L30 76 A10 10 0 0 1 20 66 A11 11 0 0 1 35 55 Z" fill="#00A3E0" />
            </svg>
          </div>
          <div>
            <div className="flex items-center gap-1.5">
              <span className="text-xs font-black tracking-widest text-c9-cyan uppercase">CLOUD9</span>
              <span className="text-[10px] bg-c9-blue/20 text-c9-blue px-1.5 py-0.5 rounded font-mono font-bold">BOOTH V2.6</span>
            </div>
            <h1 className="text-sm font-bold tracking-tight text-white">CLUTCH OPERATOR</h1>
          </div>
        </div>

        {/* Round Counter */}
        {currentRound > 0 && (
          <div className="hidden sm:flex items-center gap-2 px-3 py-1 rounded-md bg-c9-surface/80 border border-slate-700 font-mono text-xs">
            <span className="text-slate-400">ROUND:</span>
            <span className="text-white font-bold">{currentRound}/{totalRounds}</span>
          </div>
        )}
      </div>

      {/* Center: Global 60s Timer */}
      <div className="flex items-center gap-6">
        <div className={`flex items-center gap-2 px-5 py-1.5 rounded-lg border font-mono font-black transition-all ${timeColor} ${isKiosk ? 'text-3xl' : 'text-2xl'}`}>
          <Clock className={`w-5 h-5 ${isUrgent ? 'animate-spin' : ''}`} />
          <span>{timeRemaining.toFixed(1)}s</span>
        </div>

        {/* Multiplier Streak Badge */}
        <div className="flex items-center gap-2 px-3 py-1.5 rounded-lg bg-c9-surface border border-slate-700/80">
          <Zap className={`w-4 h-4 ${multiplier >= 2.5 ? 'text-[#FFB800] fill-[#FFB800] animate-bounce' : 'text-c9-cyan'}`} />
          <div className="flex flex-col">
            <span className="text-[10px] text-slate-400 font-mono leading-none">STREAK MULTIPLIER</span>
            <span className={`text-sm font-mono font-black ${multiplier >= 2.5 ? 'text-[#FFB800]' : 'text-c9-cyan'}`}>
              {multiplier.toFixed(1)}x {multiplier >= 3.0 ? 'CLUTCH GOD' : ''}
            </span>
          </div>
        </div>
      </div>

      {/* Right: Score & Crowd Hype & Controls */}
      <div className="flex items-center gap-4">
        {/* Live Score */}
        <div className="text-right">
          <div className="text-[10px] text-slate-400 font-mono tracking-wider">TOTAL SCORE</div>
          <div className="text-xl sm:text-2xl font-black font-mono text-white tracking-tight text-right">
            {score.toLocaleString()}
          </div>
        </div>

        {/* Cloud9 Crowd Hype Meter */}
        <div className="hidden md:flex flex-col w-28 gap-1">
          <div className="flex justify-between items-center text-[10px] font-mono">
            <span className="text-slate-400 flex items-center gap-1">
              <Flame className="w-3 h-3 text-[#FF3366]" /> HYPE
            </span>
            <span className="text-c9-cyan font-bold">{hype}%</span>
          </div>
          <div className="w-full h-2 rounded-full bg-slate-800 overflow-hidden border border-slate-700">
            <div 
              className="h-full bg-gradient-to-r from-c9-blue to-c9-cyan transition-all duration-300"
              style={{ width: `${hype}%` }}
            />
          </div>
        </div>

        {/* Buttons */}
        <div className="flex items-center gap-1.5">
          <button
            onClick={onOpenLeaderboard}
            className="p-2 rounded-lg bg-c9-surface hover:bg-c9-card border border-slate-700 text-slate-200 hover:text-white transition-colors"
            title="Booth Leaderboard"
          >
            <Trophy className="w-4 h-4 text-[#FFB800]" />
          </button>

          <button
            onClick={onToggleMute}
            className="p-2 rounded-lg bg-c9-surface hover:bg-c9-card border border-slate-700 text-slate-200 hover:text-white transition-colors"
            title={isMuted ? "Unmute Audio" : "Mute Audio"}
          >
            {isMuted ? <VolumeX className="w-4 h-4 text-slate-400" /> : <Volume2 className="w-4 h-4 text-c9-cyan" />}
          </button>

          <button
            onClick={onToggleKiosk}
            className="p-2 rounded-lg bg-c9-surface hover:bg-c9-card border border-slate-700 text-slate-200 hover:text-white transition-colors"
            title={isKiosk ? "Exit Booth Kiosk View" : "Enter Booth Kiosk View"}
          >
            {isKiosk ? <Minimize2 className="w-4 h-4 text-c9-blue" /> : <Maximize2 className="w-4 h-4 text-slate-300" />}
          </button>
        </div>
      </div>
    </header>
  );
}
