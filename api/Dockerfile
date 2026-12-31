FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY global.json .
COPY Directory.Build.props .
COPY Directory.Packages.props .

COPY src/Steward.Domain/Steward.Domain.csproj src/Steward.Domain/
COPY src/Steward.Application/Steward.Application.csproj src/Steward.Application/
COPY src/Steward.Infrastructure/Steward.Infrastructure.csproj src/Steward.Infrastructure/
COPY src/Steward.Api/Steward.Api.csproj src/Steward.Api/

RUN dotnet restore src/Steward.Api/Steward.Api.csproj

COPY . .

RUN dotnet publish src/Steward.Api/Steward.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

RUN dotnet tool restore

RUN dotnet ef migrations bundle \
    --project src/Steward.Infrastructure \
    --startup-project src/Steward.Api \
    --configuration Release \
    --output /app/publish/steward-migrate

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

WORKDIR /app

EXPOSE 8080
EXPOSE 8443

COPY --from=build /app/publish .

RUN mkdir -p \
        /home/app/.dotnet/corefx/cryptography/x509stores \
        /home/app/.aspnet/DataProtection-Keys \
    && chown -R "$APP_UID:$APP_UID" \
        /home/app/.dotnet \
        /home/app/.aspnet

USER $APP_UID

ENTRYPOINT ["dotnet", "Steward.Api.dll"]
