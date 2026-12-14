# KeyGate Design

**Spec**: `.specs/features/keygate/spec.md`
**Status**: Approved
**Reviewed**: review.md

---

## Architecture Overview

```mermaid
flowchart LR
    Apps[React / React Native / serviços] -->|/connect/*| API
    Admin[Client administrativo] -->|/api/admin/*| API
    API[KeyGate.API] --> Service[KeyGate.Service]
    Service --> Core[KeyGate.Core: interfaces]
    Repository[KeyGate.Repository] --> Core
    Repository --> SQL[(SQL Server)]
    Resource[APIs .NET] -->|discovery + JWKS| API
```

```mermaid
sequenceDiagram
    participant C as Client
    participant A as KeyGate.API
    participant S as Service
    participant D as Banco
    C->>A: GET /connect/authorize (PKCE)
    A-->>C: redirect /account/login
    C->>A: POST e-mail e senha
    A->>S: verificar credenciais
    S->>D: UserManager (falhas, bloqueio)
    alt senha provisória
        A-->>C: cookie curto de troca, tela de troca
    end
    A-->>C: cookie SSO, volta ao authorize
    A-->>C: redirect_uri?code=
    C->>A: POST /connect/token
    A->>S: montar principal (usuário ativo, papéis, auth_time)
    S->>D: leitura
    A-->>C: access, id e refresh token
```

Projeto novo: não há código a reaproveitar. O que se reaproveita é o que as bibliotecas já fazem: PKCE, rotação, detecção de reuso, comparação de `redirect_uri`, discovery e JWKS (OpenIddict); hash de senha, bloqueio e security stamp (Identity); rate limiter, CORS, health checks e Data Protection (ASP.NET Core).

## Solution

```
KeyGate.slnx  Directory.Build.props  Directory.Packages.props  .gitignore  README.md
src/KeyGate.Core | KeyGate.Repository | KeyGate.Service | KeyGate.API
tests/KeyGate.Tests
samples/KeyGate.SampleClient      (console, sem pacote)
```

| Pacote | Versão | Projeto |
| --- | --- | --- |
| Microsoft.Extensions.Identity.Stores, OpenIddict.EntityFrameworkCore.Models | 10.0.x / 7.10.1 | Core |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore, EF Core SqlServer e Design, OpenIddict.EntityFrameworkCore, Microsoft.AspNetCore.DataProtection.EntityFrameworkCore | 10.0.x / 7.10.1 | Repository |
| Microsoft.Extensions.Identity.Core, OpenIddict.Abstractions, FluentValidation 12.2.0, Riok.Mapperly 4.3.1 | | Service |
| OpenIddict.AspNetCore, OpenIddict.Validation.ServerIntegration, OpenIddict.Validation.AspNetCore, Autofac.Extensions.DependencyInjection 11.0.3 | | API |
| xunit.v3, xunit.runner.visualstudio, Microsoft.NET.Test.Sdk, Microsoft.AspNetCore.Mvc.Testing, Microsoft.AspNetCore.Authentication.JwtBearer, Microsoft.EntityFrameworkCore.Sqlite | | Tests |

Core referencia pacotes só para que `KeyGateUser` e `KeyGateClient` existam onde o Service os vê; nenhum deles traz EF.

## Data Models

Todas as datas são `DateTime` UTC (SQLite não ordena `DateTimeOffset`). Chaves `Guid`.

| Entidade | Campos | Restrições |
| --- | --- | --- |
| `KeyGateUser : IdentityUser<Guid>` | `DisplayName`(200), `IsDisabled`, `MustChangePassword`; `UserName` = e-mail | índices únicos em `NormalizedUserName` e `NormalizedEmail` |
| `Application : BaseEntity` | `Key`(50), `Name`(200), `IsDisabled`, `Version` (Guid, concurrency token) | `Key` única |
| `ApplicationRole : BaseEntity` | `ApplicationId`, `Name`(100), `NormalizedName` | único (`ApplicationId`, `NormalizedName`) |
| `UserRoleAssignment : BaseEntity` | `UserId`, `RoleId` | único (`UserId`, `RoleId`); cascade do papel |
| `AuditEntry : BaseEntity` | `OccurredAtUtc`, `ActorUserId?`, `Action`(100), `TargetType`(50), `TargetId`(100)?, `IpAddress`(45)? | índice em `OccurredAtUtc` |
| `KeyGateClient` (aplicação do OpenIddict) | `ApplicationId`, `IsDisabled` | FK sem cascade |

