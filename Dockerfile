
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src


COPY mix4-product-assembly-service.csproj ./
COPY Domain/Domain.csproj Domain/
RUN dotnet restore mix4-product-assembly-service.csproj

COPY . .
RUN dotnet publish mix4-product-assembly-service.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false


FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_EnableDiagnostics=0

EXPOSE 8080
USER $APP_UID


ENTRYPOINT ["dotnet", "mix4-product-assembly-service.dll"]
