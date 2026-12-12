# KeyGate Specification

**Approved**: 2026-12-12 - user: "Aprovado pode continuar"; mudanças da revisão do plano (Q18 a Q20): "Proteger tudo (Recomendado)", "Pedir confirmação (Recomendado)", "Issuer obrigatório (Recomendado)"

## Problem Statement

Várias aplicações (React, React Native e APIs .NET) precisam de uma identidade única. O KeyGate é o serviço central de SSO: autentica usuários via OpenID Connect, emite tokens para usuários e serviços e mantém o cadastro de usuários, aplicações, papéis e clients.

## Goals

- [ ] Um client React ou React Native autentica um usuário por Authorization Code com PKCE, e uma API .NET valida o access token localmente.
- [ ] Um serviço obtém token por Client Credentials.
- [ ] Um administrador faz todos os cadastros por API, e cada ação fica auditada.
- [ ] O serviço roda em mais de uma instância sobre o mesmo banco.

## Vocabulário

| Termo | Significado |
| --- | --- |
| Aplicação (`Application`) | Um produto (ex.: Vendas). Tem uma chave única, que é o `audience` e o escopo da sua API, e agrupa papéis e clients. |
| Client | Um registro OAuth de uma aplicação: público (SPA, mobile) ou confidencial (servidor, serviço). |
| Papel | Pertence a uma aplicação. |
| Admin | Usuário com o papel `admin` da aplicação reservada `keygate`. |

## Out of Scope

| Feature | Reason |
| --- | --- |
| MFA | Excluído no pedido |
| Login social | Excluído no pedido |
| Painel administrativo web | Excluído no pedido |
| Cache distribuído | Excluído no pedido. Consequência: o rate limit é contado por instância |
| Autocadastro, "esqueci minha senha" e envio de e-mail | O cadastro é só de administradores (Q6) |
| Tela de consentimento | Q11 |
| Introspecção de access token | Q2 |
| Expurgo de auditoria | Q12 |
| Aplicar a migration em um banco existente | O pedido manda criar sem aplicar |

---

## Must never

| # | Must never | Criterion |
| --- | --- | --- |
| N1 | Quem não é admin usar os cadastros | ADM-01, ADM-02, ADM-09 |
| N2 | Usuário desativado logar ou obter token novo | LOGIN-03, OIDC-12 |
| N3 | Papéis de uma aplicação aparecerem no token de outra | OIDC-05 |
| N4 | Código ou token enviado a uma `redirect_uri` não registrada | OIDC-03, OIDC-18 |
| N5 | Senha, token, client secret ou chave vazar em log, auditoria, resposta de erro ou repositório | OPS-01, OPS-02, AUD-03, ERR-01 |
| N6 | Refresh token já usado (fora da tolerância de 30 s) ou authorization code repetido gerar tokens | OIDC-09, OIDC-10 |
| N7 | O serviço ficar sem administrador | ADM-03, ADM-04, ADM-05 |

## External behavior

Bibliotecas em processo das quais os critérios dependem. Fonte lida na tag 7.10.1 do `openiddict-core`.

| Behavior relied on | Verified by | Evidence |
| --- | --- | --- |
| OpenIddict rotaciona refresh tokens por padrão e aceita um token já usado dentro de `RefreshTokenReuseLeeway` (padrão 30 s); fora dela, revoga a autorização e a cadeia | doc | https://raw.githubusercontent.com/openiddict/openiddict-core/7.10.1/src/OpenIddict.Server/OpenIddictServerHandlers.Protection.cs |
| Authorization code repetido é recusado e a cadeia de tokens é revogada, sem tolerância | doc | Mesmo arquivo, `ValidateTokenEntry` |
| Access token é cifrado (JWE) por padrão; `DisableAccessTokenEncryption()` o deixa como JWT assinado | doc | https://documentation.openiddict.com/configuration/token-formats |
| OpenIddict não consulta o status do usuário na renovação; o endpoint de token do KeyGate precisa consultar | doc | Leitura do `Protection.cs`: não há consulta ao `UserManager`. O teste de OIDC-12 confirma |
| Expiração deslizante existe; teto absoluto não existe e precisa ser implementado no KeyGate | doc | https://raw.githubusercontent.com/openiddict/openiddict-core/7.10.1/src/OpenIddict.Server/OpenIddictServerOptions.cs |
| `redirect_uri` é comparada de forma exata; só para client `native` em loopback a porta é livre | doc | https://raw.githubusercontent.com/openiddict/openiddict-core/7.10.1/src/OpenIddict.Core/Managers/OpenIddictApplicationManager.cs |

