using Domain.Entities;
using Infrastructure.Database;
using Infrastructure.Database.Repositories;
using Microsoft.EntityFrameworkCore;

namespace UnitTests.Infrastructure;

public sealed class VideoRepositoryUsoTests
{
    private static readonly DateTime Janeiro = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task SomarUsoDoMes_AplicaARegraDeContagem()
    {
        await using var db = CriarDb();
        var userId = Guid.NewGuid();
        var ignorado = Adicionar(db, userId, 1_000_000);
        Adicionar(db, userId, 1);
        Adicionar(db, userId, 10, v =>
        {
            v.MarcarEmTriagem();
            v.RejeitarNaTriagem("x");
        });
        Adicionar(db, userId, 999, v => Enfileirar(v, 100));
        Adicionar(db, userId, 999, v =>
        {
            Enfileirar(v, 1_000);
            v.MarcarCancelado();
        });
        Adicionar(db, userId, 2_000_000, v => v.CancelarSessaoAguardandoUpload());
        Adicionar(db, userId, 3_000_000, v =>
        {
            v.MarcarEmTriagem();
            v.MarcarFalhaAoPersistir("x");
        });
        Adicionar(db, userId, 4_000_000, v =>
        {
            Enfileirar(v, 4_000_000);
            v.MarcarFalha("x");
        });
        Adicionar(db, Guid.NewGuid(), 5_000_000);
        await db.SaveChangesAsync();
        var repo = new VideoRepository(db);

        await repo.BloquearUsoDoUsuarioAsync(userId);
        var total = await repo.SomarUsoDoMesAsync(userId, Janeiro, ignorado.Id);

        Assert.Equal(1_111, total);
    }

    [Fact]
    public async Task Uso_RespeitaOLimiteDoMes()
    {
        await using var db = CriarDb();
        var userId = Guid.NewGuid();
        Adicionar(db, userId, 1, criadoEm: Janeiro.AddTicks(-1));
        Adicionar(db, userId, 10, criadoEm: Janeiro);
        Adicionar(db, userId, 100, criadoEm: Janeiro.AddMonths(1).AddTicks(-1));
        Adicionar(db, userId, 1_000, criadoEm: Janeiro.AddMonths(1));
        await db.SaveChangesAsync();
        var repo = new VideoRepository(db);

        var total = await repo.SomarUsoDoMesAsync(userId, Janeiro, Guid.Empty);
        var porMes = await repo.ListarUsoMensalAsync(userId, Janeiro);

        Assert.Equal(110, total);
        Assert.Equal(
            [(2026, 1, 110L), (2026, 2, 1_000L)],
            porMes.OrderBy(u => u.Mes).Select(u => (u.Ano, u.Mes, u.Bytes)));
    }

    private static void Enfileirar(Video video, long sizeBytes)
    {
        video.MarcarEmTriagem();
        video.MarcarEnfileirado(10, 1, 10, 10, sizeBytes);
    }

    private static Video Adicionar(
        AppDbContext db,
        Guid userId,
        long declarado,
        Action<Video>? preparar = null,
        DateTime? criadoEm = null)
    {
        var video = Video.Criar(userId, "a.mp4", declarado);
        preparar?.Invoke(video);
        db.Videos.Add(video);
        db.Entry(video).Property(v => v.CriadoEm).CurrentValue = criadoEm ?? Janeiro.AddDays(5);
        return video;
    }

    private static AppDbContext CriarDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options);
}
