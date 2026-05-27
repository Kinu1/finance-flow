FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine AS runtime
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine AS build
WORKDIR /src
COPY FinanceFlow.sln ./
COPY src/FinanceFlow.Domain/FinanceFlow.Domain.csproj src/FinanceFlow.Domain/
COPY src/FinanceFlow.Application/FinanceFlow.Application.csproj src/FinanceFlow.Application/
COPY src/FinanceFlow.Infrastructure/FinanceFlow.Infrastructure.csproj src/FinanceFlow.Infrastructure/
COPY src/FinanceFlow.Api/FinanceFlow.Api.csproj src/FinanceFlow.Api/
RUN dotnet restore src/FinanceFlow.Api/FinanceFlow.Api.csproj
COPY . .
RUN dotnet publish src/FinanceFlow.Api/FinanceFlow.Api.csproj -c Release -o /app/publish

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "FinanceFlow.Api.dll"]
