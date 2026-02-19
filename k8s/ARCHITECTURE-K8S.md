# 🏗️ Arquitetura Kubernetes - BankMore

## Visão Geral da Infraestrutura

```mermaid
graph TB
    subgraph "Kubernetes Cluster - Namespace: bankmore"
        subgraph "Load Balancers"
            LB1[LoadBalancer<br/>conta-corrente-api<br/>Port: 5000]
            LB2[LoadBalancer<br/>transferencia-api<br/>Port: 5001]
        end
        
        subgraph "Conta Corrente - 2 réplicas"
            CC1[Pod 1<br/>conta-corrente-api]
            CC2[Pod 2<br/>conta-corrente-api]
            CCDB[(SQLite<br/>conta-corrente.db<br/>PVC: 500Mi)]
        end
        
        subgraph "Transferência - 2 réplicas"
            TR1[Pod 1<br/>transferencia-api]
            TR2[Pod 2<br/>transferencia-api]
            TRDB[(SQLite<br/>transferencia.db<br/>PVC: 500Mi)]
        end
        
        subgraph "Tarifas Worker - 2 réplicas"
            TF1[Pod 1<br/>tarifas-worker]
            TF2[Pod 2<br/>tarifas-worker]
            TFDB[(SQLite<br/>tarifas.db<br/>PVC: 500Mi)]
        end
        
        subgraph "Infraestrutura - 1 réplica cada"
            REDIS[Redis<br/>Cache<br/>PVC: 1Gi]
            ZK[Zookeeper<br/>Coordenação<br/>PVC: 1Gi]
            KAFKA[Kafka<br/>Message Broker<br/>PVC: 2Gi]
        end
        
        subgraph "ConfigMaps"
            CM1[conta-corrente-config]
            CM2[transferencia-config]
            CM3[tarifas-config]
        end
        
        subgraph "Horizontal Pod Autoscalers"
            HPA1[HPA<br/>Min: 2, Max: 10<br/>CPU: 70%, Mem: 80%]
            HPA2[HPA<br/>Min: 2, Max: 10<br/>CPU: 70%, Mem: 80%]
            HPA3[HPA<br/>Min: 2, Max: 8<br/>CPU: 75%, Mem: 85%]
        end
    end
    
    subgraph "External"
        CLIENT[Clientes HTTP]
    end
    
    CLIENT -->|HTTP Requests| LB1
    CLIENT -->|HTTP Requests| LB2
    
    LB1 -.->|Round Robin| CC1
    LB1 -.->|Round Robin| CC2
    
    LB2 -.->|Round Robin| TR1
    LB2 -.->|Round Robin| TR2
    
    CC1 --> CCDB
    CC2 --> CCDB
    CC1 --> REDIS
    CC2 --> REDIS
    CC1 -->|Consume| KAFKA
    CC2 -->|Consume| KAFKA
    
    TR1 --> TRDB
    TR2 --> TRDB
    TR1 --> REDIS
    TR2 --> REDIS
    TR1 -->|Publish| KAFKA
    TR2 -->|Publish| KAFKA
    TR1 -.->|HTTP| LB1
    TR2 -.->|HTTP| LB1
    
    TF1 --> TFDB
    TF2 --> TFDB
    TF1 -->|Consume & Publish| KAFKA
    TF2 -->|Consume & Publish| KAFKA
    
    KAFKA --> ZK
    
    CM1 -.->|Config| CC1
    CM1 -.->|Config| CC2
    CM2 -.->|Config| TR1
    CM2 -.->|Config| TR2
    CM3 -.->|Config| TF1
    CM3 -.->|Config| TF2
    
    HPA1 -.->|Scale| CC1
    HPA1 -.->|Scale| CC2
    HPA2 -.->|Scale| TR1
    HPA2 -.->|Scale| TR2
    HPA3 -.->|Scale| TF1
    HPA3 -.->|Scale| TF2
    
    style LB1 fill:#4CAF50
    style LB2 fill:#4CAF50
    style KAFKA fill:#FF9800
    style REDIS fill:#F44336
    style ZK fill:#9C27B0
    style HPA1 fill:#2196F3
    style HPA2 fill:#2196F3
    style HPA3 fill:#2196F3
```

## Recursos por Microsserviço

### Conta Corrente API
```yaml
Réplicas: 2 (min) → 10 (max com HPA)
CPU Request: 200m (0.2 cores)
CPU Limit: 500m (0.5 cores)
Memory Request: 256Mi
Memory Limit: 512Mi
Storage: 500Mi (ReadWriteMany)
Health Checks: Liveness + Readiness (HTTP /health)
Port: 8080 interno → 5000 externo
```

### Transferência API
```yaml
Réplicas: 2 (min) → 10 (max com HPA)
CPU Request: 200m (0.2 cores)
CPU Limit: 500m (0.5 cores)
Memory Request: 256Mi
Memory Limit: 512Mi
Storage: 500Mi (ReadWriteMany)
Health Checks: Liveness + Readiness (HTTP /health)
Port: 8080 interno → 5001 externo
```

### Tarifas Worker
```yaml
Réplicas: 2 (min) → 8 (max com HPA)
CPU Request: 200m (0.2 cores)
CPU Limit: 500m (0.5 cores)
Memory Request: 256Mi
Memory Limit: 512Mi
Storage: 500Mi (ReadWriteMany)
Health Checks: Não (background worker)
```

## Estratégia de Deploy

### Rolling Update
```yaml
Strategy: RollingUpdate
MaxSurge: 1        # Permite 1 pod extra durante deploy
MaxUnavailable: 0  # Garante zero downtime
```

