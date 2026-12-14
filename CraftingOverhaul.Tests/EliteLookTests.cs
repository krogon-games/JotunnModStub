using Corruption.Rules;
using Xunit;

namespace CraftingOverhaul.Tests
{
    /// <summary>Elite look: stars on the health bar, colours, star row (brief D, elite core round).</summary>
    public class EliteLookTests
    {
        [Theory]
        [InlineData(1, 0, 0)]
        [InlineData(2, 0, 1)]
        [InlineData(3, 0, 2)]
        [InlineData(4, 3, 3)]
        [InlineData(5, 4, 4)]
        public void StarsFollowRankThenLevel(int level, int rankStars, int expected)
        {
            Assert.Equal(expected, EliteLookRules.StarsFor(level, rankStars));
        }

        [Fact]
        public void HexParsing()
        {
            Assert.True(EliteLookRules.TryParseHex("#8888FF", out int r, out int g, out int b, out int a));
            Assert.Equal(new[] { 0x88, 0x88, 0xFF, 255 }, new[] { r, g, b, a });
            Assert.True(EliteLookRules.TryParseHex("#FFD24A80", out r, out g, out b, out a));
            Assert.Equal(0x80, a);
            Assert.False(EliteLookRules.TryParseHex("8888FF", out _, out _, out _, out _));
            Assert.False(EliteLookRules.TryParseHex("#88FF", out _, out _, out _, out _));
            Assert.False(EliteLookRules.TryParseHex("#GG8888", out _, out _, out _, out _));
            Assert.False(EliteLookRules.TryParseHex(null, out _, out _, out _, out _));
        }

        [Fact]
        public void StarRowIsCentredAndEvenlySpaced()
        {
            var two = EliteLookRules.StarOffsets(2, 20, 5);
            Assert.Equal(new[] { -5.0, 15.0 }, two);
            var four = EliteLookRules.StarOffsets(4, 10, 0);
            Assert.Equal(new[] { -15.0, -5.0, 5.0, 15.0 }, four);
            Assert.Equal(new[] { 0.0 }, EliteLookRules.StarOffsets(1, 10, 0));
            Assert.Empty(EliteLookRules.StarOffsets(0, 10, 0));
        }

        [Fact]
        public void GlowColourAndRealTableStars()
        {
            Assert.Equal("#FFD24A", EliteLookRules.GlowHex("elite", "#FFFF77"));
            Assert.Equal("#8888FF", EliteLookRules.GlowHex("champion", "#8888FF"));
            Assert.Equal("#8888FF", EliteLookRules.GlowHex("lone_champion", "#8888FF"));
            Assert.True(EliteLookRules.LightRange(0.5) >= 2.0);
            Assert.Equal(4.0, EliteLookRules.LightRange(2.0));
        }
    }
}
