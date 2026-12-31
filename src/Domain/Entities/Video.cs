using Domain.Enums;
using Domain.Exceptions;

namespace Domain.Entities;

public sealed class Video
{
    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string NomeOriginal { get; private set; } = string.Empty;

    public StatusVideo Status { get; private set; }

    public string? MotivoFalha { get; private set; }

    public int? TotalFrames { get; private set; }

    public double? DurationSeconds { get; private set; }

    public int? Width { get; private set; }

    public int? Height { get; private set; }

    public long? SizeBytes { get; private set; }

    public long? TamanhoDeclaradoBytes { get; private set; }

    public DateTime CriadoEm { get; private set; }

    public const int NomeOriginalMaxLength = 255;

    public const string NomeOriginalPadrao = "video.bin";

    public string ObjectKeyOriginal => $"{UserId}/{Id}/original";

    private Video()
    {
    }

    public static Video Criar(Guid userId, string? nomeOriginal, long tamanhoDeclaradoBytes)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("UserId inválido.", nameof(userId));
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tamanhoDeclaradoBytes);

        return new Video
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            NomeOriginal = NormalizarNomeOriginal(nomeOriginal),
            Status = StatusVideo.AguardandoUpload,
            MotivoFalha = null,
            TotalFrames = null,
            DurationSeconds = null,
            Width = null,
            Height = null,
            SizeBytes = null,
            TamanhoDeclaradoBytes = tamanhoDeclaradoBytes,
            CriadoEm = DateTime.UtcNow
        };
    }

    public string ThumbObjectKey(int index) => ThumbTags.ObjectKey(UserId, Id, index);

    public void MarcarEmTriagem()
    {
        if (Status is StatusVideo.EmTriagem)
        {
            return;
        }

        EnsureStatus(StatusVideo.AguardandoUpload);
        Status = StatusVideo.EmTriagem;
        MotivoFalha = null;
    }

    public void RejeitarNaTriagem(string motivo)
    {
        EnsureStatus(StatusVideo.EmTriagem);
        EnsureMotivo(motivo);
        Status = StatusVideo.RejeitadoNaTriagem;
        MotivoFalha = motivo;
    }

    public void MarcarFalhaAoPersistir(string motivo)
    {
        EnsureStatus(StatusVideo.EmTriagem);
        EnsureMotivo(motivo);
        Status = StatusVideo.FalhaAoPersistir;
        MotivoFalha = motivo;
    }

    public void MarcarEnfileirado(
        int totalFrames,
        double durationSeconds,
        int width,
        int height,
        long sizeBytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(totalFrames);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(durationSeconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sizeBytes);
        EnsureStatus(StatusVideo.EmTriagem);
        TotalFrames = totalFrames;
        DurationSeconds = durationSeconds;
        Width = width;
        Height = height;
        SizeBytes = sizeBytes;
        Status = StatusVideo.Enfileirado;
        MotivoFalha = null;
    }

    public void MarcarExtraindoFrames()
    {
        if (Status is StatusVideo.CancelamentoSolicitado)
        {
            return;
        }

        EnsureStatus(StatusVideo.Enfileirado);
        Status = StatusVideo.ExtraindoFrames;
    }

    public void MarcarCriandoZip()
    {
        if (Status is StatusVideo.CancelamentoSolicitado
            or StatusVideo.CriandoZip
            or StatusVideo.Sucesso
            or StatusVideo.Falha
            or StatusVideo.Cancelado)
        {
            return;
        }

        EnsureStatus(StatusVideo.Enfileirado, StatusVideo.ExtraindoFrames);
        Status = StatusVideo.CriandoZip;
    }

    public void MarcarSucesso()
    {
        EnsureStatus(
            StatusVideo.ExtraindoFrames,
            StatusVideo.CriandoZip,
            StatusVideo.CancelamentoSolicitado);
        Status = StatusVideo.Sucesso;
        MotivoFalha = null;
    }

    public void MarcarFalha(string motivo)
    {
        EnsureMotivo(motivo);
        EnsureStatus(
            StatusVideo.Enfileirado,
            StatusVideo.ExtraindoFrames,
            StatusVideo.CriandoZip,
            StatusVideo.CancelamentoSolicitado);
        Status = StatusVideo.Falha;
        MotivoFalha = motivo;
    }

    public void SolicitarCancelamento()
    {
        EnsureStatus(
            StatusVideo.Enfileirado,
            StatusVideo.ExtraindoFrames,
            StatusVideo.CriandoZip);
        Status = StatusVideo.CancelamentoSolicitado;
    }

    public void CancelarSessaoAguardandoUpload()
    {
        EnsureStatus(StatusVideo.AguardandoUpload);
        Status = StatusVideo.Cancelado;
        MotivoFalha = null;
    }

    public void MarcarCancelado()
    {
        EnsureStatus(
            StatusVideo.Enfileirado,
            StatusVideo.ExtraindoFrames,
            StatusVideo.CriandoZip,
            StatusVideo.CancelamentoSolicitado);
        Status = StatusVideo.Cancelado;
        MotivoFalha = null;
    }

    public void RetomarSessaoUpload(long tamanhoDeclaradoBytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tamanhoDeclaradoBytes);
        EnsureStatus(StatusVideo.AguardandoUpload);
        TamanhoDeclaradoBytes = tamanhoDeclaradoBytes;
    }

    public bool ExcedeTamanhoDeclarado(long tamanhoRealBytes) =>
        tamanhoRealBytes > TamanhoDeclaradoBytes;

    private void EnsureStatus(params StatusVideo[] allowed)
    {
        if (Array.IndexOf(allowed, Status) < 0)
        {
            throw new BusinessRuleException(
                $"Transição inválida a partir de '{Status}'.");
        }
    }

    private static string NormalizarNomeOriginal(string? nomeOriginal)
    {
        var nome = nomeOriginal?.Trim();
        if (string.IsNullOrEmpty(nome))
        {
            return NomeOriginalPadrao;
        }

        return nome.Length > NomeOriginalMaxLength ? nome[..NomeOriginalMaxLength] : nome;
    }

    private static void EnsureMotivo(string motivo)
    {
        if (string.IsNullOrWhiteSpace(motivo))
        {
            throw new ArgumentException("Motivo inválido.", nameof(motivo));
        }
    }
}
