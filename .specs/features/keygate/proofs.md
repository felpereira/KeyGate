# keygate proofs

**HEAD**: c3815a6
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
  Passed CLI-01 a taken client id answers 409 and an inconsistent definition 400 [370 ms]
  Passed ROLE-02 assigning and removing a role can be repeated without error [428 ms]
  Passed LOGIN-14 logout without a session revokes the hinted user's tokens without asking [427 ms]
[xUnit.net 00:00:12.60]   Finished:    KeyGate.Tests (ID = 'f05fad27b845b023cea2ea145ca14f79a17b0455d066a95e520e18b9dd6784d2')
  Passed OIDC-01 a code with PKCE S256 yields access, ID and refresh tokens [302 ms]
  Passed APP-01 an application is created with a unique key [267 ms]
  Passed LOGIN-02 one sign-in serves a second client without consent or password [285 ms]
  Passed LOGIN-12 another user's ID token asks first and revokes only the signed-in user [463 ms]
  Passed ROLE-01 a role name repeats across applications but not within one [277 ms]
  Passed APP-02 applications are listed, fetched and renamed without changing the key [266 ms]

Test Run Successful.
Total tests: 187
     Passed: 187
 Total time: 12,9238 Seconds
```
