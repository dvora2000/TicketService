# Stop hook: runs the tests when Claude finishes and C# files have uncommitted changes.
# Exit 0 = Claude may stop. Exit 2 = Claude gets the message below and keeps working.

$payload = [Console]::In.ReadToEnd() | ConvertFrom-Json

# Already continuing because of this hook: let Claude stop, to avoid an endless loop.
if ($payload.stop_hook_active) { exit 0 }

Set-Location $env:CLAUDE_PROJECT_DIR

$changed = git status --porcelain --untracked-files=all -- '*.cs' '*.csproj'
if ($LASTEXITCODE -eq 0 -and -not $changed) { exit 0 }

$output = dotnet test 2>&1 | ForEach-Object { "$_" }
if ($LASTEXITCODE -eq 0) { exit 0 }

$tail = ($output | Select-Object -Last 40) -join "`n"
[Console]::Error.WriteLine("dotnet test failed. Fix the cause; do not weaken the tests. If a file is locked, ask the user to stop the running service.`n$tail")
exit 2