Entidades do OpenIddict substituídas com chave `Guid`: `KeyGateClient`, authorization, scope e token. `KeyGateDbContext : IdentityUserContext<KeyGateUser, Guid>` (sem tabelas de role), mais `DataProtectionKey`.

Cada `Application` cria um scope do OpenIddict com nome e resource iguais à `Key`.

## Components

### Core
- `Entities/`, `Dtos/` (requests e responses por recurso, `PagedResult<T>`), `Exceptions/` (`ResourceNotFoundException`, `ConflictException`, `PersistenceException`).
- `IGenericRepository<T> where T : BaseEntity`: `FetchByIdAsync`, `FetchFirstAsync(predicate)`, `ListAsync(predicate)`, `CountAsync(predicate)`, `AddAsync`, `Remove`. Sem `IQueryable` na interface.
- `IAuditEntryRepository : IGenericRepository<AuditEntry>`: `ListPageAsync(page, pageSize)`.
- `IUnitOfWork`: `SaveChangesAsync`, `ExecuteInTransactionAsync(operation, ct)`. `UserManager` e managers do OpenIddict usam o mesmo `DbContext` do escopo, então entram na transação.
- Interfaces de serviço, `ICurrentActor` (id do usuário e IP), `IDatabaseProbe`.

### Repository
`KeyGateDbContext`, `Configurations/`, `Migrations/`, `GenericRepository<T>`, `AuditEntryRepository`, `UnitOfWork`, `DatabaseProbe`, factory de design-time (connection string fictícia; gerar migration não conecta).

### Service
| Serviço | Responsabilidade |
| --- | --- |
| `UserService` | cadastro, desativação, reset, papéis do usuário |
| `ApplicationService` | aplicações, papéis, scope correspondente |
| `ClientService` | clients, secret, validação de URIs, escopos concedidos |
| `AdminGuard` | proteção do último admin e do último client administrativo |
| `SignInService` | credenciais, bloqueio, troca de senha |
| `TokenPrincipalService` | decide se emite e com quais claims, audience e validade |
| `SessionRevocationService` | revogação por usuário, por usuário+client, por client |
| `AuditService` | gravação e consulta |
| `AdminSeeder` | primeiro admin |

Mais `Mapping/` (Mapperly) e `Validators/` (FluentValidation, chamados pelos serviços). Listagens de `UserManager.Users` e dos managers são materializadas via `IAsyncEnumerable<T>`, sem referência a EF.

### API
`Controllers/Admin/`, `Controllers/Connect/` (`Authorization`, `Token`, `EndSession` em passthrough), `Pages/Account/` (`Login`, `ChangePassword`, `Logout`, `SignedOut`), `Pages/Error`, `Security/`, `ErrorHandling/`, `Health/`, `Modules/` (Autofac), `Program.cs` dividido em métodos de extensão por assunto.

| Método e rota (`/api/admin`) | Ação |
| --- | --- |
| `POST`, `GET /users`; `GET`, `PUT /users/{id}` | USER-01, 05, 07 |
| `POST /users/{id}/deactivate`, `/activate`, `/reset-password` `{temporaryPassword}` | USER-04, 06 |
| `PUT`, `DELETE /users/{id}/roles/{roleId}` | ROLE-02 |
| `POST`, `GET /applications`; `GET`, `PUT /applications/{id}`; `POST /{id}/deactivate`, `/activate` | APP-01..03 |
| `POST`, `GET /applications/{id}/roles`; `DELETE /roles/{id}` | ROLE-01, 03 |
| `POST /applications/{id}/clients`; `GET /clients`; `GET`, `PUT /clients/{id}`; `POST /{id}/deactivate`, `/activate`, `/rotate-secret` | CLI-01..05 |
| `GET /audit-entries` | AUD-04 |

Contratos: `{email, displayName, temporaryPassword}` (usuário), `{key, name}` (aplicação), `{name}` (papel), `{clientId, displayName, type: public|confidential, applicationType: web|native, flows: [authorization_code, refresh_token, client_credentials], redirectUris[], postLogoutRedirectUris[], grantedApplicationKeys[]}` (client). `page` começa em 1, `pageSize` 20, acima de 100 é 400.

## Mechanisms

**Endpoints OIDC.** `/connect/authorize`, `/connect/token`, `/connect/logout`; só authorization code, refresh e client credentials habilitados; PKCE obrigatório e só S256; `DisableAccessTokenEncryption`; `RefreshTokenReuseLeeway` 30 s; consentimento implícito.

