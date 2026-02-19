# 🏦 BankMore - Sistema Bancário com Microserviços

Sistema bancário digital construído com arquitetura de microserviços usando **.NET 8.0**, **DDD**, **CQRS** e **Saga Pattern**.

## 🎯 Visão Geral

Sistema com gestão de contas correntes, transferências entre contas, consulta de saldo em tempo real e sistema de tarifas automático.

## 🚀 Tecnologias Utilizadas

### Backend
- **.NET 8.0** - Framework principal
- **C#** - Linguagem de programação
- **MediatR** - Implementação CQRS
- **Dapper** - Micro ORM para acesso a dados
- **FluentValidation** - Validação de dados
- **BCrypt.NET** - Criptografia de senhas

### Mensageria & Cache
- **Apache Kafka** - Mensageria assíncrona entre microserviços
- **Zookeeper** - Coordenação do Kafka
- **Redis** - Cache distribuído

### Banco de Dados
- **SQLite** - Desenvolvimento

### DevOps & Infraestrutura
- **Docker** - Containerização
- **Docker Compose** - Orquestração local
- **Kubernetes** - Orquestração em produção
- **Helm** - Gerenciamento de pacotes K8s

### Testes
- **xUnit** - Framework de testes
- **FluentAssertions** - Assertions fluentes
- **Moq** - Mock de dependências

## 📦 Como Executar

### Pré-requisitos
- Docker
- Docker Compose

### Executar com Docker Compose

```bash
# Parar e remover containers existentes
docker compose down

# Construir e iniciar todos os serviços
docker compose up -d --build
```

### Verificar os Serviços

```bash
# Ver logs dos containers
docker compose logs -f

# Verificar status dos containers
docker compose ps
```

### Acessar as APIs

- **Conta Corrente API**: http://localhost:5001/swagger
- **Transferência API**: http://localhost:5002/swagger
- **Redis**: localhost:6379

### Parar os Serviços

```bash
docker compose down
```

## 📊 Arquitetura

O projeto segue uma arquitetura limpa em camadas:

- **API Layer** - Controllers, Middleware, Autenticação
- **Application Layer** - CQRS, Handlers, DTOs
- **Domain Layer** - Aggregates, Entities, Eventos
- **Infrastructure Layer** - Repositórios, DB, Cache, Kafka

### Microserviços

- **Conta Corrente** - Gestão de contas e saldos
- **Transferência** - Processamento de transferências
- **Tarifas** - Processamento de tarifas (worker)

## ⚡ Funcionalidades

- ✅ Gestão de Contas Correntes
- ✅ Transferências entre Contas
- ✅ Sistema de Tarifas Automático
- ✅ Consulta de Saldo em Tempo Real
- ✅ Comunicação Assíncrona (Kafka)
- ✅ Cache Distribuído (Redis)
- ✅ Saga Pattern para compensação de falhas
- ✅ Autoscaling (HPA no Kubernetes)
- ✅ Health Checks e Observabilidade

## 📚 Documentação Adicional

- [Arquitetura Kubernetes](k8s/ARCHITECTURE-K8S.md)
- [Comandos Kubernetes](k8s/COMANDOS-K8S.md)
- [Guia de Produção](k8s/PRODUCTION-GUIDE.md)

## 🧪 Executar Testes

```bash
# Executar todos os testes
dotnet test

# Executar testes de um projeto específico
dotnet test tests/BankMore.ContaCorrente.Tests
```

## 🏗️ Estrutura do Projeto

```
bankmore-microservices/
 src/
    ContaCorrente/          # Microserviço de Conta Corrente
    Transferencia/          # Microserviço de Transferência
    Tarifas/                # Worker de Tarifas
    Shared/                 # Código compartilhado
 tests/                      # Testes unitários e integração
 k8s/                        # Manifests Kubernetes
 scripts/                    # Scripts de automação
 docker-compose.yml          # Orquestração Docker
 deploy-k8s.ps1             # Deploy Kubernetes
```
