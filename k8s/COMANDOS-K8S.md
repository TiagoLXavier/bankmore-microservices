# 🎯 BankMore - Comandos Úteis Kubernetes

## 🚀 Deploy Rápido

```powershell
# Deploy completo com script automatizado
.\deploy-k8s.ps1

# Apenas infraestrutura
.\deploy-k8s.ps1 -OnlyInfra

# Limpar e fazer deploy novo
.\deploy-k8s.ps1 -Clean

# Deploy microsserviços (infra já rodando)
.\deploy-k8s.ps1 -SkipInfra
```

## 📦 Deploy Manual

```powershell
# 1. Infraestrutura
kubectl apply -f k8s/deploy-all.yaml

# 2. Aguardar (30-60 segundos)
kubectl wait --for=condition=ready pod -l app=kafka -n bankmore --timeout=120s

# 3. Microsserviços
kubectl apply -f k8s/deploy-microservices.yaml

# 4. Autoscaling (opcional)
kubectl apply -f k8s/autoscaling.yaml
```

## 🔍 Monitoramento

```powershell
# Ver tudo
kubectl get all -n bankmore

# Ver pods em tempo real
kubectl get pods -n bankmore -w

# Ver réplicas
kubectl get deployments -n bankmore

# Status dos HPA (autoscaling)
kubectl get hpa -n bankmore

# Métricas de recursos
kubectl top nodes
kubectl top pods -n bankmore
```

## 📊 Logs

```powershell
# Logs de todos os pods de um serviço
kubectl logs -f -l app=conta-corrente-api -n bankmore --all-containers=true
kubectl logs -f -l app=transferencia-api -n bankmore --all-containers=true
kubectl logs -f -l app=tarifas-worker -n bankmore --all-containers=true

# Logs de um pod específico
kubectl logs -f pod/<pod-name> -n bankmore

# Últimas 100 linhas
kubectl logs --tail=100 -l app=conta-corrente-api -n bankmore

# Logs anteriores (após crash)
kubectl logs --previous pod/<pod-name> -n bankmore
```

## 🔄 Scaling Manual

```powershell
# Escalar para 3 réplicas
kubectl scale deployment conta-corrente-api -n bankmore --replicas=3
kubectl scale deployment transferencia-api -n bankmore --replicas=5
kubectl scale deployment tarifas-worker -n bankmore --replicas=4

# Ver número atual de réplicas
kubectl get deployments -n bankmore
```

## 🌐 Acesso aos Serviços

```powershell
# Port-forward para acessar localmente
kubectl port-forward -n bankmore service/conta-corrente-api 5000:5000
kubectl port-forward -n bankmore service/transferencia-api 5001:5001

# Abrir em outra janela e acessar:
# http://localhost:5000 - Conta Corrente
# http://localhost:5001 - Transferência
```

## 🔧 Configuração

```powershell
# Editar ConfigMap
kubectl edit configmap conta-corrente-config -n bankmore
kubectl edit configmap transferencia-config -n bankmore
kubectl edit configmap tarifas-config -n bankmore

# Aplicar alterações (reiniciar pods)
kubectl rollout restart deployment conta-corrente-api -n bankmore
kubectl rollout restart deployment transferencia-api -n bankmore
kubectl rollout restart deployment tarifas-worker -n bankmore
```

## 🔄 Rolling Update

```powershell
# Atualizar imagem
kubectl set image deployment/conta-corrente-api `
  conta-corrente-api=bankmore-microservices-conta-corrente-api:v2 `
  -n bankmore

# Verificar status
kubectl rollout status deployment/conta-corrente-api -n bankmore

# Histórico de rollouts
kubectl rollout history deployment/conta-corrente-api -n bankmore

# Rollback para versão anterior
kubectl rollout undo deployment/conta-corrente-api -n bankmore

# Rollback para revisão específica
kubectl rollout undo deployment/conta-corrente-api --to-revision=2 -n bankmore
```

## 🐛 Debug e Troubleshooting

```powershell
# Descrever pod (ver eventos e erros)
kubectl describe pod <pod-name> -n bankmore

# Descrever deployment
kubectl describe deployment conta-corrente-api -n bankmore

# Ver eventos recentes
kubectl get events -n bankmore --sort-by='.lastTimestamp'

# Entrar em um pod
kubectl exec -it <pod-name> -n bankmore -- /bin/sh

# Executar comando em um pod
kubectl exec <pod-name> -n bankmore -- ls -la /app

# Verificar conectividade
kubectl exec <pod-name> -n bankmore -- ping kafka
kubectl exec <pod-name> -n bankmore -- curl http://conta-corrente-api:5000/health
```

## 💾 Persistent Volumes

```powershell
# Ver PVCs
kubectl get pvc -n bankmore

# Descrever PVC
kubectl describe pvc conta-corrente-db-pvc -n bankmore

# Ver uso de disco (dentro do pod)
kubectl exec <pod-name> -n bankmore -- df -h
```

## 🧪 Teste de Alta Disponibilidade