**Principal do usuário** (`TokenPrincipalService`, usado no authorize, na troca de código e na renovação): usuário existe e não está desativado; o security stamp da claim é o atual (rejeita tokens anteriores a reset ou desativação, inclusive os emitidos em paralelo à revogação); `auth_time` (hora do login, levada de token em token) tem menos de 30 dias; `audience` = `Key` da aplicação do client; papéis lidos agora, só dessa aplicação; validade do refresh = mínimo entre 14 dias e o que falta para `auth_time` + 30 dias. No authorize, na troca e na renovação, qualquer escopo de aplicação diferente da `Key` do próprio client é recusado com `invalid_scope`, mesmo que o client tenha a permissão para Client Credentials. Destinos: `role` vai no access token; `sub`, `email`, `name`, `auth_time` no ID token; security stamp em nenhum dos dois.

**Client credentials.** `sub` = `client_id`; audience = escopos pedidos (todos concedidos) ou a própria `Key`; sem papéis.

**Client ou aplicação desativados.** Handler do OpenIddict na validação dos pedidos de authorize, token e logout recusa; a desativação também revoga authorizations e tokens do client.

**Revogação.** Sempre authorizations e tokens juntos, para que um token emitido em paralelo caia junto com a authorization. Logout: subject + client. Desativação e reset: subject, mais novo security stamp (o cookie SSO é validado a cada requisição, `ValidationInterval` zero).

**Auditoria de reuso.** Handler registrado antes de `ValidateTokenEntry` grava o evento quando o token apresentado já foi resgatado e está fora da tolerância (ou é um code). A recusa e a revogação continuam sendo do OpenIddict.

**Login.** `SignInService` confere a senha e o contador de falhas, refazendo o incremento em caso de conflito de concorrência; para e-mail inexistente calcula um hash descartável, para o tempo não revelar a conta. Senha provisória gera só um cookie de 10 minutos de um esquema próprio, aceito apenas pela tela de troca; ele leva o security stamp, a tela recusa se o stamp mudou ou o usuário está desativado, e a troca grava sobre essa mesma versão do usuário (`ConcurrencyStamp`). O cookie SSO só nasce depois da troca. Cookie SSO de 8 h com expiração deslizante. O retorno só é seguido se for local.

**Logout.** Com sessão: hint do mesmo `sub` encerra direto; hint ausente, inválido ou de outro `sub` pede confirmação, e o usuário revogado é sempre o da sessão, no client do pedido (do hint ou de `client_id`; sem client conhecido só encerra a sessão). Sem sessão: hint válido revoga o `sub` do hint no client dele; sem hint, só mostra "Você saiu.".

**API administrativa.** Autenticação só por `OpenIddict.Validation.AspNetCore` com `UseLocalServer`, sem audience na validação (token de outra audience precisa dar 403, não 401). A policy exige `aud=keygate`, papel `admin` e confere no banco que o usuário segue ativo e admin.

**Transação administrativa.** Uma ação = uma `ExecuteInTransactionAsync` com a alteração e o `AuditEntry`. Toda ação que pode reduzir admins ou clients administrativos (desativação, atualização de client, remoção de papel) começa trocando `Version` da aplicação `keygate` (concurrency token) e só depois conta o que restaria (admins ativos e clients administrativos, na definição de ADM-05): a segunda transação simultânea falha e vira 409.

**Unicidade.** `UnitOfWork.SaveChangesAsync` e `ExecuteInTransactionAsync` capturam `DbUpdateException`, inclusive a lançada por `UserManager` e managers do OpenIddict dentro da transação, desfazem, limpam o change tracker e lançam `PersistenceException` (Core); o conflito de concorrência vira `ConflictException`. Toda escrita passa por um desses dois métodos. O serviço verifica a existência antes e, ao receber `PersistenceException`, verifica de novo: se a duplicata existe, é 409; senão, relança. O Service não conhece EF nem códigos de erro de provedor.

**Seed.** Antes de o servidor aceitar requisições: sem admin ativo, valida a configuração `Seed:Admin` e `Seed:Client` e cria tudo numa transação. Se outra instância vencer (chave `keygate` duplicada), confirma que há admin e segue.

**Chaves.** Certificados de assinatura e de cifra em listas de configuração (arquivo e senha vindos de segredo), o que permite trocar com sobreposição. Data Protection com `PersistKeysToDbContext`, `ProtectKeysWithCertificate`, `UnprotectKeysWithAnyCertificate` e `SetApplicationName("KeyGate")`. Certificados de desenvolvimento só em Development.

**Erros.** Um `IExceptionHandler` decide pelo caminho: `/api` → ProblemDetails; `/connect` e `/.well-known` → JSON OAuth `server_error`; resto → página de erro. `ValidationException` 400, `ResourceNotFoundException` 404, `ConflictException` e conflito de concorrência 409. ProblemDetails para 401 e 403 só sob `/api`.

