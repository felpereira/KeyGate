# KeyGate

Serviço central de identidade (SSO) para aplicações web, mobile e APIs .NET. Fala OpenID Connect e OAuth 2.0:

- Authorization Code com PKCE, com rotação de refresh token;
- Client Credentials;
- login, logout, troca de senha provisória, bloqueio por tentativas e limite de requisições no login;
- cadastro de usuários, aplicações, papéis e clients por uma API administrativa;
- auditoria, health checks e logs sem senhas nem tokens.

Stack: .NET 10, ASP.NET Core, ASP.NET Core Identity, OpenIddict, EF Core e SQL Server.

## Estrutura

| Projeto | Conteúdo |
| --- | --- |
| `src/KeyGate.Core` | Entidades, DTOs e interfaces. Não referencia outro projeto |
| `src/KeyGate.Repository` | `DbContext`, configurações do EF, migrations, repositórios e Unit of Work |
| `src/KeyGate.Service` | Regras de negócio, mapeamentos (Mapperly) e validadores (FluentValidation) |
| `src/KeyGate.API` | Controllers, endpoints OIDC, telas de login, middlewares e injeção de dependência |
| `tests/KeyGate.Tests` | Testes unitários, de arquitetura e de integração |
| `samples/KeyGate.SampleClient` | Client console de exemplo |

```bash
dotnet build
dotnet test
```

Os testes rodam sobre SQLite em memória e não precisam de SQL Server.

## Rodar localmente

Pré-requisitos: .NET 10 SDK, um SQL Server (o LocalDB serve) e a ferramenta do EF (`dotnet tool install --global dotnet-ef`).

```bash
dotnet dev-certs https --trust

cd src/KeyGate.API
dotnet user-secrets set "ConnectionStrings:KeyGate" "Server=(localdb)\MSSQLLocalDB;Database=KeyGate;Integrated Security=true"
dotnet user-secrets set "KeyGate:Seed:Admin:Email" "admin@exemplo.com"
dotnet user-secrets set "KeyGate:Seed:Admin:DisplayName" "Administrador"
dotnet user-secrets set "KeyGate:Seed:Admin:Password" "<uma senha provisória com 12 ou mais caracteres>"
dotnet user-secrets set "KeyGate:Seed:Client:RedirectUris:0" "http://localhost:7890/callback"
cd ../..
```

