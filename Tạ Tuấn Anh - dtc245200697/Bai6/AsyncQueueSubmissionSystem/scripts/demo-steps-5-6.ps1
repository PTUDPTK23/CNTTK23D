$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $projectRoot

Write-Host '=== BAI 6 - BUOC 5-6: NOP BAI, WORKER, TRANG THAI ==='
dotnet build AsyncQueueSubmissionSystem.slnx
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

$containerName = 'edusubmit-rabbitmq'
$runningContainers = docker ps --format '{{.Names}}'
if ($runningContainers -notcontains $containerName) {
    $allContainers = docker ps -a --format '{{.Names}}'
    if ($allContainers -contains $containerName) {
        docker start $containerName | Out-Null
    }
    else {
        docker run --name $containerName --rm -d -p 5672:5672 -p 15672:15672 rabbitmq:3-management | Out-Null
    }
}
docker exec $containerName rabbitmqctl await_startup | Out-Null

$apiOutput = Join-Path $env:TEMP 'edusubmit-api-demo.log'
$apiError = Join-Path $env:TEMP 'edusubmit-api-demo.err.log'
$workerOutput = Join-Path $env:TEMP 'edusubmit-worker-demo.log'
$workerError = Join-Path $env:TEMP 'edusubmit-worker-demo.err.log'
Remove-Item $apiOutput, $apiError, $workerOutput, $workerError -Force -ErrorAction SilentlyContinue

$api = Start-Process -FilePath 'dotnet' -ArgumentList @(
    'src\Submission.Api\bin\Debug\net10.0\Submission.Api.dll',
    '--urls', 'http://localhost:5000'
) -PassThru -RedirectStandardOutput $apiOutput -RedirectStandardError $apiError -WindowStyle Hidden
$worker = $null
try {
    $apiReady = $false
    for ($attempt = 0; $attempt -lt 30; $attempt++) {
        try {
            Invoke-WebRequest -Uri 'http://localhost:5000/' -UseBasicParsing | Out-Null
            $apiReady = $true
            break
        }
        catch { Start-Sleep -Milliseconds 500 }
    }
    if (-not $apiReady) { throw 'Submission.Api did not start on port 5000.' }

    $submissionIds = @()
    for ($number = 1; $number -le 4; $number++) {
        $payload = @{
            assignmentId = 1
            studentId = ('SV{0:D3}' -f $number)
            answerText = "Bai lam so $number de minh hoa luong nop bai bat dong bo qua RabbitMQ."
        } | ConvertTo-Json -Compress
        $response = Invoke-WebRequest -Uri 'http://localhost:5000/api/submissions' `
            -Method Post -ContentType 'application/json' -Body $payload -UseBasicParsing
        $accepted = $response.Content | ConvertFrom-Json
        $submissionIds += $accepted.submissionId
        Write-Host "POST /api/submissions -> $($response.StatusCode) $($response.StatusDescription), id=$($accepted.submissionId)"
    }

    Write-Host 'Queue truoc khi bat worker:'
    $queueBefore = docker exec $containerName rabbitmqctl list_queues --no-table-headers name messages_ready messages_unacknowledged durable |
        Where-Object { $_ -match '^edusubmit\.grading\.jobs' }
    Write-Host $queueBefore

    $worker = Start-Process -FilePath 'dotnet' -ArgumentList @(
        'src\Grading.Worker\bin\Debug\net10.0\Grading.Worker.dll'
    ) -PassThru -RedirectStandardOutput $workerOutput -RedirectStandardError $workerError -WindowStyle Hidden

    $deadline = (Get-Date).AddSeconds(25)
    do {
        Start-Sleep -Milliseconds 500
        $gradedLines = @()
        if (Test-Path $workerOutput) {
            $gradedLines = @(Get-Content $workerOutput | Where-Object { $_ -match 'Da cham submission' })
        }
    } while ($gradedLines.Count -lt 4 -and (Get-Date) -lt $deadline)
    if ($gradedLines.Count -ne 4) {
        if (Test-Path $workerError) { Get-Content $workerError | Write-Host }
        throw "Expected four grading results; found $($gradedLines.Count)."
    }

    Write-Host 'Worker output:'
    $gradedLines | ForEach-Object { Write-Host $_ }
    Write-Host 'Queue sau khi worker cham xong:'
    $queueAfter = docker exec $containerName rabbitmqctl list_queues --no-table-headers name messages_ready messages_unacknowledged durable |
        Where-Object { $_ -match '^edusubmit\.grading\.jobs' }
    Write-Host $queueAfter

    Write-Host 'GET status sau khi worker cham:'
    $statusSummary = @()
    foreach ($submissionId in $submissionIds) {
        $status = Invoke-RestMethod -Uri "http://localhost:5000/api/submissions/$submissionId" -Method Get
        $statusSummary += "$submissionId=$($status.status)"
    }
    Write-Host ($statusSummary -join ', ')
}
finally {
    foreach ($process in @($worker, $api)) {
        if ($process) {
            $process.Refresh()
            if (-not $process.HasExited) { Stop-Process -Id $process.Id -Force }
        }
    }
}
