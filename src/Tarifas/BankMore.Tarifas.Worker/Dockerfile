# Tarifas Worker Dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Clear any existing nuget configs
RUN rm -f nuget.config NuGet.Config || true

# Copy csproj files and restore
COPY ["src/Shared/BankMore.Shared.Core/BankMore.Shared.Core.csproj", "src/Shared/BankMore.Shared.Core/"]
COPY ["src/Tarifas/BankMore.Tarifas.Domain/BankMore.Tarifas.Domain.csproj", "src/Tarifas/BankMore.Tarifas.Domain/"]
COPY ["src/Tarifas/BankMore.Tarifas.Infrastructure/BankMore.Tarifas.Infrastructure.csproj", "src/Tarifas/BankMore.Tarifas.Infrastructure/"]
COPY ["src/Tarifas/BankMore.Tarifas.Worker/BankMore.Tarifas.Worker.csproj", "src/Tarifas/BankMore.Tarifas.Worker/"]
RUN dotnet restore "src/Tarifas/BankMore.Tarifas.Worker/BankMore.Tarifas.Worker.csproj"

# Copy source code
COPY src/ src/
COPY database/ database/

# Build
WORKDIR "/src/src/Tarifas/BankMore.Tarifas.Worker"
RUN dotnet build "BankMore.Tarifas.Worker.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "BankMore.Tarifas.Worker.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
COPY database/init-tarifas.sql database/

# Create database directory
RUN mkdir -p database

ENTRYPOINT ["dotnet", "BankMore.Tarifas.Worker.dll"]
