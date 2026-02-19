# Transferência API Dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Clear any existing nuget configs
RUN rm -f nuget.config NuGet.Config || true

# Copy csproj files and restore
COPY ["src/Shared/BankMore.Shared.Core/BankMore.Shared.Core.csproj", "src/Shared/BankMore.Shared.Core/"]
COPY ["src/Transferencia/BankMore.Transferencia.Domain/BankMore.Transferencia.Domain.csproj", "src/Transferencia/BankMore.Transferencia.Domain/"]
COPY ["src/Transferencia/BankMore.Transferencia.Application/BankMore.Transferencia.Application.csproj", "src/Transferencia/BankMore.Transferencia.Application/"]
COPY ["src/Transferencia/BankMore.Transferencia.Infrastructure/BankMore.Transferencia.Infrastructure.csproj", "src/Transferencia/BankMore.Transferencia.Infrastructure/"]
COPY ["src/Transferencia/BankMore.Transferencia.API/BankMore.Transferencia.API.csproj", "src/Transferencia/BankMore.Transferencia.API/"]
RUN dotnet restore "src/Transferencia/BankMore.Transferencia.API/BankMore.Transferencia.API.csproj"

# Copy source code
COPY src/ src/
COPY database/ database/

# Build
WORKDIR "/src/src/Transferencia/BankMore.Transferencia.API"
RUN dotnet build "BankMore.Transferencia.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "BankMore.Transferencia.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
COPY database/init-transferencia.sql database/

# Create database directory
RUN mkdir -p database

ENTRYPOINT ["dotnet", "BankMore.Transferencia.API.dll"]
