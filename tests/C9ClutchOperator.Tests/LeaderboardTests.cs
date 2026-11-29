using System.Collections.Generic;
using System.Linq;
using C9ClutchOperator.Core.Engines;
using C9ClutchOperator.Core.Models;
using Xunit;

namespace C9ClutchOperator.Tests
{
    public class LeaderboardTests
    {
        [Fact]
        public void LeaderboardManager_SortsEntriesByScoreAndAccuracy()
        {
            var manager = new BoothLeaderboardManager(); // uses default seeds
            
            var newHigh = new SessionSummary(
                "session-top-1",
                "C9_CHAMPION",
                16000,
                5,
                100.0,
                170,
                OperatorRank.SPlus,
                "Cloud9 Stage IGL & Major MVP",
                new List<ReactionResult>()
            );

            manager.RecordSession(newHigh);

            var top = manager.GetTopRankings(10);
            Assert.NotEmpty(top);
            Assert.Equal("C9_CHAMPION", top[0].PlayerTag);
            Assert.Equal(16000, top[0].TotalScore);

            int rank = manager.GetPlayerRank("session-top-1");
            Assert.Equal(1, rank);

            // Verify seeded entries are marked [DEMO]
            var seeded = top.FirstOrDefault(e => e.SessionId == "c9-booth-seed-1");
            Assert.NotNull(seeded);
            Assert.StartsWith("[DEMO]", seeded.PlayerTag);
        }

        [Fact]
        public void LeaderboardManager_DeduplicatesSamePlayerTag_KeepingPersonalBest()
        {
            var manager = new BoothLeaderboardManager();

            var run1 = new SessionSummary("s1", "C9_ACE", 12000, 3, 80.0, 250, OperatorRank.A, "Title", new List<ReactionResult>());
            var run2 = new SessionSummary("s2", "C9_ACE", 18500, 5, 95.0, 190, OperatorRank.SPlus, "Title", new List<ReactionResult>());
            var run3 = new SessionSummary("s3", "C9_ACE", 14000, 4, 88.0, 220, OperatorRank.S, "Title", new List<ReactionResult>());

            manager.RecordSession(run1);
            manager.RecordSession(run2);
            manager.RecordSession(run3);

            var top = manager.GetTopRankings(10);
            var aceEntries = top.Where(e => e.PlayerTag == "C9_ACE").ToList();

            Assert.Single(aceEntries);
            Assert.Equal(18500, aceEntries[0].TotalScore);
            Assert.Equal("s2", aceEntries[0].SessionId);
        }
    }
}
