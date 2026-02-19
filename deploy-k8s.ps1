# ============================================
# BankMore - Script de Deploy Kubernetes
# ============================================
# Deploy automatizado com verificações
# ============================================

param(
    [switch]$SkipInfra,
    [switch]$OnlyInfra,
    [switch]$Clean
)

$ErrorActionPreference = "Stop"

function Write-Step {
    param($Message)
    Write-Host "`n$Message" -ForegroundColor Cyan
    Write-Host ("=" * 60) -ForegroundColor Cyan
}

function Write-Success {
    param($Message)
    Write-Host "✅ $Message" -ForegroundColor Green
}

function Write-Warning {
    param($Message)  
    Write-Host "⚠️  $Message" -ForegroundColor Yellow
}

function Write-Error-Custom {
    param($Message)
    Write-Host "❌ $Message" -ForegroundColor Red
}

function Wait-ForPods {
    param(
        [string]$Label,
        [int]$Timeout = 120,
        [string]$Namespace = "bankmore"
    )
    
    Write-Host "Aguardando pods com label $Label..." -ForegroundColor Yellow
    kubectl wait --for=condition=ready pod -l $Label -n $Namespace --timeout="${Timeout}s" 2>$null
    
    if ($LASTEXITCODE -eq 0) {
        Write-Success "Pods $Label prontos"
        return $true
    } else {
        Write-Warning "Timeout aguardando pods $Label - continuando..."
        return $false
    }
}

# ============================================
# LIMPEZA
# ============================================
if ($Clean) {
    Write-Step "🗑️  Removendo deployment existente"
    
    kubectl delete namespace bankmore 2>$null
    
    if ($LASTEXITCODE -eq 0) {
        Write-Success "Namespace removido"
    }
    
    Write-Host "`nAguardando 10 segundos para recursos serem liberados..." -ForegroundColor Yellow
    Start-Sleep -Seconds 10
    
    if ($OnlyInfra) {
        exit 0
    }
}

# ============================================
# PRÉ-REQUISITOS
# ============================================
Write-Step "🔍 Verificando pré-requisitos"

# Verificar kubectl
try {
    kubectl version --client --short 2>$null | Out-Null
    Write-Success "kubectl instalado"
} catch {
    Write-Error-Custom "kubectl não encontrado. Instale o kubectl primeiro."
    exit 1
}

# Verificar cluster
try {
    kubectl cluster-info 2>$null | Out-Null
    Write-Success "Kubernetes cluster acessível"
} catch {
    Write-Error-Custom "Não foi possível conectar ao cluster Kubernetes"
    exit 1
}

# Verificar imagens Docker (apenas aviso)
$images = @(
    "bankmore-microservices-conta-corrente-api:latest",
    "bankmore-microservices-transferencia-api:latest",
    "bankmore-microservices-tarifas-worker:latest"
)

foreach ($image in $images) {
    docker images $image --format "{{.Repository}}:{{.Tag}}" 2>$null | Out-Null
    if ($LASTEXITCODE -eq 0) {
        Write-Success "Imagem encontrada: $image"
    } else {
        Write-Warning "Imagem não encontrada: $image - Execute 'docker compose build' primeiro"
    }
}

# ============================================
# DEPLOY INFRAESTRUTURA
# ============================================
if (-not $SkipInfra) {
    Write-Step "🏗️  Deploy da Infraestrutura (Redis, Zookeeper, Kafka)"
    
    kubectl apply -f k8s/deploy-all.yaml
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error-Custom "Falha ao aplicar infraestrutura"
        exit 1
    }
    
    Write-Success "Manifestos de infraestrutura aplicados"
    
    # Aguardar Redis
    Write-Host "`nAguardando Redis ficar pronto..." -ForegroundColor Yellow
    Wait-ForPods -Label "app=redis" -Timeout 60
    
    # Aguardar Zookeeper
    Write-Host "`nAguardando Zookeeper ficar pronto..." -ForegroundColor Yellow
    Wait-ForPods -Label "app=zookeeper" -Timeout 60
    
    # Aguardar Kafka (mais tempo)
    Write-Host "`nAguardando Kafka ficar pronto..." -ForegroundColor Yellow
    Start-Sleep -Seconds 10  # Dar tempo para Kafka conectar no Zookeeper
    Wait-ForPods -Label "app=kafka" -Timeout 120
    
    Write-Success "Infraestrutura deployada e pronta"
}

if ($OnlyInfra) {
    Write-Success "`nDeploy de infraestrutura concluído!"
    kubectl get all -n bankmore
    exit 0
}

# ============================================
# DEPLOY MICROSSERVIÇOS
# ============================================
Write-Step "🚀 Deploy dos Microsserviços (2 réplicas cada)"

kubectl apply -f k8s/deploy-microservices.yaml

if ($LASTEXITCODE -ne 0) {
    Write-Error-Custom "Falha ao aplicar microsserviços"
    exit 1
}

Write-Success "Manifestos de microsserviços aplicados"

# Aguardar pods dos microsserviços
Write-Host "`nAguardando microsserviços ficarem prontos (pode levar 1-2 minutos)..." -ForegroundColor Yellow

Start-Sleep -Seconds 15  # Dar tempo para pods iniciarem

# Verificar cada microsserviço
$services = @(
    @{ Name = "Conta Corrente"; Label = "app=conta-corrente-api" },
    @{ Name = "Transferência"; Label = "app=transferencia-api" },
    @{ Name = "Tarifas"; Label = "app=tarifas-worker" }
)

foreach ($service in $services) {
    Write-Host "`nVerificando $($service.Name)..." -ForegroundColor Yellow
    Wait-ForPods -Label $service.Label -Timeout 120
}

# ============================================
# VERIFICAÇÃO FINAL
# ============================================
Write-Step "📊 Status Final do Deploy"

Write-Host "`nPods:" -ForegroundColor Cyan
kubectl get pods -n bankmore

Write-Host "`nServices:" -ForegroundColor Cyan
kubectl get services -n bankmore

Write-Host "`nDeployments:" -ForegroundColor Cyan
kubectl get deployments -n bankmore

Write-Host "`nPersistent Volume Claims:" -ForegroundColor Cyan
kubectl get pvc -n bankmore

# ============================================
# INFORMAÇÕES DE ACESSO
# ============================================
Write-Step "🌐 Informações de Acesso"

Write-Host @"

Para acessar os serviços:

1. Conta Corrente API:
   kubectl port-forward -n bankmore service/conta-corrente-api 5000:5000
   URL: http://localhost:5000

2. Transferência API:
   kubectl port-forward -n bankmore service/transferencia-api 5001:5001
   URL: http://localhost:5001

3. Ver logs:
   kubectl logs -f -l app=conta-corrente-api -n bankmore --all-containers=true
   kubectl logs -f -l app=transferencia-api -n bankmore --all-containers=true
   kubectl logs -f -l app=tarifas-worker -n bankmore --all-containers=true

4. Escalar réplicas:
   kubectl scale deployment conta-corrente-api -n bankmore --replicas=3

5. Ver todos os recursos:
   kubectl get all -n bankmore

"@ -ForegroundColor Yellow

Write-Success "`n🎉 Deploy concluído com sucesso!"

# Contar réplicas
$replicas = kubectl get deployments -n bankmore -o jsonpath='{range .items[*]}{.metadata.name}{"="}{.status.replicas}{"\n"}{end}' 2>$null

Write-Host "`nRéplicas ativas:" -ForegroundColor Cyan
$replicas
