# LESSONS - auto-maintained by scripts/lessons.py

> Machine-owned. Do NOT hand-edit. Changes are overwritten on the next `lessons.py` write.
> Canonical state lives in `.specs/lessons.json`. Edit lessons only via the script.
> promote_threshold=2 distinct features · window_days=45 · quarantine_threshold=2

## Confirmed (load these at Plan/Checks)

Corroborated across multiple features. Safe to apply as guidance.

_none_

## Candidates (under observation - do NOT load as guidance yet)

Seen once or not yet corroborated. Tracked, not trusted.

### L-001 - Test cookie-dependent endpoints with a POST that carries no cookie, as a cross-site request under SameSite=Lax does
- signal: `weak_test` · recurrence: 1 feature(s) · scope: `api/auth` · harmful: 0
- features: keygate
- evidence: verification.md: cross-site logout POST (api/auth)
- last seen: 2026-12-12T23:27:54Z

### L-002 - A secret-in-logs test must drive every redirect that carries a token and list each token it creates, and be seen failing without the fix
- signal: `weak_test` · recurrence: 1 feature(s) · scope: `api/logging` · harmful: 0
- features: keygate
- evidence: verification.md: ID token in redirect logs (api/logging)
- last seen: 2026-12-12T23:27:54Z

### L-003 - Probe accepted input with legitimate unusual characters, since library defaults can be stricter than the application's own validator
- signal: `weak_test` · recurrence: 1 feature(s) · scope: `service/validation` · harmful: 0
- features: keygate
- evidence: verification.md: InvalidUserName for valid e-mails (service/validation)
- last seen: 2026-12-12T23:27:54Z

### L-004 - Anchor validation regexes with \z, never $, and test a trailing newline
- signal: `weak_test` · recurrence: 1 feature(s) · scope: `service/validation` · harmful: 0
- features: keygate
- evidence: verification.md: trailing newline in keys (service/validation)
- last seen: 2026-12-12T23:27:54Z

### L-005 - Assert the status code the criterion names, not only that the state stayed unchanged
- signal: `weak_test` · recurrence: 1 feature(s) · scope: `tests` · harmful: 0
- features: keygate
- evidence: verification.md: forged antiforgery answered 302 (tests)
- last seen: 2026-12-12T23:27:54Z

### L-006 - Every path that creates a record, seeding included, applies the same validation rule as the API
- signal: `weak_test` · recurrence: 1 feature(s) · scope: `service` · harmful: 0
- features: keygate
- evidence: verification.md: seed redirect URI (service)
- last seen: 2026-12-12T23:27:54Z

## Quarantined (failed when applied - ignore)

A confirmed lesson that recurred alongside failure. Kept for the maintainer to review.

_none_