## Assumptions & Open Questions

| Assumption / decision | Chosen default | Rationale | Confirmed? |
| --- | --- | --- | --- |
| A1 Alcance do logout, agora que uma aplicação tem vários clients | Revoga os refresh tokens do usuário só no client que pediu o logout; sem `id_token_hint` válido, pede confirmação na tela | Sair da web não derruba o mobile; a confirmação evita logout forçado por outro site | y |
| A2 Duração da sessão SSO (cookie do KeyGate) | 8 horas, deslizante | Um dia de trabalho | y |
| A3 Acesso entre aplicações | Fluxos de usuário só pedem o escopo da própria aplicação; um client de serviço pede os escopos de outras aplicações que o admin conceder a ele | Mantém N3 simples e cobre comunicação entre serviços | y |
| A4 Secret, URIs e papéis | Secret gerado pelo KeyGate, mostrado uma vez, e a rotação invalida o anterior na hora; `http` só em loopback e esquemas próprios só em client nativo; papel pode ser excluído e a exclusão remove as atribuições | Padrões comuns de OAuth | y |
| A5 Mensagens e senha | Conta inexistente, desativada, bloqueada ou senha errada mostram a mesma mensagem; a senha exige só comprimento mínimo, sem regras de composição | Não revela quais e-mails existem; segue a orientação do NIST | y |
| A6 Endpoints não pedidos | Sem UserInfo, sem revogação e sem introspecção; as claims vão no ID token | Menor superfície | y |
| A7 CORS | Permitido só para as origens das `redirect_uri` registradas em clients ativos | SPAs React precisam chamar o endpoint de token | y |
| A8 Auditoria atômica | Se a auditoria não puder ser gravada, a ação administrativa não é aplicada | Nenhuma ação sem registro | y |
| A9 Admin desativado ou rebaixado com token ainda válido | A API administrativa consulta o banco e recusa na hora, sem esperar os 10 minutos do token | Fecha a janela justamente onde dá para criar outro admin; as APIs das aplicações seguem Q7 | y |

**Open questions:** none - A1 a A9 confirmados na aprovação (Q17).

## Answers

- Q1 Papéis globais ou por aplicação: "Por aplicação (Recomendado)" - criteria OIDC-05, ROLE-01, ROLE-02
- Q2 Como as APIs validam o access token: "JWT assinado, curto (Recomendado)" - criteria OIDC-04, OIDC-06; Out of Scope (introspecção)
- Q3 O que o logout encerra: "Sessão SSO + tokens do app (Recomendado)" - criteria LOGIN-10, LOGIN-11; Assumptions A1
- Q4 Entidade própria: "Registro de auditoria (Recomendado)" - criteria AUD-01, AUD-02, AUD-04, ARCH-04
- Q5 Primeiro administrador: "Seed + PKCE (Recomendado)" - criteria ADM-01, ADM-06, ADM-07, ADM-08
- Q6 Senha: "Provisória + troca (Recomendado)" - criteria USER-01, LOGIN-07, LOGIN-08; Out of Scope
- Q7 Desativação e remoção de papel: "Na renovação (Recomendado)" - criteria USER-04, OIDC-12, OIDC-13, CLI-05, CLI-06, APP-03
- Q8 Limites e validades: "Equilibrado (Recomendado)" - criteria LOGIN-04 (bloqueio 15 min após 5), LOGIN-06 (10/min por IP), OIDC-06 (access 10 min), OIDC-07 e OIDC-11 (refresh 14 dias deslizante, teto 30), USER-03 (senha 12), OPS-08 (ajustáveis)
- Q9 O que nunca pode acontecer: "Acesso indevido, Vazar segredos, Reuso de tokens, Ficar sem admin" - criteria ADM-01 a ADM-05, LOGIN-03, OIDC-03, OIDC-05, OIDC-09, OIDC-10, OPS-01, OPS-02
- Q10 Login e idioma: "E-mail, pt-BR (Recomendado)" - criteria LOGIN-01, USER-02
- Q11 Consentimento: "Não (Recomendado)" - criteria LOGIN-02; Out of Scope
- Q12 Auditoria, consulta e retenção: "API admin, sem expurgo (Recomendado)" - criteria AUD-04, AUD-05; Out of Scope
- Q13 A que os papéis pertencem: "À aplicação (Recomendado)" - criteria APP-01, ROLE-01, OIDC-05, CLI-01
- Q14 Reuso de refresh token: "Tolerância de 30 s" - criteria OIDC-08, OIDC-09
- Q15 Reset de senha pelo admin: "Revoga e destrava (Recomendado)" - criteria USER-06
- Q16 Client de exemplo: "Console .NET + passo a passo (Recomendado)" - criteria DOC-01, DOC-02
- Q17 Aprovação da spec com os padrões A1 a A9: "Aprovado pode continuar" - Assumptions
- Q18 Update que deixaria o serviço sem client administrativo: "Proteger tudo (Recomendado)" - criteria ADM-05
- Q19 Logout com hint de outro usuário: "Pedir confirmação (Recomendado)" - criteria LOGIN-12, LOGIN-14
- Q20 Issuer atrás de proxy: "Issuer obrigatório (Recomendado)" - criteria OPS-03, OPS-07

