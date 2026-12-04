# upload-service

Serviço de upload, triagem, thumbs de catálogo e projeção de status do sistema FIAP X. Org [`fiap-x-vcosta`](https://github.com/fiap-x-vcosta).

Canon de produto: [`docs`](https://github.com/fiap-x-vcosta/docs).

## Escopo

- Aceite de upload e projeção de status (`StatusVideo`)
- Buckets próprios: `fiap-x-upload-originais` (frio) e `fiap-x-upload-thumbs` (quente) — [ADR 001](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/001-storage-multi-tier.md)
- Outbox/inbox — [ADR 003](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/003-outbox-inbox.md)
- Persistência em **PostgreSQL** / Cloud SQL
- **Sem smoke próprio** — smoke via orquestração e2e
- **Sem HTTPRoute público** — acesso via `bff`

## Endpoints (esqueleto)

| Método | Path | Auth |
|--------|------|------|
| `GET` | `/upload/health` | anônimo |

Demais rotas de negócio e `SystemApi` entram nas próximas partes.

## Layout

| Peça | Papel |
|------|--------|
| `src/Domain` | `Video`, `StatusVideo`, tags de thumb |
| `src/Application` | Ports / casos de uso |
| `src/Infrastructure` | DI e adapters |
| `src/Api` | Controllers `Business/` e `SystemApi/` |
| `docs/modelo-de-dados.md` | ER do serviço |
| `tests/UnitTests` | Gate Coverlet ≥ 80% line/branch |
| `tests/IntegrationTests` | HTTP |
| `terraform/` | Stub (recursos na Parte 3) |
| `.github/workflows/` | CI dotnet + terraform |

## Local

```bash
export NUGET_AUTH_TOKEN=…          # PAT read:packages
dotnet restore upload-service.sln
dotnet run --project src/Api/Api.csproj
# → http://localhost:8080/upload/health
# Swagger: http://localhost:8080/swagger
```

## Chaves de mídia

- Original: `{userId}/{videoId}/original`
- Thumbs: `{userId}/{videoId}/thumbs/{index}.jpg` (`0..4`; tags de API `1s`, `-1s`, `1/2`, `2/5`, `4/5`)
