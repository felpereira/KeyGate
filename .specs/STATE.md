# STATE

## Decisions

### AD-001
- **Decision**: Camadas Core, Repository, Service e API; Repository e Service referenciam só Core, e a API é a única que conhece o Repository, para registrar dependências.
- **Reason**: Pedido do usuário; corrige o Service referenciando Repository da referência.
- **Trade-off**: Consultas sobre `IQueryable` dos managers são materializadas no Service sem EF.
- **Scope**: toda a solution
- **Date**: 2026-12-12
- **Status**: active

### AD-002
- **Decision**: Access token é JWT assinado, não cifrado, de 10 minutos; APIs validam localmente.
- **Reason**: Resposta Q2 do usuário.
- **Trade-off**: Revogação só vale para o access token quando ele expira.
- **Scope**: emissão de tokens e toda API consumidora
- **Date**: 2026-12-12
- **Status**: active

### AD-003
- **Decision**: Papéis são entidades próprias por aplicação (`Application`, `ApplicationRole`, `UserRoleAssignment`); Identity Roles não é usado.
- **Reason**: Respostas Q1 e Q13 e escolha do usuário no Design.
- **Trade-off**: Sem `RoleManager` nem `[Authorize(Roles)]` alimentado pelo Identity.
- **Scope**: modelo de autorização
- **Date**: 2026-12-12
- **Status**: active

### AD-004
- **Decision**: Testes de integração rodam em SQLite em memória; o modelo EF não usa recurso exclusivo do SQL Server.
- **Reason**: Escolha do usuário, contra a recomendação de LocalDB.
- **Trade-off**: A migration de SQL Server e o comportamento de bloqueio do SQL Server não são exercitados pelos testes.
- **Scope**: KeyGate.Tests e KeyGate.Repository
- **Date**: 2026-12-12
- **Status**: active

## Testing

> Projeto novo, sem diretrizes anteriores. Pedido do usuário ("testes unitários e de integração") e AD-004 - confirmado pelo usuário em 2026-12-12.

| Code layer | Test type | Depth | Location | Command |
| --- | --- | --- | --- | --- |
| Service | unit | todos os ramos; 1:1 com os critérios | `tests/KeyGate.Tests/Unit/` | `dotnet test tests/KeyGate.Tests` |
| API, Repository e fluxos OIDC | integration | cada rota: sucesso, borda e erro | `tests/KeyGate.Tests/Integration/` | `dotnet test tests/KeyGate.Tests` |
| Arquitetura | unit (reflexão e arquivos de projeto) | cada critério ARCH | `tests/KeyGate.Tests/Architecture/` | `dotnet test tests/KeyGate.Tests` |
| Entidades e configuração do EF | none | só build | - | - |

## Handoff
