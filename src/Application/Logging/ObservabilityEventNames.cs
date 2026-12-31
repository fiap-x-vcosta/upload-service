namespace Application.Logging;

public static class ObservabilityEventNames
{
    public const string VideoAceito = "upload.video.aceito";

    public const string TriagemIniciada = "upload.triagem.iniciada";

    public const string TriagemSucesso = "upload.triagem.sucesso";

    public const string TriagemRejeitada = "upload.triagem.rejeitada";

    public const string PersistenciaSucesso = "upload.persistencia.sucesso";

    public const string PersistenciaFalha = "upload.persistencia.falha";

    public const string StatusProjetado = "upload.status.projetado";

    public const string VideoConcluido = "upload.video.concluido";

    public const string CancelamentoSolicitado = "upload.cancelamento.solicitado";

    public const string SessaoUploadCancelada = "upload.sessao.cancelada";

    public const string SessaoUploadRetomada = "upload.sessao.retomada";

    public const string CancelamentoProcessamentoIndisponivel = "upload.cancelamento.processamento_indisponivel";

    public const string LimitesPlanoIndisponiveis = "upload.limites_plano.indisponiveis";

    public const string WorkerTriagemFalhou = "upload.worker.triagem_falhou";

    public const string WorkerOutboxFalhou = "upload.worker.outbox_falhou";

    public const string WorkerFinalizeFalhou = "upload.worker.finalize_falhou";

    public const string SessaoUploadExpirada = "upload.sessao.expirada";
}
