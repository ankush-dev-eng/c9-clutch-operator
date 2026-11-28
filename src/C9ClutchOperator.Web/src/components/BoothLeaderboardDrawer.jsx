import React, { useState } from 'react';
import { Trophy, X, Trash2, ShieldCheck, Flame } from 'lucide-react';
import { sound } from '../audio/SoundSystem';

export default function BoothLeaderboardDrawer({
  isOpen,
  onClose,
  leaderboard,
  onClearLeaderboard
}) {
  const [showConfirmClear, setShowConfirmClear] = useState(false);

  if (!isOpen) return null;

  const handleClear = () => {
    onClearLeaderboard();
    setShowConfirmClear(false);
    sound.playClick();
  };

  return (
    <div className="fixed inset-0 z-50 flex justify-end bg-black/60 backdrop-blur-sm animate-in fade-in duration-200">
      <div className="w-full max-w-md h-full glass-panel border-l border-c9-blue/40 p-6 flex flex-col justify-between shadow-2xl relative">
        {/* Drawer Header */}
        <div>
          <div className="flex items-center justify-between pb-4 border-b border-slate-700/80 mb-6">
            <div className="flex items-center gap-2">
              <Trophy className="w-5 h-5 text-[#FFB800]" />
              <h3 className="text-lg font-black text-white font-mono tracking-wide">
                BOOTH LEADERBOARD
              </h3>
            </div>
            <button
              onClick={onClose}
              className="p-1.5 rounded-lg bg-slate-800 text-slate-400 hover:text-white transition-colors"
            >
              <X className="w-5 h-5" />
            </button>
          </div>

          {/* Leaderboard Table */}
          <div className="space-y-2.5 overflow-y-auto max-h-[calc(100vh-220px)] pr-1">
            {leaderboard.map((entry, index) => {
              const isTop3 = index < 3;
              const medalColor = index === 0 
                ? 'text-[#FFB800] border-[#FFB800]/50 bg-[#FFB800]/10' 
                : index === 1 
                  ? 'text-slate-300 border-slate-400/50 bg-slate-400/10' 
                  : index === 2 
                    ? 'text-amber-600 border-amber-600/50 bg-amber-600/10' 
                    : 'text-slate-400 border-slate-700 bg-c9-surface/40';

              return (
                <div
                  key={`${entry.tag}-${index}`}
                  className={`flex items-center justify-between p-3 rounded-xl border transition-all ${
                    isTop3 ? 'glass-panel-active' : 'bg-c9-surface/70 border-slate-800'
                  }`}
                >
                  <div className="flex items-center gap-3">
                    <span className={`w-6 h-6 rounded-md border font-mono font-black text-xs flex items-center justify-center shrink-0 ${medalColor}`}>
                      #{index + 1}
                    </span>
                    <div>
                      <div className="text-sm font-bold text-white font-mono flex items-center gap-1.5">
                        {entry.tag}
                        {entry.rank === 'S+' && <Flame className="w-3.5 h-3.5 text-[#FF3366]" />}
                      </div>
                      <div className="text-[10px] font-mono text-slate-400">
                        {entry.accuracy}% ACC | {entry.avgTime}ms REFLEX
                      </div>
                    </div>
                  </div>

                  <div className="text-right">
                    <div className="text-sm font-black font-mono text-c9-cyan">
                      {entry.score.toLocaleString()}
                    </div>
                    <span className="text-[9px] font-mono px-1 py-0.5 rounded bg-c9-navy text-c9-blue border border-c9-blue/30 font-bold">
                      RANK {entry.rank}
                    </span>
                  </div>
                </div>
              );
            })}
          </div>
        </div>

        {/* Booth Staff Controls */}
        <div className="pt-4 border-t border-slate-800">
          {!showConfirmClear ? (
            <button
              onClick={() => setShowConfirmClear(true)}
              className="w-full py-2 px-3 rounded-lg bg-slate-800/80 hover:bg-rose-950/40 text-slate-400 hover:text-rose-400 font-mono text-xs flex items-center justify-center gap-2 border border-slate-700/60 transition-colors"
            >
              <Trash2 className="w-3.5 h-3.5" /> Reset Booth Daily Board (Staff)
            </button>
          ) : (
            <div className="flex gap-2">
              <button
                onClick={handleClear}
                className="flex-1 py-2 px-3 rounded-lg bg-rose-600 hover:bg-rose-500 text-white font-mono text-xs font-bold transition-colors"
              >
                Confirm Clear
              </button>
              <button
                onClick={() => setShowConfirmClear(false)}
                className="py-2 px-3 rounded-lg bg-slate-800 text-slate-300 font-mono text-xs"
              >
                Cancel
              </button>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
