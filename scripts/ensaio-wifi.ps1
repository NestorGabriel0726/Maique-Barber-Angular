<#
.SYNOPSIS
  Ensaio real em dois aparelhos (Windows): Angular na Wi-Fi, API/Postgres só no PC.

.DESCRIPTION
  - API permanece em http://127.0.0.1:5080 (não escuta na rede).
  - Angular escuta em 0.0.0.0:4200 e encaminha /api para a API local.
  - Celular e PC usam a mesma URL do Angular (mesma origem); a API não fica exposta.

.NOTES
  Não publica nada, não altera Firebase/GitHub Pages e não grava segredos.
#>

$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $PSScriptRoot
Set-Location $Root

function Get-LanIPv4 {
  Get-NetIPAddress -AddressFamily IPv4 |
    Where-Object {
      $_.IPAddress -notlike '127.*' -and
      $_.PrefixOrigin -ne 'WellKnown' -and
      $_.IPAddress -notlike '169.254.*'
    } |
    Sort-Object -Property InterfaceMetric |
    Select-Object -ExpandProperty IPAddress -First 1
}

Write-Host ''
Write-Host '=== Maique Barber — ensaio Wi-Fi ===' -ForegroundColor Cyan
Write-Host "Pasta: $Root"

# 1) API local (somente loopback)
$apiUp = $false
try {
  $resp = Invoke-WebRequest -Uri 'http://127.0.0.1:5080/api/status' -UseBasicParsing -TimeoutSec 3
  if ($resp.StatusCode -eq 200) { $apiUp = $true }
} catch {
  $apiUp = $false
}

if (-not $apiUp) {
  Write-Host 'API não respondeu em 127.0.0.1:5080. Inicie em outro terminal:' -ForegroundColor Yellow
  Write-Host '  cd api\MaiqueBarber.Api'
  Write-Host '  $env:ASPNETCORE_ENVIRONMENT="Development"'
  Write-Host '  dotnet run --urls http://127.0.0.1:5080'
  Write-Host ''
  Write-Host 'Confirme PostgreSQL local + migrations (README). Depois rode este script de novo.'
  exit 1
}

Write-Host 'API OK em http://127.0.0.1:5080 (loopback).' -ForegroundColor Green

$lan = Get-LanIPv4
if (-not $lan) {
  Write-Host 'Não foi possível obter o IPv4 da Wi-Fi. Use ipconfig e substitua <IP-do-PC>.' -ForegroundColor Yellow
  $lan = '<IP-do-PC>'
}

Write-Host ''
Write-Host 'Contas fictícias (seed Development):'
Write-Host '  Cliente : cliente.demo@maique.barber  /  Demo@123456'
Write-Host '  Barbeiro: maique@barber.com           /  Demo@123456'
Write-Host ''
Write-Host 'No celular (mesma Wi-Fi):' -ForegroundColor Cyan
Write-Host "  http://${lan}:4200/login"
Write-Host 'No PC (barbeiro):'
Write-Host '  http://127.0.0.1:4200/login'
Write-Host ''
Write-Host 'Fluxo: cliente cria reserva no celular → barbeiro vê/altera status no PC → cliente atualiza e confere.'
Write-Host 'A API e o Postgres NÃO devem ser acessados pelo celular (só o Angular).'
Write-Host ''

if (-not (Test-Path (Join-Path $Root 'node_modules'))) {
  Write-Host 'Instalando dependências npm...'
  npm install
}

npm run start:ensaio
