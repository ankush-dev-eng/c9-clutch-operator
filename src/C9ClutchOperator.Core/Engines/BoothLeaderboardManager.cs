using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using C9ClutchOperator.Core.Models;

namespace C9ClutchOperator.Core.Engines
{
    public class BoothLeaderboardManager
    {
        private readonly List<SessionSummary> _entries = new();
        private readonly string? _storageFilePath;

        public BoothLeaderboardManager(string? storageFilePath = null)
        {
            _storageFilePath = storageFilePath;
            LoadFromDisk();
        }

        public void RecordSession(SessionSummary session)
        {
            _entries.Add(session);
            SaveToDisk();
        }

        public IReadOnlyList<SessionSummary> GetTopRankings(int limit = 10)
        {
            return _entries
                .OrderByDescending(e => e.TotalScore)
                .ThenByDescending(e => e.AccuracyPercentage)
                .ThenBy(e => e.AverageResponseTimeMs)
                .Take(limit)
                .ToList();
        }

        public void ClearLeaderboard()
        {
            _entries.Clear();
            SaveToDisk();
        }

        private void LoadFromDisk()
        {
            if (string.IsNullOrEmpty(_storageFilePath) || !File.Exists(_storageFilePath))
            {
                // Seed default booth test champions
                _entries.Add(new SessionSummary(
                    "c9-booth-seed-1",
                    "C9_OXY",
                    14500,
                    5,
                    100.0,
                    185,
                    OperatorRank.SPlus,
                    "Cloud9 Stage IGL & Major MVP",
                    new List<ReactionResult>()
                ));
                _entries.Add(new SessionSummary(
                    "c9-booth-seed-2",
                    "C9_Xeppaa",
                    12800,
                    4,
                    92.5,
                    215,
                    OperatorRank.SPlus,
                    "Cloud9 Stage IGL & Major MVP",
                    new List<ReactionResult>()
                ));
                _entries.Add(new SessionSummary(
                    "c9-booth-seed-3",
                    "C9_meL",
                    11900,
                    4,
                    90.0,
                    230,
                    OperatorRank.S,
                    "Cloud9 VCT Main Roster Starter",
                    new List<ReactionResult>()
                ));
                return;
            }

            try
            {
                string json = File.ReadAllText(_storageFilePath);
                var loaded = JsonSerializer.Deserialize<List<SessionSummary>>(json);
                if (loaded != null)
                {
                    _entries.Clear();
                    _entries.AddRange(loaded);
                }
            }
            catch
            {
                // Fallback gracefully
            }
        }

        private void SaveToDisk()
        {
            if (string.IsNullOrEmpty(_storageFilePath)) return;

            try
            {
                string dir = Path.GetDirectoryName(_storageFilePath) ?? "";
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                string json = JsonSerializer.Serialize(_entries, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_storageFilePath, json);
            }
            catch
            {
                // Non-fatal
            }
        }
    }
}
