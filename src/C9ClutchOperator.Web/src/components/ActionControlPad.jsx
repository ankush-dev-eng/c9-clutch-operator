import React from 'react';
import { ShieldAlert, Crosshair, ArrowRight, CheckCircle2 } from 'lucide-react';
import { sound } from '../audio/SoundSystem';

export default function ActionControlPad({
  scenario,
  onSelectAction,
  disabled,
  selectedActionId
}) {
  const getRiskBadge = (risk) => {
    switch (risk) {
      case 'LOW':
        return 'bg-emerald-500/20 text-emerald-400 border-emerald-500/40';
      case 'MEDIUM':
        return 'bg-amber-500/20 text-amber-400 border-amber-500/40';
      case 'HIGH':
        return 'bg-rose-500/20 text-rose-400 border-rose-500/40';
      case 'EXTREME':
        return 'bg-purple-500/20 text-purple-400 border-purple-500/40 animate-pulse';
      default:
        return 'bg-slate-700/50 text-slate-300 border-slate-600';
    }
  };

  const handleClick = (action) => {
    if (disabled) return;
    sound.playClick();
    onSelectAction(action);
  };

  return (
    <div className="w-full grid grid-cols-1 md:grid-cols-2 gap-3 z-10">
      {scenario.actions.map((action, idx) => {
        const isSelected = selectedActionId === action.id;
        return (
          <button
            key={action.id}
            onClick={() => handleClick(action)}
            disabled={disabled}
            className={`relative text-left p-4 rounded-xl border transition-all duration-200 group flex items-start justify-between gap-3 ${
              isSelected
                ? 'bg-c9-blue/20 border-c9-cyan shadow-lg shadow-c9-blue/30 scale-[1.01]'
                : 'glass-panel hover:glass-panel-active hover:scale-[1.008] border-slate-700/80 active:scale-[0.99]'
            } ${disabled ? 'opacity-50 cursor-not-allowed' : 'cursor-pointer'}`}
          >
            {/* Key shortcut pill */}
            <div className="flex items-start gap-3">
              <span className="w-7 h-7 rounded-lg bg-c9-navy border border-c9-blue/40 font-mono font-bold text-xs flex items-center justify-center text-c9-cyan shrink-0 group-hover:border-c9-cyan">
                {action.key || idx + 1}
              </span>
              <div>
                <div className="flex items-center gap-2 mb-1">
                  <h4 className="text-sm font-bold text-white tracking-wide group-hover:text-c9-cyan transition-colors">
                    {action.label}
                  </h4>
                  <span className={`text-[10px] font-mono px-1.5 py-0.5 rounded border font-semibold ${getRiskBadge(action.risk)}`}>
                    {action.risk} RISK
                  </span>
                </div>
                <p className="text-xs text-slate-400 leading-relaxed font-sans line-clamp-2">
                  {action.rationale}
                </p>
              </div>
            </div>

            {/* Base score reward pill */}
            <div className="text-right shrink-0">
              <span className="text-[11px] font-mono font-bold text-emerald-400 bg-emerald-500/10 px-2 py-1 rounded border border-emerald-500/20">
                +{action.points}
              </span>
            </div>
          </button>
        );
      })}
    </div>
  );
}
