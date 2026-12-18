param(
    [ValidateSet("Submit","Check","Priority","Broker")][string]$Mode = "Submit",
    [ValidateRange(1,100)][int]$Count = 4,
    [ValidateRange(1,3)][int]$Priority = 1,
    [int]$StatusId = 1001
)
$ErrorActionPreference = "Stop"
$base = "http://localhost:5000"
function Call-Api([string]$Title, [string]$Path, [string]$Body) {
    Write-Host "`n=== $Title ===" -ForegroundColor Cyan
    if ($Body) {
        $tmp = [IO.Path]::GetTempFileName()
        try {
            [IO.File]::WriteAllText($tmp, $Body, (New-Object System.Text.UTF8Encoding($false)))
            & curl.exe -sS -i --max-time 25 -w "`nTime: %{time_total} s`n" -X POST -H "Content-Type: application/json" --data-binary "@$tmp" "$base$Path"
        } finally { Remove-Item $tmp -Force -ErrorAction SilentlyContinue }
    } else {
        & curl.exe -sS -i --max-time 25 -w "`nTime: %{time_total} s`n" "$base$Path"
    }
}
function Get-Body([int]$id, [int]$p) {
    @{ assignmentId = 7; studentId = "DTC245200551"; answerText = "RabbitMQ va Worker Service xu ly bai nop bat dong bo - bai $id."; priority = $p } | ConvertTo-Json -Compress
}
switch ($Mode) {
    "Submit" {
        for ($i=1; $i -le $Count; $i++) {
            Call-Api "POST $i/$Count (priority=$Priority)" "/api/submissions" (Get-Body $i $Priority)
        }
    }
    "Check" {
        Call-Api "GET / (200)" "/" ""
        Call-Api "GET status $StatusId (200 neu ID da nop)" "/api/submissions/$StatusId" ""
        Call-Api "GET khong ton tai (404)" "/api/submissions/999999" ""
        Call-Api "Thieu answerText (400)" "/api/submissions" '{"assignmentId":7,"studentId":"DTC245200551"}'
        Call-Api "JSON hong (400)" "/api/submissions" '{ abc'
        Call-Api "Priority 9 (400)" "/api/submissions" (Get-Body 9 9)
    }
    "Priority" {
        Call-Api "BT1 Priority 3 (202)" "/api/submissions" (Get-Body 3 3)
        Call-Api "BT1 Priority 9 (400)" "/api/submissions" (Get-Body 9 9)
    }
    "Broker" {
        Call-Api "Broker dang tat (du kien 503)" "/api/submissions" (Get-Body 1 1)
    }
}