## User Stories

### P1: Autenticação OpenID Connect ⭐ MVP

**User Story**: Como aplicação cliente, quero obter e renovar tokens por fluxos padrão para identificar o usuário ou o serviço.

**Why P1**: É a razão de existir do KeyGate.

**Acceptance Criteria**:

1. **OIDC-01** WHEN um client com o fluxo permitido envia um authorization request válido com `code_challenge` S256 e a troca do código usa o `code_verifier` correto THEN o KeyGate SHALL emitir access token e ID token, e um refresh token quando `offline_access` foi pedido.
2. **OIDC-02** IF um authorization request não traz `code_challenge`, usa método diferente de S256, ou a troca traz `code_verifier` errado THEN o KeyGate SHALL recusar com o erro OAuth correspondente e não emitir token.
3. **OIDC-03** IF a `redirect_uri` de um authorization request não está registrada no client THEN o KeyGate SHALL responder com erro na própria página, sem redirecionar para ela.
4. **OIDC-04** The KeyGate SHALL emitir access tokens como JWT assinado e não cifrado, validável por uma API .NET apenas com o documento de discovery e o JWKS publicados.
5. **OIDC-05** WHEN o KeyGate emite um token para um usuário THEN o access token SHALL ter como `audience` a chave da aplicação do client e conter somente os papéis do usuário nessa aplicação.
6. **OIDC-06** The KeyGate SHALL emitir access tokens com validade de 10 minutos.
7. **OIDC-07** WHEN um refresh token válido é usado THEN o KeyGate SHALL emitir um novo access token e um novo refresh token com validade de 14 dias a partir desse momento.
8. **OIDC-08** WHEN um refresh token já usado é reapresentado até 30 segundos depois do primeiro uso THEN o KeyGate SHALL aceitá-lo.
9. **OIDC-09** IF um refresh token já usado é reapresentado mais de 30 segundos depois do primeiro uso THEN o KeyGate SHALL responder `invalid_grant` e revogar todos os tokens daquela autorização.
10. **OIDC-10** IF um authorization code é trocado pela segunda vez THEN o KeyGate SHALL responder `invalid_grant` e revogar os tokens emitidos a partir dele.
11. **OIDC-11** IF um refresh token é usado mais de 30 dias depois do login que originou a cadeia THEN o KeyGate SHALL responder `invalid_grant`.
12. **OIDC-12** IF o usuário está desativado no momento da troca de código ou da renovação THEN o KeyGate SHALL responder `invalid_grant`.
13. **OIDC-13** WHEN um papel é removido de um usuário THEN o próximo access token emitido por renovação SHALL não conter esse papel.
14. **OIDC-14** WHEN um client confidencial ativo envia Client Credentials com secret correto e um escopo concedido THEN o KeyGate SHALL emitir um access token sem papéis de usuário e sem refresh token.
15. **OIDC-15** IF um Client Credentials vem com secret errado, de client público, ou pede escopo não concedido THEN o KeyGate SHALL recusar com o erro OAuth correspondente.
16. **OIDC-16** IF um client pede os grants password ou implicit THEN o KeyGate SHALL recusar o pedido.
17. **OIDC-17** WHEN um authorization request traz `prompt=none` e não há sessão SSO THEN o KeyGate SHALL devolver `login_required` à `redirect_uri`.
18. **OIDC-18** IF uma `post_logout_redirect_uri` não está registrada no client THEN o KeyGate SHALL não redirecionar para ela.

