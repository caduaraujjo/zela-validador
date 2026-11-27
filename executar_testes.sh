#!/usr/bin/env bash
# Builda o validador uma vez e executa contra todos os arquivos em exemplos/,
# imprimindo o nome do arquivo, o exit code e a mensagem produzida.
set -euo pipefail
cd "$(dirname "$0")"

dotnet build -c Release src/ZelaValidador/ZelaValidador.csproj >/dev/null

DLL="src/ZelaValidador/bin/Release/net10.0/ZelaValidador.dll"

for arquivo in exemplos/*.zela; do
  echo "== $arquivo =="
  set +e
  saida=$(dotnet "$DLL" "$arquivo")
  codigo=$?
  set -e
  echo "$saida"
  echo "codigo de saida: $codigo"
  echo
done
