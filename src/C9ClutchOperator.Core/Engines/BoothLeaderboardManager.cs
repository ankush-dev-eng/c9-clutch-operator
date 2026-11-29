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

        public IReadOnlyList<SessionSummary> AllEntries => _entries;
        public int TotalSessions => _entries.Count;

        public void RecordSession(SessionSummary session)
        {
            _entries.Add(session);
            SaveToDisk();
        }

        public IReadOnlyList<SessionSummary> GetTopRankings(int limit = 10)
        {
            // Deduplicate by player tag (case-insensitive) keeping personal best so the board is clean
            var uniqueEntries = _entries
                .GroupBy(e => e.PlayerTag.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(g => g.OrderByDescending(x => x.TotalScore)
                              .ThenByDescending(x => x.AccuracyPercentage)
                              .ThenBy(x => x.AverageResponseTimeMs)
                              .First())
                .ToList();

            var realEntries = uniqueEntries
                .Where(e => !e.PlayerTag.StartsWith("[DEMO]", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(e => e.TotalScore)
                .ThenByDescending(e => e.AccuracyPercentage)
                .ThenBy(e => e.AverageResponseTimeMs)
                .ToList();

            if (realEntries.Count >= limit)
            {
                return realEntries.Take(limit).ToList();
            }

            var demoEntries = uniqueEntries
                .Where(e => e.PlayerTag.StartsWith("[DEMO]", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(e => e.TotalScore)
                .ThenByDescending(e => e.AccuracyPercentage)
                .ThenBy(e => e.AverageResponseTimeMs)
                .ToList();

            return realEntries.Concat(demoEntries).Take(limit).ToList();
        }

        public int GetPlayerRank(string sessionId)
        {
            var sorted = _entries
                .OrderByDescending(e => e.TotalScore)
                .ThenByDescending(e => e.AccuracyPercentage)
                .ThenBy(e => e.AverageResponseTimeMs)
                .ToList();
            int idx = sorted.FindIndex(e => e.SessionId == sessionId);
            return idx >= 0 ? idx + 1 : sorted.Count + 1;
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
                // Seed default booth demo champions (explicitly tagged [DEMO] for transparency)
                _entries.Add(new SessionSummary(
                    "c9-booth-seed-1",
                    "[DEMO] C9_OXY",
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
                    "[DEMO] C9_Xeppaa",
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
                    "[DEMO] C9_meL",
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
                if (loaded != null && loaded.Count > 0)
                {
                    _entries.Clear();
                    _entries.AddRange(loaded);
                }
            }
            catch (Exception)
            {
                // If corrupted, preserve a backup and re-initialize gracefully
                try
                {
                    string backupPath = _storageFilePath + ".corrupt.bak";
                    if (File.Exists(_storageFilePath)) File.Copy(_storageFilePath, backupPath, true);
                }
                catch { }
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
                // Atomic save: write to temp file first, then overwrite destination
                string tempFile = _storageFilePath + ".tmp";
                File.WriteAllText(tempFile, json);
                File.Copy(tempFile, _storageFilePath, true);
                try { File.Delete(tempFile); } catch { }
            }
            catch
            {
                // Non-fatal
            }
        }
    }
}
