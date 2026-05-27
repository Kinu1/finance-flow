# FinanceFlow API

Backend financeiro para portfolio, construido com ASP.NET Core 8, Clean Architecture, CQRS com MediatR, EF Core, PostgreSQL, JWT access/refresh token, Swagger, Docker e testes automatizados.

## Stack

- ASP.NET Core 8
- Clean Architecture: Domain, Application, Infrastructure, Api
- CQRS + MediatR
- FluentValidation
- Mapster
- EF Core + PostgreSQL
- JWT access token + refresh token persistido
- Soft delete e auditoria
- xUnit, FluentAssertions, WebApplicationFactory e Testcontainers

## Modulos

- Auth: login, refresh, logout e usuario autenticado
- Categorias financeiras
- Contas financeiras
- Transacoes de receita e despesa
- Dashboard financeiro
- Relatorio CSV de transacoes

## Rotas principais

- `POST /api/v1/auth/login`
- `POST /api/v1/auth/refresh`
- `POST /api/v1/auth/logout`
- `GET /api/v1/auth/me`
- `GET|POST|PUT|DELETE /api/v1/categories`
- `GET|POST|PUT|DELETE /api/v1/financial-accounts`
- `GET|POST|PUT|DELETE /api/v1/transactions`
- `GET /api/v1/dashboard/summary`
- `GET /api/v1/reports/transactions.csv`
- `GET /health`
- `GET /swagger`

## Execucao local

Copie `.env.example` para `.env` e ajuste os valores.

```powershell
docker compose up -d db
$env:ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=financeflow;Username=financeflow;Password=<senha>"
$env:Jwt__Issuer="FinanceFlow"
$env:Jwt__Audience="FinanceFlow"
$env:Jwt__SecretKey="<segredo-com-32-bytes-ou-mais>"
$env:Seed__AdminEmail="admin@financeflow.local"
$env:Seed__AdminPassword="<senha-admin>"
dotnet run --project src/FinanceFlow.Api
```

Para subir API e banco via Docker:

```powershell
docker compose --env-file .env up --build
```

## Testes

```powershell
dotnet restore FinanceFlow.sln
dotnet build FinanceFlow.sln
dotnet test FinanceFlow.sln
```

Os testes de API usam PostgreSQL real via Testcontainers, entao o Docker precisa estar ativo.
