import React, { useState, useEffect, useRef } from 'react';
import { AlertTriangle, ShieldCheck, Zap } from 'lucide-react';
import { sound } from '../audio/SoundSystem';

export default function ClutchDefusalModal({
  scenario,
  onDefuseComplete,
  onDefuseFailed,
  roundTimeRemaining
}) {
  const [holdProgress, setHoldProgress] = useState(0.0); // 0.0 to 1.0
  const [isHolding, setIsHolding] = useState(false);
  const holdIntervalRef = useRef(null);
  const requiredSeconds = scenario.requiredHoldSeconds || 5.0;

  useEffect(() => {
    const handleKeyDown = (e) => {
      if (e.code === 'Space' && !isHolding) {
        e.preventDefault();
        startHold();
      }
    };
    const handleKeyUp = (e) => {
      if (e.code === 'Space' && isHolding) {
        e.preventDefault();
        stopHold();
      }
    };

    window.addEventListener('keydown', handleKeyDown);
    window.addEventListener('keyup', handleKeyUp);
    return () => {
      window.removeEventListener('keydown', handleKeyDown);
      window.removeEventListener('keyup', handleKeyUp);
    };
  }, [isHolding]);

  const startHold = () => {
    setIsHolding(true);
    sound.playClick();
  };

  const stopHold = () => {
    setIsHolding(false);
    if (holdProgress < 1.0) {
      sound.playMiss();
    }
  };

  useEffect(() => {
    if (isHolding) {
      const stepMs = 50;
      holdIntervalRef.current = setInterval(() => {
        setHoldProgress((prev) => {
          const next = prev + stepMs / (requiredSeconds * 1000);
          sound.playDefuseProgress(next);

          if (next >= 1.0) {
            clearInterval(holdIntervalRef.current);
            sound.playVictoryFanfare();
            onDefuseComplete();
            return 1.0;
          }
          return next;
        });
      }, stepMs);
    } else {
      clearInterval(holdIntervalRef.current);
      setHoldProgress(0.0);
    }

    return () => clearInterval(holdIntervalRef.current);
  }, [isHolding, requiredSeconds]);

  // Check if round timer runs out
  useEffect(() => {
    if (roundTimeRemaining <= 0.1 && holdProgress < 1.0) {
      onDefuseFailed();
    }
  }, [roundTimeRemaining, holdProgress]);

  const percentage = Math.min(100, Math.round(holdProgress * 100));

  return (
    <div className="w-full flex flex-col items-center justify-center p-6 glass-panel rounded-2xl border-2 border-[#FF3366]/40 shadow-2xl relative overflow-hidden">
      {/* Critical Core Defusal Banner */}
      <div className="flex items-center gap-2 mb-4 px-4 py-1.5 rounded-full bg-[#FF3366]/20 border border-[#FF3366] text-[#FF3366] font-mono font-black text-sm tracking-widest animate-pulse">
        <AlertTriangle className="w-4 h-4" /> QUANTUM CORE DETONATION IMMINENT
      </div>

      <p className="text-center text-slate-300 text-sm max-w-md mb-6 font-sans">
        Hold <kbd className="px-2 py-1 bg-c9-navy border border-c9-blue rounded text-xs font-mono font-bold text-c9-cyan">SPACEBAR</kbd> or Press and Hold the Disarm Button below for <strong>5.0 continuous seconds</strong>. Do not let go!
      </p>

      {/* Circular Progress Meter */}
      <div className="relative w-44 h-44 flex items-center justify-center mb-6">
        <svg className="w-full h-full transform -rotate-90">
          <circle
            cx="88"
            cy="88"
            r="70"
            stroke="#1E293B"
            strokeWidth="12"
            fill="transparent"
          />
          <circle
            cx="88"
            cy="88"
            r="70"
            stroke={holdProgress >= 1.0 ? '#10B981' : isHolding ? '#00F0FF' : '#FF3366'}
            strokeWidth="12"
            strokeDasharray={440}
            strokeDashoffset={440 - (440 * percentage) / 100}
            strokeLinecap="round"
            fill="transparent"
            className="transition-all duration-75"
          />
        </svg>

        <div className="absolute flex flex-col items-center justify-center text-center">
          <span className="text-3xl font-black font-mono text-white">
            {percentage}%
          </span>
          <span className="text-[10px] font-mono text-slate-400">
            {isHolding ? 'DISARMING...' : 'HOLD TO DEFUSE'}
          </span>
        </div>
      </div>

      {/* Hold Button for Touch / Mouse */}
      <button
        onMouseDown={startHold}
        onMouseUp={stopHold}
        onTouchStart={startHold}
        onTouchEnd={stopHold}
        className={`w-full max-w-sm py-4 px-6 rounded-xl font-mono font-black text-lg tracking-wider transition-all duration-150 uppercase shadow-lg select-none ${
          isHolding
            ? 'bg-c9-cyan text-c9-dark scale-95 shadow-c9-cyan/50 ring-4 ring-c9-cyan/40'
            : 'bg-c9-blue hover:bg-c9-cyan text-white hover:text-c9-dark hover:scale-[1.02] shadow-c9-blue/40'
        }`}
      >
        {isHolding ? 'HOLDING DISARM PULSE...' : 'PRESS & HOLD TO DEFUSE'}
      </button>
    </div>
  );
}