```powershell
# Deletar um pod e ver outro assumindo
kubectl delete pod <pod-name> -n bankmore

# Verificar em tempo real
kubectl get pods -n bankmore -w

# Simular carga (stress test)
kubectl run -it --rm load-generator --image=busybox -n bankmore -- /bin/sh
# Dentro do pod:
while true; do wget -q -O- http://conta-corrente-api:5000/health; done
```

## 📈 Autoscaling

```powershell
# Ver status do HPA
kubectl get hpa -n bankmore

# Detalhes do HPA
kubectl describe hpa conta-corrente-api-hpa -n bankmore

# Simular carga para testar autoscaling
kubectl run -it --rm load-generator --image=williamyeh/hey -n bankmore -- /hey -z 5m -c 50 http://conta-corrente-api:5000/health

# Acompanhar escala automática
kubectl get hpa -n bankmore -w
```

## 🗑️ Limpeza

```powershell
# Remover microsserviços (manter infraestrutura)
kubectl delete -f k8s/deploy-microservices.yaml

# Remover infraestrutura
kubectl delete -f k8s/deploy-all.yaml

# Remover HPA
kubectl delete -f k8s/autoscaling.yaml

# Remover namespace completo (CUIDADO: apaga tudo!)
kubectl delete namespace bankmore

# Remover PVCs específicos
kubectl delete pvc conta-corrente-db-pvc -n bankmore
```

## 🔒 Secrets (para produção)

```powershell
# Criar secret para connection strings sensíveis
kubectl create secret generic db-secrets -n bankmore `
  --from-literal=postgres-password='sua-senha-segura' `
  --from-literal=redis-password='outra-senha'

# Ver secrets
kubectl get secrets -n bankmore

# Usar secret no deployment (exemplo):
# env:
#   - name: DB_PASSWORD
#     valueFrom:
#       secretKeyRef:
#         name: db-secrets
#         key: postgres-password
```

## 📊 Dashboard

```powershell
# Instalar dashboard
kubectl apply -f https://raw.githubusercontent.com/kubernetes/dashboard/v2.7.0/aio/deploy/recommended.yaml

# Criar usuário admin
kubectl create serviceaccount dashboard-admin -n kubernetes-dashboard
kubectl create clusterrolebinding dashboard-admin `
  --clusterrole=cluster-admin `
  --serviceaccount=kubernetes-dashboard:dashboard-admin

# Pegar token
kubectl create token dashboard-admin -n kubernetes-dashboard

# Proxy
kubectl proxy

# Acessar: http://localhost:8001/api/v1/namespaces/kubernetes-dashboard/services/https:kubernetes-dashboard:/proxy/
```

## 🔄 Backup e Restore

```powershell
# Exportar todos os recursos
kubectl get all -n bankmore -o yaml > bankmore-backup.yaml

# Exportar ConfigMaps
kubectl get configmaps -n bankmore -o yaml > configmaps-backup.yaml

# Copiar banco de dados de um pod
kubectl cp bankmore/<pod-name>:/app/database/bankmore-conta-corrente.db ./backup-conta.db

# Restore banco de dados
kubectl cp ./backup-conta.db bankmore/<pod-name>:/app/database/bankmore-conta-corrente.db
```

## 💡 Dicas Úteis

```powershell
# Alias úteis (adicionar ao perfil PowerShell)
Set-Alias k kubectl
function kgp { kubectl get pods -n bankmore }
function kgd { kubectl get deployments -n bankmore }
function kgs { kubectl get services -n bankmore }
function klogs { param($pod) kubectl logs -f $pod -n bankmore }

# Ver contexto atual
kubectl config current-context

# Mudar namespace padrão
kubectl config set-context --current --namespace=bankmore

# Ver configuração completa
kubectl config view
```

## 🎯 Comandos para CI/CD

```powershell
# Build e push de imagens (exemplo com registry)
docker build -t seu-registry.com/bankmore/conta-corrente:v1.0 ./src/ContaCorrente/BankMore.ContaCorrente.API
docker push seu-registry.com/bankmore/conta-corrente:v1.0

# Deploy via kubectl
kubectl set image deployment/conta-corrente-api `
  conta-corrente-api=seu-registry.com/bankmore/conta-corrente:v1.0 `
  -n bankmore

# Aguardar rollout completar (para CI/CD)
kubectl rollout status deployment/conta-corrente-api -n bankmore --timeout=5m
```

## 🔍 Health Checks

```powershell
# Testar health endpoints
kubectl exec <pod-name> -n bankmore -- curl http://localhost:8080/health

# Ver configuração de probes
kubectl get pod <pod-name> -n bankmore -o jsonpath='{.spec.containers[0].livenessProbe}'
kubectl get pod <pod-name> -n bankmore -o jsonpath='{.spec.containers[0].readinessProbe}'
```

## 📱 Minikube Específico

```powershell
# Iniciar minikube com recursos adequados
minikube start --cpus=4 --memory=8192 --disk-size=20g

# Usar Docker do Minikube
minikube docker-env | Invoke-Expression

# Build direto no Minikube
docker build -t bankmore-microservices-conta-corrente-api:latest ./src/ContaCorrente/BankMore.ContaCorrente.API

# Expor serviço
minikube service conta-corrente-api -n bankmore

# Dashboard
minikube dashboard

# Tunnel para LoadBalancers
minikube tunnel
```
