# Builda o validador uma vez e executa contra todos os arquivos em exemplos/,
# imprimindo o nome do arquivo, o exit code e a mensagem produzida.
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

dotnet build -c Release src/ZelaValidador/ZelaValidador.csproj | Out-Null

$dll = Join-Path $PSScriptRoot "src/ZelaValidador/bin/Release/net10.0/ZelaValidador.dll"

Get-ChildItem -Path "exemplos" -Filter "*.zela" | Sort-Object Name | ForEach-Object {
    Write-Host "== $($_.FullName) =="
    $saida = & dotnet $dll $_.FullName
    $codigo = $LASTEXITCODE
    Write-Host $saida
    Write-Host "codigo de saida: $codigo"
    Write-Host ""
}
