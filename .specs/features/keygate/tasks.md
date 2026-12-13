# KeyGate Tasks

**Approved**: 2026-12-12 - user: "Autorizado"
**Slice gate**: `dotnet test tests/KeyGate.Tests`
**Run all**: `DOTNET_CLI_UI_LANGUAGE=en dotnet test KeyGate.slnx --logger "console;verbosity=detailed"`
**Build**: `test ! -f KeyGate.slnx || dotnet build KeyGate.slnx -warnaserror`; `test ! -f KeyGate.slnx || dotnet format KeyGate.slnx --verify-no-changes`; `test ! -d src/KeyGate.Repository/Migrations || dotnet ef migrations has-pending-model-changes --project src/KeyGate.Repository`; `test ! -f KeyGate.slnx || dotnet test KeyGate.slnx`

Cada teste tem `DisplayName` começando pelo ID do requisito. Ao fim de cada fase: build e testes, resumo do que mudou e parada até a aprovação.

## Slices

### Fase 1 - Solution, projetos e referências

- [x] **S1** Solution, cinco projetos, pacotes centralizados e testes de arquitetura - ARCH-01, ARCH-02, ARCH-06

### Fase 2 - Domínio, persistência e migration

- [x] **S2** Entidades, DbContext, Generic Repository e Unit of Work, exercitados em SQLite - ARCH-04
- [x] **S3** Migration inicial para SQL Server, sem aplicar; script SQL gerado e conferido - ARCH-07

### Fase 3 - Identity e OpenIddict

- [x] **S4** Caminho mínimo: login por e-mail e Authorization Code com PKCE até os tokens - OIDC-01, OIDC-02, LOGIN-01, LOGIN-02
  Where: `Program.cs`, `Controllers/Connect`, `Pages/Account/Login`, `SignInService`, `TokenPrincipalService`, factory de testes
- [x] **S5** Formato, audience, papéis, validade e redirect_uri, com API de teste usando JwtBearer - OIDC-03..06
- [x] **S6** Renovação, rotação e reuso - OIDC-07..10
- [x] **S7** Teto de 30 dias, usuário desativado e papel removido na renovação - OIDC-11..13
- [x] **S8** Client Credentials, grants recusados e prompt=none - OIDC-14..17
- [x] **S9** Falhas de login e bloqueio - LOGIN-03..05
- [x] **S10** Senha provisória, antiforgery, retorno local e sessão de 8 h - LOGIN-07..09, LOGIN-13
- [x] **S11** Logout e revogação por usuário e client - LOGIN-10, LOGIN-12, LOGIN-14
- [x] **S12** Redirecionamento após o logout - LOGIN-11, OIDC-18

### Fase 4 - Cadastros administrativos

- [x] **S13** Seed do primeiro admin - ADM-06..08
- [x] **S14** API administrativa protegida e criação de usuário - ADM-01, ADM-02, USER-01, ARCH-03
- [x] **S15** Auditoria das ações administrativas e consulta - AUD-01, AUD-03, AUD-04, AUD-06
- [x] **S16** Validação, conflito, consulta e atualização de usuários - USER-02, USER-03, USER-05, USER-07
- [x] **S17** Aplicações, papéis e atribuição - APP-01, APP-02, ROLE-01, ROLE-02
- [x] **S18** Criação de clients, secret e URIs - CLI-01..03, ARCH-05
- [x] **S19** Consulta, atualização e desativação de clients e aplicações - CLI-04, CLI-05, APP-03, ROLE-03
- [x] **S20** Desativação e reset de usuário - USER-04, USER-06, CLI-06, AUD-05
- [x] **S21** Proteção do último admin e do último client administrativo - ADM-03..05, ADM-09

### Fase 5 - Segurança, observabilidade, testes e README

- [x] **S22** Eventos de segurança na auditoria - AUD-02
- [x] **S23** Tratamento global de erros - ERR-01..03
- [x] **S24** Logs sem segredos e configuração externa - OPS-01, OPS-02
- [x] **S25** Certificados, issuer e duas instâncias - OPS-03, OPS-04
- [x] **S26** Health checks e ajustes por configuração - OPS-05, OPS-06, OPS-08
- [x] **S27** Rate limit, proxy confiável e CORS - LOGIN-06, OPS-07, OPS-09
- [x] **S28** Client console de exemplo e README - DOC-01, DOC-02

## Handoff

**Settled mid-build:** 2026-12-12, ao aprovar a fase 1: "sim continue até finalizar sem me perguntar nada" - dispensa a parada por fase do item 2 das Delivery constraints; push, banco existente e apagar arquivos seguem fora do autorizado.
**Dispatched:** plan review - returned (review.md); Verifier - returned (verification.md), 6 achados corrigidos
**Walked:** 2026-12-12, autorizado pelo usuário ("sim") - banco novo `KeyGateWalk` no LocalDB, migration aplicada, Edge headless e o client de exemplo: login, erros de login, troca de senha provisória, logout, SSO, bloqueio, 429, PKCE, renovação, reuso de refresh token, Client Credentials, cadastro pela API e auditoria. Quatro defeitos, todos corrigidos e repetidos no SQL Server: 500 sem log (9f30958), `clientId` em outra caixa respondia 500 (ae458eb), e-mail com acento barrado pelo navegador (98c064f), hora da auditoria sem UTC (61f4c5d). Em 98c064f a asserção de LOGIN-01 sobre `type="email"` passou a ser sobre o campo `name="Email"`.
