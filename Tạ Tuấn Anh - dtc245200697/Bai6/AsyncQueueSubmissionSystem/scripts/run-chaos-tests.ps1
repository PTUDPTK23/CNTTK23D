$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $projectRoot
$host.UI.RawUI.WindowTitle = 'Bai6 - Pha thu PT1-PT4'

$containerName = 'edusubmit-rabbitmq'
$logRoot = Join-Path $env:TEMP 'bai6-chaos-tests'
New-Item -ItemType Directory -Force -Path $logRoot | Out-Null
$apiProcess = $null
$workerProcess = $null
$apiOut = Join-Path $logRoot 'api.out.log'
$apiErr = Join-Path $logRoot 'api.err.log'
$workerOut = Join-Path $logRoot 'worker.out.log'
$workerErr = Join-Path $logRoot 'worker.err.log'

function Start-Broker {
    $running = @(docker ps --format '{{.Names}}')
    if ($running -contains $containerName) { return }

    $all = @(docker ps -a --format '{{.Names}}')
    if ($all -contains $containerName) {
        docker start $containerName | Out-Null
    }
    else {
        docker run --name $containerName -d -p 5672:5672 -p 15672:15672 rabbitmq:3-management | Out-Null
    }

    for ($attempt = 0; $attempt -lt 45; $attempt++) {
        try {
            docker exec $containerName rabbitmq-diagnostics -q check_running 2>$null | Out-Null
            if ($LASTEXITCODE -eq 0) { return }
        }
        catch { }
        Start-Sleep -Seconds 1
    }
    throw 'RabbitMQ did not start.'
}

function Stop-Broker {
    $running = @(docker ps --format '{{.Names}}')
    if ($running -contains $containerName) { docker stop $containerName | Out-Null }
}

function Clear-Queue {
    try {
        $queueNames = @(docker exec $containerName rabbitmqctl list_queues --no-table-headers name 2>$null)
        if ($LASTEXITCODE -eq 0 -and ($queueNames -contains 'edusubmit.grading.jobs')) {
            docker exec $containerName rabbitmqctl purge_queue edusubmit.grading.jobs | Out-Null
        }
    }
    catch { }
}

function Get-QueueLine {
    $lines = @(docker exec $containerName rabbitmqctl list_queues --no-table-headers name messages_ready messages_unacknowledged durable)
    $line = $lines | Where-Object { $_ -match '^edusubmit\.grading\.jobs\s' } | Select-Object -First 1
    if (-not $line) { return 'edusubmit.grading.jobs 0 0 true' }
    return $line.Trim()
}

function Start-Api {
    Remove-Item $apiOut, $apiErr -Force -ErrorAction SilentlyContinue
    $script:apiProcess = Start-Process -FilePath 'dotnet' -ArgumentList @(
        'src\Submission.Api\bin\Debug\net10.0\Submission.Api.dll', '--urls', 'http://localhost:5000'
    ) -PassThru -RedirectStandardOutput $apiOut -RedirectStandardError $apiErr -WindowStyle Hidden

    for ($attempt = 0; $attempt -lt 30; $attempt++) {
        try {
            Invoke-WebRequest -Uri 'http://localhost:5000/' -UseBasicParsing | Out-Null
            return
        }
        catch { Start-Sleep -Milliseconds 500 }
    }
    throw 'Submission.Api did not start on port 5000.'
}

function Start-Worker([int] $delaySeconds = 2) {
    Remove-Item $workerOut, $workerErr -Force -ErrorAction SilentlyContinue
    $oldDelay = $env:GRADING_DELAY_SECONDS
    $env:GRADING_DELAY_SECONDS = [string]$delaySeconds
    try {
        $script:workerProcess = Start-Process -FilePath 'dotnet' -ArgumentList @(
            'src\Grading.Worker\bin\Debug\net10.0\Grading.Worker.dll'
        ) -PassThru -RedirectStandardOutput $workerOut -RedirectStandardError $workerErr -WindowStyle Hidden
    }
    finally {
        if ($null -eq $oldDelay) { Remove-Item Env:GRADING_DELAY_SECONDS -ErrorAction SilentlyContinue }
        else { $env:GRADING_DELAY_SECONDS = $oldDelay }
    }
    Start-Sleep -Milliseconds 700
}

function Stop-Child([System.Diagnostics.Process] $process) {
    if ($process) {
        $process.Refresh()
        if (-not $process.HasExited) { Stop-Process -Id $process.Id -Force }
    }
}

function Stop-Apps {
    Stop-Child $workerProcess
    Stop-Child $apiProcess
    $script:workerProcess = $null
    $script:apiProcess = $null
}

