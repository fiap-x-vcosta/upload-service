using Application.Abstractions.Persistence;
using Application.UseCases.Video.Queries.ObterUsoMensal;
using Moq;

namespace UnitTests.Application;

public sealed class ObterUsoMensalQueryHandlerTests
{
    private readonly Mock<IVideoRepository> _videos = new();
    private readonly Mock<TimeProvider> _relogio = new();

    public ObterUsoMensalQueryHandlerTests() =>
        _relogio.Setup(r => r.GetUtcNow()).Returns(new DateTimeOffset(2026, 1, 15, 0, 0, 0, TimeSpan.Zero));

    [Fact]
    public async Task Handle_PreencheMesesSemEnvioComZero()
    {
        var userId = Guid.NewGuid();
        _videos.Setup(v => v.ListarUsoMensalAsync(
                userId,
                new DateTime(2025, 11, 1, 0, 0, 0, DateTimeKind.Utc),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([new UsoMensal(2025, 11, 10), new UsoMensal(2026, 1, 30)]);

        var result = await CriarHandler().Handle(new ObterUsoMensalQuery(userId, 3), CancellationToken.None);

        Assert.Equal(userId, result.UserId);
        Assert.Equal(
            [
                new UsoDoMes(new DateOnly(2026, 1, 1), 30),
                new UsoDoMes(new DateOnly(2025, 12, 1), 0),
                new UsoDoMes(new DateOnly(2025, 11, 1), 10)
            ],
            result.Meses);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public async Task Handle_MesesForaDoIntervalo_Lanca(int meses)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            CriarHandler().Handle(new ObterUsoMensalQuery(Guid.NewGuid(), meses), CancellationToken.None));
    }

    private ObterUsoMensalQueryHandler CriarHandler() => new(_videos.Object, _relogio.Object);
}