**Independent Test**: O client console faz login, renova e obtém um token de serviço; uma API de teste valida os tokens pelo JWKS.

---

### P1: Login, sessão e logout ⭐ MVP

**User Story**: Como usuário, quero entrar uma vez com e-mail e senha e usar todas as aplicações, com minha conta protegida contra tentativas de adivinhação.

**Why P1**: O Authorization Code depende dele.

**Acceptance Criteria**:

1. **LOGIN-01** WHEN um authorization request chega sem sessão SSO THEN o KeyGate SHALL mostrar uma tela de login em português que pede e-mail e senha.
2. **LOGIN-02** WHEN o usuário envia credenciais corretas THEN o KeyGate SHALL criar a sessão SSO e concluir o authorization request sem tela de consentimento, e um segundo client SHALL concluir o dele sem pedir a senha de novo.
3. **LOGIN-03** IF o e-mail não existe, a senha está errada, a conta está desativada ou bloqueada THEN o KeyGate SHALL não criar sessão e mostrar "E-mail ou senha inválidos.".
4. **LOGIN-04** WHEN uma conta acumula 5 falhas seguidas THEN o KeyGate SHALL bloqueá-la por 15 minutos, recusando inclusive a senha correta.
5. **LOGIN-05** WHEN um login é bem-sucedido THEN o KeyGate SHALL zerar o contador de falhas da conta.
6. **LOGIN-06** IF um mesmo IP envia mais de 10 tentativas de login em 1 minuto a uma instância THEN o KeyGate SHALL responder 429 sem verificar a senha.
7. **LOGIN-07** WHILE a senha do usuário é provisória o KeyGate SHALL exigir a troca na tela própria antes de concluir qualquer authorization request.
8. **LOGIN-08** IF a nova senha tem menos de 12 caracteres, é igual à provisória ou não confere com a confirmação THEN o KeyGate SHALL recusá-la com a razão e manter a senha atual.
9. **LOGIN-09** IF um formulário do KeyGate é enviado sem token antiforgery válido, ou traz um endereço de retorno externo THEN o KeyGate SHALL responder 400 ao envio sem token e não redirecionar para o endereço externo.
10. **LOGIN-10** WHEN um client chama o endpoint de logout com o `id_token_hint` do usuário logado THEN o KeyGate SHALL encerrar a sessão SSO e revogar os refresh tokens do usuário naquele client.
11. **LOGIN-11** WHEN o logout termina com uma `post_logout_redirect_uri` registrada THEN o KeyGate SHALL redirecionar para ela; sem ela, SHALL mostrar a tela "Você saiu.".
12. **LOGIN-12** IF o endpoint de logout é chamado, havendo sessão SSO, sem `id_token_hint` válido ou com o hint de outro usuário THEN o KeyGate SHALL pedir confirmação antes de encerrar a sessão e revogar apenas tokens do usuário da sessão no client que pediu, quando ele for conhecido.
14. **LOGIN-14** WHEN o logout é chamado sem sessão SSO e com `id_token_hint` válido THEN o KeyGate SHALL revogar os refresh tokens do usuário do hint naquele client, sem pedir confirmação.
13. **LOGIN-13** WHILE a sessão SSO está sem uso há mais de 8 horas o KeyGate SHALL exigir novo login.

**Independent Test**: Errar a senha 5 vezes bloqueia; um usuário com senha provisória só chega ao app depois de trocá-la; o logout impede a renovação no client.

---

### P1: Cadastros administrativos ⭐ MVP

**User Story**: Como administrador, quero cadastrar usuários, aplicações, papéis e clients por API.

**Why P1**: Sem cadastro não há quem autenticar.

**Acceptance Criteria**:

