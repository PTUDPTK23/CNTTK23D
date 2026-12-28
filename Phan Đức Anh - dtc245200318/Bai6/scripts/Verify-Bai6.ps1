param([string]$BaseUrl = "http://localhost:5000")

$ErrorActionPreference = "Stop"

function Assert-StatusCode {
    param([scriptblock]$Action, [int]$Expected, [string]$Name)

    try {
        $response = & $Action
        $actual = [int]$response.StatusCode
    }
    catch {
        $actual = [int]$_.Exception.Response.StatusCode
    }

    if ($actual -ne $Expected) {
        throw "${Name}: expected HTTP $Expected, got HTTP $actual"
    }
    Write-Host "PASS $Name -> HTTP $actual"
}

$health = Invoke-RestMethod -Method Get -Uri "$BaseUrl/"
if ($health.service -ne "Submission.Api" -or $health.status -ne "running") {
    throw "Health response did not match the expected service."
}
Write-Host "PASS GET / -> service=$($health.service), status=$($health.status)"

$missingAnswer = '{"assignmentId":6,"studentId":"DTC245200318","priority":1}'
Assert-StatusCode -Name "POST missing answerText" -Expected 400 -Action {
    Invoke-WebRequest -Method Post -Uri "$BaseUrl/api/submissions" -ContentType "application/json" -Body $missingAnswer
}

$invalidPriority = '{"assignmentId":6,"studentId":"DTC245200318","answerText":"test","priority":9}'
Assert-StatusCode -Name "POST priority 9" -Expected 400 -Action {
    Invoke-WebRequest -Method Post -Uri "$BaseUrl/api/submissions" -ContentType "application/json" -Body $invalidPriority
}

Assert-StatusCode -Name "GET missing submission" -Expected 404 -Action {
    Invoke-WebRequest -Method Get -Uri "$BaseUrl/api/submissions/999999"
}
