$ErrorActionPreference = 'Stop'
$deploymentPath = $PSScriptRoot
$sitePath = Join-Path $env:SystemDrive 'inetpub\FleetOS'
$backupPath = Join-Path $deploymentPath 'previous-release'
$buildPath = Join-Path $deploymentPath 'build'
$cachePath = Join-Path $deploymentPath 'repository.git'
$journalPath = Join-Path $deploymentPath 'deployment-in-progress'
$successPath = Join-Path $deploymentPath 'deployed-commit.txt'
$failurePath = Join-Path $deploymentPath 'failed-commit.txt'
$statusPath = Join-Path $deploymentPath 'status.txt'
$logPath = Join-Path $deploymentPath 'deployment.log'
$offlinePath = Join-Path $sitePath 'app_offline.htm'
$url = 'https://localhost:8443'
$env:GIT_TERMINAL_PROMPT = '0'
$env:GCM_INTERACTIVE = 'never'
$env:FLEETOS_TEST_SQL_SERVER = 'localhost'
$env:CI = 'true'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

function Write-Status([string]$Message) {
    $entry = "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') $Message"
    Set-Content -LiteralPath $statusPath -Value $entry -Encoding UTF8
    Add-Content -LiteralPath $logPath -Value $entry -Encoding UTF8
    Write-Host $entry
}

function Invoke-Native([string]$Executable, [string[]]$Arguments, [int]$MaxExitCode = 0) {
    $ErrorActionPreference = 'Continue'
    & $Executable @Arguments 2>&1 | ForEach-Object { Add-Content -LiteralPath $logPath -Value "$_" -Encoding UTF8 }
    if ($LASTEXITCODE -gt $MaxExitCode -or $LASTEXITCODE -lt 0) {
        throw "$Executable exited with code $LASTEXITCODE. See $logPath."
    }
}

