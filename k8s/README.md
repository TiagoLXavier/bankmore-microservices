# 🚀 BankMore - Kubernetes Deployment

Configurações de orquestração Kubernetes para o sistema BankMore com alta disponibilidade.

## 📋 Pré-requisitos

- Kubernetes cluster (Minikube, Docker Desktop, ou cloud provider)
- kubectl configurado
- Docker images já buildadas localmente

## 🏗️ Arquitetura

### Infraestrutura (1 réplica cada)
- **Redis**: Cache distribuído
- **Zookeeper**: Coordenação do Kafka
- **Kafka**: Message broker

### Microsserviços (2 réplicas cada)
- **Conta Corrente API**: Gerenciamento de contas
- **Transferência API**: Processamento de transferências com Saga Pattern
- **Tarifas Worker**: Processamento assíncrono de tarifas

## 🚀 Deploy Completo

### Opção 1: Deploy tudo de uma vez

```powershell
# 1. Deploy infraestrutura
kubectl apply -f k8s/deploy-all.yaml

# 2. Aguardar infraestrutura ficar pronta (30-60 segundos)
kubectl wait --for=condition=ready pod -l app=kafka -n bankmore --timeout=120s

# 3. Deploy microsserviços
kubectl apply -f k8s/deploy-microservices.yaml
```

### Opção 2: Deploy passo a passo

```powershell
# 1. Criar namespace
kubectl apply -f k8s/infrastructure/namespace.yaml

# 2. Deploy infraestrutura
kubectl apply -f k8s/infrastructure/redis-deployment.yaml
kubectl apply -f k8s/infrastructure/zookeeper-deployment.yaml
kubectl apply -f k8s/infrastructure/kafka-deployment.yaml

# 3. Aguardar infraestrutura
kubectl wait --for=condition=ready pod -l app=redis -n bankmore --timeout=60s
kubectl wait --for=condition=ready pod -l app=zookeeper -n bankmore --timeout=60s
kubectl wait --for=condition=ready pod -l app=kafka -n bankmore --timeout=120s

# 4. Deploy microsserviços
kubectl apply -f k8s/conta-corrente/configmap.yaml
kubectl apply -f k8s/conta-corrente/deployment.yaml

kubectl apply -f k8s/transferencia/configmap.yaml
kubectl apply -f k8s/transferencia/deployment.yaml

kubectl apply -f k8s/tarifas/configmap.yaml
kubectl apply -f k8s/tarifas/deployment.yaml
```

## 🔍 Verificar Status

```powershell
# Ver todos os recursos
kubectl get all -n bankmore

# Ver pods
kubectl get pods -n bankmore

# Ver services
kubectl get services -n bankmore

# Ver deployments com réplicas
kubectl get deployments -n bankmore

# Logs de um pod específico
kubectl logs -f <pod-name> -n bankmore

# Logs de todos os pods de um deployment
kubectl logs -f -l app=conta-corrente-api -n bankmore --all-containers=true
```

## 📊 Réplicas Configuradas

| Serviço | Réplicas | Tipo |
|---------|----------|------|
| Conta Corrente API | 2 | Deployment |
| Transferência API | 2 | Deployment |
| Tarifas Worker | 2 | Deployment |
| Redis | 1 | Deployment |
| Zookeeper | 1 | Deployment |
| Kafka | 1 | Deployment |

## 🔧 Escalar Réplicas

```powershell
# Escalar conta corrente para 3 réplicas
kubectl scale deployment conta-corrente-api -n bankmore --replicas=3

# Escalar transferência para 5 réplicas
kubectl scale deployment transferencia-api -n bankmore --replicas=5

# Escalar tarifas para 3 réplicas
kubectl scale deployment tarifas-worker -n bankmore --replicas=3
```

## 🌐 Acessar Serviços

### Docker Desktop / Minikube

```powershell
# Pegar IP externo dos LoadBalancers
kubectl get services -n bankmore

# Acessar APIs
# Conta Corrente: http://localhost:5000
# Transferência: http://localhost:5001
```

### Minikube específico

```powershell
# Expor serviços
minikube service conta-corrente-api -n bankmore
minikube service transferencia-api -n bankmore
```

## 🔄 Rolling Update

As configurações já incluem estratégia de RollingUpdate:
- **maxSurge: 1** - permite 1 pod extra durante update
- **maxUnavailable: 0** - garante zero downtime