Aplique a migration (seção [Migration](#migration)) e suba o serviço:

```bash
dotnet run --project src/KeyGate.API
```

Ele escuta em `https://localhost:7001` no ambiente `Development`. Nesse ambiente, e só nele, o KeyGate aceita subir sem certificados configurados: o OpenIddict cria certificados de desenvolvimento no repositório de certificados do usuário.

## Configuração

Tudo vem da configuração padrão do ASP.NET Core (variáveis de ambiente, user secrets, `appsettings`). Em variável de ambiente, o separador é `__`.

| Variável | Padrão | Para quê |
| --- | --- | --- |
| `ConnectionStrings__KeyGate` | — | SQL Server |
| `KeyGate__Issuer` | — | URL pública `https`. Obrigatória fora de `Development` |
| `KeyGate__Certificates__Signing__0__Path` / `__Password` | — | Assinatura dos tokens |
| `KeyGate__Certificates__Encryption__0__Path` / `__Password` | — | Criptografia de codes e refresh tokens |
| `KeyGate__Certificates__DataProtection__0__Path` / `__Password` | — | Proteção das chaves de cookie |
| `KeyGate__AccessTokenLifetime` | `00:10:00` | Validade do access token |
| `KeyGate__RefreshTokenLifetime` | `14.00:00:00` | Validade do refresh token, renovada a cada uso |
| `KeyGate__RefreshTokenMaximumLifetime` | `30.00:00:00` | Teto contado a partir do login |
| `KeyGate__RefreshTokenReuseLeeway` | `00:00:30` | Tolerância para a repetição de um refresh |
| `KeyGate__SessionLifetime` | `08:00:00` | Sessão SSO |
| `KeyGate__MaxFailedSignInAttempts` | `5` | Falhas até o bloqueio |
| `KeyGate__LockoutDuration` | `00:15:00` | Duração do bloqueio |
| `KeyGate__SignInAttemptsPerMinute` | `10` | Envios do login por IP, por instância |
| `KeyGate__MinimumPasswordLength` | `12` | Tamanho mínimo de senha |
| `KeyGate__TrustedProxies__0` | vazio | IP ou rede (`10.0.0.0/8`) do proxy cujos `X-Forwarded-For` e `X-Forwarded-Proto` valem |
| `KeyGate__Seed__Admin__Email` / `__DisplayName` / `__Password` | — | Primeiro administrador |
| `KeyGate__Seed__Client__ClientId` / `__RedirectUris__0` | `keygate-admin` / — | Primeiro client administrativo |

Atrás de um balanceador ou proxy reverso, configure `KeyGate__TrustedProxies`. Sem isso o limite de login conta o IP do proxy, ou seja, vale para todos os usuários juntos.

CORS não se configura: o serviço aceita as origens das `redirect_uri` dos clients ativos, sem credenciais.

Endpoints de saúde: `/health/live` (o processo responde) e `/health/ready` (o banco responde).

## Segredos e certificados

Nenhum segredo nem certificado fica no repositório. Em produção, entregue-os por variáveis de ambiente, por um cofre de segredos ou por arquivos montados no container.

Gere três certificados, um para cada uso. Exemplo com OpenSSL (defina `PFX_PASSWORD` antes):

```bash
create() {
  openssl req -x509 -newkey rsa:3072 -nodes -days 730 -subj "/CN=KeyGate $1" \
    -addext "keyUsage=critical,$2" -keyout "$1.key" -out "$1.crt"
  openssl pkcs12 -export -inkey "$1.key" -in "$1.crt" -out "$1.pfx" -passout env:PFX_PASSWORD
  rm "$1.key" "$1.crt"
}
create signing        digitalSignature
create encryption     keyEncipherment
create dataprotection keyEncipherment,dataEncipherment
```

**Várias instâncias:** todas usam o mesmo banco e os mesmos três certificados. As chaves de cookie ficam na tabela `DataProtectionKeys`, criptografadas com o certificado de Data Protection.

**Rotação:** acrescente o certificado novo na lista (`__1__`) antes de o antigo vencer.

- Assinatura e criptografia: o OpenIddict usa o certificado válido de validade mais distante e continua aceitando os demais. Remova o antigo depois que os tokens emitidos com ele expirarem.
- Data Protection: a posição `__0__` protege as chaves novas. Coloque o novo em `__0__`, mantenha o antigo na lista por pelo menos 90 dias (a vida de uma chave).

## Migration

O KeyGate não altera o banco ao subir. Gere o script, revise e aplique:

```bash
dotnet ef migrations script --idempotent --project src/KeyGate.Repository -o keygate.sql
```

Ou, para um banco local de desenvolvimento:

```bash
dotnet ef database update --project src/KeyGate.Repository --connection "<connection string>"
```

## Primeiro administrador

Na subida, se não houver nenhum administrador ativo, o KeyGate cria a partir de `KeyGate:Seed`:

- a aplicação reservada `keygate` e o papel `admin`;
- o usuário administrador, com senha **provisória**: ela precisa ser trocada no primeiro login;
- o client público `keygate-admin`, com as `redirect_uri` configuradas.

Sem essa configuração o serviço não sobe. Depois do primeiro login, remova `KeyGate__Seed__Admin__Password` da configuração.

Para obter um token administrativo na máquina local, use o exemplo com o client `keygate-admin`:

```bash
KEYGATE_CLIENT_ID=keygate-admin dotnet run --project samples/KeyGate.SampleClient -- --print-access-token
```

No PowerShell:

```powershell
$env:KEYGATE_CLIENT_ID = "keygate-admin"
dotnet run --project samples/KeyGate.SampleClient -- --print-access-token
```

O token impresso vale como uma senha até expirar.

## API administrativa

Base `/api/admin`, com `Authorization: Bearer <token>`. Só aceita token de um usuário ativo com o papel `admin` da aplicação `keygate`. Erros seguem ProblemDetails.

| Recurso | Operações |
| --- | --- |
| Usuários | `POST`, `GET /users`; `GET`, `PUT /users/{id}`; `POST /users/{id}/deactivate`, `/activate`, `/reset-password` |
| Papéis do usuário | `PUT`, `DELETE /users/{id}/roles/{roleId}` |
| Aplicações | `POST`, `GET /applications`; `GET`, `PUT /applications/{id}`; `POST /applications/{id}/deactivate`, `/activate` |
| Papéis | `POST`, `GET /applications/{id}/roles`; `DELETE /roles/{id}` |
| Clients | `POST /applications/{id}/clients`; `GET /clients`; `GET`, `PUT /clients/{id}`; `POST /clients/{id}/deactivate`, `/activate`, `/rotate-secret` |
| Auditoria | `GET /audit-entries` |

Usuários, aplicações e clients não são excluídos, apenas desativados. O serviço recusa (`409`) o que o deixaria sem administrador ativo ou sem client administrativo.

Uma desativação ou remoção de papel vale na próxima renovação: um access token já emitido continua válido nas suas APIs por até 10 minutos.

## Cadastrar um client

Uma **aplicação** é um produto: a chave dela é o `audience` dos tokens. Os **papéis** pertencem à aplicação e os **clients** são o que se autentica.

```bash
TOKEN="<token administrativo>"
API="https://localhost:7001/api/admin"

# 1. a aplicação (guarde o id devolvido)
curl -X POST "$API/applications" -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"key":"sample","name":"Exemplo"}'

# 2. o client público do console
curl -X POST "$API/applications/<id>/clients" -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"clientId":"sample-console","displayName":"Console","type":"public","applicationType":"native",
       "flows":["authorization_code","refresh_token"],"redirectUris":["http://localhost:7890/callback"]}'

# 3. o client de serviço: o secret aparece só nesta resposta
curl -X POST "$API/applications/<id>/clients" -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"clientId":"sample-worker","displayName":"Worker","type":"confidential","applicationType":"web",
       "flows":["client_credentials"]}'
```

| Campo | Valores |
| --- | --- |
| `type` | `public` (SPA, mobile, desktop) ou `confidential` (backend) |
| `applicationType` | `web` ou `native` |
| `flows` | `authorization_code`, `refresh_token`, `client_credentials` (só confidencial) |
| `redirectUris`, `postLogoutRedirectUris` | absolutas, sem fragmento; `http` só em loopback; esquema próprio só em `native` |
| `grantedApplicationKeys` | outras aplicações que um client de serviço pode chamar |

Depois rode o exemplo completo:

```bash
KEYGATE_SERVICE_CLIENT_ID=sample-worker KEYGATE_SERVICE_CLIENT_SECRET="<secret>" \
  dotnet run --project samples/KeyGate.SampleClient
```

Ele abre o navegador, faz o login com PKCE, renova o token e obtém um token de serviço. O exemplo usa só `HttpClient` para mostrar o protocolo e não valida o ID token: em uma aplicação real, use uma biblioteca OpenID Connect.

## Integração com React

Cadastre um client `public`, `web`, com os fluxos `authorization_code` e `refresh_token`. Use [`oidc-client-ts`](https://github.com/authts/oidc-client-ts) (ou `react-oidc-context`, sobre ela):

```ts
const settings = {
  authority: "https://id.exemplo.com",
  client_id: "shop-web",
  redirect_uri: "https://loja.exemplo.com/callback",
  post_logout_redirect_uri: "https://loja.exemplo.com/",
  response_type: "code",          // PKCE é automático
  scope: "openid profile email offline_access",
};
```

- Mantenha os tokens em memória quando puder; `localStorage` fica exposto a qualquer script injetado.
- O refresh token é de uso único: sempre guarde o novo.
- Os papéis vêm no **access token**, não no ID token. A interface pode lê-los para esconder botões, mas quem autoriza é a API.

## Integração com React Native

Cadastre um client `public`, `native`, com uma `redirect_uri` de esquema próprio. Use [`react-native-app-auth`](https://github.com/FormidableLabs/react-native-app-auth), que abre o navegador do sistema (não use WebView):

```ts
const config = {
  issuer: "https://id.exemplo.com",
  clientId: "shop-mobile",
  redirectUrl: "com.exemplo.loja:/callback",
  scopes: ["openid", "profile", "email", "offline_access"],
};
```

Guarde o refresh token no armazenamento seguro do aparelho (Keychain ou Keystore) e substitua-o a cada renovação. Se o aplicativo renovar em paralelo, serialize as renovações: depois de 30 segundos, reusar um refresh token encerra a cadeia inteira.

## Integração com uma API .NET

A API só precisa da URL do KeyGate: descoberta e JWKS fornecem o restante.

```csharp
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.Authority = "https://id.exemplo.com/";
    options.Audience = "shop";                          // a chave da aplicação
    options.MapInboundClaims = false;
    options.TokenValidationParameters.ValidTypes = ["at+jwt"];  // recusa um ID token no lugar do access token
    options.TokenValidationParameters.RoleClaimType = "role";
});
```

`RequireRole("manager")` funciona com os papéis da aplicação. Em um token de usuário, `sub` é o id do usuário; em um token de serviço, é o `client_id`, e não há papéis. Uma API que aceita os dois deve distinguir os casos antes de tratar `sub` como usuário.
