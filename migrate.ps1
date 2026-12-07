#requires -Version 3.0

# Script de migration manuelle : Copier les dossiers dans les nouveaux projets

$solutionRoot = "D:\Dot net\print_attestation"
$apiProjectPath = "$solutionRoot"
$coreProjectPath = "$solutionRoot\print_attestation.Core"
$infraProjectPath = "$solutionRoot\print_attestation.Infrastructure"
$workerProjectPath = "$solutionRoot\print_attestation.Worker"

Write-Host "Migration du code vers la nouvelle architecture en couches..." -ForegroundColor Green

# ==============================================
# MIGRATION VERS CORE
# ==============================================
Write-Host "`n[CORE] Migration des DTOs, Enums, Interfaces, Security..." -ForegroundColor Cyan

# Dtos
if (Test-Path "$apiProjectPath\Dtos") {
	Copy-Item -Path "$apiProjectPath\Dtos" -Destination "$coreProjectPath\Dtos" -Recurse -Force
	Write-Host "  ✓ Dtos copiés vers Core"
}

# Enum
if (Test-Path "$apiProjectPath\Enum") {
	Copy-Item -Path "$apiProjectPath\Enum" -Destination "$coreProjectPath\Enum" -Recurse -Force
	Write-Host "  ✓ Enum copiés vers Core"
}

# Interface (ContextDb sera cependant en Infrastructure)
if (Test-Path "$apiProjectPath\Interface") {
	Copy-Item -Path "$apiProjectPath\Interface" -Destination "$coreProjectPath\Interface" -Recurse -Force
	Write-Host "  ✓ Interface copiés vers Core"
}

# Security
if (Test-Path "$apiProjectPath\Security") {
	Copy-Item -Path "$apiProjectPath\Security" -Destination "$coreProjectPath\Security" -Recurse -Force
	Write-Host "  ✓ Security copiés vers Core"
}

# Tools (utilitaires communs)
if (Test-Path "$apiProjectPath\Tools") {
	Copy-Item -Path "$apiProjectPath\Tools" -Destination "$coreProjectPath\Tools" -Recurse -Force
	Write-Host "  ✓ Tools copiés vers Core"
}

# ==============================================
# MIGRATION VERS INFRASTRUCTURE
# ==============================================
Write-Host "`n[INFRASTRUCTURE] Migration des Models, Repositories, Services externes..." -ForegroundColor Cyan

# Model
if (Test-Path "$apiProjectPath\Model") {
	Copy-Item -Path "$apiProjectPath\Model" -Destination "$infraProjectPath\Model" -Recurse -Force
	Write-Host "  ✓ Model copiés vers Infrastructure"
}

# Implementation (Repositories)
if (Test-Path "$apiProjectPath\Implementation") {
	Copy-Item -Path "$apiProjectPath\Implementation" -Destination "$infraProjectPath\Implementation" -Recurse -Force
	Write-Host "  OK Implementation (Repositories) copies vers Infrastructure"
}

# Services externes (ServiceAsaci, ServiceMessagerie, TraceService, OracleService)
$servicesDir = "$infraProjectPath\Services"
if (-not (Test-Path $servicesDir)) {
	New-Item -ItemType Directory -Path $servicesDir -Force | Out-Null
}

Copy-Item -Path "$apiProjectPath\Services\ServiceAsaci.cs" -Destination "$servicesDir\" -Force -ErrorAction SilentlyContinue
Copy-Item -Path "$apiProjectPath\Services\ServiceMessagerie.cs" -Destination "$servicesDir\" -Force -ErrorAction SilentlyContinue
Copy-Item -Path "$apiProjectPath\Services\TraceService.cs" -Destination "$servicesDir\" -Force -ErrorAction SilentlyContinue
Copy-Item -Path "$apiProjectPath\Services\OracleService.cs" -Destination "$servicesDir\" -Force -ErrorAction SilentlyContinue
Write-Host "  ✓ Services externes copiés vers Infrastructure"

# ==============================================
# MIGRATION VERS WORKER
# ==============================================
Write-Host "`n[WORKER] Migration du AttestationWorkerService..." -ForegroundColor Cyan

$workerServicesDir = "$workerProjectPath\Services"
if (-not (Test-Path $workerServicesDir)) {
	New-Item -ItemType Directory -Path $workerServicesDir -Force | Out-Null
}

Copy-Item -Path "$apiProjectPath\Workers\AttestationWorkerService.cs" -Destination "$workerProjectPath\" -Force -ErrorAction SilentlyContinue
Write-Host "  ✓ AttestationWorkerService copié vers Worker"

Write-Host "`n✓ Migration complétée !" -ForegroundColor Green
Write-Host "`nProchaines étapes :"
Write-Host "  1. Mettre à day les namespaces dans les fichiers copiés"
Write-Host "  2. Ajouter les références de projets à l'API"
Write-Host "  3. Tester la compilation"