function Assert-Directory([string]$Path) {
    if ((Test-Path -LiteralPath $Path) -and
        ((Get-Item -LiteralPath $Path -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Expected a regular directory at $Path."
    }
}

function Copy-Release([string]$Source, [string]$Destination) {
    # Only the dedicated IIS root and its private rollback directory are mirror destinations.
    if ([IO.Path]::GetFullPath($Destination) -notin @($sitePath, $backupPath)) {
        throw "Unexpected release destination $Destination."
    }
    Assert-Directory $Source
    Assert-Directory $Destination
    if (-not (Test-Path -LiteralPath (Join-Path $Source 'wwwroot\index.html'))) {
        throw "The release at $Source is missing the Angular entry point."
    }
    Invoke-Native 'robocopy.exe' @($Source, $Destination, '/E', '/PURGE', '/XJ', '/R:12', '/W:2', '/NP',
        '/XF', 'app_offline.htm', 'appsettings.Production.json', 'appsettings.Local.json',
        '/XD', 'uploads', 'logs') -MaxExitCode 7
}

function Test-Site {
    $deadline = (Get-Date).AddSeconds(45)
    do {
        try {
            $page = Invoke-WebRequest -Uri "$url/" -UseBasicParsing -TimeoutSec 8
            $asset = [regex]::Match($page.Content, 'src="(main-[^"]+\.js)"').Groups[1].Value
            $csrf = Invoke-RestMethod -Uri "$url/api/auth/csrf" -UseBasicParsing -TimeoutSec 8
            if ($page.Content -notmatch '<app-root' -or -not $asset -or -not $csrf.token) {
                throw 'The Angular page or authentication API did not respond as expected.'
            }
            $null = Invoke-WebRequest -Uri "$url/$asset" -UseBasicParsing -TimeoutSec 8
            return
        } catch {
            if ((Get-Date) -ge $deadline) { throw }
            Start-Sleep -Seconds 2
        }
    } while ($true)
}

function Restore-PreviousRelease {
    if (-not (Test-Path -LiteralPath (Join-Path $backupPath 'FleetOS.API.dll'))) {
        throw "The rollback package is missing from $backupPath."
    }
    if (-not (Test-Path -LiteralPath $offlinePath)) {
        Set-Content -LiteralPath $offlinePath -Value 'Restoring FleetOS.'
    }
    Copy-Release $backupPath $sitePath
    Remove-Item -LiteralPath $offlinePath
    Test-Site
    Remove-Item -LiteralPath $journalPath
    Write-Status 'Restored and verified the previous IIS release.'
}

function Get-RemoteCommit {
    $reference = & git.exe ls-remote --exit-code $config.Repository "refs/heads/$($config.Branch)"
    if ($LASTEXITCODE -ne 0 -or $reference -notmatch '^([0-9a-f]{40})\s') {
        throw "Could not read $($config.Branch) from the Git remote."
    }
    return $Matches[1]
}

function Test-DatabaseSchema([string]$Source) {
    $query = 'SET NOCOUNT ON; SELECT MigrationId FROM dbo.__EFMigrationsHistory UNION ALL SELECT MigrationId FROM auth.__IdentityMigrations;'
    $installed = & sqlcmd.exe -S localhost -d FleetOSDb -E -C -b -l 5 -W -h -1 -Q $query
    if ($LASTEXITCODE -ne 0) { throw 'Could not verify the IIS FleetOS database migration history.' }
    $expected = Get-ChildItem -LiteralPath @(
        (Join-Path $Source 'src\FleetOS.Infrastructure\Migrations'),
        (Join-Path $Source 'src\FleetOS.Infrastructure\Authentication\Migrations')
    ) -File | Where-Object Name -Match '^\d{14}_[^.]+\.cs$' | Select-Object -ExpandProperty BaseName

    $installed = @($installed | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    $missing = @($expected | Where-Object { $_ -notin $installed })
    $extra = @($installed | Where-Object { $_ -notin $expected })
    if ($missing.Count -or $extra.Count) {
        throw "FleetOSDb schema differs from this commit. Pending migrations: $($missing -join ', '). Database-only migrations: $($extra -join ', ')."
    }
}

function Build-Release([string]$Commit) {
    if (-not (Test-Path -LiteralPath $cachePath)) {
        Invoke-Native 'git.exe' @('init', '--bare', $cachePath)
    }
    Invoke-Native 'git.exe' @('-C', $cachePath, 'fetch', '--no-tags', '--depth=1', $config.Repository, "refs/heads/$($config.Branch)")
    $fetchedCommit = & git.exe -C $cachePath rev-parse --verify FETCH_HEAD
    if ($LASTEXITCODE -ne 0) { throw 'Could not identify the fetched Git commit.' }
    if ($fetchedCommit -ne $Commit) { return $null }

    Assert-Directory $buildPath
    if (Test-Path -LiteralPath $buildPath) { Remove-Item -LiteralPath $buildPath -Recurse -Force }
    $source = Join-Path $buildPath 'source'
    $archive = Join-Path $buildPath 'source.zip'
    $publish = Join-Path $buildPath 'publish'
    New-Item -ItemType Directory -Path $buildPath | Out-Null
    Invoke-Native 'git.exe' @('-C', $cachePath, 'archive', '--format=zip', "--output=$archive", $Commit)
    Expand-Archive -LiteralPath $archive -DestinationPath $source
    Push-Location -LiteralPath (Join-Path $source 'src\FleetOS.Web')
    try {
        Invoke-Native 'npm.cmd' @('ci', '--no-audit', '--no-fund')
        Invoke-Native 'npm.cmd' @('test')
        Invoke-Native 'npm.cmd' @('run', 'build')
    } finally { Pop-Location }

    Push-Location -LiteralPath $source
    try {
        Invoke-Native 'dotnet.exe' @('test', 'FleetOS.sln', '-c', 'Release', '--verbosity', 'quiet')
        Invoke-Native 'dotnet.exe' @('publish', 'src/FleetOS.API', '-c', 'Release', '-p:IncludeFleetOsWeb=true', '-o', $publish)
    } finally { Pop-Location }

    foreach ($file in 'FleetOS.API.dll', 'web.config', 'wwwroot\index.html') {
        if (-not (Test-Path -LiteralPath (Join-Path $publish $file))) { throw "The publish is missing $file." }
    }
    return $publish
}

$commit = $null
try {
    $config = Get-Content -LiteralPath (Join-Path $deploymentPath 'deployment.json') -Raw | ConvertFrom-Json
    Assert-Directory $deploymentPath
    Assert-Directory $sitePath
    if (Test-Path -LiteralPath $journalPath) { Restore-PreviousRelease }

    $commit = Get-RemoteCommit
    $deployed = if (Test-Path -LiteralPath $successPath) { Get-Content -LiteralPath $successPath }
    if ($commit -eq $config.Baseline -or $commit -eq $deployed) {
        if (-not (Test-Path -LiteralPath $statusPath)) {
            Write-Status "Watching $($config.Branch) after $commit. Waiting for the next push."
        }
        exit 0
    }
    if ((Test-Path -LiteralPath $failurePath) -and (Get-Content -LiteralPath $failurePath) -eq $commit -and
        (Get-Item -LiteralPath $failurePath).LastWriteTime -gt (Get-Date).AddMinutes(-15)) {
        exit 0
    }

    Write-Status "Building $($config.Branch) at $commit."
    $publishPath = Build-Release $commit
    if (-not $publishPath -or (Get-RemoteCommit) -ne $commit) {
        Write-Status 'A newer commit arrived during the build. Checking it on the next run.'
        exit 0
    }

    Test-DatabaseSchema (Join-Path $buildPath 'source')
    if (Test-Path -LiteralPath $offlinePath) { throw 'An IIS maintenance page already exists. Deployment will retry.' }
    Copy-Release $sitePath $backupPath
    Set-Content -LiteralPath $journalPath -Value $commit
    try {
        Set-Content -LiteralPath $offlinePath -Value 'Updating FleetOS.'
        Copy-Release $publishPath $sitePath
        Remove-Item -LiteralPath $offlinePath
        Test-Site
    } catch {
        $deploymentError = $_
        Restore-PreviousRelease
        throw $deploymentError
    }
    Remove-Item -LiteralPath $journalPath
    Set-Content -LiteralPath $successPath -Value $commit
    Remove-Item -LiteralPath $failurePath -ErrorAction SilentlyContinue
    Write-Status "Deployed and verified $commit at $url."
} catch {
    if ($commit) { Set-Content -LiteralPath $failurePath -Value $commit }
    Write-Status "Deployment failed. $($_.Exception.Message)"
    exit 1
}