```powershell
# Atualizar imagem
kubectl set image deployment/conta-corrente-api conta-corrente-api=bankmore-microservices-conta-corrente-api:v2 -n bankmore

# Verificar status do rollout
kubectl rollout status deployment/conta-corrente-api -n bankmore

# Rollback se necessário
kubectl rollout undo deployment/conta-corrente-api -n bankmore
```

## 🏥 Health Checks

Todos os microsserviços têm:
- **Liveness Probe**: Verifica se o pod está vivo (restart automático se falhar)
- **Readiness Probe**: Verifica se o pod está pronto para receber tráfego

## 📦 Persistent Volumes

Cada serviço tem seu próprio PVC:
- `conta-corrente-db-pvc` - 500Mi (ReadWriteMany)
- `transferencia-db-pvc` - 500Mi (ReadWriteMany)
- `tarifas-db-pvc` - 500Mi (ReadWriteMany)
- `redis-pvc` - 1Gi
- `zookeeper-data-pvc` - 1Gi
- `kafka-data-pvc` - 2Gi

## 🗑️ Remover Tudo

```powershell
# Remover pods e deployments (preserva volumes)
kubectl delete -f k8s/deploy-microservices.yaml
kubectl delete -f k8s/deploy-all.yaml

# Remover namespace completo (remove TUDO incluindo volumes)
kubectl delete namespace bankmore
```

## 📈 Monitoramento

### Métricas de CPU/Memória

```powershell
# Ver uso de recursos
kubectl top nodes
kubectl top pods -n bankmore
```

### Dashboard Kubernetes

```powershell
# Instalar dashboard (se não tiver)
kubectl apply -f https://raw.githubusercontent.com/kubernetes/dashboard/v2.7.0/aio/deploy/recommended.yaml

# Acessar dashboard
kubectl proxy
# http://localhost:8001/api/v1/namespaces/kubernetes-dashboard/services/https:kubernetes-dashboard:/proxy/
```

## 🔐 ConfigMaps

Todas as configurações são gerenciadas via ConfigMaps:
- `conta-corrente-config`
- `transferencia-config`
- `tarifas-config`

Para alterar configurações:

```powershell
# Editar ConfigMap
kubectl edit configmap conta-corrente-config -n bankmore

# Reiniciar pods para aplicar
kubectl rollout restart deployment conta-corrente-api -n bankmore
```

## 🎯 Recursos por Microsserviço

### Requests (garantido)
- CPU: 200m (0.2 cores)
- Memória: 256Mi

### Limits (máximo)
- CPU: 500m (0.5 cores)
- Memória: 512Mi

## 🚨 Troubleshooting

```powershell
# Ver logs de erro
kubectl logs -l app=conta-corrente-api -n bankmore --tail=100

# Descrever pod com problemas
kubectl describe pod <pod-name> -n bankmore

# Entrar em um pod
kubectl exec -it <pod-name> -n bankmore -- /bin/sh

# Ver eventos do namespace
kubectl get events -n bankmore --sort-by='.lastTimestamp'
```

## 🔄 Teste de Alta Disponibilidade

```powershell
# Deletar um pod e ver outro assumindo
kubectl delete pod <pod-name> -n bankmore

# Verificar que outro pod continua respondendo
kubectl get pods -n bankmore -w
```

## 📚 Estrutura de Arquivos

```
k8s/
├── README.md                          # Este arquivo
├── deploy-all.yaml                    # Deploy infraestrutura completa
├── deploy-microservices.yaml          # Deploy microsserviços com 2 réplicas
├── infrastructure/
│   ├── namespace.yaml
│   ├── redis-deployment.yaml
│   ├── zookeeper-deployment.yaml
│   └── kafka-deployment.yaml
├── conta-corrente/
│   ├── configmap.yaml
│   └── deployment.yaml
├── transferencia/
│   ├── configmap.yaml
│   └── deployment.yaml
└── tarifas/
    ├── configmap.yaml
    └── deployment.yaml
```

## ✅ Checklist de Deploy

- [ ] Kubernetes cluster disponível
- [ ] kubectl configurado
- [ ] Docker images buildadas
- [ ] Deploy infraestrutura aplicado
- [ ] Kafka e Zookeeper prontos
- [ ] Deploy microsserviços aplicado
- [ ] Todas as 2 réplicas de cada serviço rodando
- [ ] Health checks passando
- [ ] Services acessíveis
- [ ] Logs sem erros críticos
