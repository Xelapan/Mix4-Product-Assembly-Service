$ErrorActionPreference = "Stop"



docker build -t   edwinfbi/mix4:product-assembly-service .
if ($LASTEXITCODE -ne 0) { throw "docker build falló (exit $LASTEXITCODE)." }

docker push edwinfbi/mix4:product-assembly-service
if ($LASTEXITCODE -ne 0) { throw "docker push falló (exit $LASTEXITCODE)." }

Write-Host "Listo: edwinfbi/mix4:product-assembly-service compilada y enviada" -ForegroundColor Green