**Borda.** Issuer em `KeyGate:Issuer`, passado a `SetIssuer`; obrigatório fora de Development. Rate limiter de janela fixa por IP, só no `POST /account/login`. `ForwardedHeaders` (`X-Forwarded-For` e `X-Forwarded-Proto`) apenas com proxies listados. CORS por `ICorsPolicyProvider` que compara a origem com as `redirect_uri` dos clients ativos. `/health/live` sem verificações; `/health/ready` usa `IDatabaseProbe`.

**Logs.** Filtros fixados em código (nível mínimo Warning) para `Microsoft.AspNetCore.Hosting.Diagnostics`, `OpenIddict` e comandos do EF, que escrevem query strings e pedidos; a configuração não os abaixa. Sem log de corpo de requisição.

## Testes

Unitários para Service e integração com `WebApplicationFactory` sobre `https://localhost`, com o provedor trocado para SQLite em memória (`EnsureCreated`, um banco por factory). O tempo vem de `TimeProvider`, falso nos testes, para validade, tolerância, bloqueio e sessão. Concorrência (ADM-04, USER-02) é provada de forma determinística, com dois escopos que leem antes e gravam depois. OPS-04 usa duas factories no mesmo banco. Uma API mínima dentro dos testes valida o token com `JwtBearer` (`ValidTypes = at+jwt`, `RoleClaimType = role`).

---

## Must never

| # | Mechanism |
| --- | --- |
| N1 | Policy única aplicada ao grupo `/api/admin`, só bearer, com checagem no banco; teste percorre todas as rotas administrativas sem admin |
| N2 | `SignInService` e `TokenPrincipalService` recusam `IsDisabled`; security stamp trocado e authorizations revogadas |
| N3 | Papéis consultados por `ApplicationId` do client, num único ponto (`TokenPrincipalService`) |
| N4 | Comparação exata do OpenIddict; URIs validadas no cadastro (CLI-03) |
| N5 | Filtros de log fixos; `AuditEntry` sem campo de texto livre (login falho grava o id da conta, nunca o que foi digitado); DTOs de resposta sem hash nem secret; `IExceptionHandler` sem detalhe interno; segredos só em configuração externa |
| N6 | Rotação e detecção de reuso do OpenIddict, tolerância de 30 s |
| N7 | `AdminGuard` com o concurrency token da aplicação `keygate` |

## Risks & Concerns

| Concern | Location | Impact | Mitigation |
| --- | --- | --- | --- |
| SQLite nos testes, SQL Server em produção | AD-004 | Erro de migration ou de bloqueio só aparece no ambiente real | O build confere `migrations has-pending-model-changes`; o script SQL da migration é gerado e revisado na fase 2; aplicar num LocalDB descartável só com autorização |
| Tolerância de 30 s | Q14 | Token roubado aceito na janela | Aceito pelo usuário |
| Rate limit por instância | Out of Scope | N instâncias permitem N vezes o limite | Bloqueio de conta é global, no banco |
| Access token vive 10 min após revogação | AD-002 | APIs consumidoras aceitam token de usuário desativado | Aceito (Q7); a API administrativa confere no banco |
| CORS percorre os clients a cada requisição com `Origin` | `Security/` | Custo cresce com o número de clients | Aceitável para dezenas; revisar se crescer |
| Tela de login pode ser posta em iframe | `Pages/Account` | Clickjacking | Cabeçalho `X-Frame-Options: DENY` nas páginas |
| Parâmetro `client` das revogações do OpenIddict pode ser o id interno, não o `client_id` | `SessionRevocationService` | Revogação que não revoga nada | Usar o id interno; teste de LOGIN-10 prova |

## Tech Decisions

| Decision | Choice | Rationale |
| --- | --- | --- |
| Teto de 30 dias | Claim `auth_time` mais validade do refresh reduzida | O OpenIddict não tem teto; assim conta do login, como diz OIDC-11 |
| Client ↔ aplicação | Entidade de client do OpenIddict estendida | FK e consulta, sem repositório por cima do manager |
| `Application` x "application" do OpenIddict | No código, a do OpenIddict é sempre "client" | Evita a ambiguidade |
| Autofac | Módulos para serviços e repositórios; Identity, OpenIddict e EF por `IServiceCollection` | As bibliotecas só registram assim |
| Versões | .NET 10, pacotes Microsoft 10.0.x, OpenIddict 7.10.1 | Última estável; a 8 ainda é preview |

Decisões de projeto: AD-001 a AD-004 em `.specs/STATE.md`.
