using Domain.Services;

namespace UnitTests.Domain.Services;

public sealed class ThumbSeekTests
{
    [Fact]
    public void Resolve_DeduplicaTimestampsIguais()
    {
        var seeks = ThumbSeek.Resolve(0.2);

        Assert.NotEmpty(seeks);
        Assert.Equal(seeks.Select(s => s.Seconds).Distinct().Count(), seeks.Count);
        Assert.All(seeks, s => Assert.InRange(s.Seconds, 0, 0.2));
    }

    [Fact]
    public void Resolve_DuracaoTipica_CincoAlvos()
    {
        var seeks = ThumbSeek.Resolve(100);

        Assert.Equal(5, seeks.Count);
        Assert.Contains(seeks, s => s.Index == 0 && Math.Abs(s.Seconds - 1.0) < 0.01);
    }
}
