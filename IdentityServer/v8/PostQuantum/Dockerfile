FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build

WORKDIR /src

COPY Directory.Packages.props ./
COPY Aspire.ServiceDefaults/Aspire.ServiceDefaults.csproj Aspire.ServiceDefaults/
COPY PostQuantum/IdentityServer/IdentityServer.csproj PostQuantum/IdentityServer/
COPY PostQuantum/Client/Client.csproj PostQuantum/Client/

RUN dotnet restore PostQuantum/IdentityServer/IdentityServer.csproj -p:NuGetAudit=false \
    && dotnet restore PostQuantum/Client/Client.csproj -p:NuGetAudit=false

COPY Aspire.ServiceDefaults/ Aspire.ServiceDefaults/
COPY PostQuantum/IdentityServer/ PostQuantum/IdentityServer/
COPY PostQuantum/Client/ PostQuantum/Client/
COPY PostQuantum/SeedGenerator.cs PostQuantum/

RUN dotnet publish PostQuantum/IdentityServer/IdentityServer.csproj \
        --configuration Release \
        --no-restore \
        --output /app/identityserver \
    && dotnet publish PostQuantum/Client/Client.csproj \
        --configuration Release \
        --no-restore \
        --output /app/client \
    && dotnet publish PostQuantum/SeedGenerator.cs \
        --configuration Release \
        --output /app/seed-generator \
        -p:PublishAot=false \
        -p:NuGetAudit=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine

WORKDIR /app

COPY --from=build /app/identityserver identityserver/
COPY --from=build /app/client client/
COPY --from=build /app/seed-generator seed-generator/
COPY PostQuantum/run-container.sh ./

ENV ASPNETCORE_URLS=http://localhost:5001

ENTRYPOINT ["sh", "run-container.sh"]
