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
    }
}
