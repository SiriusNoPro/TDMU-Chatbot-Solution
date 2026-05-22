param(
    [switch]$SkipBuild,
    [switch]$SkipNpmInstall,
    [int]$WaitTimeoutSeconds = 60,
    [string]$FlowisePredictionUrl = $env:VITE_CHATBOT_PREDICTION_URL
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$logDir = Join-Path $PSScriptRoot "run-logs"
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$startedProcesses = @()

if ([string]::IsNullOrWhiteSpace($FlowisePredictionUrl)) {
    $FlowisePredictionUrl = "http://localhost:3000/api/v1/prediction/8454ee90-7a3b-46b7-9aa1-fe7cc433af52"
}

$env:VITE_CHATBOT_PREDICTION_URL = $FlowisePredictionUrl

$services = @(
    @{
        Name = "identity-service"
        Project = "src\identity-service\identity-service.csproj"
        Url = "http://localhost:5252"
        Port = 5252
    },
    @{
        Name = "content-service"
        Project = "src\content-service\content-service.csproj"
        Url = "http://localhost:5106"
        Port = 5106
    },
    @{
        Name = "schedule-service"
        Project = "src\schedule-service\schedule-service.csproj"
        Url = "http://localhost:5107"
        Port = 5107
    },
    @{
        Name = "support-service"
        Project = "src\support-service\support-service.csproj"
        Url = "http://localhost:5108"
        Port = 5108
    },
    @{
        Name = "map-service"
        Project = "src\map-service\map-service.csproj"
        Url = "http://localhost:5105"
        Port = 5105
    },
    @{
        Name = "api-gateway"
        Project = "src\api-gateway\api-gateway.csproj"
        Url = "http://localhost:5042"
        Port = 5042
    }
)

$frontends = @(
    @{
        Name = "web-user"
        Script = "dev:user"
        Url = "http://localhost:5173/"
        Port = 5173
    },
    @{
        Name = "web-admin"
        Script = "dev:admin"
        Url = "http://localhost:5174/admin/"
        Port = 5174
    }
)

function Test-PortListening {
    param([int]$Port)

    $connection = Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue |
        Select-Object -First 1
    if ($null -ne $connection) {
        return $true
    }

    $netstat = netstat -ano | Select-String "[:.]$Port\s+.*LISTENING"
    return $null -ne ($netstat | Select-Object -First 1)
}

function Invoke-Step {
    param(
        [string]$Name,
        [scriptblock]$Command
    )

    Write-Host "[run] $Name"
    & $Command
    if ($LASTEXITCODE -ne 0) {
        throw "$Name failed with exit code $LASTEXITCODE"
    }
}

function Show-LogTail {
    param(
        [string]$Path,
        [int]$LineCount = 30
    )

    if (-not (Test-Path $Path)) {
        return
    }

    $content = Get-Content -LiteralPath $Path -Tail $LineCount -ErrorAction SilentlyContinue
    if ($content) {
        Write-Host "  Log: $Path"
        foreach ($line in $content) {
            Write-Host "    $line"
        }
    }
}

function Prepare-Backend {
    if ($SkipBuild) {
        Write-Host "[skip] dotnet restore/build"
        return
    }

    $solutionPath = Join-Path $root "src\tdmu-chatbot-solution.sln"
    if (-not (Test-Path $solutionPath)) {
        throw "Solution not found: $solutionPath"
    }

    Invoke-Step "dotnet restore" { dotnet restore $solutionPath }
    Invoke-Step "dotnet build" { dotnet build $solutionPath --no-restore }
}

function Prepare-Frontend {
    if ($SkipNpmInstall) {
        Write-Host "[skip] npm install"
        return
    }

    $webRoot = Join-Path $root "src\web"
    $packageJson = Join-Path $webRoot "package.json"
    $nodeModules = Join-Path $webRoot "node_modules"

    if (-not (Test-Path $packageJson)) {
        throw "Frontend package.json not found: $packageJson"
    }

    if (Test-Path $nodeModules) {
        Write-Host "[skip] npm install, node_modules already exists"
        return
    }

    Push-Location $webRoot
    try {
        Invoke-Step "npm install" { npm install }
    }
    finally {
        Pop-Location
    }
}

function New-LogPaths {
    param([string]$Name)

    $paths = @{
        Out = Join-Path $logDir "$Name.out.log"
        Err = Join-Path $logDir "$Name.err.log"
    }

    foreach ($extension in @("out", "err")) {
        $path = Join-Path $logDir "$Name.$extension.log"
        if (Test-Path $path) {
            try {
                Remove-Item -LiteralPath $path -Force
            }
            catch {
                $stamp = Get-Date -Format "yyyyMMdd-HHmmss"
                if ($extension -eq "out") {
                    $paths.Out = Join-Path $logDir "$Name.$stamp.out.log"
                }
                else {
                    $paths.Err = Join-Path $logDir "$Name.$stamp.err.log"
                }
            }
        }
    }

    return $paths
}

function Start-Backend {
    param($Service)

    $projectPath = Join-Path $root $Service.Project
    if (-not (Test-Path $projectPath)) {
        throw "Project not found: $projectPath"
    }

    if (Test-PortListening -Port $Service.Port) {
        Write-Host "[skip] $($Service.Name) already listening on $($Service.Url)"
        return
    }

    $logs = New-LogPaths -Name $Service.Name

    $process = Start-Process `
        -FilePath "dotnet" `
        -ArgumentList @("run", "--no-restore", "--project", $Service.Project, "--launch-profile", "http") `
        -WorkingDirectory $root `
        -RedirectStandardOutput $logs.Out `
        -RedirectStandardError $logs.Err `
        -WindowStyle Hidden `
        -PassThru

    $script:startedProcesses += [pscustomobject]@{
        Name = $Service.Name
        Port = $Service.Port
        Url = $Service.Url
        Process = $process
        OutLog = $logs.Out
        ErrLog = $logs.Err
    }

    Write-Host "[start] $($Service.Name) -> $($Service.Url)"
}

function Start-Frontend {
    param($Frontend)

    $webRoot = Join-Path $root "src\web"
    if (-not (Test-Path $webRoot)) {
        throw "Frontend not found: $webRoot"
    }

    if (Test-PortListening -Port $Frontend.Port) {
        Write-Host "[skip] $($Frontend.Name) already listening on $($Frontend.Url)"
        return
    }

    $logs = New-LogPaths -Name $Frontend.Name

    $process = Start-Process `
        -FilePath "npm.cmd" `
        -ArgumentList @("run", $Frontend.Script) `
        -WorkingDirectory $webRoot `
        -RedirectStandardOutput $logs.Out `
        -RedirectStandardError $logs.Err `
        -WindowStyle Hidden `
        -PassThru

    $script:startedProcesses += [pscustomobject]@{
        Name = $Frontend.Name
        Port = $Frontend.Port
        Url = $Frontend.Url
        Process = $process
        OutLog = $logs.Out
        ErrLog = $logs.Err
    }

    Write-Host "[start] $($Frontend.Name) -> $($Frontend.Url)"
}

function Wait-StartedPorts {
    param([int]$TimeoutSeconds)

    if ($script:startedProcesses.Count -eq 0) {
        return
    }

    Write-Host ""
    Write-Host "Waiting for services to bind ports..."

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        $pending = @(
            $script:startedProcesses |
                Where-Object { -not (Test-PortListening -Port $_.Port) }
        )

        if ($pending.Count -eq 0) {
            Write-Host "[ok] All started services are listening"
            return
        }

        Start-Sleep -Seconds 2
    } while ((Get-Date) -lt $deadline)

    Write-Host "[warn] Some services did not bind ports within ${TimeoutSeconds}s"
    foreach ($item in $pending) {
        $process = $item.Process
        $process.Refresh()
        $status = "still running"
        if ($process.HasExited) {
            $status = "exited with code $($process.ExitCode)"
        }

        Write-Host "  $($item.Name) on port $($item.Port): not listening ($status)"
        Show-LogTail -Path $item.ErrLog
        Show-LogTail -Path $item.OutLog
    }
}

Prepare-Backend
Prepare-Frontend

foreach ($service in $services) {
    Start-Backend -Service $service
}

foreach ($frontend in $frontends) {
    Start-Frontend -Frontend $frontend
}

Wait-StartedPorts -TimeoutSeconds $WaitTimeoutSeconds

Write-Host ""
Write-Host "Local URLs:"
Write-Host "  User frontend : http://localhost:5173/"
Write-Host "  Admin frontend: http://localhost:5174/admin/"
Write-Host "  API gateway   : http://localhost:5042/"
Write-Host "  Identity docs : http://localhost:5252/swagger/index.html"
Write-Host "  Flowise       : $FlowisePredictionUrl"
Write-Host ""
Write-Host "Logs: $logDir"

$ports = @($services.Port + $frontends.Port) | Sort-Object
Write-Host ""
Write-Host "Listening ports:"
foreach ($port in $ports) {
    $rows = netstat -ano | Select-String "[:.]$port\s+.*LISTENING"
    if ($rows) {
        foreach ($row in $rows) {
            Write-Host "  $($row.Line.Trim())"
        }
    }
    else {
        Write-Host "  port ${port}: not listening"
    }
}
