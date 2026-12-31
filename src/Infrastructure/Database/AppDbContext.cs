using System.Reflection;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Database;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Video> Videos => Set<Video>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    public static string NormalizeNomeFiltro(string nome) =>
        throw new NotSupportedException();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var videos = modelBuilder.Entity<Video>();
        videos.ToTable("videos");
        videos.HasKey(v => v.Id);
        videos.Property(v => v.UserId).IsRequired();
        videos.Property(v => v.NomeOriginal).HasMaxLength(Video.NomeOriginalMaxLength).IsRequired();
        videos.Property(v => v.Status).HasConversion<short>().IsRequired();
        videos.Property(v => v.MotivoFalha);
        videos.Property(v => v.TotalFrames);
        videos.Property(v => v.DurationSeconds);
        videos.Property(v => v.Width);
        videos.Property(v => v.Height);
        videos.Property(v => v.SizeBytes);
        videos.Property(v => v.TamanhoDeclaradoBytes);
        videos.Property(v => v.CriadoEm).IsRequired();
        videos.Ignore(v => v.ObjectKeyOriginal);
        videos.HasIndex(v => new { v.UserId, v.CriadoEm });
        videos.HasIndex(v => v.Status);

        var outbox = modelBuilder.Entity<OutboxMessage>();
        outbox.ToTable("outbox");
        outbox.HasKey(o => o.Id);
        outbox.Property(o => o.EventId).IsRequired();
        outbox.Property(o => o.Type).HasMaxLength(200).IsRequired();
        outbox.Property(o => o.Version).IsRequired();
        outbox.Property(o => o.OccurredAt).IsRequired();
        outbox.Property(o => o.Payload).HasColumnType("jsonb").IsRequired();
        outbox.Property(o => o.PublishedAt);
        outbox.HasIndex(o => o.PublishedAt);

        var inbox = modelBuilder.Entity<InboxMessage>();
        inbox.ToTable("inbox");
        inbox.HasKey(i => i.EventId);
        inbox.Property(i => i.ProcessedAt).IsRequired();

        modelBuilder
            .HasDbFunction(typeof(AppDbContext).GetMethod(
                nameof(NormalizeNomeFiltro),
                BindingFlags.Public | BindingFlags.Static)!)
            .HasName("normalize_nome_filtro");
    }
}
