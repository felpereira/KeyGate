# keygate proofs

**HEAD**: 45922c3
**Tree**: clean
**Shell**: C:/Program Files/Git\bin\bash.exe -o pipefail
**Result**: 91 pass, 0 fail

| Check | Proof | Result |
| --- | --- | --- |
| OIDC-01 | `run all` | pass |
| OIDC-02 | `run all` | pass |
| OIDC-03 | `run all` | pass |
| OIDC-04 | `run all` | pass |
| OIDC-05 | `run all` | pass |
| OIDC-06 | `run all` | pass |
| OIDC-07 | `run all` | pass |
| OIDC-08 | `run all` | pass |
| OIDC-09 | `run all` | pass |
| OIDC-10 | `run all` | pass |
| OIDC-11 | `run all` | pass |
| OIDC-12 | `run all` | pass |
| OIDC-13 | `run all` | pass |
| OIDC-14 | `run all` | pass |
| OIDC-15 | `run all` | pass |
| OIDC-16 | `run all` | pass |
| OIDC-17 | `run all` | pass |
| OIDC-18 | `run all` | pass |
| LOGIN-01 | `run all` | pass |
| LOGIN-02 | `run all` | pass |
| LOGIN-03 | `run all` | pass |
| LOGIN-04 | `run all` | pass |
| LOGIN-05 | `run all` | pass |
| LOGIN-06 | `run all` | pass |
| LOGIN-07 | `run all` | pass |
| LOGIN-08 | `run all` | pass |
| LOGIN-09 | `run all` | pass |
| LOGIN-10 | `run all` | pass |
| LOGIN-11 | `run all` | pass |
| LOGIN-12 | `run all` | pass |
| LOGIN-14 | `run all` | pass |
| LOGIN-13 | `run all` | pass |
| ADM-01 | `run all` | pass |
| ADM-02 | `run all` | pass |
| ADM-09 | `run all` | pass |
| ADM-03 | `run all` | pass |
| ADM-04 | `run all` | pass |
| ADM-05 | `run all` | pass |
| ADM-06 | `run all` | pass |
| ADM-07 | `run all` | pass |
| ADM-08 | `run all` | pass |
| USER-01 | `run all` | pass |
| USER-02 | `run all` | pass |
| USER-03 | `run all` | pass |
| USER-04 | `run all` | pass |
| USER-05 | `run all` | pass |
| USER-06 | `run all` | pass |
| USER-07 | `run all` | pass |
| APP-01 | `run all` | pass |
| APP-02 | `run all` | pass |
| APP-03 | `run all` | pass |
| ROLE-01 | `run all` | pass |
| ROLE-02 | `run all` | pass |
| ROLE-03 | `run all` | pass |
| CLI-01 | `run all` | pass |
| CLI-02 | `run all` | pass |
| CLI-03 | `run all` | pass |
| CLI-04 | `run all` | pass |
| CLI-05 | `run all` | pass |
| CLI-06 | `run all` | pass |
| AUD-01 | `run all` | pass |
| AUD-02 | `run all` | pass |
| AUD-03 | `run all` | pass |
| AUD-04 | `run all` | pass |
| AUD-05 | `run all` | pass |
| AUD-06 | `run all` | pass |
| ERR-01 | `run all` | pass |
| ERR-02 | `run all` | pass |
| ERR-03 | `run all` | pass |
| OPS-01 | `run all` | pass |
| OPS-02 | `run all` | pass |
| OPS-03 | `run all` | pass |
| OPS-04 | `run all` | pass |
| OPS-05 | `run all` | pass |
| OPS-06 | `run all` | pass |
| OPS-07 | `run all` | pass |
| OPS-08 | `run all` | pass |
| OPS-09 | `run all` | pass |
| ARCH-01 | `run all` | pass |
| ARCH-02 | `run all` | pass |
| ARCH-03 | `run all` | pass |
| ARCH-04 | `run all` | pass |
| ARCH-05 | `run all` | pass |
| ARCH-06 | `run all` | pass |
| ARCH-07 | `run all` | pass |
| DOC-01 | `run all` | pass |
| DOC-02 | `run all` | pass |
| Build | `test ! -f KeyGate.slnx // dotnet build KeyGate.slnx -warnaserror` | pass |
| Build | `test ! -f KeyGate.slnx // dotnet format KeyGate.slnx --verify-no-changes` | pass |
| Build | `test ! -d src/KeyGate.Repository/Migrations // dotnet ef migrations has-pending-model-changes --project src/Ke` | pass |
| Build | `test ! -f KeyGate.slnx // dotnet test KeyGate.slnx` | pass |

## Output

`Run all` - exit 0

```
  Passed CLI-04 clients are listed, fetched and updated without ever showing the secret [418 ms]
  Passed USER-03 an e-mail with spaces or line breaks answers 400(email: "new@example.com\n") [258 ms]
  Passed LOGIN-08 a new password that is short, unchanged or unconfirmed is refused with the reason(password: "short", confirmation: "short", reason: "pelo menos 12 caracteres") [406 ms]
  Passed USER-05 users are listed in pages and detailed with their roles by application [320 ms]
  Passed LOGIN-08 a new password that is short, unchanged or unconfirmed is refused with the reason(password: "a brand new passphrase", confirmation: "something else entirely", reason: "não confere") [356 ms]
  Passed USER-07 name and e-mail are updated under the same rules [365 ms]
  Passed LOGIN-08 a new password that is short, unchanged or unconfirmed is refused with the reason(password: "correct horse battery staple", confirmation: "correct horse battery staple", reason: "diferente da provisória") [405 ms]
[xUnit.net 00:00:13.82]   Finished:    KeyGate.Tests (ID = 'f05fad27b845b023cea2ea145ca14f79a17b0455d066a95e520e18b9dd6784d2')
  Passed USER-03 a name above 200 characters answers 400 [247 ms]
  Passed LOGIN-07 a temporary password must be replaced before any authorization completes [467 ms]

Test Run Successful.
Total tests: 198
     Passed: 198
 Total time: 14,1206 Seconds
```
