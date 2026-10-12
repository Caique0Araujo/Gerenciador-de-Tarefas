@echo off
rem Atalho para o publicar.ps1 (duplo clique). Repassa os parâmetros, ex.: publicar.cmd -Versao 1.1.0
chcp 65001 > nul
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0publicar.ps1" %*
echo.
pause
