# KeyGate verification

verified_sha: 8e1741c4dd36e55f15dd738b33170742c4c4c6c4
fix_pass_sha: bb9be24e4f317be0027b69de9b454158c2f4d2d9
**Verdict**: FAIL
**Proofs**: `proofs.md` at c3815a61231ab1e30412e4dc32e954ab355abaef
**Verifier**: independent sub-agent (author != verifier)

## Findings

| Finding | Probe | Fix | Closed |
| --- | --- | --- | --- |
| Another site can end the SSO session without confirmation (LOGIN-12, A1, Q19). A cross-site POST to `/connect/logout` arrives without the `SameSite=Lax` session cookie, so `EndSessionController` sees no session, skips the confirmation and still calls `SignOutAsync`, which deletes the cookie | Signed-in browser, POST `/connect/logout` with an empty form and the cookie withheld on that request only, as a browser does cross-site: 302 to `/account/signed-out` with `Set-Cookie: keygate.session=; expires=1970`; the next authorize went to `/account/login` (expected: confirmation, session kept) | when a POST carries no session cookie, redirect to the same parameters as GET (the cookie travels on a top-level GET, which then asks); do not emit the cookie deletion on a request that showed no session | a27e22e |
| An ID token is written to the log at the default levels (OPS-01, N5). MVC's redirect result executors log the destination at Information, and only Hosting.Diagnostics, EF commands and OpenIddict are pinned | No `Logging` setting. (a) Session of ana, GET `/connect/logout?id_token_hint=<bob's>`: `RedirectResultExecutor: Executing RedirectResult, redirecting to /account/logout?id_token_hint=eyJ...` holds the whole token. (b) Authorize request with `id_token_hint` and no session, then sign in: `LocalRedirectResultExecutor` logs the returnUrl with the token | pin the MVC redirect executor categories (or `Microsoft.AspNetCore.Mvc`) to Warning beside the other sensitive categories; cover both paths in the OPS-01 test | 551f7be, 0ba14ed |
| Well-formed e-mails are refused, so those users cannot be registered (USER-01, USER-03, USER-07). `UserName` is the e-mail and Identity's default `AllowedUserNameCharacters` still applies | POST `/api/admin/users` with `o'connor@example.com`, `joão@example.com`, `maria#1@example.com`: each 400 `InvalidUserName` (expected 201) | set `options.User.AllowedUserNameCharacters = ""` in `IdentityRegistration.ConfigureAccounts` | 6439a30 |
| An application key with a trailing newline is accepted, below the minimum length and as a look-alike of an existing or the reserved key; keys are immutable and applications are never deleted (APP-01). `$` in `^[a-z0-9-]+$` matches before a final `\n` | POST `/api/admin/applications` with `vendas` (201), then `"vendas\n"` 201, `"ab\n"` 201 (`ab` is 400), `"keygate\n"` 201 (expected 400) | end the pattern with `\z`; same change in the `ClientId` pattern of `ClientValidators`, which has the same anchor | c976e54 |
| The logout confirmation form sent without a valid antiforgery token is answered 302, not 400 (LOGIN-09). The session is kept, only the code is wrong; the test named LOGIN-12 "a confirmation without the antiforgery token ends nothing" pins the 302 | Signed-in browser, POST `/connect/logout` with `confirm=true` and `__RequestVerificationToken=forged`: 302 to `/account/logout?confirm=true` (expected 400) | when the form has the `confirm` field and antiforgery fails, return 400; update that test | a27e22e |
| The first-admin seed accepts an `http` redirect URI outside loopback and registers the admin client with it, as a native client, so its codes would travel in clear text (A4, ADM-07). Needs an operator's misconfiguration | `KeyGate:Seed:Client:RedirectUris:0 = http://admin.example.com/cb`: startup succeeds and authorize for `keygate-admin` with that URI is accepted (302 to `/account/login`) | validate the seed URIs with the same rule as the API (`ClientDefinitionValidator`) and fail naming `KeyGate:Seed:Client:RedirectUris` | bb9be24 |

## Notes

- Probed: with an SSO session kept in use for 30 days (authorize every 7 h), authorize answers `error=invalid_grant` to the client instead of asking for a new sign-in, and each attempt renews the cookie, so the user stays refused until 8 h idle or logout. OIDC-11 speaks only of refresh tokens; challenging when the session is older than the ceiling would settle it.
- Probed and cleared: reuse of the first refresh token after three rotations revokes the newest one; a code exchanged again after two rotations revokes the third generation (OIDC-09, OIDC-10).
- Probed and cleared: a `post_logout_redirect_uri` registered only on another client is refused with 400, with `id_token_hint` or with `client_id` (OIDC-18).
- Seen in the e-mail probe: errors raised by Identity are keyed by its error code (`InvalidUserName`), not by the field (USER-03, ERR-02).
- The OPS-01 test logs out with the user's own hint, so it never reaches the confirmation redirect.
- Not probed: the fixed window of LOGIN-06 (the design's choice) lets up to 20 attempts through across a window boundary.
- Not probed: `RemoveRoleAsync` repeated in parallel, or two unrelated guarded operations at once, answers 409 "changed by another operation" (ROLE-02, the guard's shared version).
- Not probed (needs SQL Server): under a case-insensitive collation, a `clientId` differing only in case from an existing one is likely to answer 500 instead of 409.
- Not probed: two instances seeding at once have a narrow window where the second finds the e-mail already taken and fails to start with `InvalidOperationException`, which is not caught (ADM-08).
- Not probed: an authorization request sent by POST without a session loses its parameters, since the return address keeps only the query string.
- Not probed: `prompt=login` and `max_age` do not force a new sign-in; no criterion asks for them.
