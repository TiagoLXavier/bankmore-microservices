# ContaCorrente API Dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Clear any existing nuget configs
RUN rm -f nuget.config NuGet.Config || true

# Copy csproj files and restore
COPY ["src/Shared/BankMore.Shared.Core/BankMore.Shared.Core.csproj", "src/Shared/BankMore.Shared.Core/"]
COPY ["src/ContaCorrente/BankMore.ContaCorrente.Domain/BankMore.ContaCorrente.Domain.csproj", "src/ContaCorrente/BankMore.ContaCorrente.Domain/"]
COPY ["src/ContaCorrente/BankMore.ContaCorrente.Application/BankMore.ContaCorrente.Application.csproj", "src/ContaCorrente/BankMore.ContaCorrente.Application/"]
COPY ["src/ContaCorrente/BankMore.ContaCorrente.Infrastructure/BankMore.ContaCorrente.Infrastructure.csproj", "src/ContaCorrente/BankMore.ContaCorrente.Infrastructure/"]
COPY ["src/ContaCorrente/BankMore.ContaCorrente.API/BankMore.ContaCorrente.API.csproj", "src/ContaCorrente/BankMore.ContaCorrente.API/"]
RUN dotnet restore "src/ContaCorrente/BankMore.ContaCorrente.API/BankMore.ContaCorrente.API.csproj"

# Copy source code
COPY src/ src/
COPY database/ database/

# Build
WORKDIR "/src/src/ContaCorrente/BankMore.ContaCorrente.API"
RUN dotnet build "BankMore.ContaCorrente.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "BankMore.ContaCorrente.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
COPY database/init-contacorrente.sql database/

# Create database directory
RUN mkdir -p database

ENTRYPOINT ["dotnet", "BankMore.ContaCorrente.API.dll"]
