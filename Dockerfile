# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1 \
    DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1

COPY mix4-product-assembly-service.csproj ./
COPY Domain/Domain.csproj Domain/
RUN --mount=type=cache,id=mix4-nuget,target=/root/.nuget/packages \
    dotnet restore mix4-product-assembly-service.csproj \
    --nologo \
    /p:NuGetAudit=false

COPY . .
RUN --mount=type=cache,id=mix4-nuget,target=/root/.nuget/packages \
    dotnet publish mix4-product-assembly-service.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    --nologo \
    /p:UseAppHost=false \
    /p:DebugType=None \
    /p:DebugSymbols=false \
    /p:NuGetAudit=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_EnableDiagnostics=0

EXPOSE 8080
USER $APP_UID

ENTRYPOINT ["dotnet", "mix4-product-assembly-service.dll"]
