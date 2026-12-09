#Requires -RunAsAdministrator

param(
    [ValidatePattern('^[A-Za-z0-9][A-Za-z0-9._/-]*$')]
    [string]$Branch = 'dev',
    [string]$Repository = 'https://github.com/adityat25/FleetOS.git'
)

$ErrorActionPreference = 'Stop'
$taskName = 'FleetOS IIS Deployment'
$deploymentPath = Join-Path $env:LOCALAPPDATA 'FleetOS\IisDeployment'
$sitePath = Join-Path $env:SystemDrive 'inetpub\FleetOS'
$account = [Security.Principal.WindowsIdentity]::GetCurrent()
$env:GIT_TERMINAL_PROMPT = '0'
$env:GCM_INTERACTIVE = 'never'

if (-not (Test-Path -LiteralPath (Join-Path $sitePath 'FleetOS.API.dll'))) {
    throw "The existing FleetOS IIS publish was not found at $sitePath."
}
if ((Get-Item -LiteralPath $sitePath).Attributes -band [IO.FileAttributes]::ReparsePoint) {
    throw "The IIS deployment directory must be a regular directory at $sitePath."
}

$reference = & git.exe ls-remote --exit-code $Repository "refs/heads/$Branch"
if ($LASTEXITCODE -ne 0 -or $reference -notmatch '^([0-9a-f]{40})\s') {
    throw "Could not read $Branch from the Git remote using the Windows account's Git credentials."
}
$baseline = $Matches[1]

$task = Get-ScheduledTask -TaskName $taskName -ErrorAction SilentlyContinue
if ($task.State -eq 'Running') { throw 'Wait for the current FleetOS deployment before changing its task.' }

New-Item -ItemType Directory -Path $deploymentPath -Force | Out-Null
$scriptPath = Join-Path $deploymentPath 'Invoke-FleetOSIisDeployment.ps1'
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Invoke-FleetOSIisDeployment.ps1') -Destination $scriptPath -Force
$configPath = Join-Path $deploymentPath 'deployment.json'
$oldConfig = if (Test-Path -LiteralPath $configPath) { Get-Content -LiteralPath $configPath -Raw | ConvertFrom-Json }
if (-not $oldConfig -or $oldConfig.Branch -ne $Branch -or $oldConfig.Repository -ne $Repository) {
    @{ Repository = $Repository; Branch = $Branch; Baseline = $baseline } |
        ConvertTo-Json | Set-Content -LiteralPath $configPath -Encoding UTF8
}

# The task runs with the user's standard token. It needs file access only to this IIS site.
& icacls.exe $sitePath /grant "*$($account.User.Value):(OI)(CI)(M)"
if ($LASTEXITCODE -ne 0) { throw 'Could not grant the deployment task access to the IIS site directory.' }

$powerShell = Join-Path $env:windir 'System32\WindowsPowerShell\v1.0\powershell.exe'
$arguments = '-NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy Bypass -File "{0}"' -f $scriptPath
$action = New-ScheduledTaskAction -Execute $powerShell -Argument $arguments -WorkingDirectory $deploymentPath
$timer = New-ScheduledTaskTrigger -Once -At (Get-Date).AddMinutes(1) -RepetitionInterval (New-TimeSpan -Minutes 1)
$logon = New-ScheduledTaskTrigger -AtLogOn -User $account.Name
$principal = New-ScheduledTaskPrincipal -UserId $account.Name -LogonType Interactive -RunLevel Limited
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries `
    -StartWhenAvailable -MultipleInstances IgnoreNew -ExecutionTimeLimit (New-TimeSpan -Hours 1)

Register-ScheduledTask -TaskName $taskName -Action $action -Trigger @($timer, $logon) -Principal $principal `
    -Settings $settings -Description "Build and deploy FleetOS pushes from $Branch to local IIS." -Force | Out-Null
Start-ScheduledTask -TaskName $taskName
Write-Host "Registered $taskName. Deployment logs are in $deploymentPath."
