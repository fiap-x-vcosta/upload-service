# Modelo de dados — `upload-service`

Persistência: PostgreSQL (Cloud SQL na GCP; Postgres local nos testes). Object storage: buckets `fiap-x-upload-originais` (frio) e `fiap-x-upload-thumbs` (quente). Outbox/inbox conforme [ADR 003](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/003-outbox-inbox.md).

## Video

Projeção de status do vídeo para listagem/histórico.

| Coluna | Tipo | Regras |
|--------|------|--------|
| `Id` | `uuid` | PK |
| `UserId` | `uuid` | dono; filtro de listagem |
| `NomeOriginal` | `varchar(255)` | nome informado na sessão de upload; vazio vira `video.bin`; truncado em 255 |
| `Status` | `smallint` | enum numérico `StatusVideo` (JSON string na API) |
| `MotivoFalha` | `text` null | rejeição/falha |
| `TotalFrames` | `int` null | frames da fonte (ffprobe); preenchido ao enfileirar; handoff Pub/Sub |
| `DurationSeconds` | `double` null | duração da fonte; listagem; preenchido ao enfileirar |
| `Width` | `int` null | largura em pixels; listagem; preenchido ao enfileirar |
| `Height` | `int` null | altura em pixels; listagem; preenchido ao enfileirar |
| `SizeBytes` | `bigint` null | tamanho do arquivo original; listagem; preenchido ao enfileirar |
| `TamanhoDeclaradoBytes` | `bigint` null | tamanho informado na sessão, substituído na retomada; teto da URL assinada e da triagem; `null` só em vídeos anteriores à coluna |
| `CriadoEm` | `timestamptz` | UTC na criação da sessão de upload |

Índices: `(UserId, CriadoEm)` para listagem paginada por cursor; `Status` para filtros por estado.

Uso mensal: soma de `SizeBytes`, ou de `TamanhoDeclaradoBytes` enquanto o real não é conhecido, pelo mês UTC de `CriadoEm`. Ficam fora `Falha`, `FalhaAoPersistir` e `Cancelado` sem `SizeBytes` (cancelado antes do envio). Sessão expirada é removida da tabela.

Filtro `nome` da listagem: função SQL `normalize_nome_filtro(text)` (bind no parâmetro já normalizado na aplicação); sem coluna denormalizada.

Chaves de object storage e conjunto de thumbs **não** são colunas: chaves calculadas no domínio a partir de `UserId` + `Id` (+ índice `0..4`).

### StatusVideo (persistido como número)

| Valor | Nome |
|------:|------|
| 0 | `AguardandoUpload` |
| 1 | `EmTriagem` |
| 2 | `RejeitadoNaTriagem` |
| 3 | `FalhaAoPersistir` |
| 4 | `Enfileirado` |
| 5 | `ExtraindoFrames` |
| 6 | `CriandoZip` |
| 7 | `CancelamentoSolicitado` |
| 8 | `Sucesso` |
| 9 | `Falha` |
| 10 | `Cancelado` |

`AguardandoUpload`: sessão criada; objeto ainda não confirmado. Finalize (`upload-originais-object-finalize`) → `EmTriagem`.

`ExtraindoFrames` ← evento `iniciado`; `CriandoZip` ← evento `criandoZip` ([catálogo](https://github.com/fiap-x-vcosta/docs/blob/main/eventos/02_processamento-video-atualizado.md)).

### Chaves de object storage

- Original (frio `fiap-x-upload-originais`): `{userId}/{videoId}/original`
- Thumb (quente `fiap-x-upload-thumbs`): `{userId}/{videoId}/thumbs/{index}.jpg` com `index` em `0..4`

## Outbox

Intenção de publicação no Pub/Sub na mesma transação do estado de domínio ([ADR 003](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/003-outbox-inbox.md)).

| Coluna | Tipo | Regras |
|--------|------|--------|
| `Id` | `uuid` | PK |
| `EventId` | `uuid` | idempotência do envelope |
| `Type` | `text` | nome do tópico / tipo do catálogo |
| `Version` | `int` | versão do contrato |
| `OccurredAt` | `timestamptz` | UTC |
| `Payload` | `jsonb` | envelope completo |
| `PublishedAt` | `timestamptz` null | preenchido pelo relay após publish |

Publica tipicamente `upload-video-atualizado`.

## Inbox

Deduplicação de consumo ([ADR 003](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/003-outbox-inbox.md)).

| Coluna | Tipo | Regras |
|--------|------|--------|
| `EventId` | `uuid` | PK / unique |
| `ProcessedAt` | `timestamptz` | UTC |

Consome tipicamente `processamento-video-atualizado`.