1. **ADM-01** WHEN uma API administrativa é chamada com access token válido, `audience` `keygate` e papel `admin` THEN o KeyGate SHALL executar a operação.
2. **ADM-02** IF a chamada vem sem token, ou só com o cookie de sessão, THEN o KeyGate SHALL responder 401; IF vem com token sem o papel `admin` ou de outra `audience` THEN SHALL responder 403.
3. **ADM-09** IF o usuário de um token administrativo ainda válido está desativado ou perdeu o papel `admin` THEN o KeyGate SHALL responder 403.
3. **ADM-03** IF uma operação desativaria ou retiraria o papel `admin` do último admin ativo THEN o KeyGate SHALL responder 409 e não alterar nada.
4. **ADM-04** WHEN duas operações simultâneas tentam remover os dois últimos admins THEN o KeyGate SHALL manter ao menos um admin ativo.
5. **ADM-05** IF uma operação, atualização inclusive, desativaria a aplicação `keygate`, excluiria o papel `admin` dela ou deixaria o serviço sem client administrativo (ativo, da aplicação `keygate`, com `authorization_code` e ao menos uma `redirect_uri`) THEN o KeyGate SHALL responder 409 e não alterar nada.
6. **ADM-06** WHEN o serviço sobe e não há admin ativo THEN o KeyGate SHALL criar, a partir da configuração, a aplicação `keygate`, o papel `admin`, o usuário admin com senha provisória e um client público administrativo.
7. **ADM-07** IF não há admin ativo e a configuração do primeiro admin está ausente ou inválida THEN o KeyGate SHALL falhar a subida com uma mensagem que nomeia a chave faltante.
8. **ADM-08** WHEN o serviço sobe com um admin já existente, ou várias instâncias sobem juntas, THEN o KeyGate SHALL não criar registros duplicados nem sobrescrever senhas.
9. **USER-01** WHEN um admin cria um usuário com e-mail, nome e senha provisória THEN o KeyGate SHALL responder 201 sem devolver a senha e marcar a senha como provisória.
10. **USER-02** IF o e-mail já existe, sem distinguir maiúsculas, THEN o KeyGate SHALL responder 409, inclusive quando duas criações simultâneas disputam o mesmo e-mail.
11. **USER-03** IF um campo é inválido (e-mail mal formado, nome vazio ou acima de 200 caracteres, senha com menos de 12) THEN o KeyGate SHALL responder 400 com o erro por campo.
12. **USER-04** WHEN um admin desativa um usuário THEN o KeyGate SHALL revogar os refresh tokens dele, recusar novos logins e manter o registro; a reativação SHALL permitir login de novo.
13. **USER-05** WHEN um admin consulta usuários THEN o KeyGate SHALL devolver lista paginada (padrão 20, máximo 100) e detalhe com papéis por aplicação, sem hash de senha; um id inexistente SHALL receber 404.
14. **USER-06** WHEN um admin redefine a senha de um usuário THEN o KeyGate SHALL revogar os refresh tokens, encerrar a sessão SSO, remover o bloqueio e marcar a senha como provisória.
15. **USER-07** WHEN um admin atualiza nome ou e-mail de um usuário THEN o KeyGate SHALL gravar a alteração, aplicando as regras de USER-02 e USER-03.
16. **APP-01** WHEN um admin cria uma aplicação com chave e nome THEN o KeyGate SHALL responder 201; a chave SHALL ter de 3 a 50 caracteres minúsculos, dígitos ou hífen, ser única e imutável.
17. **APP-02** WHEN um admin lista, consulta ou renomeia uma aplicação THEN o KeyGate SHALL devolver ou gravar os dados, com lista paginada.
18. **APP-03** WHEN um admin desativa uma aplicação THEN o KeyGate SHALL tratar todos os clients dela como desativados até a reativação.
19. **ROLE-01** WHEN um admin cria um papel numa aplicação THEN o KeyGate SHALL aceitar o mesmo nome em aplicações diferentes e responder 409 para nome repetido na mesma aplicação.
20. **ROLE-02** WHEN um admin atribui ou remove um papel de um usuário THEN o KeyGate SHALL gravar a mudança, e repetir a operação SHALL ter o mesmo resultado sem erro.
21. **ROLE-03** WHEN um admin exclui um papel THEN o KeyGate SHALL removê-lo de todos os usuários.
22. **CLI-01** WHEN um admin cria um client numa aplicação com tipo, fluxos, `redirect_uri` e `post_logout_redirect_uri` THEN o KeyGate SHALL registrá-lo com PKCE obrigatório no Authorization Code.
23. **CLI-02** WHEN um admin cria um client confidencial ou rotaciona seu secret THEN o KeyGate SHALL gerar o secret, devolvê-lo somente nessa resposta e invalidar o anterior.
24. **CLI-03** IF um client público pede Client Credentials, ou uma URI é relativa, tem fragmento, usa `http` fora de loopback ou usa esquema próprio sem ser nativo THEN o KeyGate SHALL responder 400.
25. **CLI-04** WHEN um admin lista, consulta ou atualiza um client, ou concede a um client de serviço o escopo de outra aplicação, THEN o KeyGate SHALL devolver ou gravar os dados sem expor o secret.
26. **CLI-05** WHEN um admin desativa um client THEN o KeyGate SHALL recusar os pedidos dele aos endpoints OAuth e revogar os refresh tokens dele.
27. **CLI-06** The KeyGate SHALL não oferecer exclusão física de usuários, aplicações ou clients.

