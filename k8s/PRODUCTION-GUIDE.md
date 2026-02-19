# 🎯 BankMore - Guia de Produção Kubernetes

## ✅ Checklist Pré-Deploy em Produção

### Infraestrutura
- [ ] Cluster Kubernetes provisionado (AKS, EKS, GKE ou on-premise)
- [ ] Nodes com recursos adequados (CPU, RAM, Disk)
- [ ] Storage Class configurado para PVCs
- [ ] Load Balancer configurado (cloud ou Ingress Controller)
- [ ] DNS configurado para domínios
- [ ] Certificados SSL/TLS obtidos (Let's Encrypt ou similar)

### Segurança
- [ ] RBAC habilitado e configurado
- [ ] Network Policies implementadas
- [ ] Secrets criados (não usar ConfigMaps para dados sensíveis)
- [ ] Service Accounts específicos por microsserviço
- [ ] Pod Security Policies/Standards aplicadas
- [ ] Image scanning habilitado
- [ ] Registry privado configurado

### Alta Disponibilidade
- [ ] Mínimo 3 nodes no cluster (para HA)
- [ ] 2+ réplicas por microsserviço
- [ ] Anti-affinity configurado (pods em nodes diferentes)
- [ ] Resource requests/limits definidos
- [ ] Health checks (liveness + readiness) configurados
- [ ] PodDisruptionBudget criado

### Monitoramento
- [ ] Prometheus instalado
- [ ] Grafana configurado com dashboards
- [ ] Alertas configurados (PagerDuty, Slack, etc.)
- [ ] Log aggregation (ELK, Loki, CloudWatch)
- [ ] Distributed tracing (Jaeger, Zipkin)
- [ ] APM configurado (New Relic, DataDog)

### Backup & DR
- [ ] Backup automático de PVCs
- [ ] Backup de configurações (etcd)
- [ ] Plano de disaster recovery documentado
- [ ] RTO/RPO definidos
- [ ] Testes de restore realizados

### Performance
- [ ] HPA configurado e testado
- [ ] VPA considerado (Vertical Pod Autoscaler)
- [ ] Cluster Autoscaler habilitado
- [ ] Resource quotas por namespace
- [ ] Rate limiting implementado

## 🔐 Segurança em Produção

### 1. Substituir ConfigMaps por Secrets

#### Criar Secrets
```powershell
# Database secrets
kubectl create secret generic db-secrets -n bankmore `
  --from-literal=conta-corrente-conn="Data Source=/app/database/bankmore-conta-corrente.db" `
  --from-literal=transferencia-conn="Data Source=/app/database/bankmore-transferencia.db" `
  --from-literal=tarifas-conn="Data Source=/app/database/bankmore-tarifas.db"

# Redis secret
kubectl create secret generic redis-secret -n bankmore `
  --from-literal=password="seu-password-redis-seguro"

# Kafka SASL/SSL (se usar autenticação)
kubectl create secret generic kafka-secret -n bankmore `
  --from-literal=username="bankmore-user" `
  --from-literal=password="senha-kafka-segura"
```

#### Usar Secrets no Deployment
```yaml
env:
- name: ConnectionStrings__DefaultConnection
  valueFrom:
    secretKeyRef:
      name: db-secrets
      key: conta-corrente-conn
- name: Redis__Password
  valueFrom:
    secretKeyRef:
      name: redis-secret
      key: password
```

### 2. Network Policies

```yaml
# k8s/network-policies.yaml
apiVersion: networking.k8s.io/v1
kind: NetworkPolicy
metadata:
  name: bankmore-network-policy
  namespace: bankmore
spec:
  podSelector: {}
  policyTypes:
  - Ingress
  - Egress
  
  ingress:
  # Permitir tráfego do LoadBalancer
  - from:
    - namespaceSelector:
        matchLabels:
          name: ingress-nginx
    ports:
    - protocol: TCP
      port: 8080
  
  # Permitir comunicação interna no namespace
  - from:
    - podSelector: {}
    ports:
    - protocol: TCP
      port: 5000
    - protocol: TCP
      port: 5001
  
  egress:
  # Permitir DNS
  - to:
    - namespaceSelector:
        matchLabels:
          name: kube-system
    ports:
    - protocol: UDP
      port: 53
  
  # Permitir comunicação com Kafka/Redis/Zookeeper
  - to:
    - podSelector:
        matchLabels:
          tier: messaging
    - podSelector:
        matchLabels:
          tier: cache
  
  # Permitir HTTPS externo (para APIs externas se necessário)
  - to:
    - namespaceSelector: {}
    ports:
    - protocol: TCP
      port: 443
```

### 3. Pod Security Standards

```yaml
# k8s/pod-security.yaml
apiVersion: v1
kind: Namespace
metadata:
  name: bankmore
  labels:
    pod-security.kubernetes.io/enforce: baseline
    pod-security.kubernetes.io/audit: restricted
    pod-security.kubernetes.io/warn: restricted
```

### 4. RBAC - Service Accounts

```yaml
# k8s/rbac.yaml
---
apiVersion: v1
kind: ServiceAccount
metadata:
  name: conta-corrente-sa
  namespace: bankmore
---
apiVersion: rbac.authorization.k8s.io/v1
kind: Role
metadata:
  name: conta-corrente-role
  namespace: bankmore
rules:
- apiGroups: [""]
  resources: ["configmaps", "secrets"]
  verbs: ["get", "list"]
---
apiVersion: rbac.authorization.k8s.io/v1
kind: RoleBinding
metadata:
  name: conta-corrente-binding
  namespace: bankmore
subjects:
- kind: ServiceAccount
  name: conta-corrente-sa
  namespace: bankmore
roleRef:
  kind: Role
  name: conta-corrente-role
  apiGroup: rbac.authorization.k8s.io
```

## 🔄 Alta Disponibilidade Avançada

### 1. Anti-Affinity (Distribuir pods em nodes diferentes)

```yaml
spec:
  affinity:
    podAntiAffinity:
      preferredDuringSchedulingIgnoredDuringExecution:
      - weight: 100
        podAffinityTerm:
          labelSelector:
            matchExpressions:
            - key: app
              operator: In
              values:
              - conta-corrente-api
          topologyKey: kubernetes.io/hostname
```

### 2. PodDisruptionBudget

```yaml
# k8s/pdb.yaml
---
apiVersion: policy/v1
kind: PodDisruptionBudget
metadata:
  name: conta-corrente-pdb
  namespace: bankmore
spec:
  minAvailable: 1
  selector:
    matchLabels:
      app: conta-corrente-api
---
apiVersion: policy/v1
kind: PodDisruptionBudget
metadata:
  name: transferencia-pdb
  namespace: bankmore
spec:
  minAvailable: 1
  selector:
    matchLabels:
      app: transferencia-api
---
apiVersion: policy/v1
kind: PodDisruptionBudget
metadata:
  name: tarifas-pdb
  namespace: bankmore
spec:
  minAvailable: 1
  selector:
    matchLabels:
      app: tarifas-worker
```

### 3. Resource Quotas

```yaml
# k8s/resource-quota.yaml
apiVersion: v1
kind: ResourceQuota
metadata:
  name: bankmore-quota
  namespace: bankmore
spec:
  hard:
    requests.cpu: "10"
    requests.memory: 20Gi
    limits.cpu: "20"
    limits.memory: 40Gi
    persistentvolumeclaims: "10"
    services.loadbalancers: "3"
```

## 📊 Monitoramento Completo

### 1. Prometheus + Grafana

```powershell
# Instalar Prometheus Operator
helm repo add prometheus-community https://prometheus-community.github.io/helm-charts
helm repo update
helm install prometheus prometheus-community/kube-prometheus-stack `
  --namespace monitoring --create-namespace

# Verificar
kubectl get pods -n monitoring
```

### 2. ServiceMonitor para Microsserviços

```yaml
# k8s/monitoring/service-monitor.yaml
apiVersion: monitoring.coreos.com/v1
kind: ServiceMonitor
metadata:
  name: bankmore-apis
  namespace: bankmore
spec:
  selector:
    matchLabels:
      tier: backend
  endpoints:
  - port: http
    path: /metrics
    interval: 30s
```

### 3. Alertas

```yaml
# k8s/monitoring/alerts.yaml
apiVersion: monitoring.coreos.com/v1
kind: PrometheusRule
metadata:
  name: bankmore-alerts
  namespace: bankmore
spec:
  groups:
  - name: bankmore
    interval: 30s
    rules:
    - alert: HighPodCPU
      expr: rate(container_cpu_usage_seconds_total{namespace="bankmore"}[5m]) > 0.8
      for: 5m
      labels:
        severity: warning
      annotations:
        summary: "Pod {{ $labels.pod }} high CPU usage"
        description: "CPU usage above 80% for 5 minutes"
    
    - alert: PodCrashLooping
      expr: rate(kube_pod_container_status_restarts_total{namespace="bankmore"}[15m]) > 0
      for: 5m
      labels:
        severity: critical
      annotations:
        summary: "Pod {{ $labels.pod }} is crash looping"
        description: "Pod has restarted {{ $value }} times in the last 15 minutes"
    
    - alert: PodNotReady
      expr: kube_pod_status_ready{namespace="bankmore",condition="false"} == 1
      for: 3m
      labels:
        severity: warning
      annotations:
        summary: "Pod {{ $labels.pod }} not ready"
        description: "Pod has been in not ready state for 3 minutes"
```

## 🚀 Ingress NGINX com SSL

### 1. Instalar Ingress Controller

```powershell
helm repo add ingress-nginx https://kubernetes.github.io/ingress-nginx
helm install ingress-nginx ingress-nginx/ingress-nginx `
  --namespace ingress-nginx --create-namespace
```

### 2. Cert-Manager para SSL

```powershell
# Instalar cert-manager
kubectl apply -f https://github.com/cert-manager/cert-manager/releases/download/v1.13.0/cert-manager.yaml

# Criar ClusterIssuer para Let's Encrypt
kubectl apply -f - <<EOF
apiVersion: cert-manager.io/v1
kind: ClusterIssuer
metadata:
  name: letsencrypt-prod
spec:
  acme:
    server: https://acme-v02.api.letsencrypt.org/directory
    email: seu-email@empresa.com
    privateKeySecretRef:
      name: letsencrypt-prod
    solvers:
    - http01:
        ingress:
          class: nginx
EOF
```

### 3. Ingress com SSL

```yaml
# k8s/ingress.yaml
apiVersion: networking.k8s.io/v1
kind: Ingress
metadata:
  name: bankmore-ingress
  namespace: bankmore
  annotations:
    cert-manager.io/cluster-issuer: letsencrypt-prod
    nginx.ingress.kubernetes.io/ssl-redirect: "true"
    nginx.ingress.kubernetes.io/force-ssl-redirect: "true"
    nginx.ingress.kubernetes.io/rate-limit: "100"
spec:
  ingressClassName: nginx
  tls:
  - hosts:
    - api.bankmore.com
    - conta-corrente.bankmore.com
    - transferencia.bankmore.com
    secretName: bankmore-tls
  rules:
  - host: conta-corrente.bankmore.com
    http:
      paths:
      - path: /
        pathType: Prefix
        backend:
          service:
            name: conta-corrente-api
            port:
              number: 5000
  - host: transferencia.bankmore.com
    http:
      paths:
      - path: /
        pathType: Prefix
        backend:
          service:
            name: transferencia-api
            port:
              number: 5001
```

## 💾 Backup Automático

### 1. Velero para Backup de Cluster

```powershell
# Instalar Velero (exemplo com AWS S3)
velero install `
  --provider aws `
  --plugins velero/velero-plugin-for-aws:v1.8.0 `
  --bucket bankmore-backups `
  --backup-location-config region=us-east-1 `
  --snapshot-location-config region=us-east-1 `
  --secret-file ./credentials-velero

# Backup diário
velero schedule create bankmore-daily `
  --schedule="0 2 * * *" `
  --include-namespaces bankmore `
  --ttl 720h0m0s
```

### 2. Backup de Bancos de Dados (CronJob)

```yaml
# k8s/backup-cronjob.yaml
apiVersion: batch/v1
kind: CronJob
metadata:
  name: database-backup
  namespace: bankmore
spec:
  schedule: "0 3 * * *"  # 3 AM diariamente
  jobTemplate:
    spec:
      template:
        spec:
          containers:
          - name: backup
            image: busybox
            command:
            - /bin/sh
            - -c
            - |
              DATE=$(date +%Y%m%d_%H%M%S)
              cp /app/database/*.db /backup/backup_$DATE.db
            volumeMounts:
            - name: db-volume
              mountPath: /app/database
            - name: backup-volume
              mountPath: /backup
          restartPolicy: OnFailure
          volumes:
          - name: db-volume
            persistentVolumeClaim:
              claimName: conta-corrente-db-pvc
          - name: backup-volume
            persistentVolumeClaim:
              claimName: backup-pvc
```

## 🔍 Observabilidade Avançada

### 1. OpenTelemetry

```csharp
// Program.cs - Adicionar OpenTelemetry
builder.Services.AddOpenTelemetry()
    .WithTracing(tracerProviderBuilder =>
        tracerProviderBuilder
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddSqlClientInstrumentation()
            .AddOtlpExporter(options =>
            {
                options.Endpoint = new Uri("http://otel-collector:4317");
            }))
    .WithMetrics(meterProviderBuilder =>
        meterProviderBuilder
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddOtlpExporter(options =>
            {
                options.Endpoint = new Uri("http://otel-collector:4317");
            }));
```

### 2. Jaeger para Distributed Tracing

```powershell
# Instalar Jaeger
kubectl apply -f https://raw.githubusercontent.com/jaegertracing/jaeger-operator/main/deploy/crds/jaegertracing.io_jaegers_crd.yaml
kubectl apply -f https://raw.githubusercontent.com/jaegertracing/jaeger-operator/main/deploy/operator.yaml

# Deploy Jaeger instance
kubectl apply -f - <<EOF
apiVersion: jaegertracing.io/v1
kind: Jaeger
metadata:
  name: bankmore-jaeger
  namespace: bankmore
spec:
  strategy: production
  storage:
    type: elasticsearch
EOF
```

## 🌐 Multi-Region / Multi-Cluster

### 1. Configuração para Múltiplos Clusters

```yaml
# k8s/multi-cluster/federation.yaml
apiVersion: types.kubefed.io/v1beta1
kind: FederatedDeployment
metadata:
  name: conta-corrente-api-federated
  namespace: bankmore
spec:
  placement:
    clusters:
    - name: us-east-1
    - name: us-west-2
    - name: eu-west-1
  template:
    # Deployment spec aqui
```

### 2. Global Load Balancer

- AWS Route53 com health checks
- GCP Global Load Balancer
- Azure Traffic Manager
- Cloudflare Load Balancing

## 📈 Performance Tuning

### 1. Vertical Pod Autoscaler

```yaml
# k8s/vpa.yaml
apiVersion: autoscaling.k8s.io/v1
kind: VerticalPodAutoscaler
metadata:
  name: conta-corrente-vpa
  namespace: bankmore
spec:
  targetRef:
    apiVersion: apps/v1
    kind: Deployment
    name: conta-corrente-api
  updatePolicy:
    updateMode: "Auto"
```

### 2. Kafka de Alta Performance

```yaml
# k8s/kafka-ha.yaml
# 3 brokers, replication factor 3
apiVersion: kafka.strimzi.io/v1beta2
kind: Kafka
metadata:
  name: bankmore-kafka-cluster
  namespace: bankmore
spec:
  kafka:
    version: 3.5.0
    replicas: 3
    listeners:
      - name: plain
        port: 9092
        type: internal
        tls: false
      - name: tls
        port: 9093
        type: internal
        tls: true
    config:
      offsets.topic.replication.factor: 3
      transaction.state.log.replication.factor: 3
      transaction.state.log.min.isr: 2
      default.replication.factor: 3
      min.insync.replicas: 2
    storage:
      type: persistent-claim
      size: 100Gi
  zookeeper:
    replicas: 3
    storage:
      type: persistent-claim
      size: 10Gi
```

## 🎯 Estratégias de Deploy Avançadas

### 1. Blue-Green Deployment

```yaml
# Service aponta para "green" inicialmente
apiVersion: v1
kind: Service
metadata:
  name: conta-corrente-api
  namespace: bankmore
spec:
  selector:
    app: conta-corrente-api
    version: green
  ports:
  - port: 5000
    targetPort: 8080

# Quando deploy novo estiver pronto, trocar para "blue"
# kubectl patch service conta-corrente-api -n bankmore -p '{"spec":{"selector":{"version":"blue"}}}'
```

### 2. Canary Deployment

```yaml
# 90% tráfego para stable, 10% para canary
apiVersion: networking.istio.io/v1beta1
kind: VirtualService
metadata:
  name: conta-corrente
  namespace: bankmore
spec:
  hosts:
  - conta-corrente-api
  http:
  - match:
    - headers:
        canary:
          exact: "true"
    route:
    - destination:
        host: conta-corrente-api
        subset: canary
  - route:
    - destination:
        host: conta-corrente-api
        subset: stable
      weight: 90
    - destination:
        host: conta-corrente-api
        subset: canary
      weight: 10
```

## 📋 Runbook Produção

### Problemas Comuns

#### 1. Pod em CrashLoopBackOff
```powershell
# Verificar logs
kubectl logs <pod-name> -n bankmore --previous

# Descrever pod para ver eventos
kubectl describe pod <pod-name> -n bankmore

# Verificar configuração
kubectl get pod <pod-name> -n bankmore -o yaml
```

#### 2. Alta latência
```powershell
# Verificar CPU/Memory
kubectl top pods -n bankmore

# Verificar HPA
kubectl get hpa -n bankmore

# Escalar manualmente se necessário
kubectl scale deployment conta-corrente-api --replicas=5 -n bankmore
```

#### 3. Pod não consegue conectar em serviços
```powershell
# Entrar no pod
kubectl exec -it <pod-name> -n bankmore -- /bin/sh

# Testar DNS
nslookup kafka
nslookup redis

# Testar conectividade
ping kafka
curl http://conta-corrente-api:5000/health
```

## 🎉 Conclusão

Este guia cobre os principais aspectos para levar o BankMore para produção com **Alta Disponibilidade**, **Segurança** e **Observabilidade**.

### Próximos Passos
1. ✅ Implementar secrets ao invés de ConfigMaps
2. ✅ Configurar Ingress com SSL
3. ✅ Instalar Prometheus + Grafana
4. ✅ Configurar backups automáticos
5. ✅ Implementar Network Policies
6. ✅ Configurar alertas
7. ✅ Realizar testes de carga
8. ✅ Documentar runbooks
9. ✅ Treinar equipe de operações
10. ✅ Deploy em produção! 🚀
