# ── Etapa 1: build ────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore em camada própria (só refaz quando um .csproj muda)
COPY global.json ArkaPro.Order.slnx ./
COPY ArkaPro.Order.Domain/ArkaPro.Order.Domain.csproj ArkaPro.Order.Domain/
COPY ArkaPro.Order.Application/ArkaPro.Order.Application.csproj ArkaPro.Order.Application/
COPY ArkaPro.Order.Infrastructure/ArkaPro.Order.Infrastructure.csproj ArkaPro.Order.Infrastructure/
COPY ArkaPro.Order.Api/ArkaPro.Order.Api.csproj ArkaPro.Order.Api/
RUN dotnet restore ArkaPro.Order.Api/ArkaPro.Order.Api.csproj

COPY . .
RUN dotnet publish ArkaPro.Order.Api/ArkaPro.Order.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ── Etapa 2: runtime ──────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
# A imagem oficial já escuta na 8080 (ASPNETCORE_HTTP_PORTS)
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

COPY --from=build /app/publish .

# Usuário sem privilégios (já existe na imagem oficial)
USER $APP_UID

ENTRYPOINT ["dotnet", "ArkaPro.Order.Api.dll"]
