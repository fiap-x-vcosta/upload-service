# upload-service

Serviço de upload, triagem, thumbs de catálogo e projeção de status do sistema FIAP X. Org [`fiap-x-vcosta`](https://github.com/fiap-x-vcosta).

Canon de produto: [`docs`](https://github.com/fiap-x-vcosta/docs).

## Escopo

- Aceite HTTP de **sessão de upload** (`AguardandoUpload` + **202** + URL assinada de escrita); o cliente faz PUT direto no frio — [ADR 006](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/006-upload-url-assinada-finalize.md)
- Worker: consome `OBJECT_FINALIZE` → `EmTriagem`; triagem (ffprobe + até 5 thumbs)
- Buckets próprios: `fiap-x-upload-originais` (frio) e `fiap-x-upload-thumbs` (quente) — [ADR 001](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/001-storage-multi-tier.md)
- Outbox (`upload-video-atualizado`) / inbox (`processamento-video-atualizado`) — [ADR 003](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/003-outbox-inbox.md)
- Persistência em **PostgreSQL** / Cloud SQL
- **Sem smoke próprio** — smoke via orquestração e2e
- **Sem HTTPRoute público** — acesso via `bff`

## Endpoints

| Método | Path | Auth |
|--------|------|------|
| `GET` | `/upload/health` | anônimo |
| `POST` | `/upload/videos` | JWT — cria sessão (`videoId`, `uploadUrl`, `expiresAt`) a partir de `nomeOriginal`, `contentType` e `tamanhoBytes` (obrigatório, > 0; senão **400**); **sem** multipart do arquivo |
| `GET` | `/upload/videos?limit&cursor&sort&nome&status` | JWT; resposta com `prevCursor`/`nextCursor`/`totalCount`/`totalPages` |
| `GET` | `/upload/videos/{id}/thumbs/{index}` | JWT |
| `POST` | `/upload/videos/{id}/cancelamento` | JWT |
| `POST` | `/upload/videos/{id}/retomada-upload` | JWT — nova URL assinada enquanto `AguardandoUpload`; `tamanhoBytes` (obrigatório) substitui o declarado |
| `GET` | `/system/upload/videos/{videoId}` | `X-Service-Key` |
| `GET` | `/system/upload/usuarios/{userId}/uso?meses` | `X-Service-Key` — bytes enviados por mês (UTC), do mais recente ao mais antigo; `meses` de 1 a 12, padrão 1 |

O PUT na `uploadUrl` exige o header `x-goog-content-length-range: 0,{tamanhoBytes}`, com o valor declarado na sessão ou na retomada. A triagem rejeita o arquivo maior que o declarado.

## Limites do plano

Na sessão e na retomada, o serviço consulta `GET /system/assinatura/limites/{userId}` no [`assinatura-service`](https://github.com/fiap-x-vcosta/assinatura-service) (timeout de 5 s) e valida `tamanhoBytes` ([ADR 008](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/008-assinatura-limites-plano.md)):

- acima de `maxVideoMb` ou do volume mensal `maxUploadMbMes`: **422**, título "Limite do plano excedido"
- limites indisponíveis ou usuário sem assinatura: **503**

A regra de contagem está em [uso mensal de upload](https://github.com/fiap-x-vcosta/docs/blob/main/especificacao/02_requisitos-funcionais.md#uso-mensal-de-upload). Envios simultâneos do mesmo usuário são serializados por um advisory lock do Postgres.

## Layout

| Peça | Papel |
|------|--------|
| `src/Domain` | `Video`, `StatusVideo`, tags de thumb |
| `src/Application` | UseCases MediatR + ports |
| `src/Infrastructure` | EF, storage, FFmpeg, outbox/inbox, workers |
| `src/Api` | Controllers `Business/` + `SystemApi/` |
| `docs/modelo-de-dados.md` | ER do serviço |
| `docs/requestly/` | Collection Requestly |
| `tests/UnitTests` | Gate Coverlet ≥ 80% line/branch |
| `tests/IntegrationTests` | HTTP + Testcontainers |
| `terraform/` | Cloud SQL, buckets frio/quente, Pub/Sub sub+DLQ, SM |
| `k8s/` | Deployments API+worker (mesma imagem), Service ClusterIP, HPA, KSA — **sem** HTTPRoute público |
| `Dockerfile` | Multi-stage .NET 8 + ffmpeg + secret NuGet BuildKit |
| `.github/workflows/` | CI dotnet + terraform no PR; SonarCloud também no `push` da `main`; `build-push`; `deploy` / `tf-apply` / `tf-destroy` manuais |

## Local

### Docker (API + worker + Postgres + fake-GCS + Pub/Sub)

```bash
cp .env.example .env
# JWT_PUBLIC_KEY_FILE → PEM público do autenticacao-service
# NUGET_AUTH_TOKEN → PAT read:packages (build da imagem)

export NUGET_AUTH_TOKEN=…   # necessário no build
docker compose --env-file .env --profile app up --build
# API :8082  |  Postgres :5433  |  fake-GCS :4443  |  Pub/Sub :8085
# UI emuladores: http://localhost:9090  (Storage + Pub/Sub)
# health: GET http://localhost:8082/upload/health
# criar ou retomar sessão exige o assinatura-service em :8088
```

Storage compartilhado via **fake-gcs**; Pub/Sub via emulador oficial (`PUBSUB_EMULATOR_HOST`). O fake-gcs não emite `OBJECT_FINALIZE`: no compose orquestrado (`e2e`), um **proxy** na frente do fake-gcs publica no tópico `upload-originais-object-finalize` do emulator após PUT 2xx (mesmo contrato que a notificação GCS na GCP). Compose usa **ffmpeg real** (`Media:UseStub=false`) — envie um MP4 válido para ver thumbs JPEG. UI: [gcp-emulator-ui](https://github.com/drehelis/gcp-emulator-ui) em `:9090` (buckets + tópicos; subscription `debug-upload-video-atualizado` para puxar eventos do outbox).

Requestly: collection em `docs/requestly/upload.requestly.json` (`uploadBaseUrl` + Bearer `{{token}}`). Environments compartilhados: [`e2e/docs/requestly/environments/fiap-x.requestly.json`](https://github.com/fiap-x-vcosta/e2e/blob/main/docs/requestly/environments/fiap-x.requestly.json).

### `dotnet run` (processo único)

```bash
docker compose up db -d
dotnet restore upload-service.sln
dotnet run --project src/Api/Api.csproj
# → http://localhost:8080/upload/health
```

Development usa storage/PubSub in-memory no mesmo processo (`appsettings.Development.json`).

## Chaves de mídia

- Original: `{userId}/{videoId}/original`
- Thumbs: `{userId}/{videoId}/thumbs/{index}.jpg` (`0..4`); listagem devolve URLs `/upload/videos/{id}/thumbs/{index}`

## Kubernetes

- Namespace `fiap-x`; Service ClusterIP só na API; Workload Identity KSA→GSA `upload-service@fiap-x-vcosta.iam.gserviceaccount.com`
- Dois Deployments, **mesma imagem** `upload-service`:
  - `upload-service` — HTTP + migrate (`Hosting__RunWorkers=false`)
  - `upload-worker` — finalize do original / triagem / outbox / inbox (`Hosting__RunWorkers=true`, sem migrate)
- Sidecars: Cloud SQL Auth Proxy (privado) + Datadog agent
- JWT via JWKS interno: `http://autenticacao-service.fiap-x.svc.cluster.local/autenticacao/.well-known/jwks.json`
- **Sem** `HTTPRoute` / `HealthCheckPolicy` — API só interna ao cluster (entrada pública = `/bff`)
- Deploy manual (`workflow_dispatch`) sincroniza Secret a partir de org secrets + SM `upload-service-app-config`; aplica os dois Deployments; smoke `in-cluster` no health da API
- Orquestração canônica da janela = e2e `demo-up` / `demo-down`

## Infra GCP (Terraform)

- Cloud SQL Postgres 16 privada (`db-f1-micro`, ZONAL, backups off); database/usuário `upload`
- Buckets Standard (ADR 001): `fiap-x-upload-originais` (frio), `fiap-x-upload-thumbs` (quente) + bucket de access logs; IAM `objectUser` na SA `upload-service`; CORS no frio para a origem do `web`
- Pub/Sub (catálogo): publisher em `upload-video-atualizado`; subscription `upload-processamento-video-atualizado` + DLQ (tópicos em [`infra-events`](https://github.com/fiap-x-vcosta/infra-events))
- Pub/Sub (plataforma): tópico `upload-originais-object-finalize` + subscription do worker (+ DLQ) **neste** Terraform; `google_storage_notification` `OBJECT_FINALIZE` no bucket frio → esse tópico (fora do catálogo; [ADR 006](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/006-upload-url-assinada-finalize.md))
- Secret Manager `upload-service-app-config` (JSON): `ConnectionStrings__DefaultConnection` (`Host=127.0.0.1` via Cloud SQL Auth Proxy)
- Apply/destroy: workflows manuais `tf-apply` / `tf-destroy` (custo; destruir após validar)
- Deploy GKE + smoke canônico: orquestração e2e

```bash
cd terraform
terraform fmt -check
terraform init -backend=false
terraform validate
```