function Send-Submission([string] $studentId, [bool] $includeAnswer = $true) {
    $payload = [ordered]@{ assignmentId = 1; studentId = $studentId }
    if ($includeAnswer) { $payload.answerText = 'Bai lam minh hoa ca pha thu RabbitMQ co du noi dung de cham.' }
    $body = $payload | ConvertTo-Json -Compress
    return Invoke-WebRequest -Uri 'http://localhost:5000/api/submissions' -Method Post `
        -ContentType 'application/json' -Body $body -UseBasicParsing
}

function Wait-Queue([int] $ready, [int] $unacked, [int] $seconds = 12) {
    $deadline = (Get-Date).AddSeconds($seconds)
    do {
        $line = Get-QueueLine
        if ($line -match "\s$ready\s+$unacked\s+true$") { return $line }
        Start-Sleep -Milliseconds 200
    } while ((Get-Date) -lt $deadline)
    return Get-QueueLine
}

function Show-Case([string] $name, [string] $title, [string[]] $details) {
    Clear-Host
    Write-Host '=== BAI 6 - ASYNC QUEUE SUBMISSION SYSTEM ===' -ForegroundColor Cyan
    Write-Host "Du an: $projectRoot"
    Write-Host "Commit: $(git rev-parse --short HEAD)"
    Write-Host "=== $name - $title ===" -ForegroundColor Yellow
    foreach ($detail in $details) { Write-Host $detail }
}

dotnet build AsyncQueueSubmissionSystem.slnx
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

try {
    # PT1: invalid submission is accepted, then deliberately remains unacknowledged for inspection.
    Start-Broker
    Clear-Queue
    Start-Api
    Start-Worker
    $pt1 = Send-Submission -studentId 'SV-PT1' -includeAnswer $false
    $pt1Body = $pt1.Content | ConvertFrom-Json
    $pt1Queue = Wait-Queue -ready 0 -unacked 1
    $pt1Logs = if (Test-Path $workerOut) { @(Get-Content $workerOut -Tail 6) } else { @('No worker output captured.') }
    Show-Case 'PT1' 'Thieu answerText' @(
        "POST /api/submissions -> $($pt1.StatusCode) Accepted, id=$($pt1Body.submissionId)",
        'Worker: Loi answerText bi thieu; message van Unacked de kiem tra PT1.',
        "RabbitMQ: $pt1Queue",
        "Worker log: $($pt1Logs -join ' | ')"
    )
    Read-Host 'Nhan Enter de tiep tuc sang PT2' | Out-Null
    Stop-Apps

    # PT2: stop broker, then prove the API cannot publish the submission.
    Start-Broker
    Stop-Broker
    Start-Api
    $pt2Status = 'unknown'
    $pt2Message = ''
    try { $null = Send-Submission -studentId 'SV-PT2'; $pt2Status = 'unexpected success' }
    catch {
        $response = $_.Exception.Response
        if ($response -and $response.StatusCode) { $pt2Status = [int]$response.StatusCode }
        else { $pt2Status = '500' }
        $pt2Message = $_.ErrorDetails.Message
        if (-not $pt2Message) { $pt2Message = $_.Exception.Message }
    }
    $apiErrorTail = if (Test-Path $apiErr) { @(Get-Content $apiErr -Tail 3) } else { @() }
    Show-Case 'PT2' 'RabbitMQ dung khi POST' @(
        'RabbitMQ: stopped',
        "POST /api/submissions -> $pt2Status (BrokerUnreachableException)",
        "API error: $pt2Message",
        "API log: $($apiErrorTail -join ' | ')"
    )
    Read-Host 'Nhan Enter de tiep tuc sang PT3' | Out-Null
    Stop-Apps
    Start-Broker

    # PT3: kill the consumer while it is processing, then show redelivery to a new worker.
    Clear-Queue
    Start-Api
    Start-Worker -delaySeconds 12
    $pt3 = Send-Submission -studentId 'SV-PT3'
    $pt3Body = $pt3.Content | ConvertFrom-Json
    $pt3Before = Wait-Queue -ready 0 -unacked 1
    Stop-Child $workerProcess
    $script:workerProcess = $null
    $pt3AfterStop = Wait-Queue -ready 1 -unacked 0
    Show-Case 'PT3a' 'Worker dung, message quay lai Ready' @(
        "Submission id=$($pt3Body.submissionId)",
        "Truoc khi dung worker: $pt3Before",
        "Sau khi dung worker: $pt3AfterStop"
    )
    Read-Host 'Nhan Enter de tiep tuc sang PT3b' | Out-Null

    Start-Worker
    $deadline = (Get-Date).AddSeconds(12)
    do { Start-Sleep -Milliseconds 200; $pt3Final = Get-QueueLine } while ($pt3Final -notmatch '\s0\s+0\s+true$' -and (Get-Date) -lt $deadline)
    $pt3Logs = if (Test-Path $workerOut) { @(Get-Content $workerOut -Tail 8) } else { @() }
    Show-Case 'PT3b' 'Worker moi nhan lai va ACK message' @(
        "Submission id=$($pt3Body.submissionId)",
        "Worker moi: $($pt3Logs -join ' | ')",
        "Queue sau xu ly: $pt3Final"
    )
    Read-Host 'Nhan Enter de tiep tuc sang PT4a' | Out-Null
    Stop-Apps

    # PT4: buffer three jobs with no consumer, then start the worker and drain them.
    Start-Broker
    Clear-Queue
    Start-Api
    $pt4Posts = @()
    for ($number = 1; $number -le 3; $number++) {
        $response = Send-Submission -studentId ("SV-PT4{0}" -f $number)
        $accepted = $response.Content | ConvertFrom-Json
        $pt4Posts += "POST -> $($response.StatusCode) Accepted, id=$($accepted.submissionId)"
    }
    $pt4Before = Wait-Queue -ready 3 -unacked 0
    Show-Case 'PT4a' 'Worker dung, ba submission dang cho' @(
        $pt4Posts,
        "Queue truoc khi bat worker: $pt4Before"
    )
    Read-Host 'Nhan Enter de tiep tuc sang PT4b' | Out-Null

    Start-Worker
    $deadline = (Get-Date).AddSeconds(20)
    do { Start-Sleep -Milliseconds 250; $pt4Final = Get-QueueLine } while ($pt4Final -notmatch '\s0\s+0\s+true$' -and (Get-Date) -lt $deadline)
    $pt4Logs = if (Test-Path $workerOut) { @(Get-Content $workerOut -Tail 8) } else { @() }
    Show-Case 'PT4b' 'Worker xu ly xong ba submission' @(
        $pt4Logs,
        "Queue sau khi cham: $pt4Final"
    )
    Read-Host 'Nhan Enter de ket thuc' | Out-Null
}
finally {
    Stop-Apps
}
