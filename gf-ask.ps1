<#
.SYNOPSIS
  Project GF Dynamic Model Router — picks the optimal verified `agy` model for
  your prompt based on task type + live quota buckets, then runs `agy`.
.EXAMPLE
  .\gf-ask.ps1 "Audit Game-001 C# scripts for mobile GC allocations"
.EXAMPLE
  .\gf-ask.ps1 -Interactive "Design the wave difficulty curve for Game-001"
.EXAMPLE
  .\gf-ask.ps1 -DryRun "Update README.md with build instructions"
#>
param(
  [Parameter(Mandatory = $true, Position = 0)]
  [string]$Prompt,
  [switch]$Interactive,
  [switch]$DryRun
)

$argsList = @("-m", "GameFactory.Supervisor.cli", "run", $Prompt)
if ($Interactive) { $argsList += "--interactive" }
if ($DryRun) { $argsList += "--dry-run" }

Push-Location $PSScriptRoot
try {
  & python @argsList
  exit $LASTEXITCODE
} finally {
  Pop-Location
}
