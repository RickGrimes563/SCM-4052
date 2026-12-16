
$ErrorActionPreference = "Stop"

$ProjectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$LogDirectory = Join-Path $ProjectRoot "logs"
$LogFile = Join-Path $LogDirectory "deployment.log"
$ClusterName = "scm-4052"
$Namespace = "scm-4052"

New-Item -ItemType Directory -Force -Path $LogDirectory | Out-Null

Start-Transcript -Path $LogFile -Append

try {
    Set-Location $ProjectRoot

    Write-Host "===== SCM-4052 CI/CD STARTED ====="

    Write-Host "`n[1/7] Reading Git commit..."
    $Commit = git rev-parse HEAD
    if ($LASTEXITCODE -ne 0) { throw "Git command failed." }
    Write-Host "Commit: $Commit"

    Write-Host "`n[2/7] Building .NET solution..."
    dotnet build .\SCM-4052.slnx
    if ($LASTEXITCODE -ne 0) { throw "Dotnet build failed." }

    Write-Host "`n[3/7] Building Docker images..."
    docker compose build
    if ($LASTEXITCODE -ne 0) { throw "Docker build failed." }

    Write-Host "`n[4/7] Loading images into Kind..."
    kind load docker-image scm-4052-servicea:v1 --name $ClusterName
    if ($LASTEXITCODE -ne 0) { throw "ServiceA image loading failed." }

    kind load docker-image scm-4052-serviceb:v1 --name $ClusterName
    if ($LASTEXITCODE -ne 0) { throw "ServiceB image loading failed." }

    Write-Host "`n[5/7] Applying Kubernetes manifests..."
    kubectl apply -f .\k8s.yaml
    if ($LASTEXITCODE -ne 0) { throw "Kubernetes apply failed." }

    Write-Host "`n[6/7] Waiting for deployments..."
    kubectl rollout status deployment/serviceb -n $Namespace --timeout=120s
    if ($LASTEXITCODE -ne 0) { throw "ServiceB rollout failed." }

    kubectl rollout status deployment/servicea -n $Namespace --timeout=120s
    if ($LASTEXITCODE -ne 0) { throw "ServiceA rollout failed." }

    Write-Host "`n[7/7] Checking final pods..."
    kubectl get pods -n $Namespace
    if ($LASTEXITCODE -ne 0) { throw "Pod verification failed." }

    Write-Host "`n===== CI/CD COMPLETED SUCCESSFULLY ====="
}
catch {
    Write-Host "`n===== CI/CD FAILED ====="
    Write-Host $_
    Stop-Transcript
    exit 1
}

Stop-Transcript
