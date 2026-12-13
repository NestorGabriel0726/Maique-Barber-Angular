#!/usr/bin/env bash
# Ensaio real em dois aparelhos (Linux/macOS): Angular na LAN, API/Postgres só em loopback.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"

echo ""
echo "=== Maique Barber — ensaio Wi-Fi ==="
echo "Pasta: $ROOT"

if ! curl -fsS "http://127.0.0.1:5080/api/status" >/dev/null 2>&1; then
  echo "API não respondeu em 127.0.0.1:5080. Em outro terminal:"
  echo "  cd api/MaiqueBarber.Api"
  echo "  ASPNETCORE_ENVIRONMENT=Development dotnet run --urls http://127.0.0.1:5080"
  echo "Confirme PostgreSQL local + migrations (README)."
  exit 1
fi

echo "API OK em http://127.0.0.1:5080 (loopback)."

LAN="$(hostname -I 2>/dev/null | awk '{print $1}')"
LAN="${LAN:-<IP-do-PC>}"

echo ""
echo "Contas fictícias (seed Development):"
echo "  Cliente : cliente.demo@maique.barber  /  Demo@123456"
echo "  Barbeiro: maique@barber.com           /  Demo@123456"
echo ""
echo "No celular (mesma Wi-Fi): http://${LAN}:4200/login"
echo "No PC (barbeiro):         http://127.0.0.1:4200/login"
echo ""
echo "Fluxo: cliente cria reserva → barbeiro altera status → cliente atualiza e confere."
echo "A API e o Postgres NÃO ficam expostos na rede."
echo ""

if [[ ! -d node_modules ]]; then
  npm install
fi

exec npm run start:ensaio