**Independent Test**: Com o admin semeado, criar aplicação, papel, client e usuário pela API e fazer login com eles.

---

### P1: Auditoria ⭐ MVP

**User Story**: Como administrador, quero saber quem fez o quê e quais eventos de segurança ocorreram.

**Why P1**: É a entidade própria do serviço (Q4).

**Acceptance Criteria**:

1. **AUD-01** WHEN uma ação administrativa altera dados THEN o KeyGate SHALL gravar autor, ação, alvo, data/hora UTC e IP.
2. **AUD-02** WHEN ocorre login falho, bloqueio, troca de senha ou reuso de token detectado THEN o KeyGate SHALL gravar o evento.
3. **AUD-03** The KeyGate SHALL não gravar senha, hash, token, código ou secret em registro de auditoria.
4. **AUD-04** WHEN um admin consulta a auditoria THEN o KeyGate SHALL devolver os registros do mais novo ao mais antigo, paginados (padrão 20, máximo 100).
5. **AUD-05** The KeyGate SHALL não oferecer alteração nem exclusão de registros de auditoria.
6. **AUD-06** IF a auditoria de uma ação administrativa não puder ser gravada THEN o KeyGate SHALL não aplicar a ação.

**Independent Test**: Criar um usuário, errar uma senha e ver os dois registros pela API.

---

### P1: Erros, segurança e operação ⭐ MVP

**User Story**: Como operador, quero erros padronizados, segredos fora do código e sinais de saúde para rodar o KeyGate em várias instâncias.

**Why P1**: Sem isso o serviço não vai para produção.

**Acceptance Criteria**:

1. **ERR-01** IF uma exceção não tratada ocorre numa API administrativa THEN o KeyGate SHALL responder 500 em `application/problem+json` com um identificador de rastreio, sem mensagem interna nem stack trace.
2. **ERR-02** WHEN uma API administrativa falha por validação, não encontrado ou conflito THEN o KeyGate SHALL responder ProblemDetails com 400, 404 ou 409.
3. **ERR-03** IF um endpoint OAuth/OIDC falha, inclusive por exceção não tratada, THEN o KeyGate SHALL responder no formato OAuth (`error`, `error_description`), não em ProblemDetails.
4. **OPS-01** The KeyGate SHALL não escrever em log senhas, tokens, authorization codes, client secrets nem cookies.
5. **OPS-02** The KeyGate SHALL ler connection string, certificados e senha do primeiro admin de configuração externa, e o repositório SHALL não conter nenhum deles.
6. **OPS-03** IF o serviço sobe fora de Development sem certificados de assinatura, de cifra e de Data Protection ou sem a URL pública (issuer) configurados THEN o KeyGate SHALL falhar a subida.
7. **OPS-04** WHEN duas instâncias usam o mesmo banco e os mesmos certificados THEN um cookie ou token emitido por uma SHALL ser aceito pela outra.
8. **OPS-05** WHEN `/health/live` é chamado THEN o KeyGate SHALL responder 200 se o processo está no ar, sem consultar o banco.
9. **OPS-06** WHEN `/health/ready` é chamado THEN o KeyGate SHALL responder 200 com o banco acessível e 503 sem ele, sem detalhes da falha no corpo.
10. **OPS-07** WHERE um proxy confiável está configurado o KeyGate SHALL usar o IP e o esquema encaminhados por ele; caso contrário SHALL ignorar os cabeçalhos de encaminhamento.
11. **OPS-08** The KeyGate SHALL permitir ajustar por configuração o bloqueio, o rate limit, as validades e a senha mínima.
12. **OPS-09** IF uma requisição de navegador vem de origem que não é de uma `redirect_uri` registrada em client ativo THEN o KeyGate SHALL não conceder CORS a ela.

