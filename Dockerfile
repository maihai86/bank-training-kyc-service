FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 5002

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props .
COPY Directory.Packages.props .
COPY KycService.sln .
COPY src/KycService.Api/KycService.Api.csproj src/KycService.Api/
COPY src/KycService.Application/KycService.Application.csproj src/KycService.Application/
COPY src/KycService.Domain/KycService.Domain.csproj src/KycService.Domain/
COPY src/KycService.Infrastructure/KycService.Infrastructure.csproj src/KycService.Infrastructure/

RUN dotnet restore KycService.sln

COPY src/ src/

RUN dotnet build src/KycService.Api/KycService.Api.csproj -c Release --no-restore

FROM build AS publish
RUN dotnet publish src/KycService.Api/KycService.Api.csproj -c Release -o /app/publish --no-build

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "KycService.Api.dll"]
