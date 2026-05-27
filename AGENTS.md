# FinanceFlow Codex Instructions

## Lazy skills

Keep specialized skills offline by default. When a task names a skill, uses a slash-style prompt, or asks for domain-specific help, search first with:

```powershell
& "C:\Users\pedro\.codex\skills\lazy-skill-loader\scripts\search_offline_skills.ps1" -Query "<task keywords>" -Limit 8
```

Read only the selected offline `SKILL.md`. Do not restore or activate the full skill library unless explicitly requested.

## Active project skills

Use these skills for this project when the work matches their domain:

- `dotnet-patterns`: ASP.NET Core, C#, dependency injection, async/await, Options Pattern, EF Core boundaries.
- `csharp-testing`: xUnit, FluentAssertions, WebApplicationFactory, Testcontainers, test organization.
- `api-design`: REST naming, status codes, pagination/filtering, error responses, API versioning.
- `database-migrations`: EF Core migration planning, schema-change safety, rollback awareness.
- `postgres-patterns`: PostgreSQL types, indexes, query patterns, security and performance checks.
- `docker-patterns`: Dockerfile, Docker Compose, healthchecks, volumes, local service networking.
- `security-review`: JWT, secrets, input validation, authorization, sensitive data handling.
- `verification-loop`: build, test, coverage, smoke checks, secret scan, final validation.
- `git-workflow`: branch flow, commit style, merge discipline.
- `coding-standards`: baseline naming, readability, organization, comments and code quality.

## ECC rules mirrored locally

The selected ECC rules are mirrored under `.codex/rules/ecc/`:

- `csharp/coding-style.md`
- `csharp/patterns.md`
- `csharp/security.md`
- `csharp/testing.md`
- `common/development-workflow.md`
- `common/git-workflow.md`
- `common/security.md`
- `common/testing.md`

Apply these rules when planning or implementing FinanceFlow. Prefer the C# rules for backend code and the common rules for workflow, security and tests.

## FinanceFlow defaults

- Backend first with ASP.NET Core 8, PostgreSQL, EF Core, JWT, Swagger and Docker.
- Keep the architecture professional but enxuta: API controllers, services, DTOs, entities, DbContext and auth helpers.
- Use `main` plus `dev` unless the user changes the branch strategy.
- Validate with real commands before calling a stage complete: restore/build/test, Docker startup, `/health`, Swagger and at least one authenticated endpoint.