**Independent Test**: Derrubar o banco muda o readiness; um token de uma instância vale na outra.

---

### P1: Arquitetura e persistência ⭐ MVP

**User Story**: Como mantenedor, quero camadas com dependências fixas para evoluir o serviço sem acoplamento.

**Why P1**: É requisito do pedido e base das fases 1 e 2.

**Acceptance Criteria**:

1. **ARCH-01** The KeyGate SHALL ser uma solution .NET 10 com `KeyGate.Core`, `KeyGate.Repository`, `KeyGate.Service`, `KeyGate.API` e `KeyGate.Tests`, usando ASP.NET Core, EF Core, SQL Server, ASP.NET Core Identity e OpenIddict.
2. **ARCH-02** The KeyGate SHALL respeitar as referências: Core não referencia projeto algum; Repository e Service referenciam apenas Core; API referencia Core, Service e Repository, este só para registrar dependências.
3. **ARCH-03** The KeyGate SHALL fazer o fluxo API, Service, Repository, sem controller acessar o DbContext.
4. **ARCH-04** The KeyGate SHALL usar Generic Repository e Unit of Work somente para entidades próprias, e `UserManager` e os managers do OpenIddict sem repositório por cima.
5. **ARCH-05** The KeyGate SHALL colocar em Core entidades, DTOs e interfaces de repositórios, services e Unit of Work; em Service as regras, os mapeamentos com Mapperly e os validadores FluentValidation; em API os controllers, endpoints OIDC, Razor Pages, middlewares e a injeção com Autofac.
6. **ARCH-06** The KeyGate SHALL nomear código em inglês, começar nomes de métodos com verbo e propagar `CancellationToken` onde a API chamada o aceita.
7. **ARCH-07** The KeyGate SHALL ter uma migration inicial versionada e SHALL não aplicar migrations automaticamente.

**Independent Test**: Build limpo, testes de arquitetura verdes e migration gerada sem tocar em banco.

---

### P2: README e client de exemplo

**User Story**: Como desenvolvedor de uma aplicação, quero um exemplo executável para integrar ao KeyGate.

**Why P2**: O serviço funciona sem ele.

**Acceptance Criteria**:

1. **DOC-01** WHEN o desenvolvedor executa o client console de exemplo THEN o exemplo SHALL concluir Authorization Code com PKCE, renovação e Client Credentials contra um KeyGate local.
2. **DOC-02** The KeyGate SHALL ter um README que cobre configuração, segredos e certificados, migration, primeiro admin, cadastro de um client, e a integração com React, React Native e API .NET.

**Independent Test**: Seguir o README numa máquina limpa até o exemplo rodar.

---

## Delivery constraints

Vêm do pedido e valem para Design, Tasks e Execute.

1. Cinco fases: (1) solution, projetos e referências; (2) domínio, persistência e migration inicial sem aplicar; (3) Identity e OpenIddict; (4) cadastros administrativos; (5) segurança, observabilidade, testes e README com exemplo.
2. Ao fim de cada fase: build e testes, resumo do que mudou e espera pela aprovação.
3. Perguntar antes de adicionar dependência não citada, apagar arquivo ou alterar banco existente.
4. Testes unitários e de integração.
5. Funções pequenas, baixo acoplamento e sem duplicação, avaliados na revisão de cada fase.
6. Ao final, avaliar o código criado e apontar riscos.

## Sources

- Pedido do usuário na conversa de 2026-12-12 (contexto, arquitetura, requisitos, regras de código, fora de escopo e execução).
- https://github.com/BerkayKulak/NLayerArchitecture - referência só para a organização em camadas. Não seguimos dela: Service referenciando Repository, `IQueryable` saindo do repositório e mapeamento nos controllers.
