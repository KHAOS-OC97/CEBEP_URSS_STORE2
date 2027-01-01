@echo off
setlocal
title CEBEP - Publicar Release

set "ROOT=%~dp0"
set "VERSION=%~1"

if "%VERSION%"=="" (
    echo.
    echo CEBEP ^| URSS Store - Publicador de Release
    echo.
    set /p VERSION=Informe a versao (ex.: v1.0.1): 
)

if "%VERSION%"=="" (
    echo Nenhuma versao informada.
    pause
    exit /b 1
)

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%ROOT%publicar-release.ps1" -Version "%VERSION%"
if errorlevel 1 (
    echo.
    echo A publicacao terminou com erro. Leia a mensagem acima.
    pause
    exit /b 1
)

echo.
echo Publicacao concluida.
pause
exit /b 0