### Sequência de Deploy
1. Criar novo pod (replica + 1)
2. Aguardar health checks passarem
3. Direcionar tráfego para novo pod
4. Remover pod antigo
5. Repetir até todas as réplicas atualizadas

## Alta Disponibilidade

### Pod Distribution
- **Anti-affinity**: Distribui pods em diferentes nodes
- **Multiple replicas**: Mínimo 2 réplicas por serviço
- **Health checks**: Restart automático de pods não saudáveis

### Data Persistence
- **PVCs**: Persistent Volume Claims para dados
- **ReadWriteMany**: Permite acesso compartilhado entre réplicas
- **Backup**: Volumes persistem mesmo com pod deletado

### Load Balancing
- **Service Type**: LoadBalancer para APIs externas
- **ClusterIP**: Para comunicação interna
- **Round Robin**: Distribuição equitativa de carga

## Autoscaling

### Horizontal Pod Autoscaler (HPA)
```yaml
Conta Corrente & Transferência:
  Min Replicas: 2
  Max Replicas: 10
  Trigger CPU: 70%
  Trigger Memory: 80%

Tarifas Worker:
  Min Replicas: 2
  Max Replicas: 8
  Trigger CPU: 75%
  Trigger Memory: 85%
```

### Scale Up Policy
- Aumenta até 100% das réplicas atuais
- Pode adicionar até 2 pods por vez
- Sem delay (stabilizationWindow: 0)

### Scale Down Policy
- Reduz até 50% das réplicas atuais
- Aguarda 5 minutos de estabilização
- Mais conservador que scale up

## Comunicação entre Serviços

### Fluxo de Transferência
```
1. Cliente → Transferência API
2. Transferência API → Conta Corrente API (HTTP)
3. Transferência API → Kafka (Publish)
4. Kafka → Tarifas Worker (Consume)
5. Tarifas Worker → Kafka (Publish)
6. Kafka → Conta Corrente API (Consume)
```

### Service Discovery
```yaml
Conta Corrente: http://conta-corrente-api:5000
Transferência: http://transferencia-api:5001
Redis: redis:6379
Zookeeper: zookeeper:2181
Kafka: kafka:9092
```

## Configuração Centralizada

### ConfigMaps
- **Environment Variables**: Injetadas nos pods
- **Connection Strings**: URLs de serviços internos
- **Feature Flags**: Valores de tarifas, intervalos
- **Kafka Topics**: Nomes dos tópicos

### Vantagens
- Mudança sem rebuild de imagens
- Configuração por ambiente (dev/prod)
- Versionamento via Git
- Rollout restart para aplicar

## Segurança (Recomendações)

### Secrets (não implementado)
```yaml
- Database passwords
- API keys
- Certificates
- Redis auth
```

### Network Policies
```yaml
- Isolamento de namespaces
- Whitelist de comunicação
- Deny all by default
```

### RBAC
```yaml
- Service accounts por microsserviço
- Least privilege principle
- Role-based access control
```

## Monitoramento

### Métricas Disponíveis
- CPU e Memory usage (kubectl top)
- Pod restarts e crashes
- HPA scaling events
- Deployment rollout status

### Logs
- Agregação via kubectl logs
- Filtro por labels (app, tier)
- Streaming em tempo real
- Histórico de pods anteriores

### Recomendações Futuras
- **Prometheus**: Coleta de métricas
- **Grafana**: Dashboards visuais
- **ELK/Loki**: Agregação de logs
- **Jaeger**: Distributed tracing

## Disaster Recovery

### Backup Strategy
```powershell
# Backup de configuração
kubectl get all -n bankmore -o yaml > backup.yaml

# Backup de dados
kubectl cp <pod>:/app/database/db.db backup-db.db
```

### Restore Strategy
```powershell
# Restore configuração
kubectl apply -f backup.yaml

# Restore dados
kubectl cp backup-db.db <pod>:/app/database/db.db
```

### HA Kafka (Produção)
- 3+ brokers
- Replication factor: 3
- Min in-sync replicas: 2
- Multi-AZ deployment

## Custos Estimados

### Recursos Totais (2 réplicas por serviço)
```
APIs (4 pods):
- CPU: 4 × 200m = 800m (0.8 cores)
- Memory: 4 × 256Mi = 1024Mi (1Gi)

Workers (2 pods):
- CPU: 2 × 200m = 400m (0.4 cores)
- Memory: 2 × 256Mi = 512Mi (0.5Gi)

Infra (3 pods):
- CPU: ~600m estimado
- Memory: ~1Gi estimado

Total Minimum:
- CPU: ~1.8 cores
- Memory: ~2.5Gi
- Storage: ~6Gi
```

### Com Autoscaling (Peak)
```
Max pods: 28 (10+10+8)
CPU: ~5.6 cores
Memory: ~7.2Gi
```

## Otimizações Futuras

### Performance
- [ ] Implementar cache distribuído (Redis Cluster)
- [ ] Connection pooling otimizado
- [ ] Compressão de mensagens Kafka
- [ ] CDN para assets estáticos

### Resiliência
- [ ] Circuit breakers (Polly)
- [ ] Retry policies com exponential backoff
- [ ] Bulkhead isolation
- [ ] Rate limiting

### Observability
- [ ] OpenTelemetry integration
- [ ] Custom metrics (business KPIs)
- [ ] APM (Application Performance Monitoring)
- [ ] Alerting rules

### Infrastructure
- [ ] Multi-region deployment
- [ ] Blue-green deployments
- [ ] Canary releases
- [ ] Feature flags (LaunchDarkly)
