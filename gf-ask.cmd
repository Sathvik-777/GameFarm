@echo off
REM Project GF Dynamic Model Router (works in CMD and PowerShell without ExecutionPolicy changes)
REM Usage:
REM   .\gf-ask "Audit Game-001 scripts for Unity GC allocations"
REM   .\gf-ask "Design wave progression for Game-001" --interactive
REM   .\gf-ask "Update README.md" --dry-run
pushd "%~dp0"
python -m GameFactory.Supervisor.cli run %*
set EXITCODE=%ERRORLEVEL%
popd
exit /b %EXITCODE%
